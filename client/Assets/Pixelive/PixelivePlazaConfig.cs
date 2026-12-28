using System;
using System.Collections.Generic;
using UnityEngine;

namespace Pixelive
{
    [Serializable]
    public struct PixeliveCircleObstacle
    {
        public string Id;
        public Vector2 Center;
        public float Radius;

        public PixeliveCircleObstacle(string id, float x, float y, float radius)
        {
            Id = id;
            Center = new Vector2(x, y);
            Radius = radius;
        }
    }

    [Serializable]
    public struct PixeliveRectObstacle
    {
        public string Id;
        public Vector2 Center;
        public Vector2 Size;
        public bool SupportsOcclusionFade;

        public float MinX => Center.x - Size.x * 0.5f;
        public float MaxX => Center.x + Size.x * 0.5f;
        public float MinY => Center.y - Size.y * 0.5f;
        public float MaxY => Center.y + Size.y * 0.5f;

        public PixeliveRectObstacle(string id, float cx, float cy, float width, float depth, bool supportsOcclusionFade = false)
        {
            Id = id;
            Center = new Vector2(cx, cy);
            Size = new Vector2(width, depth);
            SupportsOcclusionFade = supportsOcclusionFade;
        }

        public bool Contains(Vector2 point)
        {
            return point.x >= MinX && point.x <= MaxX && point.y >= MinY && point.y <= MaxY;
        }

        public float DistanceToOuterEdge(Vector2 point)
        {
            float dx = Mathf.Max(MinX - point.x, 0f, point.x - MaxX);
            float dy = Mathf.Max(MinY - point.y, 0f, point.y - MaxY);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }
    }

    public enum PixeliveLandmarkShape
    {
        RingFromCenter, // Central Christmas tree: minDist..maxDist from center
        AabbOuterEdge,  // Buildings: distance <= maxDist from AABB outer edge
        NorthGate,      // Handled by north-gate ready HUD (highest priority)
    }

    [Serializable]
    public sealed class PixeliveLandmarkConfig
    {
        public string Id;
        public string DisplayName;
        public string ActionLabel;
        public string ActionKey;
        public string Description;
        public string[] Blessings;
        public PixeliveLandmarkShape Shape;
        public Vector2 Center;
        public float MinX;
        public float MaxX;
        public float MinY;
        public float MaxY;
        public float MinDistance;
        public float MaxDistance;

        public bool EvaluateProximity(Vector2 logicalPos, out float metricDistance)
        {
            if (Shape == PixeliveLandmarkShape.NorthGate)
            {
                metricDistance = float.MaxValue;
                return false;
            }

            if (Shape == PixeliveLandmarkShape.RingFromCenter)
            {
                float d = Vector2.Distance(logicalPos, Center);
                metricDistance = d;
                return d >= MinDistance && d <= MaxDistance;
            }

            float dx = Mathf.Max(MinX - logicalPos.x, 0f, logicalPos.x - MaxX);
            float dy = Mathf.Max(MinY - logicalPos.y, 0f, logicalPos.y - MaxY);
            float edgeDist = Mathf.Sqrt(dx * dx + dy * dy);
            metricDistance = edgeDist;
            return edgeDist <= MaxDistance;
        }

        public string GetContentText(int seedIndex)
        {
            if (Blessings != null && Blessings.Length > 0)
            {
                int idx = Mathf.Abs(seedIndex) % Blessings.Length;
                return Blessings[idx];
            }
            return string.IsNullOrEmpty(Description) ? DisplayName : Description;
        }
    }

    [Serializable]
    public struct PixeliveReadyZoneConfig
    {
        public string Shape;
        public float AbsDiffMax;
        public float MinSum;
        public float MaxSum;
        public float MinX;
        public float MaxX;
        public float MinY;
        public float MaxY;

        public bool Contains(float x, float y)
        {
            if (x < MinX || x > MaxX || y < MinY || y > MaxY) return false;
            float diff = Mathf.Abs(x - y);
            float sum = x + y;
            return diff <= AbsDiffMax && sum >= MinSum && sum <= MaxSum;
        }
    }

