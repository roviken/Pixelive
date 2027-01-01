using System;
using System.Collections.Generic;
using UnityEngine;

namespace Pixelive
{
    public sealed class PixeliveComposedLook
    {
        public Texture2D Texture;
        public Sprite Sprite;
        public Sprite[] Walk;
        public float HeadHeight;
        internal string TownKey;
        internal int Users;
        internal LinkedListNode<PixeliveComposedLook> IdleNode;
        public Vector2 Pivot;
        public int Width;
        public int Height;
    }

    /// <summary>
    /// Composites Tailor46 V2 layered idle art. Hair is recolored with the prototype palette formula.
    /// Walk-cycle layered frames are not in the V2 pack; town derives steps from the dressed composite.
    /// </summary>
    public sealed class PixeliveTailorComposer
    {
        // A 460 px dressed figure matches the legacy 51 px actor at 64 PPU.
        public const float TownPpu = 576f;
        private readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
        private readonly Dictionary<string, Texture2D> tintedHair = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
        private readonly Dictionary<string, Texture2D> thumbnails = new Dictionary<string, Texture2D>();
        private readonly Queue<string> tintOrder = new Queue<string>();
        public int TintCount => tintedHair.Count;
        private readonly Dictionary<string, PixeliveComposedLook> looks = new Dictionary<string, PixeliveComposedLook>(StringComparer.Ordinal);
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();

        public const int IdleTownLimit = 16;
        private readonly LinkedList<PixeliveComposedLook> idleTown = new LinkedList<PixeliveComposedLook>();
        public int IdleTownCount => idleTown.Count;
        public int TownBakeCount { get; private set; }

        // Each actor holds one reference. Only unreferenced poses enter the eviction queue.
        public PixeliveComposedLook AcquireTown(string role, PixeliveOutfitLoadout outfit,
            PixeliveFacing facing, PixeliveComposedLook previous)
        {
            var next = ComposeCore(role, outfit, facing, TownPpu);
            return Retain(next, previous);
        }

        internal PixeliveComposedLook Retain(PixeliveComposedLook next, PixeliveComposedLook previous)
        {
            if (next == previous) return next;
            if (next != null)
            {
                if (next.IdleNode != null) idleTown.Remove(next.IdleNode);
                next.IdleNode = null;
                next.Users++;
            }
            ReleaseTown(previous);
            return next;
        }

        internal void TrimTints()
        {
            // Called after completion or cancellation, never during layer reads.
            while (tintOrder.Count > 32)
            {
                string oldest = tintOrder.Dequeue();
                var tint = tintedHair[oldest];
                tintedHair.Remove(oldest);
                if (Application.isPlaying) UnityEngine.Object.Destroy(tint);
                else UnityEngine.Object.DestroyImmediate(tint);
            }
        }

        internal void DiscardUnclaimed(PixeliveComposedLook look)
        {
            if (look == null || look.Users != 0 || look.IdleNode != null) return;
            if (Cached(look.TownKey) != look) return;
            looks.Remove(look.TownKey);
            DestroyTown(look);
        }

        public void ReleaseTown(PixeliveComposedLook look)
        {
            if (look == null || look.Users <= 0 || --look.Users > 0) return;
            look.IdleNode = idleTown.AddLast(look);
            if (idleTown.Count <= IdleTownLimit) return;
            var victim = idleTown.First.Value;
            idleTown.RemoveFirst();
            victim.IdleNode = null;
            looks.Remove(victim.TownKey);
            DestroyTown(victim);
        }

        private static void DestroyTown(PixeliveComposedLook look)
        {
            DestroyFrame(look.Sprite);
            foreach (var frame in look.Walk) DestroyFrame(frame);
        }

