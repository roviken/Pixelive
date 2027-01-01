using System;
using UnityEngine;

namespace Pixelive
{
    public enum PixeliveFacing
    {
        SE = 0, // Row 0 (top)
        SW = 1, // Row 1
        NE = 2, // Row 2
        NW = 3, // Row 3 (bottom)
    }

    public enum PixeliveAnimClip
    {
        Idle,
        Walk,
        Throw,
        Hit,
    }

    /// <summary>
    /// Authoritative timing and grid specification for v3 character sheets (640x256, 10x4, 64x64)
    /// and v1.1 snow hit VFX sheet (256x64, 4x1, 64x64). No PNGs are imported until LFS is merged.
    /// </summary>
    public static class PixeliveCharacterAnimSpec
    {
        public const int SheetWidth = 640;
        public const int SheetHeight = 256;
        public const int Columns = 10;
        public const int Rows = 4;
        public const int CellSize = 64;
        public const int PixelsPerUnit = 64;
        public static readonly Vector2 PivotTopLeftPx = new Vector2(32f, 56f);
        public static readonly Vector2 UnityPivot = new Vector2(0.5f, 0.125f);

        public static readonly string[] RowOrder = { "SE", "SW", "NE", "NW" };
        public static readonly string[] ColumnOrder =
        {
            "idle",
            "walk_a",
            "walk_pass_a",
            "walk_b",
            "walk_pass_b",
            "throw_windup",
            "throw_release",
            "throw_recover",
            "hit_recoil",
            "hit_recover",
        };

        public static readonly int[] IdleCols = { 0 };
        public const float IdleFps = 1f;
        public const bool IdleLoop = true;

        public static readonly int[] WalkCols = { 1, 2, 3, 4 };
        public const float WalkFps = 8f;
        public const bool WalkLoop = true;

        public static readonly int[] ThrowCols = { 5, 6, 7 };
        public const float ThrowFps = 10f;
        public const bool ThrowLoop = false;
        public const int ThrowReleaseCol = 6;

        public static readonly int[] HitCols = { 8, 9 };
        public const float HitFps = 8f;
        public const bool HitLoop = false;
        public const int HitBurstCol = 8;

        public const int SnowHitWidth = 256;
        public const int SnowHitHeight = 64;
        public const int SnowHitCols = 4;
        public const int SnowHitRows = 1;
        public static readonly Vector2 SnowHitUnityPivot = new Vector2(0.5f, 0.5f);
        public const float SnowHitFps = 10f;

        public static int[] GetClipCols(PixeliveAnimClip clip)
        {
            return clip switch
            {
                PixeliveAnimClip.Walk => WalkCols,
                PixeliveAnimClip.Throw => ThrowCols,
                PixeliveAnimClip.Hit => HitCols,
                _ => IdleCols,
            };
        }

        public static float GetClipFps(PixeliveAnimClip clip)
        {
            return clip switch
            {
                PixeliveAnimClip.Walk => WalkFps,
                PixeliveAnimClip.Throw => ThrowFps,
                PixeliveAnimClip.Hit => HitFps,
                _ => IdleFps,
            };
        }

        public static bool IsLooping(PixeliveAnimClip clip)
        {
            return clip == PixeliveAnimClip.Idle || clip == PixeliveAnimClip.Walk;
        }

        public static PixeliveFacing FromLogicalDelta(Vector2 delta, PixeliveFacing fallback)
        {
            if (delta.sqrMagnitude < 0.0001f) return fallback;
            // Screen-space projection u=(x-y)/2, v=(x+y)/4
            float u = delta.x - delta.y;
            float v = delta.x + delta.y;
            // Preserve the ambiguous half of the facing at snapshot rounding boundaries.
            bool east = Mathf.Abs(u) <= 0.0003f ? fallback == PixeliveFacing.SE || fallback == PixeliveFacing.NE : u > 0f;
            bool north = Mathf.Abs(v) <= 0.0003f ? fallback == PixeliveFacing.NE || fallback == PixeliveFacing.NW : v > 0f;
            if (north) return east ? PixeliveFacing.NE : PixeliveFacing.NW;
            return east ? PixeliveFacing.SE : PixeliveFacing.SW;
        }

        public static int GetFrameIndex(PixeliveFacing facing, int col)
        {
            return (int)facing * Columns + Mathf.Clamp(col, 0, Columns - 1);
        }
    }

    public sealed class PixeliveRoleVisualDescriptor
    {
        public string RoleId;
        public string DisplayName;
        public Color Tint;
        public Sprite PlaceholderSprite;
        public Sprite[] SheetFrames; // Row-major 4x10 (40 frames) when v3 art is imported
    }

    public interface IPixeliveRoleVisualProvider
    {
        PixeliveRoleVisualDescriptor Resolve(string roleId);
    }

    public sealed class PixelivePlaceholderVisualProvider : IPixeliveRoleVisualProvider
    {
        public static readonly Color32 BoyAccent = new Color32(214, 69, 69, 255);    // 红帽背包
        public static readonly Color32 GirlAccent = new Color32(108, 200, 168, 255); // 薄荷斗篷

        private readonly Sprite placeholderSprite;
        private readonly PixeliveRoleVisualDescriptor boy;
        private readonly PixeliveRoleVisualDescriptor girl;