    /// <summary>
    /// Safe sorting helpers for 32x32 isometric coordinates.
    /// At outerBounds = +/-16, v = (x+y)/4 reaches +/-8.0.
    /// Using Scale = 250 and Stride = 4 keeps dynamic sorting orders within [-8003, +8003],
    /// leaving generous headroom inside Unity's 16-bit sortingOrder range [-32768, 32767]
    /// even when falling back to the Default sorting layer.
    /// </summary>
    public static class PixeliveSorting
    {
        public const string LayerGround = "Ground";
        public const string LayerGroundDecal = "GroundDecal";
        public const string LayerWorldDynamic = "WorldDynamic";
        public const string LayerOverhead = "Overhead";
        public const string LayerWeatherVfx = "WeatherVFX";
        public const string LayerWorldUi = "WorldUI";

        public static readonly string[] ExpectedLayers =
        {
            LayerGround,
            LayerGroundDecal,
            LayerWorldDynamic,
            LayerOverhead,
            LayerWeatherVfx,
            LayerWorldUi
        };

        public const int DynamicScale = 250;
        public const int DynamicStride = 4;

        public const int BiasObstacle = 0;
        public const int BiasRemoteActor = 1;
        public const int BiasLocalActor = 2;
        public const int BiasForegroundProp = 3;

        public const int GroundOrder = -20000;
        public const int GroundDecalOrder = -16000;
        public const int DynamicMinOrder = -12000;
        public const int DynamicMaxOrder = 12000;
        public const int OverheadOrder = 16000;
        public const int WeatherVfxOrder = 20000;
        public const int WorldUiOrder = 24000;

        public static int ComputeDynamicOrder(float projectedY, int bias)
        {
            int clampedBias = Mathf.Clamp(bias, 0, DynamicStride - 1);
            int raw = -Mathf.RoundToInt(projectedY * DynamicScale) * DynamicStride + clampedBias;
            return Mathf.Clamp(raw, DynamicMinOrder, DynamicMaxOrder);
        }

        public static void ApplyBand(Renderer renderer, string preferredLayer, int fallbackOrder)
        {
            if (renderer == null) return;
            if (SortingLayerExists(preferredLayer))
            {
                renderer.sortingLayerName = preferredLayer;
            }
            else
            {
                renderer.sortingLayerName = "Default";
            }
            renderer.sortingOrder = Mathf.Clamp(fallbackOrder, short.MinValue, short.MaxValue);
        }

        public static void ApplyDynamic(Renderer renderer, float projectedY, int bias)
        {
            ApplyBand(renderer, LayerWorldDynamic, ComputeDynamicOrder(projectedY, bias));
        }

        public static bool SortingLayerExists(string layerName)
        {
            if (string.IsNullOrEmpty(layerName) || layerName == "Default") return true;
            return SortingLayer.NameToID(layerName) != 0;
        }
    }

    /// <summary>
    /// Configuration object driving the 32x32 8-player plaza geometry, obstacles,
    /// 8 standard spawn seats (0..7), landmarks, and north-gate 2-seat ready zone.
    /// Overridable by server snapshot map/landmarks/readyZone data.
    /// </summary>
    [Serializable]
    public sealed class PixelivePlazaConfig
    {
        public bool IsCandidateUnapproved = true;
        public string SourceTag = "P02-8p-candidate (overridable by server snapshot)";

        public int GridSize = 32;
        public float OuterBounds = 16f;
        public float PlayerRadius = 0.35f;
        public float PlayerCenterBounds = 15.65f;

        public Vector2 ProjectionX = new Vector2(0.5f, -0.5f); // u = (x - y) / 2
        public Vector2 ProjectionY = new Vector2(0.25f, 0.25f); // v = (x + y) / 4

        // Standard 8 spawn points (seats 0..7) matching pixelive-p02-8player-protocol.md & design.md
        public Vector2[] PrimarySpawns = new Vector2[8];
        public float SpawnMinSeparation = 0.7f;

        public Vector2 ArchCenter = new Vector2(12f, 12f);
        public PixeliveCircleObstacle[] CircleObstacles = Array.Empty<PixeliveCircleObstacle>();
        public PixeliveRectObstacle[] RectObstacles = Array.Empty<PixeliveRectObstacle>();
        public PixeliveLandmarkConfig[] Landmarks = Array.Empty<PixeliveLandmarkConfig>();

        public Vector2[] LeftAroundTreePath = Array.Empty<Vector2>();
        public Vector2[] RightAroundTreePath = Array.Empty<Vector2>();
        public float AroundTreeMinClearance = 2.83f;
        public float AroundTreeRequiredClearance = 1.60f;

