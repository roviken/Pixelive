using System;
using UnityEngine;

namespace Pixelive
{
    public static class PixeliveCabin
    {
        // Both 128x112 source layers share a front corner (64,104), with side
        // corners 47.5 pixels away. Map the two floor edges independently.
        public static Sprite Project(Sprite source, Vector2 size, bool roof)
        {
            const int ppu = 64, margin = 24, height = 384;
            int left = Mathf.RoundToInt(size.y * ppu / 2);
            int right = Mathf.RoundToInt(size.x * ppu / 2);
            int width = left + right + 2 * margin;
            int pivot = margin + left;
            var input = source.texture;
            if (input.width != 128 || input.height != 112 || !input.isReadable)
                throw new InvalidOperationException("Cabin requires original readable 128x112 layers");
            var pixels = input.GetPixels32();
            var output = new Color32[width * height];
            for (int x = 0; x < width; x++)
            {
                float dx = x + 0.5f - pivot;
                float scale = (dx < 0 ? left : right) / 47.5f;
                float u = dx / scale;
                int sx = Mathf.FloorToInt(64.5f + u);
                if (sx < 0 || sx >= 128) continue;
                // Preserve the projected 2:1 slope. The 14 px door becomes 70 px.
                float baseline = Mathf.Abs(dx) * 0.5f;
                float sourceBase = 8f + Mathf.Abs(u) * 0.5f;
                for (int y = 0; y < height; y++)
                {
                    float elevation = y + 0.5f - baseline;
                    float sy = roof ? sourceBase + 16f + (elevation - 80f) / 2.7f
                                    : sourceBase + elevation / 5f;
                    int row = Mathf.FloorToInt(sy);
                    if (row >= 0 && row < input.height) output[y * width + x] = pixels[row * 128 + sx];
                }
            }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(output);
            texture.Apply(false, !Application.isEditor);
            return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2((float)pivot / width, 0),
                ppu, 0, SpriteMeshType.FullRect);
        }
    }
}
