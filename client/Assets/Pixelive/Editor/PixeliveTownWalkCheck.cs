using System;
using System.Collections.Generic;
using Pixelive;
using UnityEngine;

public static class PixeliveTownWalkCheck
{
    public static void Run()
    {
#if UNITY_EDITOR
        PixeliveAtlasCheck.Run();
#endif
        foreach (PixeliveFacing facing in Enum.GetValues(typeof(PixeliveFacing)))
        {
            bool east = facing == PixeliveFacing.SE || facing == PixeliveFacing.NE;
            bool north = facing == PixeliveFacing.NE || facing == PixeliveFacing.NW;
            float u = east ? 1f : -1f;
            float v = north ? 1f : -1f;
            foreach (var delta in new[] { Vector2.zero, new Vector2(u + v, v - u),
                new Vector2(v, v + 0.0001f), new Vector2(u, -u - 0.0001f) })
                if (PixeliveCharacterAnimSpec.FromLogicalDelta(delta, facing) != facing)
                    throw new Exception($"Facing jitter {facing} {delta}");
        }
        var plaza = new PixelivePlazaConfig();
        for (int x = -1; x <= 1; x++)
        for (int y = -1; y <= 1; y++)
        {
            if (x == 0 && y == 0) continue;
            var stride = new PixeliveTownStride();
            if (stride.Advance(false, 0) != -1) throw new Exception("Spawn must be idle");
            var delta = new Vector2(x, y).normalized * 0.2f;
            float travel = plaza.Project(delta).magnitude;
            int mask = 0;
            for (int tick = 1; tick <= 40; tick++)
            {
                int phase = stride.Advance(true, tick <= 20 ? travel : plaza.Project(-delta).magnitude);
                mask |= 1 << phase;
                float expected = tick * travel % 0.8f;
                if (Math.Abs(stride.Distance - expected) > 0.0001f || phase != (int)(expected / 0.2f))
                    throw new Exception($"Stride mismatch {x},{y} at {tick}");
            }
            if (mask != 15 || stride.Advance(false, 0) != -1 || stride.Distance != 0 ||
                stride.Advance(true, travel) != 0) throw new Exception("Stop/restart failed");
            Debug.Log($"direction {x},{y} travel={travel:F6} phases={mask} reversal/stop OK");
        }
        var composer = new PixeliveTailorComposer();
        try
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var boy = PixeliveAppearanceCatalog.DefaultOutfit(0);
            var pinned = composer.AcquireTown("boy", boy, PixeliveFacing.SE, null);
            Debug.Log($"First town bake ms={watch.Elapsed.TotalMilliseconds:F3}");
            watch.Restart();
            for (int i = 0; i < 1000; i++)
                if (composer.AcquireTown("boy", boy, PixeliveFacing.SE, pinned) != pinned)
                    throw new Exception("Cache miss");
            Debug.Log($"1000 hits ms={watch.Elapsed.TotalMilliseconds:F3}");
            CheckSnapshots();
            CheckAbandonedBake();
            CheckBatch();
            CheckShoes();
            var shared = composer.AcquireTown("boy", boy, PixeliveFacing.SE, null);
            composer.ReleaseTown(shared);
            if (composer.TownBakeCount != 1 || composer.IdleTownCount != 0) throw new Exception("Shared ownership");
            PixeliveComposedLook look = null;
            var timings = new List<double>();
            for (int character = 0; character < 2; character++)
            for (int style = 0; style < 6; style++)
            foreach (PixeliveFacing facing in Enum.GetValues(typeof(PixeliveFacing)))
            {
                var role = PixeliveAppearanceCatalog.RoleIdFromIndex(character);
                var outfit = PixeliveAppearanceCatalog.DefaultOutfit(character);
                outfit.Hat = style == 0 ? -1 : style;
                outfit.Hair = 0;
                outfit.Bag = style % 2;
                outfit.Shoe = outfit.Coat = style;
                var wire = PixeliveAppearanceCatalog.EncodeCompact(role, outfit);
                var decoded = PixeliveAppearanceCatalog.ResolveNetworkOutfit(role, wire);
                watch.Restart();
                look = composer.AcquireTown(role, decoded, facing, look);
                timings.Add(watch.Elapsed.TotalMilliseconds);
                if (composer.TintCount > 32) throw new Exception("Tint cache exceeded budget");
                if (look.Walk.Length != 4 || look.HeadHeight > 1.1f || composer.IdleTownCount > PixeliveTailorComposer.IdleTownLimit)
                    throw new Exception($"Invalid size, cycle or cache {wire} {facing}");
                var hashes = new HashSet<int>();
                int top = 0;
                foreach (var frame in new[] { look.Sprite, look.Walk[0], look.Walk[1], look.Walk[2], look.Walk[3] })
                {
                    if (frame.pivot != look.Sprite.pivot || frame.pivot.y != 0)
                        throw new Exception("Foot pivot changed");
                    var pixels = frame.texture.GetPixels32();
                    bool grounded = false;
                    int hash = 17;
                    for (int i = 0; i < pixels.Length; i++)
                    {
                        if (pixels[i].a > 64)
                        {
                            if (i < look.Width) grounded = true;
                            top = Math.Max(top, i / look.Width + 1);
                        }
                        hash = unchecked(hash * 31 + pixels[i].GetHashCode());
                    }
                    if (!grounded || !hashes.Add(hash))
                        throw new Exception($"Floating or duplicate step {wire} {facing}");
                }
                if (Math.Abs(look.HeadHeight - top / look.Sprite.pixelsPerUnit - 0.05f) > 0.0001f)
                    throw new Exception("Nameplate includes transparent padding");
            }
            timings.Sort();
            Debug.Log($"New outfit ms median={timings[24]:F3} p95={timings[45]:F3} max={timings[47]:F3}");
            composer.ReleaseTown(look);
            if (composer.IdleTownCount != PixeliveTailorComposer.IdleTownLimit || pinned.Sprite == null || pinned.Sprite.texture == null ||
                composer.AcquireTown("boy", boy, PixeliveFacing.SE, pinned) != pinned)
                throw new Exception("Pinned look lost");
            composer.ReleaseTown(pinned);
            Debug.Log($"48 dressed views / 240 frames passed, bakes={composer.TownBakeCount} idle={composer.IdleTownCount}");
        }
        finally { composer.Dispose(); }
    }

    private static void CheckSnapshots()
    {
        var composer = new PixeliveTailorComposer();
        var queue = new PixeliveTownQueue(composer);
        var go = new GameObject();
        var markerGo = new GameObject();
        var body = go.AddComponent<SpriteRenderer>();
        var marker = markerGo.AddComponent<SpriteRenderer>();
        var animator = go.AddComponent<PixeliveSpriteAnimator>();
        var plaza = new PixelivePlazaConfig();
        var actor = new PixeliveTownActor(queue, Vector2.zero, body, animator, marker);
        var outfit = PixeliveAppearanceCatalog.DefaultOutfit(0);
        var visual = new PixeliveRoleVisualDescriptor { SheetFrames = new Sprite[40] };
        int ticks = 0;
        double peak = 0;
        void Drain()
        {
            while (queue.Pending > 0)
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                queue.Tick();
                peak = Math.Max(peak, sw.Elapsed.TotalMilliseconds);
                if (++ticks > 500) throw new Exception("Queue stalled");
            }
        }
        void Send(float x, float y) => actor.Snapshot(new Vector2(x, y), plaza, "boy",
            PixeliveAppearanceCatalog.EncodeCompact("boy", outfit), visual);
        try
        {
            Send(0, 0);
            if (composer.TownBakeCount != 0 || !animator.enabled || queue.Pending != 1)
                throw new Exception("Synchronous spawn bake");
            Drain();
            var expected = composer.AcquireTown("boy", outfit, PixeliveFacing.SE, null);
            if (body.sprite != expected.Sprite || animator.enabled || actor.IsMoving ||
                Math.Abs(marker.transform.localPosition.y - expected.HeadHeight) > 0.0001f ||
                Math.Abs(actor.NameHeight(true) - expected.HeadHeight - 0.25f) > 0.0001f)
                throw new Exception("Spawn pose or nameplate");
            for (int i = 0; i < visual.SheetFrames.Length; i++) visual.SheetFrames[i] = expected.Sprite;
            Send(0, -0.2f);
            animator.SetFacing(PixeliveFacing.NW);
            if (body.sprite != expected.Walk[0] || !actor.IsMoving) throw new Exception("First step overwritten");
            Send(0.2f, -0.2f);
            Drain();
            var turn = composer.AcquireTown("boy", outfit, PixeliveFacing.NE, null);
            if (body.sprite != turn.Walk[1]) throw new Exception("Turn phase");
            Send(0.2f, -0.2f);
            if (body.sprite != turn.Sprite || actor.IsMoving) throw new Exception("Stop");
            outfit.Shoe = 2;
            Send(0.2f, -0.2f);
            queue.Tick(0);
            outfit.Shoe = 3;
            Send(0.2f, -0.2f);
            if (queue.Pending != 1 || !animator.enabled || body.sprite != expected.Sprite)
                throw new Exception("Pending change must rebind sheet");
            Drain();
            var changed = composer.AcquireTown("boy", outfit, PixeliveFacing.NE, null);
            if (body.sprite != changed.Sprite || animator.enabled || composer.TownBakeCount != 3)
                throw new Exception("Superseded outfit applied");
            outfit.Shoe = 4;
            var shoe = PixeliveAppearanceCatalog.ItemId(0, 6, 4);
            var dirs = PixeliveTailorLayers.Table[shoe];
            var original = dirs["0_2"];
            try
            {
                dirs["0_2"] = new[] { new PixeliveTailorLayerPart("missing_test_shoe", 0, 0, 25) };
                Send(0.2f, -0.2f);
                Drain();
                if (!animator.enabled || body.sprite != expected.Sprite || actor.NameHeight(false) != 0.88f)
                    throw new Exception("Failed load did not retain fallback");
            }
            finally { dirs["0_2"] = original; }
            outfit.Shoe = 3;
            Send(0.2f, -0.2f);
            if (body.sprite != changed.Sprite || animator.enabled) throw new Exception("Fallback recovery");
            actor.Dispose();
            actor.Dispose();
            if (composer.IdleTownCount != 0) throw new Exception("Double release of shared pose");
            composer.ReleaseTown(expected);
            composer.ReleaseTown(turn);
            composer.ReleaseTown(changed);
            Debug.Log($"Snapshot spawn/first step/turn/stop/change/cancel/failure/recovery/nameplate passed ticks={ticks} peakMs={peak:F3}");
        }
        finally
        {
            actor.Dispose();
            queue.Dispose();
            composer.Dispose();
            UnityEngine.Object.DestroyImmediate(go);
            UnityEngine.Object.DestroyImmediate(markerGo);
        }
    }

    private static void CheckAbandonedBake()
    {
        var composer = new PixeliveTailorComposer();
        var queue = new PixeliveTownQueue(composer);
        var go = new GameObject();
        var actor = new PixeliveTownActor(queue, Vector2.zero, go.AddComponent<SpriteRenderer>(),
            go.AddComponent<PixeliveSpriteAnimator>(), null);
        try
        {
            var outfit = PixeliveAppearanceCatalog.DefaultOutfit(0);
            actor.Snapshot(Vector2.zero, new PixelivePlazaConfig(), "boy",
                PixeliveAppearanceCatalog.EncodeCompact("boy", outfit), new PixeliveRoleVisualDescriptor());
            var start = typeof(PixeliveTownActor).GetMethod("StartBake",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            // Simulate a late producer finishing after the actor gave up its queue slot.
            using (var work = ((IEnumerable<int>)start.Invoke(actor, null)).GetEnumerator())
            {
                if (!work.MoveNext()) throw new Exception("No work to cancel");
                actor.Dispose();
                while (work.MoveNext()) { }
            }
            var replacement = composer.AcquireTown("boy", outfit, PixeliveFacing.SE, null);
            if (composer.TownBakeCount != 2 || composer.IdleTownCount != 0)
                throw new Exception("Unclaimed pose remained cached");
            composer.ReleaseTown(replacement);
            Debug.Log("Zero-user late completion discarded and rebaked");
        }
        finally
        {
            actor.Dispose();
            queue.Dispose();
            composer.Dispose();
            UnityEngine.Object.DestroyImmediate(go);
        }
    }

    private static void CheckBatch()
    {
        var composer = new PixeliveTailorComposer();
        var queue = new PixeliveTownQueue(composer);
        var actors = new List<PixeliveTownActor>();
        var roots = new List<GameObject>();
        var plaza = new PixelivePlazaConfig();
        try
        {
            for (int i = 0; i < 8; i++)
            {
                var root = new GameObject();
                roots.Add(root);
                var actor = new PixeliveTownActor(queue, Vector2.zero, root.AddComponent<SpriteRenderer>(),
                    root.AddComponent<PixeliveSpriteAnimator>(), null);
                actors.Add(actor);
                var outfit = PixeliveAppearanceCatalog.DefaultOutfit(0);
                outfit.Coat = i % 4;
                actor.Snapshot(Vector2.zero, plaza, "boy", PixeliveAppearanceCatalog.EncodeCompact("boy", outfit),
                    new PixeliveRoleVisualDescriptor());
            }
            if (composer.TownBakeCount != 0 || queue.Pending != 8) throw new Exception("Batch baked on snapshot");
            int ticks = 0, overBudget = 0;
            double peak = 0;
            while (queue.Pending != 0)
            {
                int before = composer.TownBakeCount;
                var timer = System.Diagnostics.Stopwatch.StartNew();
                queue.Tick();
                double elapsed = timer.Elapsed.TotalMilliseconds;
                if (elapsed > 2) overBudget++;
                peak = Math.Max(peak, elapsed);
                if (composer.TownBakeCount - before > 1 || ++ticks > 1000) throw new Exception("Queue budget");
            }
            if (composer.TownBakeCount != 4 || composer.IdleTownCount != 0) throw new Exception("Shared queue cache");
            foreach (var actor in actors) actor.Dispose();
            if (composer.IdleTownCount != 4) throw new Exception("Room cleanup");
            Debug.Log($"8-actor batch: 0 snapshot bakes, 4 unique bakes, ticks={ticks} over2ms={overBudget} peakMs={peak:F3}");
        }
        finally
        {
            foreach (var actor in actors) actor.Dispose();
            queue.Dispose();
            composer.Dispose();
            foreach (var root in roots) UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static void CheckShoes()
    {
        var type = typeof(PixeliveTailorComposer);
        const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.NonPublic;
        var bake = type.GetMethod("BakeFrames", hidden | System.Reflection.BindingFlags.Instance);
        var release = type.GetMethod("DestroyTown", hidden | System.Reflection.BindingFlags.Static);
        var composer = new PixeliveTailorComposer();
        int comparisons = 0;
        int[] crossing = new int[4];
        for (int character = 0; character < 2; character++)
        for (int style = 0; style < 6; style++)
        for (int dir = 0; dir < 4; dir++)
        {
            var shoe = PixeliveAppearanceCatalog.ItemId(character, 6, style);
            var part = PixeliveTailorLayers.Table[shoe][character + "_" + dir][0];
            var tex = Resources.Load<Texture2D>("Tailor/Layers/" + part.Path);
            var pixels = tex.GetPixels32();
            int origin = -part.X;
            // Tag source halves without changing the real alpha contour.
            for (int i = 0; i < pixels.Length; i++)
                pixels[i].r = (byte)(i % tex.width < origin ? 10 : 200);
            for (int axis = 0; axis < 3; axis++)
            {
                PixeliveComposedLook look = null;
                Action<PixeliveComposedLook> done = value => look = value;
                var steps = (IEnumerable<int>)bake.Invoke(composer, new object[]
                    { pixels, tex.width, tex.height, origin, dir, character, axis, done });
                foreach (int step in steps) { }
                try
                {
                    var idle = look.Sprite.texture.GetPixels32();
                    int center = (int)Math.Round(look.Sprite.pivot.x);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        int start = side < 0 ? 0 : origin, end = side < 0 ? origin : tex.width;
                        int row = 0;
                        while (row < tex.height)
                        {
                            int x = start;
                            while (x < end && pixels[row * tex.width + x].a <= 64) x++;
                            if (x < end) break;
                            row++;
                        }
                        if (row >= tex.height) throw new Exception("Empty shoe half");
                        for (int x = start; x < end; x++)
                        {
                            var src = pixels[row * tex.width + x];
                            if (src.a <= 64) continue;
                            int target = center + (int)Math.Floor((x - origin) / 4f);
                            if (idle[target].a < src.a) throw new Exception($"Bottom row lost {part.Path} {x}");
                            comparisons++;
                        }
                    }
                    for (int phase = 0; phase < 4; phase++)
                    {
                        var dst = look.Walk[phase].texture.GetPixels32();
                        int planted = 0;
                        for (int x = 0; x < look.Width; x++) if (dst[x].a > 64) planted++;
                        if (planted == 0) throw new Exception($"No contact {part.Path} {axis} {phase}");
                        bool passing = phase == 1 || phase == 3;
                        int east = dir == 0 || dir == 2 ? 1 : -1;
                        int leading = phase == 0 || phase == 3 ? 1 : -1;
                        if (!passing && leading * east > 0) continue;
                        // At 36 source pixels both boots overlap near the center. A
                        // passing boot crosses from the lifted side into the support side.
                        int col = passing ? center - (leading > 0 ? 1 : 0) : center;
                        int near = dir < 2 ? leading : -leading;
                        var sample = dst[9 * look.Width + col];
                        if (sample.a > 64 && axis != 2)
                        {
                            if (sample.r != (near < 0 ? 10 : 200))
                                throw new Exception($"Wrong front foot {part.Path} {axis} {phase}");
                            crossing[phase]++;
                        }
                    }
                }
                finally { release.Invoke(null, new object[] { look }); }
            }
        }
        foreach (int count in crossing) if (count == 0) throw new Exception("Missing overlap coverage");
        Debug.Log("Contact/pass overlap probes " + string.Join(",", crossing));
        Debug.Log($"48 source shoe layers x 3 projections x 4 phases passed, bottom alpha comparisons={comparisons}");
    }
}
