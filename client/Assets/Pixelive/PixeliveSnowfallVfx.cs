using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Pixelive
{
    /// <summary>
    /// Three-layer WebGL-budgeted snowfall system (<= 91 active particles total)
    /// aligned with #11 LIGHTING_WEATHER_SPEC_11.json:
    /// - Far layer:  45 flakes (vfx_flake_small, speedY=-0.6,  windX=-0.18, alpha=0.65, order=0)
    /// - Mid layer:  30 flakes (vfx_flake_med,   speedY=-1.0,  windX=-0.32, alpha=0.85, order=1)
    /// - Near layer: 16 flakes (vfx_flake_star / vfx_flake_big_crystal, speedY=-1.45, windX=-0.45, alpha=0.92, order=2)
    /// Uses pooled SpriteRenderers on the WeatherVFX sorting layer with zero per-frame allocations.
    /// </summary>
    public sealed class PixeliveSnowfallVfx : MonoBehaviour
    {
        public const int FarCount = 45;
        public const int MidCount = 30;
        public const int NearCount = 16;
        public const int TotalBudget = FarCount + MidCount + NearCount; // 91

        private struct Flake
        {
            public Transform Transform;
            public SpriteRenderer Renderer;
            public Vector2 LocalOffset;
            public float SpeedY;
            public float WindX;
            public float SwayPhase;
            public float SwayFreq;
            public float SwayAmp;
        }

        private Flake[] flakes;
        private Camera followCamera;
        private float halfSpanX = 9.5f;
        private float halfSpanY = 5.6f;
        private Sprite fallbackFlakeSprite;
        private Texture2D fallbackFlakeTexture;

        public void Initialize(Camera targetCamera, PixeliveArtCatalog catalog)
        {
            followCamera = targetCamera;
            Sprite small = catalog != null ? catalog.FindSingleSprite("vfx_flake_small") : null;
            Sprite med = catalog != null ? catalog.FindSingleSprite("vfx_flake_med") : null;
            Sprite star = catalog != null ? catalog.FindSingleSprite("vfx_flake_star") : null;
            Sprite bigCrystal = catalog != null
                ? (catalog.VfxFlakeBigCrystal != null ? catalog.VfxFlakeBigCrystal : catalog.FindSingleSprite("vfx_flake_big_crystal"))
                : null;

            Sprite fallback = small ?? med ?? star;
            if (fallback == null)
            {
                DisposeFallbackSprite();
                fallback = MakeFallbackFlakeSprite(out fallbackFlakeTexture);
                fallbackFlakeSprite = fallback;
            }
            small ??= fallback;
            med ??= fallback;
            star ??= fallback;
            bigCrystal ??= star;

            flakes = new Flake[TotalBudget];
            int idx = 0;

            // Layer 0: Far (45)
            for (int i = 0; i < FarCount; i++)
            {
                flakes[idx++] = CreateFlake("SnowFar", i, small, -0.60f, -0.18f, 0.65f, 0, 0.14f);
            }

            // Layer 1: Mid (30)
            for (int i = 0; i < MidCount; i++)
            {
                flakes[idx++] = CreateFlake("SnowMid", i, med, -1.00f, -0.32f, 0.85f, 1, 0.22f);
            }

            // Layer 2: Near (16)
            for (int i = 0; i < NearCount; i++)
            {
                Sprite sp = (i & 1) == 0 ? star : bigCrystal;
                flakes[idx++] = CreateFlake("SnowNear", i, sp, -1.45f, -0.45f, 0.92f, 2, 0.30f);
            }
        }

        private Flake CreateFlake(
            string prefix,
            int index,
            Sprite sprite,
            float speedY,
            float windX,
            float alpha,
            int orderOffset,
            float swayAmp)
        {
            var go = new GameObject($"{prefix}_{index}");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = new Color(1f, 1f, 1f, alpha);
            PixeliveSorting.ApplyBand(sr, PixeliveSorting.LayerWeatherVfx, PixeliveSorting.WeatherVfxOrder + orderOffset);

            var local = new Vector2(
                UnityEngine.Random.Range(-halfSpanX, halfSpanX),
                UnityEngine.Random.Range(-halfSpanY, halfSpanY));

            return new Flake
            {
                Transform = go.transform,
                Renderer = sr,
                LocalOffset = local,
                SpeedY = speedY * UnityEngine.Random.Range(0.90f, 1.12f),
                WindX = windX * UnityEngine.Random.Range(0.88f, 1.15f),
                SwayPhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f),
                SwayFreq = UnityEngine.Random.Range(0.9f, 1.8f),
                SwayAmp = swayAmp,
            };
        }

        private void LateUpdate()
        {
            if (flakes == null || flakes.Length == 0) return;

            Vector3 camPos = followCamera != null ? followCamera.transform.position : Vector3.zero;
            if (followCamera != null && followCamera.orthographic)
            {
                halfSpanY = followCamera.orthographicSize + 1.2f;
                halfSpanX = followCamera.orthographicSize * followCamera.aspect + 1.6f;
            }

            float dt = Time.deltaTime;
            float t = Time.time;

            for (int i = 0; i < flakes.Length; i++)
            {
                ref var f = ref flakes[i];
                f.LocalOffset.x += (f.WindX + Mathf.Sin(t * f.SwayFreq + f.SwayPhase) * f.SwayAmp) * dt;
                f.LocalOffset.y += f.SpeedY * dt;

                if (f.LocalOffset.y < -halfSpanY)
                {
                    f.LocalOffset.y += halfSpanY * 2f;
                    f.LocalOffset.x = UnityEngine.Random.Range(-halfSpanX, halfSpanX);
                }
                if (f.LocalOffset.x < -halfSpanX)
                {
                    f.LocalOffset.x += halfSpanX * 2f;
                }
                else if (f.LocalOffset.x > halfSpanX)
                {
                    f.LocalOffset.x -= halfSpanX * 2f;
                }

                f.Transform.position = new Vector3(camPos.x + f.LocalOffset.x, camPos.y + f.LocalOffset.y, 0f);
            }
        }

        private void OnDestroy()
        {
            DisposeFallbackSprite();
        }

        private void DisposeFallbackSprite()
        {
            if (fallbackFlakeSprite != null)
            {
                Destroy(fallbackFlakeSprite);
                fallbackFlakeSprite = null;
            }
            if (fallbackFlakeTexture != null)
            {
                Destroy(fallbackFlakeTexture);
                fallbackFlakeTexture = null;
            }
        }

        private static Sprite MakeFallbackFlakeSprite(out Texture2D createdTexture)
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
            {
                bool on = (x == 1 || x == 2) && (y == 1 || y == 2);
                tex.SetPixel(x, y, on ? Color.white : Color.clear);
            }
            tex.Apply();
            createdTexture = tex;
            return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 64f, 0, SpriteMeshType.FullRect);
        }
    }

    /// <summary>
    /// Simple looping sprite-sheet frame player for #11 festive props (braziers, string lights, snow sparkles).
    /// </summary>
    public sealed class PixeliveLoopingSpriteAnimator : MonoBehaviour
    {
        private SpriteRenderer target;
        private Sprite[] frames;
        private float fps;
        private float phaseOffset;
        private int lastFrameIndex = -1;

        public void Initialize(SpriteRenderer renderer, Sprite[] sheetFrames, float framesPerSecond)
        {
            target = renderer;
            frames = sheetFrames;
            fps = Mathf.Max(0.5f, framesPerSecond);
            phaseOffset = UnityEngine.Random.Range(0f, 10f);
            lastFrameIndex = -1;
            if (target != null && frames != null && frames.Length > 0)
            {
                target.sprite = frames[0];
                lastFrameIndex = 0;
            }
        }

        private void Update()
        {
            if (target == null || frames == null || frames.Length <= 1) return;
            int idx = Mathf.FloorToInt((Time.time + phaseOffset) * fps) % frames.Length;
            if (idx == lastFrameIndex) return;
            lastFrameIndex = idx;
            target.sprite = frames[idx];
        }
    }

    /// <summary>
    /// Subtle 6 Hz firelight flicker matching #11 LIGHTING_WEATHER_SPEC_11.json brazier_point_light_2d.
    /// </summary>
    public sealed class PixeliveLightFlicker : MonoBehaviour
    {
        private Light2D targetLight;
        private float baseIntensity = 1.0f;
        private float minFactor = 0.92f;
        private float maxFactor = 1.08f;
        private float hz = 6f;
        private float phase;

        public void Configure(Light2D light2D, float intensity, float minF, float maxF, float frequencyHz)
        {
            targetLight = light2D;
            baseIntensity = intensity;
            minFactor = minF;
            maxFactor = maxF;
            hz = frequencyHz;
            phase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            if (targetLight == null) return;
            float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * hz * Mathf.PI * 2f + phase);
            targetLight.intensity = baseIntensity * Mathf.Lerp(minFactor, maxFactor, wave);
        }
    }
}
