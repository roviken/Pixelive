using System;
using System.Collections.Generic;
using UnityEngine;

namespace Pixelive
{
    public struct PixeliveNicknameInput
    {
        public string PlayerId;
        public string FullName;
        public string ActorKind;
        public string RoleId;
        public int SeatIndex;
        public bool IsSelf;
        public bool IsReadySeated;
        public bool IsInteractionTarget;
        public float DistanceSqToSelf;
        public Vector2 AnchorPanelPos;
        public Rect FaceBounds;
        public bool IsExpandedByUser; // hovered or focused -> show full name
    }

    public struct PixelivePlacedNickname
    {
        public PixeliveNicknameInput Input;
        public string DisplayText;
        public bool IsTruncated;
        public Rect PanelRect;
        public bool HasLeaderLine;
        public Vector2 LeaderStart;
        public Vector2 LeaderEnd;
    }

    public sealed class PixeliveOverflowCluster
    {
        public string ClusterKey;
        public Vector2 AnchorPos;
        public Rect BadgeRect;
        public readonly List<PixeliveNicknameInput> Members = new List<PixeliveNicknameInput>();
    }

    /// <summary>
    /// Screen-space 8-player overhead nickname avoidance & clustering solver (#12 UI spec):
    /// - Priority: Self > InteractionTarget > DistanceToSelf > StableId.
    /// - Avoids HUD exclusion rects and previously placed labels.
    /// - Tries 3 stacked rows above head, then left & right callouts cleared outside the center stack with leader lines.
    /// - Self is always visible (never folded); remaining collisions fold into non-overlapping expandable "+N" badges.
    /// - Zero per-frame heap allocations in steady state (cached truncation, pooled clusters, zero-alloc slot search).
    /// - Guarded against NaN/Infinity coordinates and viewport edge clamping.
    /// </summary>
    public sealed class PixeliveNicknameLayoutSolver
    {
        public const float LabelHeight = 30f;
        public const float RowStep = 34f;
        public const float HorizontalPadding = 24f;
        public const float CollisionMargin = 4f;
        public const float SideCalloutGap = 16f;
        public const float BadgeGap = 8f;
        public const float ClusterMergeRadius = 110f;
        public const float BadgeWidth = 56f;
        public const float BadgeHeight = 30f;
        public const float MaxNormalLabelWidth = 280f;
        public const float MaxExpandedLabelWidth = 360f;
        public const int NormalMaxGraphemes = 10;
        public const int CrowdedMaxGraphemes = 7;
        private const int MaxTruncateCacheEntries = 64;

