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
        private readonly Dictionary<string, PixeliveComposedLook> looks = new Dictionary<string, PixeliveComposedLook>(StringComparer.Ordinal);
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();

        public PixeliveComposedLook Compose(string roleId, PixeliveOutfitLoadout outfit, PixeliveFacing facing, float pixelsPerUnit)
        {
            int character = PixeliveAppearanceCatalog.CharacterIndex(roleId);
            var clean = PixeliveAppearanceCatalog.SanitizeOutfit(character, outfit);
            int dir = PixeliveAppearanceCatalog.FacingToPrototypeDir(facing);
            string key = character + "|" + PixeliveAppearanceCatalog.EncodeCompact(roleId, clean) + "|" + dir + "|" + pixelsPerUnit.ToString("0.###");
            if (looks.TryGetValue(key, out var cached) && cached != null && cached.Sprite != null)
                return cached;

            var parts = CollectParts(character, clean, dir);
            parts.Sort((a, b) => a.Z.CompareTo(b.Z));
            if (parts.Count == 0) return null;

            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            var loaded = new List<(PixeliveTailorLayerPart part, Texture2D tex)>(parts.Count);
            for (int i = 0; i < parts.Count; i++)
            {
                var tex = LoadPartTexture(parts[i].Path, IsHairPath(parts[i].Path) ? clean.Color : -1);
                if (tex == null) continue;
                loaded.Add((parts[i], tex));
                minX = Math.Min(minX, parts[i].X);
                minY = Math.Min(minY, parts[i].Y);
                maxX = Math.Max(maxX, parts[i].X + tex.width);
                maxY = Math.Max(maxY, parts[i].Y + tex.height);
            }

            if (loaded.Count == 0) return null;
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
                bool clipHair = useHatMask && IsHairPath(loaded[i].part.Path);
                Blit(
                    pixels,
                    width,
                    height,
                    loaded[i].tex,
                    loaded[i].part.X - minX,
                    loaded[i].part.Y - minY,
                    clipHair ? hatMaskTex : null,
                    clipHair ? hatMask.X - loaded[i].part.X : 0,
                    clipHair ? hatMask.Y - loaded[i].part.Y : 0);
            }
            if (pixelsPerUnit == TownPpu)
            {
                var town = ComposeTown(pixels, width, height, -minX, maxY, dir, character);
                looks[key] = town;
                return town;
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
            return look;
        }

        // Bake once per outfit and facing. Keep the planted foot at y=0 and move
        // the two boot halves in opposition, tapering displacement into the coat.
        private PixeliveComposedLook ComposeTown(Color32[] source, int w, int h, int origin, int floor, int dir, int character)
        {
            const int sample = 4, margin = 10;
            int width = (w + sample - 1) / sample + margin * 2;
            int height = (h + sample - 1) / sample + 4;
            int center = margin + origin / sample;
            int boot = character == 0 ? 108 : 73;
            var pivot = new Vector2(center / (float)width, 0f);
            var frames = new Sprite[5];
            for (int frame = 0; frame < frames.Length; frame++)
            {
                var dst = new Color32[width * height];
                int swing = frame == 1 ? 1 : frame == 3 ? -1 : 0;
                int lift = frame == 2 ? 1 : frame == 4 ? -1 : 0;
                for (int y = 0; y < height; y++)
                {
                    int py = y * sample + 2;
                    float weight = Mathf.Clamp01(1f - py / (float)boot);
                    int rise = lift == 0 ? 0 : Mathf.RoundToInt(9f * (1f - weight));
                    for (int x = 0; x < width; x++)
                    {
                        int px = (x - center) * sample;
                        // Sample each source half separately so the rear foot can
                        // pass behind the front foot without being clipped at x=0.
                        for (int side = -1; side <= 1; side += 2)
                        {
                            int step = swing * side * (dir == 0 || dir == 2 ? 1 : -1);
                            int sx = origin + px - Mathf.RoundToInt(step * 24f * weight);
                            int sy = floor + py - rise - (lift == side ? Mathf.RoundToInt(25f * weight) : 0);
                            if (sx < 0 || sx >= w || sy < 0 || sy >= h) continue;
                            if ((sx < origin) != (side < 0)) continue;
                            var pixel = source[sy * w + sx];
                            if (pixel.a != 0) dst[y * width + x] = pixel;
                        }
                    }
                }
                var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
                    { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                tex.SetPixels32(dst);
                tex.Apply(false, !Application.isEditor);
                frames[frame] = Sprite.Create(tex, new Rect(0, 0, width, height), pivot, TownPpu / sample, 0, SpriteMeshType.FullRect);
                owned.Add(tex);
                owned.Add(frames[frame]);
            }
            return new PixeliveComposedLook
            {
                Sprite = frames[0], Texture = frames[0].texture, Width = width, Height = height, Pivot = pivot,
                Walk = new[] { frames[1], frames[2], frames[3], frames[4] }
            };
        }

        public Texture2D ComposeThumbnail(string roleId, PixeliveOutfitLoadout outfit)
        {
            var look = Compose(roleId, outfit, PixeliveFacing.SE, 64f);
            return look != null ? look.Texture : null;
        }

        public Texture2D ComposeItemThumbnail(int character, int slot, int style, int color)
        {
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
            var srcCanvas = new Texture2D(srcW, srcH, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            var srcPixels = new Color32[srcW * srcH];
            for (int i = 0; i < loaded.Count; i++)
                Blit(srcPixels, srcW, srcH, loaded[i].tex, loaded[i].part.X - minX, loaded[i].part.Y - minY);
            srcCanvas.SetPixels32(srcPixels);
            srcCanvas.Apply(false, false);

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
            thumb.Apply(false, false);
            owned.Add(srcCanvas);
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
            looks.Clear();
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
                tintedHair[tintKey] = tinted;
                if (tinted != src) owned.Add(tinted);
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

        private static void Blit(
            Color32[] dest,
            int destW,
            int destH,
            Texture2D src,
            int dstX,
            int dstYDown,
            Texture2D hatMask = null,
            int maskOffsetX = 0,
            int maskOffsetY = 0)
        {
            Color32[] srcPixels;
            try { srcPixels = src.GetPixels32(); }
            catch (UnityException) { return; }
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