        public PixeliveReadyZoneConfig ReadyZone;

        public float TileCenterMin => -(GridSize - 1) * 0.5f; // -15.5 for GridSize 32
        public float TileCenterMax => (GridSize - 1) * 0.5f;  // +15.5 for GridSize 32
        public int TileIndexMin => -GridSize / 2;             // -16
        public int TileIndexMax => GridSize / 2 - 1;          // +15

        public Vector3 Project(float x, float y)
        {
            return new Vector3(
                x * ProjectionX.x + y * ProjectionX.y,
                x * ProjectionY.x + y * ProjectionY.y,
                0f);
        }

        public Vector3 Project(Vector2 logicalPos) => Project(logicalPos.x, logicalPos.y);

        public PixeliveLandmarkConfig FindLandmark(string landmarkId)
        {
            if (string.IsNullOrEmpty(landmarkId) || Landmarks == null) return null;
            for (int i = 0; i < Landmarks.Length; i++)
            {
                if (Landmarks[i] != null && Landmarks[i].Id == landmarkId)
                    return Landmarks[i];
            }
            return null;
        }

        /// <summary>
        /// Finds the single nearest interactable landmark for a player outside the North-Gate ready zone.
        /// North Gate always has priority (returns null when player is inside readyZone).
        /// </summary>
        public PixeliveLandmarkConfig FindNearestInteractableLandmark(Vector2 logicalPos, bool inReadyZone, out float nearestDistance)
        {
            nearestDistance = float.MaxValue;
            if (inReadyZone || Landmarks == null) return null;

            PixeliveLandmarkConfig best = null;
            for (int i = 0; i < Landmarks.Length; i++)
            {
                var lm = Landmarks[i];
                if (lm == null || lm.Shape == PixeliveLandmarkShape.NorthGate) continue;
                if (lm.EvaluateProximity(logicalPos, out float d) && d < nearestDistance)
                {
                    nearestDistance = d;
                    best = lm;
                }
            }
            return best;
        }

        public static PixelivePlazaConfig CreateP02Candidate()
        {
            var cfg = new PixelivePlazaConfig
            {
                IsCandidateUnapproved = true,
                SourceTag = "P02-8p-candidate (synchronized with pixelive-p02-8player-protocol.md)",
                GridSize = 32,
                OuterBounds = 16f,
                PlayerRadius = 0.35f,
                PlayerCenterBounds = 15.65f,
                ProjectionX = new Vector2(0.5f, -0.5f),
                ProjectionY = new Vector2(0.25f, 0.25f),
                PrimarySpawns = new[]
                {
                    new Vector2(-12.5f, -9.5f),  // seat 0
                    new Vector2(-9.5f, -12.5f),  // seat 1
                    new Vector2(-10.5f, -7.5f),  // seat 2
                    new Vector2(-7.5f, -10.5f),  // seat 3
                    new Vector2(-14.5f, -11.5f), // seat 4
                    new Vector2(-11.5f, -14.5f), // seat 5
                    new Vector2(-10.5f, -10.5f), // seat 6
                    new Vector2(-13.5f, -13.5f), // seat 7
                },
                SpawnMinSeparation = 0.7f,
                ArchCenter = new Vector2(12f, 12f),
                CircleObstacles = new[]
                {
                    new PixeliveCircleObstacle("central_tree_trunk", 0f, 0f, 1.25f),
                    new PixeliveCircleObstacle("arch_pillar_west", 10f, 14f, 0.4f),
                    new PixeliveCircleObstacle("arch_pillar_east", 14f, 10f, 0.4f),
                },
                RectObstacles = new[]
                {
                    new PixeliveRectObstacle("cabin", -10f, -2f, 4f, 4f, supportsOcclusionFade: true),
                    new PixeliveRectObstacle("gift_stall", -6.5f, 5f, 3f, 2f, supportsOcclusionFade: false),
                    new PixeliveRectObstacle("post_office", -2.5f, 10f, 5f, 4f, supportsOcclusionFade: true),
                    new PixeliveRectObstacle("candy_house", 10f, -2f, 4f, 4f, supportsOcclusionFade: true),
                    new PixeliveRectObstacle("coffee_shop", -2f, -10f, 4f, 4f, supportsOcclusionFade: true),
                },
                LeftAroundTreePath = new[]
                {
                    new Vector2(-5f, -1f),
                    new Vector2(-1f, 3f),
                    new Vector2(8.5f, 9.5f),
                },
                RightAroundTreePath = new[]
                {
                    new Vector2(-1f, -5f),
                    new Vector2(3f, -1f),
                    new Vector2(9.5f, 8.5f),
                },
                AroundTreeMinClearance = 2.83f,
                AroundTreeRequiredClearance = 1.60f,
                ReadyZone = new PixeliveReadyZoneConfig
                {
                    Shape = "iso_band",
                    AbsDiffMax = 3f,
                    MinSum = 16f,
                    MaxSum = 21f,
                    MinX = 6.5f,
                    MaxX = 12f,
                    MinY = 6.5f,
                    MaxY = 12f,
                },
            };

            cfg.Landmarks = BuildDefaultLandmarks(cfg.RectObstacles);
            return cfg;
        }