        private readonly struct TruncateCacheKey : IEquatable<TruncateCacheKey>
        {
            public readonly string Prefix;
            public readonly string BaseName;
            public readonly int MaxGraphemes;

            public TruncateCacheKey(string prefix, string baseName, int maxGraphemes)
            {
                Prefix = prefix ?? string.Empty;
                BaseName = baseName ?? string.Empty;
                MaxGraphemes = maxGraphemes;
            }

            public bool Equals(TruncateCacheKey other)
            {
                return MaxGraphemes == other.MaxGraphemes &&
                       string.Equals(Prefix, other.Prefix, StringComparison.Ordinal) &&
                       string.Equals(BaseName, other.BaseName, StringComparison.Ordinal);
            }

            public override bool Equals(object obj) => obj is TruncateCacheKey other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = MaxGraphemes;
                    hash = (hash * 397) ^ StringComparer.Ordinal.GetHashCode(Prefix);
                    hash = (hash * 397) ^ StringComparer.Ordinal.GetHashCode(BaseName);
                    return hash;
                }
            }
        }

        private readonly struct TruncateCacheValue
        {
            public readonly string DisplayText;
            public readonly bool IsTruncated;
            public readonly float EstimatedWidth;

            public TruncateCacheValue(string displayText, bool isTruncated, float estimatedWidth)
            {
                DisplayText = displayText;
                IsTruncated = isTruncated;
                EstimatedWidth = estimatedWidth;
            }
        }

        private static readonly Comparison<PixeliveNicknameInput> PriorityComparer = ComparePriority;

        private readonly List<PixeliveNicknameInput> sortedInputs = new List<PixeliveNicknameInput>(8);
        private readonly List<Rect> occupiedRects = new List<Rect>(28);
        private readonly Dictionary<TruncateCacheKey, TruncateCacheValue> truncateCache =
            new Dictionary<TruncateCacheKey, TruncateCacheValue>(16);
        private readonly List<PixeliveOverflowCluster> overflowClusterPool = new List<PixeliveOverflowCluster>(4);
        private int activeClusterPoolCount;

        public readonly List<PixelivePlacedNickname> Placed = new List<PixelivePlacedNickname>(8);
        public readonly List<PixeliveOverflowCluster> OverflowClusters = new List<PixeliveOverflowCluster>(4);

        public void Solve(
            IReadOnlyList<PixeliveNicknameInput> inputs,
            IReadOnlyList<Rect> hudExclusionRects,
            Rect safeBounds,
            Func<int, bool> hasGlyph = null)
        {
            Placed.Clear();
            OverflowClusters.Clear();
            activeClusterPoolCount = 0;
            sortedInputs.Clear();
            occupiedRects.Clear();

            if (inputs == null || inputs.Count == 0) return;

            safeBounds = SanitizeBounds(safeBounds);

            for (int i = 0; i < inputs.Count; i++)
            {
                var item = inputs[i];
                if (!IsFinite(item.AnchorPanelPos))
                {
                    item.AnchorPanelPos = safeBounds.center;
                }
                if (!IsFinite(item.DistanceSqToSelf))
                {
                    item.DistanceSqToSelf = float.MaxValue;
                }
                if (IsFinite(item.FaceBounds) && item.FaceBounds.width > 0 && item.FaceBounds.height > 0)
                    occupiedRects.Add(item.FaceBounds);
                sortedInputs.Add(item);
            }

            // Priority: Self > InteractionTarget > Distance > StableId
            sortedInputs.Sort(PriorityComparer);

            if (hudExclusionRects != null)
            {
                for (int i = 0; i < hudExclusionRects.Count; i++)
                {
                    Rect r = hudExclusionRects[i];
                    if (IsFinite(r) && r.width > 0f && r.height > 0f)
                        occupiedRects.Add(r);
                }
            }

            bool crowded = sortedInputs.Count >= 5;
            int maxGraphemes = crowded ? CrowdedMaxGraphemes : NormalMaxGraphemes;

            for (int i = 0; i < sortedInputs.Count; i++)
            {
                var item = sortedInputs[i];
                string prefix = PixeliveActorKinds.BadgePrefix(item.ActorKind);
                string baseName = item.FullName ?? string.Empty;
                int effectiveMaxGraphemes = item.IsExpandedByUser ? int.MaxValue : maxGraphemes;
                var formatted = GetOrFormatNickname(prefix, baseName, effectiveMaxGraphemes, hasGlyph);
                string displayText = formatted.DisplayText;
                bool truncated = formatted.IsTruncated;

                float width = formatted.EstimatedWidth;
                float height = LabelHeight;

                bool placed = TryFindFreeSlot(
                    item.AnchorPanelPos,
                    width,
                    height,
                    safeBounds,
                    out Rect chosenRect,
                    out bool hasLeader,
                    out Vector2 leaderStart,
                    out Vector2 leaderEnd);

                if (!placed && item.IsSelf)
                {
                    // Self is ALWAYS shown: force clamped row 0 above head.
                    chosenRect = ClampRect(
                        new Rect(item.AnchorPanelPos.x - width * 0.5f, item.AnchorPanelPos.y - height, width, height),
                        safeBounds);
                    hasLeader = false;
                    leaderStart = Vector2.zero;
                    leaderEnd = Vector2.zero;
                    placed = true;
                }

                if (placed)
                {
                    occupiedRects.Add(ExpandRect(chosenRect, CollisionMargin));
                    Placed.Add(new PixelivePlacedNickname
                    {
                        Input = item,
                        DisplayText = displayText,
                        IsTruncated = truncated,
                        PanelRect = chosenRect,
                        HasLeaderLine = hasLeader,
                        LeaderStart = leaderStart,
                        LeaderEnd = leaderEnd,
                    });
                }
                else
                {
                    AddToOverflowCluster(item, safeBounds);
                }
            }

            // Finalize cluster "+N" badge rects strictly avoiding HUD and all placed labels.
            for (int i = 0; i < OverflowClusters.Count; i++)
            {
                var cluster = OverflowClusters[i];
                Rect badgeRect = FindBadgeSlot(cluster.AnchorPos, BadgeWidth, BadgeHeight, safeBounds);
                cluster.BadgeRect = badgeRect;
                occupiedRects.Add(ExpandRect(badgeRect, CollisionMargin));
            }
        }

        private bool TryFindFreeSlot(
            Vector2 anchor,
            float width,
            float height,
            Rect safeBounds,
            out Rect chosenRect,
            out bool hasLeader,
            out Vector2 leaderStart,
            out Vector2 leaderEnd)
        {
            Vector2 safeAnchor = ClampPoint(anchor, safeBounds);

            // 1-3: Three stacked rows above head.
            // Snaps vertically above any slightly offset colliding box (e.g., Self 0.98 vs Remote 0.88)
            // within the 3-row vertical budget so Row 1 is never wasted.
            float minTopCeiling = safeAnchor.y - height - 2.6f * RowStep;
            float nextTop = safeAnchor.y - height;
            for (int row = 0; row < 3; row++)
            {
                Rect candidate = ClampRect(new Rect(safeAnchor.x - width * 0.5f, nextTop, width, height), safeBounds);
                if (!FindFirstOverlap(candidate, out Rect blocker))
                {
                    chosenRect = candidate;
                    hasLeader = false;
                    leaderStart = Vector2.zero;
                    leaderEnd = Vector2.zero;
                    return true;
                }

                float stackedAboveBlocker = blocker.yMin - height - 1f;
                float regularStep = nextTop - RowStep;
                nextTop = Mathf.Min(regularStep, stackedAboveBlocker);
                if (nextTop < minTopCeiling)
                {
                    nextTop = minTopCeiling;
                }
            }

            // Top-edge clamp: keep players near the top safe edge visible inside safeBounds
            // instead of dropping straight to overflow when upward rows collide with face bounds.
            if (safeAnchor.y - height < safeBounds.yMin + RowStep * 0.5f)
            {
                Rect topCandidate = ClampRect(
                    new Rect(safeAnchor.x - width * 0.5f, safeBounds.yMin, width, height),
                    safeBounds);
                if (!FindFirstOverlap(topCandidate, out _))
                {
                    chosenRect = topCandidate;
                    hasLeader = false;
                    leaderStart = Vector2.zero;
                    leaderEnd = Vector2.zero;
                    return true;
                }

                // When topCandidate overlaps an adjacent label or HUD, try shifting downward
                // while staying free of face bounds and all occupied rects.
                float downTop = topCandidate.yMin + RowStep;
                for (int downStep = 0; downStep < 3; downStep++)
                {
                    Rect downCandidate = ClampRect(
                        new Rect(safeAnchor.x - width * 0.5f, downTop, width, height),
                        safeBounds);
                    if (!FindFirstOverlap(downCandidate, out Rect downBlocker))
                    {
                        chosenRect = downCandidate;
                        hasLeader = false;
                        leaderStart = Vector2.zero;
                        leaderEnd = Vector2.zero;
                        return true;
                    }
                    downTop = Mathf.Max(downTop + RowStep, downBlocker.yMax + CollisionMargin);
                    if (downTop + height > safeBounds.yMax)
                        break;
                }
            }

            // 4: Left callout with leader line, cleared outside centered-column blockers.
            if (TryPlaceSideCallout(safeAnchor, width, height, safeBounds, placeRight: false, out chosenRect, out leaderStart, out leaderEnd))
            {
                hasLeader = true;
                return true;
            }

            // 5: Right callout with leader line, cleared outside centered-column blockers.
            if (TryPlaceSideCallout(safeAnchor, width, height, safeBounds, placeRight: true, out chosenRect, out leaderStart, out leaderEnd))
            {
                hasLeader = true;
                return true;
            }

            chosenRect = default;
            hasLeader = false;
            leaderStart = Vector2.zero;
            leaderEnd = Vector2.zero;
            return false;
        }

        private bool TryPlaceSideCallout(
            Vector2 safeAnchor,
            float width,
            float height,
            Rect safeBounds,
            bool placeRight,
            out Rect chosenRect,
            out Vector2 leaderStart,
            out Vector2 leaderEnd)
        {
            // L-01: Anchor is already clamped to safeBounds so players near left/right 48px edges
            // still compute valid callout clearance on the open inward side.
            float top = safeAnchor.y - height - RowStep * 0.5f;
            float x = placeRight
                ? safeAnchor.x + SideCalloutGap
                : safeAnchor.x - width - SideCalloutGap;

            for (int step = 0; step < 3; step++)
            {
                Rect raw = new Rect(x, top, width, height);
                if (raw.xMin < safeBounds.xMin || raw.xMax > safeBounds.xMax)
                    break;

                Rect candidate = ClampRect(raw, safeBounds);
                if (!FindFirstOverlap(candidate, out Rect blocker))
                {
                    chosenRect = candidate;
                    leaderStart = safeAnchor;
                    leaderEnd = placeRight
                        ? new Vector2(candidate.xMin, candidate.center.y)
                        : new Vector2(candidate.xMax, candidate.center.y);
                    return true;
                }

                // Only step past centered-column blockers straddling safeAnchor.x (or flush to safe edge);
                // never chain infinitely past an already-placed side callout.
                bool straddlesAnchor = blocker.xMin <= safeAnchor.x && blocker.xMax >= safeAnchor.x;
                bool edgeClampedCenter =
                    (!placeRight && blocker.xMax >= safeBounds.xMax - 2f && safeAnchor.x >= safeBounds.xMax - width * 0.6f) ||
                    (placeRight && blocker.xMin <= safeBounds.xMin + 2f && safeAnchor.x <= safeBounds.xMin + width * 0.6f);

                if (straddlesAnchor || edgeClampedCenter)
                {
                    x = placeRight
                        ? blocker.xMax + SideCalloutGap
                        : blocker.xMin - width - SideCalloutGap;
                }
                else
                {
                    break;
                }
            }

            chosenRect = default;
            leaderStart = Vector2.zero;
            leaderEnd = Vector2.zero;
            return false;
        }

        /// <summary>
        /// Zero-allocation "+N" overflow badge placement solver (M-01 / L-02):
        /// 1. Snaps cleanly above the top stacked row (starting at row 2 and stepping above blocker.yMin).
        /// 2. Tries flanking right/left across 4 candidate rows via zero-alloc switch.
        /// 3. Falls back to zero-alloc expanding radial ring search.
        /// </summary>
        private Rect FindBadgeSlot(Vector2 anchor, float width, float height, Rect safeBounds)
        {
            Vector2 safeAnchor = ClampPoint(anchor, safeBounds);

            // Fast path (L-02): snap tightly above the topmost centered row (avoids oversized gap above Row 2).
            float nextTop = safeAnchor.y - height - RowStep * 2f;
            for (int lift = 0; lift < 4; lift++)
            {
                Rect candidate = ClampRect(new Rect(safeAnchor.x - width * 0.5f, nextTop, width, height), safeBounds);
                if (!FindFirstOverlap(candidate, out Rect blocker))
                {
                    return candidate;
                }
                nextTop = Mathf.Min(nextTop - RowStep * 0.5f, blocker.yMin - height - 1f);
            }

            // Priority 2 (M-01 zero-alloc): flank right then left across 4 row heights.
            for (int r = 0; r < 4; r++)
            {
                float top = GetBadgeRowTop(safeAnchor.y, height, r);
                for (int dirIdx = 0; dirIdx < 2; dirIdx++)
                {
                    bool right = dirIdx == 0;
                    float x = right ? safeAnchor.x + BadgeGap : safeAnchor.x - width - BadgeGap;
                    for (int step = 0; step < 5; step++)
                    {
                        Rect raw = new Rect(x, top, width, height);
                        if (raw.xMin < safeBounds.xMin || raw.xMax > safeBounds.xMax) break;
                        Rect candidate = ClampRect(raw, safeBounds);
                        if (!FindFirstOverlap(candidate, out Rect blocker))
                        {
                            return candidate;
                        }
                        x = right ? blocker.xMax + BadgeGap : blocker.xMin - width - BadgeGap;
                    }
                }
            }

            // Priority 3 (M-01 zero-alloc): expanding radial ring search around anchor within safeBounds.
            for (int ring = 1; ring <= 6; ring++)
            {
                float dx = ring * (BadgeWidth + BadgeGap);
                float dy = ring * RowStep;
                for (int k = 0; k < 7; k++)
                {
                    Vector2 offset = GetRadialBadgeOffset(k, dx, dy, width);
                    Rect candidate = ClampRect(new Rect(safeAnchor.x + offset.x, safeAnchor.y + offset.y, width, height), safeBounds);
                    if (!OverlapsAny(candidate)) return candidate;
                }
            }

            // Final fallback: pick the candidate with minimum total overlap area so the badge
            // stays as clear of HUD, faces, and placed labels as possible.
            Rect bestFallback = ClampRect(
                new Rect(safeAnchor.x - width * 0.5f, safeAnchor.y - height - RowStep * 3.5f, width, height),
                safeBounds);
            float bestOverlap = TotalOverlapArea(bestFallback);
            if (bestOverlap <= 0f) return bestFallback;

            for (int row = 0; row < 3; row++)
            {
                float y = safeBounds.yMin + row * RowStep;
                for (int col = 0; col < 5; col++)
                {
                    float x = safeBounds.xMin + col * (width + BadgeGap);
                    Rect candidate = ClampRect(new Rect(x, y, width, height), safeBounds);
                    float area = TotalOverlapArea(candidate);
                    if (area < bestOverlap)
                    {
                        bestOverlap = area;
                        bestFallback = candidate;
                        if (bestOverlap <= 0f) return bestFallback;
                    }
                }
            }
            return bestFallback;
        }

        private float TotalOverlapArea(Rect candidate)
        {
            float total = 0f;
            for (int i = 0; i < occupiedRects.Count; i++)
            {
                Rect o = occupiedRects[i];
                if (!candidate.Overlaps(o)) continue;
                float xOverlap = Mathf.Min(candidate.xMax, o.xMax) - Mathf.Max(candidate.xMin, o.xMin);
                float yOverlap = Mathf.Min(candidate.yMax, o.yMax) - Mathf.Max(candidate.yMin, o.yMin);
                if (xOverlap > 0f && yOverlap > 0f) total += xOverlap * yOverlap;
            }
            return total;
        }

        private static float GetBadgeRowTop(float anchorY, float height, int rowIndex)
        {
            return rowIndex switch
            {
                0 => anchorY - height - RowStep * 2f,
                1 => anchorY - height - RowStep,
                2 => anchorY - height,
                _ => anchorY - height - RowStep * 3f,
            };
        }

        private static Vector2 GetRadialBadgeOffset(int index, float dx, float dy, float width)
        {
            return index switch
            {
                0 => new Vector2(dx, -dy),
                1 => new Vector2(-dx - width, -dy),
                2 => new Vector2(-width * 0.5f, -dy - RowStep),
                3 => new Vector2(dx, -RowStep * 0.5f),
                4 => new Vector2(-dx - width, -RowStep * 0.5f),
                5 => new Vector2(dx, dy * 0.5f),
                _ => new Vector2(-dx - width, dy * 0.5f),
            };
        }

        private void AddToOverflowCluster(PixeliveNicknameInput item, Rect safeBounds)
        {
            Vector2 safePos = ClampPoint(item.AnchorPanelPos, safeBounds);
            PixeliveOverflowCluster nearest = null;
            float bestDistSq = ClusterMergeRadius * ClusterMergeRadius;
            for (int i = 0; i < OverflowClusters.Count; i++)
            {
                float dSq = (OverflowClusters[i].AnchorPos - safePos).sqrMagnitude;
                if (dSq <= bestDistSq)
                {
                    bestDistSq = dSq;
                    nearest = OverflowClusters[i];
                }
            }

            if (nearest == null)
            {
                if (activeClusterPoolCount < overflowClusterPool.Count)
                {
                    nearest = overflowClusterPool[activeClusterPoolCount++];
                    nearest.Members.Clear();
                }
                else
                {
                    nearest = new PixeliveOverflowCluster();
                    overflowClusterPool.Add(nearest);
                    activeClusterPoolCount++;
                }
                nearest.ClusterKey = item.PlayerId ?? ("cluster_" + OverflowClusters.Count);
                nearest.AnchorPos = safePos;
                OverflowClusters.Add(nearest);
            }
            nearest.Members.Add(item);
        }

        private TruncateCacheValue GetOrFormatNickname(string prefix, string baseName, int maxGraphemes, Func<int, bool> hasGlyph)
        {
            var key = new TruncateCacheKey(prefix, baseName, maxGraphemes);
            if (truncateCache.TryGetValue(key, out var cached))
            {
                return cached;
            }

            bool isExpanded = maxGraphemes == int.MaxValue;
            bool truncated = false;
            string shownName = isExpanded
                ? baseName
                : PixeliveNicknameValidator.TruncateByGraphemes(baseName, maxGraphemes, out truncated);
            if (hasGlyph != null)
            {
                shownName = PixeliveNicknameValidator.SanitizeForFontDisplay(shownName, hasGlyph, out _);
            }
            string displayText = string.IsNullOrEmpty(prefix) ? shownName : prefix + shownName;
            var value = new TruncateCacheValue(displayText, truncated, EstimateLabelWidth(displayText, isExpanded));

            if (truncateCache.Count >= MaxTruncateCacheEntries)
            {
                truncateCache.Clear();
            }
            truncateCache[key] = value;
            return value;
        }

        private bool OverlapsAny(Rect candidate)
        {
            for (int i = 0; i < occupiedRects.Count; i++)
            {
                if (candidate.Overlaps(occupiedRects[i])) return true;
            }
            return false;
        }

        private bool FindFirstOverlap(Rect candidate, out Rect blocker)
        {
            for (int i = 0; i < occupiedRects.Count; i++)
            {
                if (candidate.Overlaps(occupiedRects[i]))
                {
                    blocker = occupiedRects[i];
                    return true;
                }
            }
            blocker = default;
            return false;
        }

        private static Rect ExpandRect(Rect r, float margin)
        {
            return new Rect(r.x - margin, r.y - margin, r.width + margin * 2f, r.height + margin * 2f);
        }

        private static bool IsFinite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);

        private static bool IsFinite(Vector2 p) => IsFinite(p.x) && IsFinite(p.y);

        private static bool IsFinite(Rect r) => IsFinite(r.x) && IsFinite(r.y) && IsFinite(r.width) && IsFinite(r.height);

        private static Rect SanitizeBounds(Rect bounds)
        {
            if (!IsFinite(bounds) || bounds.width <= 0f || bounds.height <= 0f)
            {
                return new Rect(48f, 48f, 1824f, 984f);
            }
            return bounds;
        }

        private static Rect ClampRect(Rect r, Rect bounds)
        {
            float rw = IsFinite(r.width) && r.width > 0f ? r.width : 56f;
            float rh = IsFinite(r.height) && r.height > 0f ? r.height : LabelHeight;
            float rx = IsFinite(r.x) ? r.x : bounds.xMin;
            float ry = IsFinite(r.y) ? r.y : bounds.yMin;
            if (!IsFinite(bounds) || bounds.width <= 0f || bounds.height <= 0f)
                return new Rect(rx, ry, rw, rh);
            float x = Mathf.Clamp(rx, bounds.xMin, Mathf.Max(bounds.xMin, bounds.xMax - rw));
            float y = Mathf.Clamp(ry, bounds.yMin, Mathf.Max(bounds.yMin, bounds.yMax - rh));
            return new Rect(x, y, rw, rh);
        }

        private static Vector2 ClampPoint(Vector2 p, Rect bounds)
        {
            float px = IsFinite(p.x) ? p.x : bounds.center.x;
            float py = IsFinite(p.y) ? p.y : bounds.center.y;
            if (!IsFinite(bounds) || bounds.width <= 0f || bounds.height <= 0f)
                return new Vector2(px, py);
            return new Vector2(
                Mathf.Clamp(px, bounds.xMin, bounds.xMax),
                Mathf.Clamp(py, bounds.yMin, bounds.yMax));
        }

        private static float EstimateLabelWidth(string text, bool isExpanded)
        {
            float maxWidth = isExpanded ? MaxExpandedLabelWidth : MaxNormalLabelWidth;
            if (string.IsNullOrEmpty(text)) return 56f;
            float units = 0f;
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (char.IsHighSurrogate(ch) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                {
                    units += 21.0f;
                    i++;
                }
                else
                {
                    // Bold 19px Latin capitals can exceed the old 12.5px allowance, notably W.
                    units += ch > 0x7F ? 21f : ch == 'W' || ch == 'M' ? 21f :
                        ch >= 'A' && ch <= 'Z' ? 16f : 12.5f;
                }
            }
            return Mathf.Clamp(units + HorizontalPadding, 56f, maxWidth);
        }

        private static int ComparePriority(PixeliveNicknameInput a, PixeliveNicknameInput b)
        {
            if (a.IsSelf != b.IsSelf) return a.IsSelf ? -1 : 1;
            if (a.IsInteractionTarget != b.IsInteractionTarget) return a.IsInteractionTarget ? -1 : 1;
            int distCmp = a.DistanceSqToSelf.CompareTo(b.DistanceSqToSelf);
            if (distCmp != 0) return distCmp;
            return string.Compare(a.PlayerId, b.PlayerId, StringComparison.Ordinal);
        }
    }
}