        private static void DestroyFrame(Sprite frame)
        {
            if (frame == null) return;
            var texture = frame.texture;
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(frame);
                UnityEngine.Object.Destroy(texture);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(frame);
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        public PixeliveComposedLook Compose(string roleId, PixeliveOutfitLoadout outfit, PixeliveFacing facing, float pixelsPerUnit)
        {
            if (pixelsPerUnit == TownPpu) throw new ArgumentException("Use AcquireTown for town poses");
            return ComposeCore(roleId, outfit, facing, pixelsPerUnit);
        }

        private PixeliveComposedLook ComposeCore(string roleId, PixeliveOutfitLoadout outfit, PixeliveFacing facing, float pixelsPerUnit)
        {
            PixeliveComposedLook result = null;
            foreach (var step in Build(roleId, outfit, facing, pixelsPerUnit, 0, value => result = value)) { }
            if (pixelsPerUnit == TownPpu) TrimTints();
            return result;
        }

        internal static string TownKey(string role, PixeliveOutfitLoadout outfit, PixeliveFacing facing, int axis)
            => role + "|" + PixeliveAppearanceCatalog.EncodeCompact(role, outfit) + "|" + facing + "|" + axis;

        internal PixeliveComposedLook Cached(string key)
            => looks.TryGetValue(key, out var look) && look.Sprite != null ? look : null;

        internal IEnumerable<int> Build(string roleId, PixeliveOutfitLoadout outfit, PixeliveFacing facing,
            float pixelsPerUnit, int axis, Action<PixeliveComposedLook> complete)
        {
            int character = PixeliveAppearanceCatalog.CharacterIndex(roleId);
            var clean = PixeliveAppearanceCatalog.SanitizeOutfit(character, outfit);
            int dir = PixeliveAppearanceCatalog.FacingToPrototypeDir(facing);
            string key = TownKey(roleId, clean, facing, axis);
            if (pixelsPerUnit != TownPpu) key += "|preview|" + pixelsPerUnit;
            var cached = Cached(key);
            if (cached != null) { complete(cached); yield break; }

            var parts = CollectParts(character, clean, dir);
            parts.Sort((a, b) => a.Z.CompareTo(b.Z));
            if (parts.Count == 0) yield break;

            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            var loaded = new List<(PixeliveTailorLayerPart part, Texture2D tex)>(parts.Count);
            for (int i = 0; i < parts.Count; i++)
            {
                yield return 0;
                var tex = LoadPartTexture(parts[i].Path, IsHairPath(parts[i].Path) ? clean.Color : -1);
                if (tex == null && pixelsPerUnit == TownPpu) yield break;
                if (tex == null) continue;
                loaded.Add((parts[i], tex));
                minX = Math.Min(minX, parts[i].X);
                minY = Math.Min(minY, parts[i].Y);
                maxX = Math.Max(maxX, parts[i].X + tex.width);
                maxY = Math.Max(maxY, parts[i].Y + tex.height);
            }

            if (loaded.Count == 0) yield break;
            int width = Math.Max(1, maxX - minX);
            int height = Math.Max(1, maxY - minY);
            var pixels = new Color32[width * height];
            Texture2D hatMaskTex = null;
            PixeliveTailorHatMask hatMask = default;
            bool useHatMask = false;
            if (clean.Hat >= 0)
            {
                string wornHat = PixeliveAppearanceCatalog.ItemId(character, 1, clean.Hat);
                string dirKey = character + "_" + dir;
                if (PixeliveTailorHatMasks.TryGet(wornHat, dirKey, out hatMask))
                {
                    hatMaskTex = LoadRaw(hatMask.Path);
                    useHatMask = hatMaskTex != null;
                }
            }
            for (int i = 0; i < loaded.Count; i++)
            {
                yield return 0;
                bool clipHair = useHatMask && IsHairPath(loaded[i].part.Path);
                foreach (var row in Blit(
                    pixels,
                    width,
                    height,
                    loaded[i].tex,
                    loaded[i].part.X - minX,
                    loaded[i].part.Y - minY,
                    clipHair ? hatMaskTex : null,
                    clipHair ? hatMask.X - loaded[i].part.X : 0,
                    clipHair ? hatMask.Y - loaded[i].part.Y : 0, pixelsPerUnit == TownPpu)) yield return row;
            }
            if (pixelsPerUnit == TownPpu)
            {
                PixeliveComposedLook town = null;
                foreach (var step in BakeFrames(pixels, width, height, -minX, dir, character, axis, value => town = value))
                    yield return step;
                town.TownKey = key;
                TownBakeCount++;
                looks[key] = town;
                complete(town);
                yield break;
            }
            var canvas = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            canvas.SetPixels32(pixels);
            canvas.Apply(false, false);

            float pivotX = Mathf.Clamp01((-minX) / (float)width);
            float pivotY = Mathf.Clamp01(maxY / (float)height);
            var sprite = Sprite.Create(canvas, new Rect(0, 0, width, height), new Vector2(pivotX, pivotY), pixelsPerUnit, 0, SpriteMeshType.FullRect);
            var look = new PixeliveComposedLook
            {
                Texture = canvas,
                Sprite = sprite,
                Pivot = new Vector2(pivotX, pivotY),
                Width = width,
                Height = height,
            };
            owned.Add(canvas);
            owned.Add(sprite);
            looks[key] = look;
            complete(look);
        }

        // Bake once per outfit and facing. Keep the planted foot at y=0 and move
        // the two boot halves in opposition, tapering displacement into the coat.
        private IEnumerable<int> BakeFrames(Color32[] source, int w, int h, int origin, int dir, int character,
            int axis, Action<PixeliveComposedLook> complete)
        {
            const int sample = 4, margin = 10;
            int width = (w + sample - 1) / sample + margin * 2;
            int height = (h + sample - 1) / sample + 4;
            int center = margin + (origin + sample / 2) / sample;
            // Locate the first visible row in Unity coordinates, independent of layer padding.
            int floor = 0;
            while (floor < source.Length && source[floor].a <= 64) floor++;
            floor /= w;
            int SoleRow(int from, int to)
            {
                for (int y = floor; y < Math.Min(h, floor + 4); y++)
                    for (int x = from; x < to; x++)
                        if (source[y * w + x].a > 64) return y;
                return floor;
            }
            int leftSole = SoleRow(0, origin), rightSole = SoleRow(origin, w);
            int top = 0;
            int boot = character == 0 ? 108 : 73;
            var pivot = new Vector2(center / (float)width, 0f);
            var frames = new Sprite[5];
            bool handedOff = false;
            try
            {
                for (int frame = 0; frame < frames.Length; frame++)
                {
                    yield return 1;
                    var dst = new Color32[width * height];
                    int swing = frame == 1 ? 1 : frame == 3 ? -1 : 0;
                    int lift = frame == 2 ? -1 : frame == 4 ? 1 : 0;
                    // During passing, the previously trailing boot moves through the center.
                    int near = frame == 0 ? 1 : PixeliveTownStride.NearSide(dir, swing == 0 ? lift : swing);
                    int reach = axis == 2 ? 5 : axis == 1 ? 28 : 24;
                    int depth = axis == 2 ? 20 : axis == 1 ? 0 : 10;
                    int east = dir == 0 || dir == 2 ? 1 : -1;
                    for (int y = 0; y < height; y++)
                    {
                        if (y % 32 == 0) yield return 0;
                        int py = y * sample;
                        float weight = Mathf.Clamp01(1f - py / (float)boot);
                        int rise = lift == 0 ? 0 : Mathf.RoundToInt(9f * (1f - weight));
                        // Draw the far half first. Both halves share one row above the ankle.
                        for (int pass = 0; pass < 2; pass++)
                        {
                            int side = pass == 0 ? -near : near;
                            int reachX = swing * side * east * reach;
                            if (lift == side) reachX = -side * 12;
                            int offset = Mathf.RoundToInt(reachX * weight);
                            int heightOffset = lift == side ? 26 : swing != 0 && side != near ? depth : 0;
                            int sole = side < 0 ? leftSole : rightSole;
                            int sy = floor + py - rise + Mathf.RoundToInt((sole - floor - heightOffset) * weight);
                            if (sy < 0 || sy >= h) continue;
                            int start = side < 0 ? 0 : origin;
                            int end = side < 0 ? origin : w;
                            int first = center + Mathf.CeilToInt((start - origin + offset - (y == 0 ? 3 : 2)) / (float)sample);
                            for (int x = first; x < width; x++)
                            {
                                int sx = origin + (x - center) * sample + 2 - offset;
                                if (sx >= end + (y == 0 ? 2 : 0)) break;
                                if (x < 0) continue;
                                var pixel = source[sy * w + Mathf.Clamp(sx, start, end - 1)];
                                // A narrow outsole can fall between horizontal sample centers.
                                if (y == 0)
                                {
                                    for (int col = Math.Max(start, sx - 2); col < Math.Min(end, sx + 2); col++)
                                        if (source[sy * w + col].a > pixel.a) pixel = source[sy * w + col];
                                }
                                if (pixel.a == 0) continue;
                                dst[y * width + x] = pixel;
                                if (pixel.a > 64) top = Math.Max(top, y + 1);
                            }
                        }
                    }
                    var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
                        { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                    tex.SetPixels32(dst);
                    tex.Apply(false, !Application.isEditor);
                    frames[frame] = Sprite.Create(tex, new Rect(0, 0, width, height), pivot, TownPpu / sample, 0, SpriteMeshType.FullRect);
                }
                complete(new PixeliveComposedLook
                {
                    HeadHeight = top * sample / TownPpu + 0.05f,
                    Sprite = frames[0], Texture = frames[0].texture, Width = width, Height = height, Pivot = pivot,
                    Walk = new[] { frames[1], frames[2], frames[3], frames[4] }
                });
                handedOff = true;
            }
            finally
            {
                if (!handedOff)
                    foreach (var frame in frames) DestroyFrame(frame);
            }
        }

        public Texture2D ComposeThumbnail(string roleId, PixeliveOutfitLoadout outfit)
        {
            var look = Compose(roleId, outfit, PixeliveFacing.SE, 64f);
            return look != null ? look.Texture : null;
        }

        private static string ThumbnailKey(int character, int slot, int style, int color)
            => character + "|" + slot + "|" + style + "|" + (slot == 0 ? color : 0);

        public Texture2D CachedThumbnail(int character, int slot, int style, int color)
            => thumbnails.TryGetValue(ThumbnailKey(character, slot, style, color), out var thumb) ? thumb : null;

        public Texture2D ComposeItemThumbnail(int character, int slot, int style, int color)
        {
            var cached = CachedThumbnail(character, slot, style, color);
            if (cached != null) return cached;
            string itemId = PixeliveAppearanceCatalog.ItemId(character, slot, style);
            if (string.IsNullOrEmpty(itemId)) return null;
            var parts = new List<PixeliveTailorLayerPart>(4);
            AddLayer(parts, itemId, character, 0);
            parts.Sort((a, b) => a.Z.CompareTo(b.Z));
            if (parts.Count == 0) return null;

            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            var loaded = new List<(PixeliveTailorLayerPart part, Texture2D tex)>(parts.Count);
            bool hair = slot == 0;
            for (int i = 0; i < parts.Count; i++)
            {
                var tex = LoadPartTexture(parts[i].Path, hair ? color : -1);
                if (tex == null) continue;
                loaded.Add((parts[i], tex));
                minX = Math.Min(minX, parts[i].X);
                minY = Math.Min(minY, parts[i].Y);
                maxX = Math.Max(maxX, parts[i].X + tex.width);
                maxY = Math.Max(maxY, parts[i].Y + tex.height);
            }
            if (loaded.Count == 0) return null;

            int srcW = Math.Max(1, maxX - minX);
            int srcH = Math.Max(1, maxY - minY);
            var srcPixels = new Color32[srcW * srcH];
            for (int i = 0; i < loaded.Count; i++)
                foreach (var row in Blit(srcPixels, srcW, srcH, loaded[i].tex, loaded[i].part.X - minX, loaded[i].part.Y - minY)) { }

            const int box = 96;
            const int pad = 6;
            float scale = Math.Min((box - pad * 2) / (float)srcW, (box - pad * 2) / (float)srcH);
            int dw = Math.Max(1, Mathf.RoundToInt(srcW * scale));
            int dh = Math.Max(1, Mathf.RoundToInt(srcH * scale));
            int ox = (box - dw) / 2;
            int oy = (box - dh) / 2;
            var thumb = new Texture2D(box, box, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            var dst = new Color32[box * box];
            for (int y = 0; y < dh; y++)
            {
                int sy = Math.Min(srcH - 1, (int)(y / scale));
                int dy = oy + y;
                if (dy < 0 || dy >= box) continue;
                for (int x = 0; x < dw; x++)
                {
                    int sx = Math.Min(srcW - 1, (int)(x / scale));
                    int dx = ox + x;
                    if (dx < 0 || dx >= box) continue;
                    int unityY = srcH - 1 - sy;
                    dst[(box - 1 - dy) * box + dx] = srcPixels[unityY * srcW + sx];
                }
            }
            thumb.SetPixels32(dst);
            thumb.Apply(false, true);
            thumbnails[ThumbnailKey(character, slot, style, color)] = thumb;
            owned.Add(thumb);
            return thumb;
        }

        public void Dispose()
        {
            for (int i = 0; i < owned.Count; i++)
            {
                if (owned[i] == null) continue;
                if (Application.isPlaying) UnityEngine.Object.Destroy(owned[i]);
                else UnityEngine.Object.DestroyImmediate(owned[i]);
            }
            owned.Clear();
            thumbnails.Clear();
            foreach (var look in looks.Values)
                if (look.Walk != null) DestroyTown(look);
            idleTown.Clear();
            looks.Clear();
            foreach (var tint in tintedHair.Values)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(tint);
                else UnityEngine.Object.DestroyImmediate(tint);
            }
            tintOrder.Clear();
            tintedHair.Clear();
            textures.Clear();
        }

        private List<PixeliveTailorLayerPart> CollectParts(int character, PixeliveOutfitLoadout outfit, int dir)
        {
            var parts = new List<PixeliveTailorLayerPart>(16);
            AddLayer(parts, PixeliveAppearanceCatalog.BodyId(character), character, dir);
            AddLayer(parts, PixeliveAppearanceCatalog.FaceId(character), character, dir);

            string coatId = outfit.Coat >= 0
                ? PixeliveAppearanceCatalog.ItemId(character, 4, outfit.Coat)
                : PixeliveAppearanceCatalog.UnderwearCoatId(character);
            string shoeId = outfit.Shoe >= 0
                ? PixeliveAppearanceCatalog.ItemId(character, 6, outfit.Shoe)
                : PixeliveAppearanceCatalog.UnderwearShoeId(character);
            AddLayer(parts, shoeId, character, dir);
            AddLayer(parts, coatId, character, dir);
            string hairId = PixeliveAppearanceCatalog.ItemId(character, 0, outfit.Hair);
            string hatId = outfit.Hat >= 0 ? PixeliveAppearanceCatalog.ItemId(character, 1, outfit.Hat) : null;
            if (!AddFittedHair(parts, hatId, hairId, character, dir))
                AddLayer(parts, hairId, character, dir);
            if (outfit.Hat >= 0) AddLayer(parts, hatId, character, dir);
            if (outfit.Pin >= 0) AddLayer(parts, PixeliveAppearanceCatalog.ItemId(character, 2, outfit.Pin), character, dir);
            if (outfit.Glass >= 0) AddLayer(parts, PixeliveAppearanceCatalog.ItemId(character, 3, outfit.Glass), character, dir);
            if (outfit.Bag >= 0) AddLayer(parts, PixeliveAppearanceCatalog.ItemId(character, 5, outfit.Bag), character, dir);
            if (outfit.Scarf >= 0) AddLayer(parts, PixeliveAppearanceCatalog.ItemId(character, 7, outfit.Scarf), character, dir);
            return parts;
        }

        private static void AddLayer(List<PixeliveTailorLayerPart> parts, string itemId, int character, int dir)
        {
            if (string.IsNullOrEmpty(itemId)) return;
            if (!PixeliveTailorLayers.Table.TryGetValue(itemId, out var dirs) || dirs == null) return;
            string key = character + "_" + dir;
            if (!dirs.TryGetValue(key, out var layerParts) || layerParts == null) return;
            for (int i = 0; i < layerParts.Length; i++) parts.Add(layerParts[i]);
        }

        private static bool AddFittedHair(List<PixeliveTailorLayerPart> parts, string hatId, string hairId, int character, int dir)
        {
            if (string.IsNullOrEmpty(hatId) || string.IsNullOrEmpty(hairId)) return false;
            string key = character + "_" + dir;
            if (!PixeliveTailorHatHair.TryGet(hatId, hairId, key, out var fitted) || fitted == null) return false;
            for (int i = 0; i < fitted.Length; i++) parts.Add(fitted[i]);
            return true;
        }

        private Texture2D LoadPartTexture(string path, int hairColor)
        {
            if (hairColor >= 0)
            {
                string tintKey = path + "#" + hairColor;
                if (tintedHair.TryGetValue(tintKey, out var tinted) && tinted != null) return tinted;
                var src = LoadRaw(path);
                if (src == null) return null;
                tinted = RecolorHair(src, hairColor);
                if (tinted != src)
                {
                    tintedHair[tintKey] = tinted;
                    tintOrder.Enqueue(tintKey);
                }
                return tinted;
            }
            return LoadRaw(path);
        }

        private Texture2D LoadRaw(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (textures.TryGetValue(path, out var cached) && cached != null) return cached;
            var tex = Resources.Load<Texture2D>("Tailor/Layers/" + path)
                ?? Resources.Load<Texture2D>("Tailor/HairHatFitted/" + path)
                ?? Resources.Load<Texture2D>("Tailor/HatMasks/" + path);
            if (tex == null) return null;
            textures[path] = tex;
            return tex;
        }

        private static bool IsHairPath(string path)
        {
            return !string.IsNullOrEmpty(path) && path.IndexOf("_hair_", StringComparison.Ordinal) >= 0;
        }

        private static Texture2D RecolorHair(Texture2D src, int colorIndex)
        {
            var palette = PixeliveAppearanceCatalog.HairPalette[Mathf.Clamp(colorIndex, 0, PixeliveAppearanceCatalog.ColorCount - 1)];
            Color32[] srcPixels;
            try
            {
                srcPixels = src.GetPixels32();
            }
            catch (UnityException)
            {
                return src;
            }

            var dst = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            var outPixels = new Color32[srcPixels.Length];
            for (int i = 0; i < srcPixels.Length; i++)
            {
                var c = srcPixels[i];
                if (c.a == 0)
                {
                    outPixels[i] = c;
                    continue;
                }
                float f = (c.r * 0.4f + c.g * 0.4f + c.b * 0.2f) / 110f;
                float lift = Math.Max(0f, f - 1f) * 55f;
                outPixels[i] = new Color32(
                    (byte)Mathf.Clamp(Mathf.RoundToInt(palette.r * f + lift), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(palette.g * f + lift), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(palette.b * f + lift), 0, 255),
                    c.a);
            }
            dst.SetPixels32(outPixels);
            dst.Apply(false, false);
            return dst;
        }

        private static IEnumerable<int> Blit(
            Color32[] dest,
            int destW,
            int destH,
            Texture2D src,
            int dstX,
            int dstYDown,
            Texture2D hatMask = null,
            int maskOffsetX = 0,
            int maskOffsetY = 0,
            bool requireReadable = false)
        {
            Color32[] srcPixels;
            try { srcPixels = src.GetPixels32(); }
            catch (UnityException) when (!requireReadable) { yield break; }
            Color32[] maskPixels = null;
            int maskW = 0;
            int maskH = 0;
            if (hatMask != null)
            {
                try
                {
                    maskPixels = hatMask.GetPixels32();
                    maskW = hatMask.width;
                    maskH = hatMask.height;
                }
                catch (UnityException)
                {
                    maskPixels = null;
                }
            }
            int srcW = src.width;
            int srcH = src.height;
            for (int y = 0; y < srcH; y++)
            {
                if (y % 32 == 0) yield return 0;
                int protoY = dstYDown + y;
                int unityY = destH - 1 - protoY;
                if (unityY < 0 || unityY >= destH) continue;
                for (int x = 0; x < srcW; x++)
                {
                    int dx = dstX + x;
                    if (dx < 0 || dx >= destW) continue;
                    // GetPixels32 is bottom-up; prototype y is top-down.
                    var sTop = srcPixels[(srcH - 1 - y) * srcW + x];
                    if (sTop.a == 0) continue;
                    if (maskPixels != null)
                    {
                        int mx = x - maskOffsetX;
                        int my = y - maskOffsetY;
                        if (mx >= 0 && my >= 0 && mx < maskW && my < maskH)
                        {
                            var mask = maskPixels[(maskH - 1 - my) * maskW + mx];
                            if (mask.a > 16) continue;
                        }
                    }
                    int di = unityY * destW + dx;
                    dest[di] = AlphaOver(dest[di], sTop);
                }
            }
        }

        private static Color32 AlphaOver(Color32 dst, Color32 src)
        {
            if (src.a == 255 || dst.a == 0) return src;
            float sa = src.a / 255f;
            float da = dst.a / 255f;
            float outA = sa + da * (1f - sa);
            if (outA <= 0.0001f) return new Color32(0, 0, 0, 0);
            byte r = (byte)Mathf.Clamp(Mathf.RoundToInt((src.r * sa + dst.r * da * (1f - sa)) / outA), 0, 255);
            byte g = (byte)Mathf.Clamp(Mathf.RoundToInt((src.g * sa + dst.g * da * (1f - sa)) / outA), 0, 255);
            byte b = (byte)Mathf.Clamp(Mathf.RoundToInt((src.b * sa + dst.b * da * (1f - sa)) / outA), 0, 255);
            byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(outA * 255f), 0, 255);
            return new Color32(r, g, b, a);
        }
    }
}
