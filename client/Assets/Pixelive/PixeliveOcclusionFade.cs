using UnityEngine;

namespace Pixelive
{
    /// <summary>
    /// Smoothly fades overhead roof/canopy SpriteRenderers to alpha=0.55 when the tracked
    /// local player stands visually behind/inside the occlusion region.
    /// Aligns with README_P02_IMPORT.md ("分层树冠/屋顶背面淡出用 alpha=0.55").
    /// </summary>
    public sealed class PixeliveOcclusionFade : MonoBehaviour
    {
        public const float DefaultFadedAlpha = 0.55f;
        public const float DefaultFadeSpeed = 10f;

        [SerializeField] private SpriteRenderer[] targets;
        [SerializeField] private float fadedAlpha = DefaultFadedAlpha;
        [SerializeField] private float fadeSpeed = DefaultFadeSpeed;

        private Rect screenWorldBounds;
        private float anchorY;
        private float currentAlpha = 1f;
        private Transform trackedPlayer;

        public void Configure(SpriteRenderer[] renderers, Rect worldOcclusionRect, float baseProjectedY, float targetAlpha = DefaultFadedAlpha)
        {
            targets = renderers;
            screenWorldBounds = worldOcclusionRect;
            anchorY = baseProjectedY;
            fadedAlpha = Mathf.Clamp01(targetAlpha);
            currentAlpha = 1f;
            ApplyAlpha(currentAlpha);
        }

        public void SetTrackedPlayer(Transform player)
        {
            trackedPlayer = player;
        }

        private void Update() => TickFade(Time.deltaTime);

        public void TickFade(float elapsed)
        {
            if (targets == null || targets.Length == 0) return;

            bool shouldFade = false;
            if (trackedPlayer != null)
            {
                Vector3 pos = trackedPlayer.position;
                // Player is behind the structure (higher projected Y than the base pivot) and overlaps its canopy/roof rect.
                shouldFade = pos.y > anchorY && screenWorldBounds.Contains(new Vector2(pos.x, pos.y));
            }

            float goal = shouldFade ? fadedAlpha : 1f;
            if (Mathf.Abs(currentAlpha - goal) < 0.002f) return;

            currentAlpha = Mathf.Lerp(currentAlpha, goal, 1f - Mathf.Exp(-fadeSpeed * elapsed));
            ApplyAlpha(currentAlpha);
        }

        private void ApplyAlpha(float alpha)
        {
            if (targets == null) return;
            for (int i = 0; i < targets.Length; i++)
            {
                var r = targets[i];
                if (r == null) continue;
                var c = r.color;
                c.a = alpha;
                r.color = c;
            }
        }
    }
}