        private static PixeliveLandmarkConfig[] BuildDefaultLandmarks(PixeliveRectObstacle[] rects)
        {
            var list = new List<PixeliveLandmarkConfig>
            {
                new PixeliveLandmarkConfig
                {
                    Id = "north_gate",
                    DisplayName = "北门准备区",
                    ActionLabel = "北门准备区",
                    ActionKey = "inspect",
                    Description = "冬夜小镇北门，两位旅人可在此入席准备。",
                    Shape = PixeliveLandmarkShape.NorthGate,
                    Center = new Vector2(12f, 12f),
                    MinDistance = 0f,
                    MaxDistance = 3f,
                },
                new PixeliveLandmarkConfig
                {
                    Id = "central_tree",
                    DisplayName = "中央圣诞树",
                    ActionLabel = "查看节日祝福",
                    ActionKey = "blessing",
                    Description = "挂满暖黄彩灯与松果的冬夜广场圣诞树。",
                    Blessings = new[]
                    {
                        "冬夜灯火长明，愿你与同伴在雪镇平安喜乐！",
                        "雪花轻落松枝间，祝今晚的相聚温暖如初。",
                        "星光与铃声相伴，愿好运随第一场初雪抵达。",
                        "炉火微暖，笑语轻扬，节日快乐！"
                    },
                    Shape = PixeliveLandmarkShape.RingFromCenter,
                    Center = Vector2.zero,
                    MinDistance = 1.6f,
                    MaxDistance = 3.0f,
                },
            };

            if (rects != null)
            {
                for (int i = 0; i < rects.Length; i++)
                {
                    var r = rects[i];
                    list.Add(CreateBuildingLandmark(r.Id, r.MinX, r.MaxX, r.MinY, r.MaxY, 1.0f));
                }
            }

            return list.ToArray();
        }

        private static PixeliveLandmarkConfig CreateBuildingLandmark(
            string id,
            float minX,
            float maxX,
            float minY,
            float maxY,
            float edgeRange)
        {
            string displayName = id switch
            {
                "cabin" => "暖灯木屋",
                "gift_stall" => "礼物小摊",
                "post_office" => "圣诞邮局",
                "candy_house" => "糖果屋",
                "coffee_shop" => "咖啡屋",
                _ => id,
            };
            string desc = id switch
            {
                "cabin" => "壁炉透出暖光的松木小屋，屋檐覆着厚厚积雪。",
                "gift_stall" => "摆满丝带礼盒与冬夜小摆件的露天市集摊位。",
                "post_office" => "寄出冬夜明信片与节日问候的蓝顶邮局。",
                "candy_house" => "挂满拐杖糖灯饰、弥漫姜饼甜香的糖果屋。",
                "coffee_shop" => "热可可与肉桂香气四溢的街角暖饮小店。",
                _ => $"小镇地标：{displayName}",
            };

            return new PixeliveLandmarkConfig
            {
                Id = id,
                DisplayName = displayName,
                ActionLabel = $"查看{displayName}",
                ActionKey = "inspect",
                Description = desc,
                Shape = PixeliveLandmarkShape.AabbOuterEdge,
                Center = new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f),
                MinX = minX,
                MaxX = maxX,
                MinY = minY,
                MaxY = maxY,
                MinDistance = 0f,
                MaxDistance = edgeRange > 0f ? edgeRange : 1.0f,
            };
        }