        public PixelivePlaceholderVisualProvider(Sprite placeholderSprite, PixeliveArtCatalog catalog = null)
        {
            this.placeholderSprite = placeholderSprite;
            var boyFrames = catalog != null && catalog.BoyFrames != null && catalog.BoyFrames.Length >= 40 ? catalog.BoyFrames : null;
            var girlFrames = catalog != null && catalog.GirlFrames != null && catalog.GirlFrames.Length >= 40 ? catalog.GirlFrames : null;

            boy = new PixeliveRoleVisualDescriptor
            {
                RoleId = PixeliveRoles.Boy,
                DisplayName = PixeliveRoles.DisplayName(PixeliveRoles.Boy),
                Tint = boyFrames != null ? Color.white : (Color)BoyAccent,
                PlaceholderSprite = boyFrames != null ? boyFrames[0] : this.placeholderSprite,
                SheetFrames = boyFrames,
            };
            girl = new PixeliveRoleVisualDescriptor
            {
                RoleId = PixeliveRoles.Girl,
                DisplayName = PixeliveRoles.DisplayName(PixeliveRoles.Girl),
                Tint = girlFrames != null ? Color.white : (Color)GirlAccent,
                PlaceholderSprite = girlFrames != null ? girlFrames[0] : this.placeholderSprite,
                SheetFrames = girlFrames,
            };
        }

        public PixeliveRoleVisualDescriptor Resolve(string roleId)
        {
            return PixeliveRoles.Normalize(roleId) == PixeliveRoles.Girl ? girl : boy;
        }
    }

    /// <summary>
    /// Runtime sprite-sheet animator ready for the v3 10x4 character sheets.
    /// Gracefully stays on placeholder sprite when SheetFrames are not assigned yet.
    /// </summary>
    public sealed class PixeliveSpriteAnimator : MonoBehaviour
    {
        private SpriteRenderer targetRenderer;
        private Sprite[] sheetFrames;
        private PixeliveFacing facing = PixeliveFacing.SE;
        private PixeliveAnimClip currentClip = PixeliveAnimClip.Idle;
        private float elapsed;
        private int lastEventCol = -1;
        private int lastAppliedSheetIndex = -1;

        public event Action<int> OnThrowRelease; // Fires on col 6
        public event Action<int> OnHitImpact;    // Fires on col 8

        public void Initialize(SpriteRenderer renderer, Sprite[] frames)
        {
            targetRenderer = renderer;
            sheetFrames = frames;
            lastAppliedSheetIndex = -1;
            ApplyCurrentFrame();
        }

        public void SetFacing(PixeliveFacing nextFacing)
        {
            if (facing == nextFacing) return;
            facing = nextFacing;
            ApplyCurrentFrame();
        }

        public void Play(PixeliveAnimClip clip, bool forceRestart = false)
        {
            if (!forceRestart && currentClip == clip) return;
            currentClip = clip;
            elapsed = 0f;
            lastEventCol = -1;
            ApplyCurrentFrame();
        }

        private void Update()
        {
            if (targetRenderer == null || sheetFrames == null || sheetFrames.Length < PixeliveCharacterAnimSpec.Rows * PixeliveCharacterAnimSpec.Columns)
                return;

            int[] cols = PixeliveCharacterAnimSpec.GetClipCols(currentClip);
            float fps = PixeliveCharacterAnimSpec.GetClipFps(currentClip);
            bool loop = PixeliveCharacterAnimSpec.IsLooping(currentClip);

            elapsed += Time.deltaTime;
            int step = Mathf.FloorToInt(elapsed * fps);
            if (!loop && step >= cols.Length)
            {
                Play(PixeliveAnimClip.Idle);
                return;
            }

            ApplyCurrentFrame();
        }

        private void ApplyCurrentFrame()
        {
            if (targetRenderer == null || sheetFrames == null || sheetFrames.Length < PixeliveCharacterAnimSpec.Rows * PixeliveCharacterAnimSpec.Columns)
                return;

            int[] cols = PixeliveCharacterAnimSpec.GetClipCols(currentClip);
            float fps = PixeliveCharacterAnimSpec.GetClipFps(currentClip);
            bool loop = PixeliveCharacterAnimSpec.IsLooping(currentClip);

            int step = Mathf.FloorToInt(elapsed * fps);
            int idx = loop ? (step % cols.Length) : Mathf.Clamp(step, 0, cols.Length - 1);
            int col = cols[idx];
            int sheetIndex = PixeliveCharacterAnimSpec.GetFrameIndex(facing, col);
            if (sheetIndex != lastAppliedSheetIndex)
            {
                lastAppliedSheetIndex = sheetIndex;
                targetRenderer.sprite = sheetFrames[sheetIndex];
            }

            if (col != lastEventCol)
            {
                lastEventCol = col;
                if (currentClip == PixeliveAnimClip.Throw && col == PixeliveCharacterAnimSpec.ThrowReleaseCol)
                    OnThrowRelease?.Invoke(col);
                if (currentClip == PixeliveAnimClip.Hit && col == PixeliveCharacterAnimSpec.HitBurstCol)
                    OnHitImpact?.Invoke(col);
            }
        }
    }
}
