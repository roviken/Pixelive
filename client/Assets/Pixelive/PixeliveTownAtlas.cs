using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pixelive
{
    [Serializable]
    public sealed class PixeliveTownAtlas
    {
        public int cellWidth = 96, cellHeight = 144, footX = 48, footY = 132;
        // Default cycle is 0.8 projected units. A loaded Town8 manifest replaces it.
        public float ppu = 144, cycle = 0.8f, idleFps = 4;
        public Layer[] layers;

        [Serializable]
        public sealed class Layer
        {
            public string item, path;
            public int order;
            public int[] orderByDirection;
            public bool dye;
            public int top;
            public int Order(int row) => orderByDirection?.Length == 8 ? orderByDirection[row] : order;
        }

        public void Validate()
        {
            if (cellWidth < 1 || cellHeight < 1 || cellWidth > 4096 / 12 || cellHeight > 4096 / 8 ||
                footX <= 0 || footX >= cellWidth || footY <= 0 || footY > cellHeight ||
                !(ppu > 0 && cycle > 0 && idleFps > 0) || layers == null || layers.Length == 0)
                throw new ArgumentException("Invalid town atlas geometry");
            var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var l in layers)
                if (l == null || string.IsNullOrWhiteSpace(l.item) || string.IsNullOrWhiteSpace(l.path) ||
                    !l.path.StartsWith("Town8/", StringComparison.Ordinal) || l.path.Contains("..") || !paths.Add(l.path) ||
                    l.top < 0 || l.top >= footY ||
                    (l.orderByDirection != null && l.orderByDirection.Length != 0 && l.orderByDirection.Length != 8))
                    throw new ArgumentException("Invalid or duplicate Town8 layer");
        }

        public bool Fits(Texture2D tex) => tex != null && tex.width == cellWidth * 12 && tex.height == cellHeight * 8;
        public Rect Cell(int row, int col) => new Rect(col * cellWidth, (7 - row) * cellHeight, cellWidth, cellHeight);
        public Vector2 Pivot => new Vector2((float)footX / cellWidth, 1f - (float)footY / cellHeight);

        public List<Layer> Resolve(string role, PixeliveOutfitLoadout outfit)
        {
            int c = PixeliveAppearanceCatalog.CharacterIndex(role);
            var required = new HashSet<string> { PixeliveAppearanceCatalog.BodyId(c), PixeliveAppearanceCatalog.FaceId(c) };
            for (int slot = 0; slot < 8; slot++)
            {
                int style = outfit.GetSlot(slot);
                if (style >= 0) required.Add(PixeliveAppearanceCatalog.ItemId(c, slot, style));
                else if (slot == 4) required.Add(PixeliveAppearanceCatalog.UnderwearCoatId(c));
                else if (slot == 6) required.Add(PixeliveAppearanceCatalog.UnderwearShoeId(c));
            }
            var selected = new List<Layer>();
            foreach (string item in required)
            {
                int before = selected.Count;
                foreach (var layer in layers) if (layer.item == item) selected.Add(layer);
                if (selected.Count == before) return null;
            }
            for (int row = 0; row < 8; row++)
            {
                var orders = new HashSet<int>();
                foreach (var layer in selected) if (!orders.Add(layer.Order(row))) return null;
            }
            return selected;
        }
    }

    public struct PixeliveAtlasMotion
    {
        public int Row { get; private set; }
        public int Column { get; private set; }
        private float distance, idle;
        private bool moving, initialized;

        public void Snapshot(Vector3 screen, bool walking, float cycle)
        {
            if (!initialized) { Row = 3; Column = 8; initialized = true; }
            if (!walking)
            {
                if (moving) { Column = 8; idle = 0; distance = 0; }
                moving = false;
                return;
            }
            Row = ((int)Math.Floor(Math.Atan2(screen.x, screen.y) * 4 / Math.PI + 0.5) + 8) % 8;
            distance = (distance + screen.magnitude) % cycle;
            Column = Math.Min(7, (int)(distance * 8 / cycle));
            moving = true;
        }

        public void Tick(float dt, float fps)
        {
            if (moving) return;
            idle = (idle + dt * fps) % 4;
            Column = 8 + (int)idle;
        }
    }

    // A room shares one lazily sliced texture per active layer.
    public sealed class PixeliveAtlasLibrary : IDisposable
    {
        public readonly PixeliveTownAtlas Spec;
        internal sealed class Sheet
        {
            public int users;
            public Texture2D texture;
            public bool failed;
            public readonly Sprite[] cells = new Sprite[96];
        }
        private readonly Dictionary<string, Sheet> sheets = new Dictionary<string, Sheet>();
        private ResourceRequest loading;
        private string loadingPath;

        public PixeliveAtlasLibrary(PixeliveTownAtlas spec) { spec.Validate(); Spec = spec; }

#if UNITY_EDITOR
        // Allows the editor check to exercise actual Unity renderers without shipping test art.
        public Func<string, Texture2D> TestTexture;
#endif

        public static PixeliveAtlasLibrary Load()
        {
            var json = Resources.Load<TextAsset>("Town8/manifest");
            if (json == null) return null;
            try { return new PixeliveAtlasLibrary(JsonUtility.FromJson<PixeliveTownAtlas>(json.text)); }
            catch (Exception ex) { Debug.LogWarning("Town8 manifest ignored: " + ex.Message); return null; }
        }

        internal Sheet Acquire(string path)
        {
            if (!sheets.TryGetValue(path, out var sheet))
            {
                sheets[path] = sheet = new Sheet();
#if UNITY_EDITOR
                if (TestTexture != null) sheet.texture = TestTexture(path);
#endif
            }
            sheet.users++;
            return sheet;
        }

        internal void Release(string path)
        {
            if (!sheets.TryGetValue(path, out var sheet) || --sheet.users > 0) return;
            sheets.Remove(path);
            Free(sheet);
        }

        private void Free(Sheet sheet)
        {
            foreach (var cell in sheet.cells)
            {
                if (cell == null) continue;
                if (Application.isPlaying) UnityEngine.Object.Destroy(cell);
                else UnityEngine.Object.DestroyImmediate(cell);
            }
#if UNITY_EDITOR
            if (TestTexture != null) return;
#endif
            if (sheet.texture != null) Resources.UnloadAsset(sheet.texture);
        }

        public void Tick()
        {
            if (loading != null)
            {
                if (!loading.isDone) return;
                var texture = loading.asset as Texture2D;
                if (sheets.TryGetValue(loadingPath, out var sheet))
                {
                    sheet.failed = !Spec.Fits(texture);
                    if (!sheet.failed) sheet.texture = texture;
                    else Debug.LogWarning("Unavailable or invalid 12x8 atlas " + loadingPath);
                }
                if (texture != null && (!sheets.ContainsKey(loadingPath) || !Spec.Fits(texture)))
                    Resources.UnloadAsset(texture);
                loading = null;
            }
            foreach (var pair in sheets)
            {
                if (pair.Value.texture != null || pair.Value.failed) continue;
                loadingPath = pair.Key;
                loading = Resources.LoadAsync<Texture2D>(loadingPath);
                return;
            }
        }

        public void Dispose()
        {
            foreach (var sheet in sheets.Values) Free(sheet);
            sheets.Clear();
        }
    }

    public sealed class PixeliveAtlasActor : IDisposable
    {
        private readonly PixeliveAtlasLibrary library;
        private readonly PixeliveTownActor pose;
        private readonly SpriteRenderer body;
        private readonly GameObject root;
        private readonly SortingGroup group;
        private readonly List<SpriteRenderer> renderers = new List<SpriteRenderer>();
        private readonly List<PixeliveAtlasLibrary.Sheet> sheets = new List<PixeliveAtlasLibrary.Sheet>();
        private List<PixeliveTownAtlas.Layer> layers;
        private string outfitKey;
        private PixeliveAtlasMotion motion;
        private float headHeight;
        private int previous = -1;
        private Vector3 pendingTravel, target;
        private float remaining;
        private float lastSnapshotTime = -1f;
        private bool placed;
        private bool reenter;
        private bool reanchorPending;
        private bool selfPredict;
        private bool driveHeld;
        private Vector2 driveLogical;
        // Set when a held-key snapshot does not advance authority. Presentation
        // then stays on the stop side of that authoritative point.
        private bool authorityHeldStop;
        // A start snapshot can still be idle before the server takes the first step.
        // Only a stop after authority has moved during this hold is a real stop.
        private bool authorityMovedWhileHeld;
        private PixelivePlazaConfig plaza;
        private readonly List<TravelSegment> queuedTravel = new List<TravelSegment>(4);
        // Presentation may lead the latest authority by this much logical walk
        // while a key is held. Widened to 0.56 so ~98ms RTT first-move snapshots
        // arrive without freezing at LeadLimit while staying well below ReanchorSlack (0.72).
        private const float LeadLimit = 0.56f;
        // While a key is held, stay at walk speed inside this logical deadband.
        // One snapshot is about 0.2 logical units, so packet timing does not set speed.
        private const float CorrectDeadband = 0.34f;
        // Outside the deadband, correction may change this frame by at most this fraction.
        private const float CorrectFraction = 0.10f;
        // Town walk is 0.004 logical units per ms. A snapshot may also include a
        // collision push, bounded here by two player radii. There is no teleport flag.
        private const float MoveSpeedPerMs = 0.004f;
        private const float ReanchorSlack = 0.72f;

        private struct TravelSegment
        {
            public Vector3 travel;
            public float duration;
            public Vector3 end;
        }
        public bool Active => root.activeSelf;
        public bool Placed => placed;
        public int Frame => previous;

        // The next self snapshot is a room re-entry. Land on that projection and
        // drop whatever travel belonged to the previous room.
        public void BeginRoomReentry()
        {
            reenter = true;
            placed = false;
        }

        // Self presentation predicts at walk speed. Remote actors never call this.
        public void EnableSelfPrediction() => selfPredict = true;

        public void SetSelfDrive(Vector2 logical, bool held)
        {
            if (!selfPredict) return;
            bool nextHeld = held && logical.sqrMagnitude > 0.0001f;
            if (!nextHeld)
            {
                driveLogical = Vector2.zero;
                driveHeld = false;
                authorityHeldStop = false;
                authorityMovedWhileHeld = false;
                return;
            }
            if (driveHeld && (logical - driveLogical).sqrMagnitude > 0.0001f)
            {
                // Switching held direction clears any previous obstacle stop and
                // waits for authority to advance in the new direction.
                authorityHeldStop = false;
                authorityMovedWhileHeld = false;
            }
            driveLogical = logical;
            driveHeld = true;
        }

        public PixeliveAtlasActor(PixeliveAtlasLibrary library, PixeliveTownActor pose, SpriteRenderer body)
        {
            this.library = library;
            this.pose = pose;
            this.body = body;
            root = new GameObject("Town8");
            root.transform.SetParent(body.transform, false);
            group = root.AddComponent<SortingGroup>();
            root.SetActive(false);
        }

        public bool Snapshot(Vector2 logical, PixelivePlazaConfig plaza, string role, string appearance)
        {
            this.plaza = plaza;
            Vector3 previousEnd = plaza.Project(pose.LastLogicalPos);
            Vector3 nextEnd = plaza.Project(logical);
            var delta = logical - pose.LastLogicalPos;
            bool moving = delta.sqrMagnitude > 0.0001f;
            // Snapshots carry no server time. Play this displacement over the
            // observed gap since the previous snapshot. An unfinished segment
            // keeps its remaining authoritative travel; the new segment waits.
            float now = Time.unscaledTime;
            float gap = lastSnapshotTime >= 0f ? now - lastSnapshotTime : 0.05f;
            float interval = 0.05f;
            if (lastSnapshotTime >= 0f && gap >= 0.001f) interval = Mathf.Min(gap, 0.25f);
            lastSnapshotTime = now;
            // The playback cap stays 0.25 s. The re-anchor budget uses the observed
            // gap, and at least 50 ms, so a same-frame packet is not treated as a jump.
            float gapMs = Mathf.Max(gap * 1000f, 50f);
            float jump = delta.magnitude;
            bool discontinuity = reenter || (placed && jump > MoveSpeedPerMs * gapMs + ReanchorSlack);
            reenter = false;
            if (discontinuity)
            {
                queuedTravel.Clear();
                pendingTravel = Vector3.zero;
                remaining = 0f;
                target = nextEnd;
                moving = false;
                reanchorPending = true;
                authorityHeldStop = false;
                authorityMovedWhileHeld = false;
            }
            else if (selfPredict)
            {
                // Logical authority still advances below. Presentation stays put
                // and Tick walks at the held-key speed, then corrects within bounds.
                queuedTravel.Clear();
                pendingTravel = Vector3.zero;
                remaining = 0f;
                target = nextEnd;
                // A held key whose snapshot did not move is an authority stop only
                // after authority has already moved during this hold. The first
                // snapshots can still be at rest before the server steps, and that
                // idle packet must not pull the predicted body back.
                if (moving)
                {
                    if (driveHeld) authorityMovedWhileHeld = true;
                    authorityHeldStop = false;
                }
                else authorityHeldStop = driveHeld && authorityMovedWhileHeld;
            }
            else
            {
                bool unfinished = remaining > 0f || queuedTravel.Count > 0;
                if (moving)
                {
                    if (unfinished)
                        queuedTravel.Add(new TravelSegment { travel = nextEnd - previousEnd, duration = interval, end = nextEnd });
                    else
                    {
                        target = nextEnd;
                        Vector3 start = placed ? body.transform.position : previousEnd;
                        pendingTravel = target - start;
                        remaining = interval;
                    }
                }
                else if (!unfinished)
                {
                    target = nextEnd;
                    pendingTravel = Vector3.zero;
                    remaining = 0;
                    motion.Snapshot(Vector3.zero, false, library.Spec.cycle);
                }
            }
            // A stop or a later move does not rewrite the active segment end.
            // Logical authority still advances to this snapshot below.
            string key = role + "|" + appearance;
            if (outfitKey != key)
            {
                outfitKey = key;
                var outfit = PixeliveAppearanceCatalog.ResolveNetworkOutfit(role, appearance);
                var next = library.Spec.Resolve(role, outfit);
                // Acquire before releasing to preserve unchanged sheets on a wardrobe edit.
                var acquired = new List<PixeliveAtlasLibrary.Sheet>();
                if (next != null) foreach (var layer in next) acquired.Add(library.Acquire(layer.path));
                ReleaseLayers();
                layers = next;
                if (layers != null)
                {
                    headHeight = 0;
                    foreach (var layer in layers)
                    {
                        sheets.Add(acquired[sheets.Count]);
                        int index = sheets.Count - 1;
                        if (index == renderers.Count)
                        {
                            var child = new GameObject("Layer");
                            child.transform.SetParent(root.transform, false);
                            renderers.Add(child.AddComponent<SpriteRenderer>());
                        }
                        var renderer = renderers[index];
                        renderer.enabled = true;
                        renderer.sortingLayerID = body.sortingLayerID;
                        renderer.color = layer.dye ? (Color)PixeliveAppearanceCatalog.HairPalette[outfit.Color] : Color.white;
                        headHeight = Mathf.Max(headHeight, (library.Spec.footY - layer.top) / library.Spec.ppu + 0.05f);
                    }
                }
            }
            if (layers == null) return false;
            if (!Ready()) return false;
            pose.External(logical, moving, headHeight);
            if (reanchorPending || !placed)
            {
                bool traveling = remaining > 0f || queuedTravel.Count > 0;
                body.transform.position = reanchorPending || !traveling ? nextEnd : previousEnd;
                if (reanchorPending)
                {
                    queuedTravel.Clear();
                    pendingTravel = Vector3.zero;
                    remaining = 0f;
                    target = nextEnd;
                    motion.Snapshot(Vector3.zero, false, library.Spec.cycle);
                    reanchorPending = false;
                }
                placed = true;
            }
            body.enabled = false;
            root.SetActive(true);
            // Self snapshots update the authority target only. A backlog or an
            // outfit recovery closes any excess on later ticks, at walk or
            // correction speed, instead of moving the body here.
            return true;
        }

        private void TickSelf(float dt, float cycle)
        {
            if (plaza == null) return;
            Vector3 pos = body.transform.position;
            Vector3 walk = Vector3.zero;
            float walkLen = 0f;
            Vector3 dir = Vector3.zero;
            if (driveHeld)
            {
                float mag = Mathf.Max(1f, driveLogical.magnitude);
                Vector2 logicalStep = driveLogical * (MoveSpeedPerMs * dt * 1000f / mag);
                walk = plaza.Project(logicalStep);
                walkLen = walk.magnitude;
                if (walkLen > 0.0000001f) dir = walk / walkLen;
            }
            Vector3 next;
            if (!driveHeld)
            {
                // Released keys settle at the walk projection speed of this offset.
                next = SettleToward(pos, target, dt);
            }
            else if (authorityHeldStop)
            {
                // Authority has stopped. Catch up to that point, and do not walk past it.
                next = SettleToward(pos, target, dt);
            }
            else if (walkLen <= 0.0000001f)
            {
                next = pos;
            }
            else
            {
                // Walk at the stable speed. Inside the deadband the snapshot does
                // not change this frame's speed. Outside it, correction stays small
                // and cannot reverse the held direction.
                next = pos + walk;
                Vector3 error = target - next;
                float alongErr = Vector3.Dot(error, dir);
                Vector3 side = error - dir * alongErr;
                float deadband = plaza.Project(driveLogical * (CorrectDeadband / Mathf.Max(1f, driveLogical.magnitude))).magnitude;
                float budget = walkLen * CorrectFraction;
                float alongCorr = 0f;
                if (alongErr > deadband) alongCorr = Mathf.Min(alongErr - deadband, budget);
                else if (alongErr < -deadband) alongCorr = Mathf.Max(alongErr + deadband, -budget);
                if (walkLen + alongCorr < 0f) alongCorr = -walkLen;
                float sideBudget = budget;
                Vector3 sideCorr = side.magnitude <= sideBudget ? side : side.normalized * sideBudget;
                next += dir * alongCorr + sideCorr;
                Vector3 delta = next - pos;
                float maxStep = walkLen * (1f + CorrectFraction);
                if (delta.magnitude > maxStep) next = pos + delta.normalized * maxStep;
                if (Vector3.Dot(next - pos, dir) < 0f) next = pos;
                // Soft-taper forward speed in the upper lead band so high-RTT frames
                // do not hard-freeze for multiple frames at LeadLimit.
                float leadProj = plaza.Project(driveLogical * (LeadLimit / Mathf.Max(1f, driveLogical.magnitude))).magnitude;
                float aheadBefore = Vector3.Dot(pos - target, dir);
                float softStart = leadProj * 0.65f;
                if (aheadBefore > softStart && leadProj > softStart)
                {
                    float t = Mathf.Clamp01((aheadBefore - softStart) / (leadProj - softStart));
                    float taper = Mathf.Lerp(1f, 0.25f, t);
                    Vector3 stepDelta = next - pos;
                    float alongStep = Vector3.Dot(stepDelta, dir);
                    if (alongStep > 0f) next = pos + (stepDelta - dir * alongStep) + dir * (alongStep * taper);
                }
                float aheadAfter = Vector3.Dot(next - target, dir);
                if (aheadAfter > leadProj) next -= dir * (aheadAfter - leadProj);
                if (Vector3.Dot(next - pos, dir) < 0f) next = pos;
            }
            // Presentation only. Logical authority stays the snapshot position.
            // The drawn body is resolved onto a standable point so it cannot
            // cross the authority stop and enter an obstacle.
            next = KeepStandable(next);
            if (driveHeld && !authorityHeldStop && walkLen > 0.0000001f)
            {
                float leadProj = plaza.Project(driveLogical * (LeadLimit / Mathf.Max(1f, driveLogical.magnitude))).magnitude;
                float aheadAfter = Vector3.Dot(next - target, dir);
                if (aheadAfter > leadProj) next -= dir * (aheadAfter - leadProj);
                if (Vector3.Dot(next - pos, dir) < 0f) next = pos;
                next = KeepStandable(next);
            }
            // Gait follows the walked projection only. Correction and settle
            // move the body, and they do not advance the walk cycle.
            float walked = 0f;
            if (driveHeld && !authorityHeldStop && walkLen > 0.0000001f)
            {
                walked = Vector3.Dot(next - pos, dir);
                if (walked < 0f) walked = 0f;
                if (walked > walkLen) walked = walkLen;
            }
            if (walked > 0.0000001f) motion.Snapshot(dir * walked, true, cycle);
            else motion.Snapshot(Vector3.zero, false, cycle);
            body.transform.position = next;
            LimitLeadGap();
        }

        // Same stand test the server uses, applied only to presentation.
        private Vector3 KeepStandable(Vector3 world)
        {
            if (plaza == null) return world;
            Vector2 logical = new Vector2(world.x + 2f * world.y, 2f * world.y - world.x);
            // A point that already stands stays put. Any point that fails the
            // stand test takes the resolved position, including a correction
            // smaller than the old squared-distance epsilon.
            if (CanStandPresentation(logical)) return world;
            Vector2 resolved = EnsureStandable(ResolvePresentation(logical));
            return plaza.Project(resolved);
        }

        private bool CanStandPresentation(Vector2 pos)
        {
            float bound = plaza.PlayerCenterBounds;
            float radius = plaza.PlayerRadius;
            if (Mathf.Abs(pos.x) > bound || Mathf.Abs(pos.y) > bound) return false;
            if (plaza.CircleObstacles != null)
            {
                foreach (var circle in plaza.CircleObstacles)
                    if (Vector2.Distance(pos, circle.Center) < circle.Radius + radius) return false;
            }
            if (plaza.RectObstacles != null)
            {
                foreach (var rect in plaza.RectObstacles)
                {
                    float dx = pos.x - Mathf.Clamp(pos.x, rect.MinX, rect.MaxX);
                    float dy = pos.y - Mathf.Clamp(pos.y, rect.MinY, rect.MaxY);
                    if (dx * dx + dy * dy < radius * radius - 0.000001f) return false;
                }
            }
            return true;
        }

        private Vector2 EnsureStandable(Vector2 logical)
        {
            Vector2 resolved = logical;
            for (int iter = 0; iter < 4; iter++)
            {
                if (CanStandPresentation(resolved)) return resolved;
                resolved = ResolvePresentation(resolved);
                if (CanStandPresentation(resolved)) return resolved;
                // Resolve can land a hair inside the stand radius. Step outward
                // until the same stand test used by the plaza accepts the point.
                if (plaza.CircleObstacles != null)
                {
                    foreach (var obs in plaza.CircleObstacles)
                    {
                        Vector2 delta = resolved - obs.Center;
                        float dist = delta.magnitude;
                        float minDist = obs.Radius + plaza.PlayerRadius;
                        if (dist < minDist)
                        {
                            Vector2 dir = dist <= 0.0000001f ? Vector2.right : delta / dist;
                            resolved = obs.Center + dir * (minDist + 0.0001f);
                        }
                    }
                }
                if (plaza.RectObstacles != null)
                {
                    foreach (var obs in plaza.RectObstacles)
                    {
                        float nearestX = Mathf.Clamp(resolved.x, obs.MinX, obs.MaxX);
                        float nearestY = Mathf.Clamp(resolved.y, obs.MinY, obs.MaxY);
                        Vector2 delta = new Vector2(resolved.x - nearestX, resolved.y - nearestY);
                        float dist = delta.magnitude;
                        if (dist < plaza.PlayerRadius)
                        {
                            Vector2 dir = dist <= 0.0000001f ? Vector2.down : delta / dist;
                            resolved = new Vector2(nearestX, nearestY) + dir * (plaza.PlayerRadius + 0.0001f);
                        }
                    }
                }
            }
            return resolved;
        }

        private Vector2 ResolvePresentation(Vector2 logical)
        {
            float bound = plaza.PlayerCenterBounds;
            float radius = plaza.PlayerRadius;
            float px = Mathf.Clamp(logical.x, -bound, bound);
            float py = Mathf.Clamp(logical.y, -bound, bound);
            for (int iter = 0; iter < 3; iter++)
            {
                px = Mathf.Clamp(px, -bound, bound);
                py = Mathf.Clamp(py, -bound, bound);
                if (plaza.CircleObstacles != null)
                {
                    foreach (var obs in plaza.CircleObstacles)
                    {
                        float dx = px - obs.Center.x;
                        float dy = py - obs.Center.y;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        float minDist = obs.Radius + radius;
                        if (dist < minDist)
                        {
                            if (dist == 0f)
                            {
                                px = obs.Center.x + minDist;
                                py = obs.Center.y;
                            }
                            else
                            {
                                float scale = minDist / dist;
                                px = obs.Center.x + dx * scale;
                                py = obs.Center.y + dy * scale;
                            }
                        }
                    }
                }
                if (plaza.RectObstacles != null)
                {
                    foreach (var obs in plaza.RectObstacles)
                    {
                        float nearestX = Mathf.Clamp(px, obs.MinX, obs.MaxX);
                        float nearestY = Mathf.Clamp(py, obs.MinY, obs.MaxY);
                        float dx = px - nearestX;
                        float dy = py - nearestY;
                        float distSq = dx * dx + dy * dy;
                        if (distSq == 0f)
                        {
                            float penLeft = px - obs.MinX;
                            float penRight = obs.MaxX - px;
                            float penBottom = py - obs.MinY;
                            float penTop = obs.MaxY - py;
                            float minPen = Mathf.Min(Mathf.Min(penLeft, penRight), Mathf.Min(penBottom, penTop));
                            if (minPen == penLeft) px = obs.MinX - radius;
                            else if (minPen == penRight) px = obs.MaxX + radius;
                            else if (minPen == penBottom) py = obs.MinY - radius;
                            else py = obs.MaxY + radius;
                        }
                        else if (distSq < radius * radius)
                        {
                            float dist = Mathf.Sqrt(distSq);
                            float scale = radius / dist;
                            px = nearestX + dx * scale;
                            py = nearestY + dy * scale;
                        }
                    }
                }
            }
            return new Vector2(Mathf.Clamp(px, -bound, bound), Mathf.Clamp(py, -bound, bound));
        }

        // Collision resolve can push the drawn body sideways past the lead limit.
        // Pull that excess back after the stand resolve. A body behind authority
        // is a lag: ticks close it, and this path does not snap it forward.
        private void LimitLeadGap()
        {
            if (!placed || plaza == null || !driveHeld) return;
            Vector2 auth = new Vector2(target.x + 2f * target.y, 2f * target.y - target.x);
            for (int iter = 0; iter < 8; iter++)
            {
                Vector3 world = body.transform.position;
                Vector2 here = new Vector2(world.x + 2f * world.y, 2f * world.y - world.x);
                Vector2 delta = here - auth;
                float gap = delta.magnitude;
                if (gap <= LeadLimit) return;
                float mag = Mathf.Max(1f, driveLogical.magnitude);
                float along = Vector2.Dot(delta, driveLogical) / mag;
                if (along < 0f) return;
                // Projecting the LeadLimit point can land a hair over the limit.
                // Aim just inside it so the stored presentation stays within LeadLimit.
                float keep = Mathf.Min(LeadLimit, gap - 0.0001f);
                if (keep < 0f) keep = 0f;
                Vector2 capped = auth + delta / gap * keep;
                body.transform.position = KeepStandable(plaza.Project(capped));
            }
        }

        private Vector3 SettleToward(Vector3 pos, Vector3 goal, float dt)
        {
            Vector3 error = goal - pos;
            float errLen = error.magnitude;
            if (errLen <= 0.0000001f) return goal;
            // Projected error back to a logical direction, then use that walk speed.
            Vector2 logical = new Vector2(2f * error.y + error.x, 2f * error.y - error.x);
            float mag = logical.magnitude;
            float cap = mag <= 0.0000001f
                ? plaza.Project(new Vector2(MoveSpeedPerMs * dt * 1000f, 0f)).magnitude
                : plaza.Project(logical * (MoveSpeedPerMs * dt * 1000f / mag)).magnitude;
            if (errLen <= cap) return goal;
            return pos + error / errLen * cap;
        }

        private bool Ready()
        {
            foreach (var sheet in sheets)
            {
                if (!sheet.failed && sheet.texture != null) continue;
                // Keep references for asynchronous recovery but never show stale layers.
                if (Active)
                {
                    root.SetActive(false);
                    body.enabled = true;
                    previous = -1;
                }
                return false;
            }
            return true;
        }

        // Remote playback follows a buffered authoritative sample. This does not
        // start a new snapshot segment and does not write the logical clock.
        public void PresentBuffered(Vector2 logical, PixelivePlazaConfig plaza)
        {
            if (!root.activeSelf || !Ready()) return;
            Vector3 next = plaza.Project(logical);
            Vector3 travel = next - body.transform.position;
            bool moving = travel.sqrMagnitude > 0.0000001f;
            motion.Snapshot(moving ? travel : Vector3.zero, moving, library.Spec.cycle);
            target = next;
            pendingTravel = Vector3.zero;
            remaining = 0;
            queuedTravel.Clear();
            body.transform.position = next;
            placed = true;
        }

        public void Tick(float dt)
        {
            // Layers can be hidden during an outfit reload. A placed self body
            // still walks toward authority, and it is not moved onto the logical point.
            if (selfPredict && placed && plaza != null && !Ready())
            {
                float hiddenCycle = library.Spec != null ? library.Spec.cycle : 0.8f;
                TickSelf(dt, hiddenCycle);
                return;
            }
            if (!root.activeSelf || !Ready()) return;
            if (group.sortingLayerID != body.sortingLayerID)
            {
                group.sortingLayerID = body.sortingLayerID;
                foreach (var renderer in renderers) renderer.sortingLayerID = body.sortingLayerID;
            }
            group.sortingOrder = body.sortingOrder;
            var spec = library.Spec;
            if (selfPredict)
            {
                TickSelf(dt, spec.cycle);
            }
            else
            {
                float budget = dt;
                while (budget > 0f && (remaining > 0f || queuedTravel.Count > 0))
                {
                    if (remaining <= 0f)
                    {
                        TravelSegment next = queuedTravel[0];
                        queuedTravel.RemoveAt(0);
                        pendingTravel = next.travel;
                        remaining = next.duration;
                        target = next.end;
                    }
                    if (remaining <= 0f) break;
                    float step = Mathf.Min(remaining, budget);
                    Vector3 travel = pendingTravel * (step / remaining);
                    if (step > 0f) motion.Snapshot(travel, true, spec.cycle);
                    remaining -= step;
                    pendingTravel -= travel;
                    budget -= step;
                }
                // The body is the presentation root for shadow, marker and label.
                // Navigation and interaction continue reading the authoritative logical sample.
                body.transform.position = target - pendingTravel;
            }
            motion.Tick(dt, spec.idleFps);
            int index = motion.Row * 12 + motion.Column;
            if (index == previous) return;
            previous = index;
            for (int i = 0; i < sheets.Count; i++)
            {
                var sheet = sheets[i];
                if (sheet.cells[index] == null)
                    sheet.cells[index] = Sprite.Create(sheet.texture, spec.Cell(motion.Row, motion.Column),
                        spec.Pivot, spec.ppu, 0, SpriteMeshType.FullRect);
                renderers[i].sprite = sheet.cells[index];
                renderers[i].sortingOrder = layers[i].Order(motion.Row);
            }
        }

        private void ReleaseLayers()
        {
            root.SetActive(false);
            body.enabled = true;
            previous = -1;
            foreach (var renderer in renderers) { renderer.sprite = null; renderer.enabled = false; }
            if (layers != null) foreach (var layer in layers) library.Release(layer.path);
            layers = null;
            sheets.Clear();
        }

        public void Dispose() => ReleaseLayers();
    }
}