        public bool ApplyServerOverrides(MapSnapshot map, ReadyZoneSnapshot readyZone)
        {
            bool changed = false;
            if (map != null)
            {
                if (map.size > 0 && map.size != GridSize) { GridSize = map.size; changed = true; }
                if (map.outerBounds != null && map.outerBounds.maxX > 0f && !Mathf.Approximately(map.outerBounds.maxX, OuterBounds))
                {
                    OuterBounds = map.outerBounds.maxX;
                    changed = true;
                }
                if (map.playerRadius > 0f && !Mathf.Approximately(map.playerRadius, PlayerRadius)) { PlayerRadius = map.playerRadius; changed = true; }
                if (map.bounds != null && map.bounds.maxX > 0f && !Mathf.Approximately(map.bounds.maxX, PlayerCenterBounds))
                {
                    PlayerCenterBounds = map.bounds.maxX;
                    changed = true;
                }

                if (map.obstacles != null && map.obstacles.Length > 0)
                {
                    var circles = new List<PixeliveCircleObstacle>();
                    var rects = new List<PixeliveRectObstacle>();
                    for (int i = 0; i < map.obstacles.Length; i++)
                    {
                        var o = map.obstacles[i];
                        if (o == null) continue;
                        if (o.kind == "circle")
                        {
                            circles.Add(new PixeliveCircleObstacle(o.id, o.x, o.y, o.radius));
                        }
                        else if (o.kind == "aabb")
                        {
                            float w = Mathf.Max(0f, o.maxX - o.minX);
                            float d = Mathf.Max(0f, o.maxY - o.minY);
                            float cx = (o.minX + o.maxX) * 0.5f;
                            float cy = (o.minY + o.maxY) * 0.5f;
                            bool fade = o.id == "cabin" || o.id == "post_office" || o.id == "candy_house" || o.id == "coffee_shop";
                            rects.Add(new PixeliveRectObstacle(o.id, cx, cy, w, d, fade));
                        }
                    }

                    bool obstaclesChanged = circles.Count != CircleObstacles.Length || rects.Count != RectObstacles.Length;
                    if (!obstaclesChanged)
                    {
                        for (int i = 0; i < circles.Count; i++)
                        {
                            if (circles[i].Id != CircleObstacles[i].Id ||
                                circles[i].Center != CircleObstacles[i].Center ||
                                !Mathf.Approximately(circles[i].Radius, CircleObstacles[i].Radius))
                            {
                                obstaclesChanged = true;
                                break;
                            }
                        }
                    }
                    if (!obstaclesChanged)
                    {
                        for (int i = 0; i < rects.Count; i++)
                        {
                            if (rects[i].Id != RectObstacles[i].Id ||
                                rects[i].Center != RectObstacles[i].Center ||
                                rects[i].Size != RectObstacles[i].Size)
                            {
                                obstaclesChanged = true;
                                break;
                            }
                        }
                    }

                    if (obstaclesChanged)
                    {
                        CircleObstacles = circles.ToArray();
                        RectObstacles = rects.ToArray();
                        Landmarks = BuildDefaultLandmarks(RectObstacles);
                        changed = true;
                    }
                }

                if (map.landmarks != null && map.landmarks.Length > 0)
                {
                    ApplyServerLandmarks(map.landmarks);
                }

                IsCandidateUnapproved = false;
                SourceTag = "server-snapshot";
            }

            if (readyZone != null && readyZone.maxSum > readyZone.minSum)
            {
                bool zoneChanged =
                    !Mathf.Approximately(readyZone.absDiffMax, ReadyZone.AbsDiffMax) ||
                    !Mathf.Approximately(readyZone.minSum, ReadyZone.MinSum) ||
                    !Mathf.Approximately(readyZone.maxSum, ReadyZone.MaxSum) ||
                    !Mathf.Approximately(readyZone.minX, ReadyZone.MinX) ||
                    !Mathf.Approximately(readyZone.maxX, ReadyZone.MaxX) ||
                    !Mathf.Approximately(readyZone.minY, ReadyZone.MinY) ||
                    !Mathf.Approximately(readyZone.maxY, ReadyZone.MaxY);
                if (zoneChanged)
                {
                    ReadyZone = new PixeliveReadyZoneConfig
                    {
                        Shape = string.IsNullOrEmpty(readyZone.shape) ? "iso_band" : readyZone.shape,
                        AbsDiffMax = readyZone.absDiffMax,
                        MinSum = readyZone.minSum,
                        MaxSum = readyZone.maxSum,
                        MinX = readyZone.minX,
                        MaxX = readyZone.maxX,
                        MinY = readyZone.minY,
                        MaxY = readyZone.maxY,
                    };
                    changed = true;
                }
            }

            return changed;
        }

        private void ApplyServerLandmarks(LandmarkDto[] serverLandmarks)
        {
            if (serverLandmarks == null || serverLandmarks.Length == 0) return;
            var merged = new List<PixeliveLandmarkConfig>(Landmarks ?? Array.Empty<PixeliveLandmarkConfig>());
            for (int i = 0; i < serverLandmarks.Length; i++)
            {
                var dto = serverLandmarks[i];
                if (dto == null || string.IsNullOrEmpty(dto.id)) continue;

                PixeliveLandmarkConfig existing = null;
                for (int j = 0; j < merged.Count; j++)
                {
                    if (merged[j].Id == dto.id)
                    {
                        existing = merged[j];
                        break;
                    }
                }

                string labelText = !string.IsNullOrEmpty(dto.label) ? dto.label : (!string.IsNullOrEmpty(dto.name) ? dto.name : null);
                if (existing != null)
                {
                    if (!string.IsNullOrEmpty(labelText))
                    {
                        if (existing.Shape == PixeliveLandmarkShape.RingFromCenter)
                        {
                            existing.ActionLabel = labelText;
                        }
                        else if (existing.Shape == PixeliveLandmarkShape.AabbOuterEdge)
                        {
                            existing.DisplayName = labelText;
                            existing.ActionLabel = $"查看{labelText}";
                        }
                        else
                        {
                            existing.DisplayName = labelText;
                        }
                    }
                    if (!string.IsNullOrEmpty(dto.action)) existing.ActionKey = dto.action;
                    if (!string.IsNullOrEmpty(dto.description)) existing.Description = dto.description;
                    if (existing.Shape != PixeliveLandmarkShape.AabbOuterEdge && (dto.x != 0f || dto.y != 0f))
                    {
                        existing.Center = new Vector2(dto.x, dto.y);
                    }
                    if (dto.minRange > 0f) existing.MinDistance = dto.minRange;
                    if (dto.maxRange > 0f) existing.MaxDistance = dto.maxRange;
                }
                else
                {
                    bool matchedBuilding = false;
                    if (dto.kind == "building" && RectObstacles != null)
                    {
                        for (int rIdx = 0; rIdx < RectObstacles.Length; rIdx++)
                        {
                            var ro = RectObstacles[rIdx];
                            if (ro.Id == dto.id)
                            {
                                var lm = CreateBuildingLandmark(ro.Id, ro.MinX, ro.MaxX, ro.MinY, ro.MaxY, dto.maxRange > 0f ? dto.maxRange : 1.0f);
                                if (!string.IsNullOrEmpty(labelText)) { lm.DisplayName = labelText; lm.ActionLabel = $"查看{labelText}"; }
                                if (!string.IsNullOrEmpty(dto.action)) lm.ActionKey = dto.action;
                                if (!string.IsNullOrEmpty(dto.description)) lm.Description = dto.description;
                                merged.Add(lm);
                                matchedBuilding = true;
                                break;
                            }
                        }
                    }

                    if (!matchedBuilding)
                    {
                        float maxD = dto.maxRange > 0f ? dto.maxRange : 2.5f;
                        var shape = dto.kind == "gate" || dto.id == "north_gate"
                            ? PixeliveLandmarkShape.NorthGate
                            : PixeliveLandmarkShape.RingFromCenter;
                        merged.Add(new PixeliveLandmarkConfig
                        {
                            Id = dto.id,
                            DisplayName = string.IsNullOrEmpty(labelText) ? dto.id : labelText,
                            ActionLabel = string.IsNullOrEmpty(labelText) ? $"查看{dto.id}" : labelText,
                            ActionKey = string.IsNullOrEmpty(dto.action) ? "inspect" : dto.action,
                            Description = string.IsNullOrEmpty(dto.description) ? (labelText ?? dto.id) : dto.description,
                            Shape = shape,
                            Center = new Vector2(dto.x, dto.y),
                            MinDistance = Mathf.Max(0f, dto.minRange),
                            MaxDistance = maxD,
                        });
                    }
                }
            }
            Landmarks = merged.ToArray();
        }
    }
}
