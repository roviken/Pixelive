using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Pixelive
{
    public static class PixeliveRoles
    {
        public const string Boy = "boy";
        public const string Girl = "girl";

        public static string Normalize(string roleId)
        {
            return roleId == Girl ? Girl : Boy;
        }

        public static string DisplayName(string roleId)
        {
            return Normalize(roleId) == Girl ? "薄荷斗篷" : "红帽背包";
        }
    }

    public static class PixeliveActorKinds
    {
        public const string Human = "human";
        public const string Bot = "bot";
        public const string Agent = "agent";

        public static string Normalize(string actorKind)
        {
            if (string.Equals(actorKind, Bot, StringComparison.OrdinalIgnoreCase)) return Bot;
            if (string.Equals(actorKind, Agent, StringComparison.OrdinalIgnoreCase)) return Agent;
            return Human;
        }

        public static string BadgePrefix(string actorKind)
        {
            return Normalize(actorKind) switch
            {
                Bot => "[BOT] ",
                Agent => "[AI] ",
                _ => string.Empty,
            };
        }
    }

    public static class PixelivePhases
    {
        public const string Plaza = "plaza";
        public const string ReadyComplete = "ready_complete";
    }

    public static class PixeliveNoticeCodes
    {
        public const string NotInReadyZone = "NOT_IN_READY_ZONE";
        public const string ReadySeatsFull = "READY_SEATS_FULL";
        public const string CombatDisabled = "COMBAT_DISABLED";
        public const string UnknownAction = "UNKNOWN_ACTION";
        public const string InvalidPayload = "INVALID_PAYLOAD";
        public const string Cooldown = "COOLDOWN";
        public const string OutOfRange = "OUT_OF_RANGE";
        public const string UnknownLandmark = "UNKNOWN_LANDMARK";
        public const string NorthGatePriority = "NORTH_GATE_PRIORITY";
    }

    [Serializable]
    public sealed class PlayerState
    {
        public string id;
        public string name;
        public int seatIndex;
        public string roleId;
        public string actorKind;
        public float x;
        public float y;
        public bool inReadyZone;
        public bool ready;
        public int readySeatIndex = -1;
    }

    [Serializable]
    public sealed class BoundsDto
    {
        public float minX;
        public float maxX;
        public float minY;
        public float maxY;
    }

    [Serializable]
    public sealed class ObstacleDto
    {
        public string id;
        public string kind; // "circle" or "aabb"
        public float x;
        public float y;
        public float radius;
        public float minX;
        public float maxX;
        public float minY;
        public float maxY;
    }

    [Serializable]
    public sealed class LandmarkDto
    {
        public string id;
        public string kind; // "tree" | "building" | "gate"
        public float x;
        public float y;
        public float minRange;
        public float maxRange;
        public string action;
        public string label;
        public string name;
        public string description;
    }

    [Serializable]
    public sealed class WorldFeaturesSnapshot
    {
        public bool snowballCombat;
        public bool aiAgents;
    }

    [Serializable]
    public sealed class MapSnapshot
    {
        public int size;
        public BoundsDto bounds;
        public BoundsDto outerBounds;
        public float playerRadius;
        public ObstacleDto[] obstacles;
        public LandmarkDto[] landmarks;
    }

    [Serializable]
    public sealed class ReadyZoneSnapshot
    {
        public string shape;
        public float absDiffMax;
        public float minSum;
        public float maxSum;
        public float minX;
        public float maxX;
        public float minY;
        public float maxY;
    }

    [Serializable]
    public sealed class WorldSnapshot
    {
        public string roomId;
        public int stateVersion;
        public string phase;
        public int maxClients;
        public int townCount = -1;
        public string[] readySeats;
        public int readyCount = -1;
        public int readyRequired;
        public WorldFeaturesSnapshot features;
        public MapSnapshot map;
        public ReadyZoneSnapshot readyZone;
        public PlayerState[] players;

        public int ResolvedMaxClients => maxClients > 0 ? maxClients : PixeliveProtocol.MaxPlayers;

        public bool HasValidPlayers => players != null;

        public bool HasValidReadyProtocol =>
            players != null &&
            !string.IsNullOrEmpty(phase) &&
            readyRequired > 0 &&
            readyCount >= 0;

        public bool IsSnowballCombatEnabled => features != null && features.snowballCombat;
        public bool IsAiAgentsEnabled => features != null && features.aiAgents;

        public int ResolvedTownCount =>
            townCount >= 0
                ? townCount
                : (players != null ? players.Length : -1);

        /// <summary>
        /// Resolves a player's ready seat index (0 or 1), or -1 if not seated.
        /// Uses top-level readySeats first to avoid JsonUtility null-to-0 ambiguity on int fields.
        /// </summary>
        public int ResolveReadySeatIndex(PlayerState player)
        {
            if (player == null || string.IsNullOrEmpty(player.id)) return -1;
            if (readySeats != null && readySeats.Length > 0)
            {
                for (int i = 0; i < readySeats.Length; i++)
                {
                    if (!string.IsNullOrEmpty(readySeats[i]) && readySeats[i] == player.id)
                        return i;
                }
                return -1;
            }
            if (!player.ready) return -1;
            return player.readySeatIndex >= 0 && player.readySeatIndex < PixeliveProtocol.ReadyRequiredDefault
                ? player.readySeatIndex
                : 0;
        }
    }

    [Serializable]
    public sealed class ReadyNoticeMessage
    {
        public string code;
        public string message;
    }

    [Serializable]
    public sealed class LandmarkInteractMessage
    {
        public string playerId;
        public string name;
        public int seatIndex;
        public string landmarkId;
        public string action;
        public long at;
        public string message;
    }

    [Serializable]
    public sealed class ActionAckMessage
    {
        public bool accepted;
        public string code;
        public string type;
        public string landmarkId;
        public string action;
        public int seq;
        public string message;
    }

    public static class PixeliveProtocol
    {
        public const string RoomName = "world";
        public const string DefaultEndpoint = "ws://127.0.0.1:2567";
        public const string MsgMove = "move";
        public const string MsgSetReady = "setReady";
        public const string MsgWorld = "world";
        public const string MsgReadyNotice = "readyNotice";
        public const string MsgInteract = "interact";
        public const string MsgLandmarkInteract = "landmarkInteract";
        public const string MsgAction = "action";
        public const string MsgActionAck = "actionAck";

        public const string ActionSnowballThrow = "snowball_throw";

        public const int MaxPlayers = 8;
        public const int ReadyRequiredDefault = 2;
        public const int MaxNicknameLength = 12;

        public static Dictionary<string, object> BuildJoinOptions(
            string name,
            string roleId,
            string actorKind = PixeliveActorKinds.Human)
        {
            return new Dictionary<string, object>
            {
                { "name", name ?? string.Empty },
                { "roleId", PixeliveRoles.Normalize(roleId) },
                { "actorKind", PixeliveActorKinds.Normalize(actorKind) }
            };
        }

        public static Dictionary<string, object> BuildSetReadyPayload(bool ready)
        {
            return new Dictionary<string, object>
            {
                { "ready", ready }
            };
        }

        public static Dictionary<string, object> BuildInteractPayload(string landmarkId, string action = null)
        {
            var payload = new Dictionary<string, object>
            {
                { "landmarkId", landmarkId ?? string.Empty }
            };
            if (!string.IsNullOrEmpty(action))
            {
                payload["action"] = action;
            }
            return payload;
        }

        public static Dictionary<string, object> BuildSnowballThrowPayload(float dx, float dy)
        {
            return new Dictionary<string, object>
            {
                { "type", ActionSnowballThrow },
                { "dx", dx },
                { "dy", dy }
            };
        }

        public static string FormatMove(int dx, int dy)
        {
            int sx = Math.Sign(dx);
            int sy = Math.Sign(dy);
            return sx + "," + sy;
        }

        public static ReadyNoticeMessage ParseReadyNotice(object raw)
        {
            if (raw == null) return null;
            if (raw is string json)
            {
                try { return JsonUtility.FromJson<ReadyNoticeMessage>(json); }
                catch { return null; }
            }
            if (raw is IDictionary dict)
            {
                return new ReadyNoticeMessage
                {
                    code = ReadString(dict, "code"),
                    message = ReadString(dict, "message"),
                };
            }
            return null;
        }

        public static LandmarkInteractMessage ParseLandmarkInteract(object raw)
        {
            if (raw == null) return null;
            if (raw is string json)
            {
                try { return JsonUtility.FromJson<LandmarkInteractMessage>(json); }
                catch { return null; }
            }
            if (raw is IDictionary dict)
            {
                return new LandmarkInteractMessage
                {
                    playerId = ReadString(dict, "playerId"),
                    name = ReadString(dict, "name"),
                    seatIndex = ReadInt(dict, "seatIndex", -1),
                    landmarkId = ReadString(dict, "landmarkId"),
                    action = ReadString(dict, "action"),
                    at = ReadLong(dict, "at", 0L),
                    message = ReadString(dict, "message"),
                };
            }
            return null;
        }

        public static ActionAckMessage ParseActionAck(object raw)
        {
            if (raw == null) return null;
            if (raw is string json)
            {
                try { return JsonUtility.FromJson<ActionAckMessage>(json); }
                catch { return null; }
            }
            if (raw is IDictionary dict)
            {
                return new ActionAckMessage
                {
                    accepted = ReadBool(dict, "accepted", false),
                    code = ReadString(dict, "code"),
                    type = ReadString(dict, "type"),
                    landmarkId = ReadString(dict, "landmarkId"),
                    action = ReadString(dict, "action"),
                    seq = ReadInt(dict, "seq", 0),
                    message = ReadString(dict, "message"),
                };
            }
            return null;
        }

        private static string ReadString(IDictionary dict, string key)
        {
            if (dict == null || !dict.Contains(key)) return string.Empty;
            var val = dict[key];
            return val != null ? Convert.ToString(val, CultureInfo.InvariantCulture) : string.Empty;
        }

        private static bool ReadBool(IDictionary dict, string key, bool fallback)
        {
            if (dict == null || !dict.Contains(key) || dict[key] == null) return fallback;
            try { return Convert.ToBoolean(dict[key], CultureInfo.InvariantCulture); }
            catch { return fallback; }
        }

        private static int ReadInt(IDictionary dict, string key, int fallback)
        {
            if (dict == null || !dict.Contains(key) || dict[key] == null) return fallback;
            try { return Convert.ToInt32(dict[key], CultureInfo.InvariantCulture); }
            catch { return fallback; }
        }

        private static long ReadLong(IDictionary dict, string key, long fallback)
        {
            if (dict == null || !dict.Contains(key) || dict[key] == null) return fallback;
            try { return Convert.ToInt64(dict[key], CultureInfo.InvariantCulture); }
            catch { return fallback; }
        }
    }

    public readonly struct NicknameValidationResult
    {
        public readonly bool IsValid;
        public readonly string Trimmed;
        public readonly string ErrorMessage;
        public readonly string WarningMessage;

        public NicknameValidationResult(bool isValid, string trimmed, string errorMessage, string warningMessage)
        {
            IsValid = isValid;
            Trimmed = trimmed;
            ErrorMessage = errorMessage;
            WarningMessage = warningMessage;
        }
    }

    public static class PixeliveNicknameValidator
    {
        /// <summary>
        /// Validates nickname strictly outside IME composition, aligned with server fc10f40:
        /// - Trim leading/trailing whitespace; empty -> "请输入昵称"; >12 Unicode code points -> "昵称最多 12 个字符".
        /// - Allows Unicode Han characters (BMP + CJK Extensions A-I), ASCII letters, digits, '_', and '-'.
        /// - Warns only when disallowed characters (e.g. punctuation/spaces/symbols) will be stripped by server.
        /// </summary>
        public static NicknameValidationResult Validate(string raw)
        {
            string trimmed = (raw ?? string.Empty).Trim();
            if (trimmed.Length == 0)
            {
                return new NicknameValidationResult(false, trimmed, "请输入昵称", string.Empty);
            }

            int codePointCount = CountCodePoints(trimmed);
            if (codePointCount > PixeliveProtocol.MaxNicknameLength)
            {
                return new NicknameValidationResult(false, trimmed, "昵称最多 12 个字符", string.Empty);
            }

            string filtered = FilterAllowedServerChars(trimmed, PixeliveProtocol.MaxNicknameLength, out bool hadDisallowed);
            if (hadDisallowed)
            {
                string preview = filtered.Length == 0 ? "Guest-xxxx" : filtered;
                return new NicknameValidationResult(
                    true,
                    trimmed,
                    string.Empty,
                    $"服务端仅保留中文、英文、数字、_、-（将显示为 {preview}）");
            }

            return new NicknameValidationResult(true, trimmed, string.Empty, string.Empty);
        }

        public static int CountCodePoints(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            int count = 0;
            for (int i = 0; i < text.Length; i++)
            {
                if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                {
                    i++;
                }
                count++;
            }
            return count;
        }

        public static string FilterAllowedServerChars(string text, int maxCodePoints, out bool hadDisallowed)
        {
            hadDisallowed = false;
            if (string.IsNullOrEmpty(text) || maxCodePoints <= 0) return string.Empty;

            var sb = new System.Text.StringBuilder(text.Length);
            int kept = 0;
            for (int i = 0; i < text.Length; i++)
            {
                int cp;
                int step = 1;
                if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                {
                    cp = char.ConvertToUtf32(text[i], text[i + 1]);
                    step = 2;
                }
                else
                {
                    cp = text[i];
                }

                if (IsAllowedServerCodePoint(cp))
                {
                    if (kept < maxCodePoints)
                    {
                        if (step == 2)
                        {
                            sb.Append(text[i]);
                            sb.Append(text[i + 1]);
                        }
                        else
                        {
                            sb.Append(text[i]);
                        }
                        kept++;
                    }
                }
                else
                {
                    hadDisallowed = true;
                }

                if (step == 2) i++;
            }
            return sb.ToString();
        }

        public const char MissingGlyphFallbackChar = '?';

        public static bool IsAllowedServerCodePoint(int cp)
        {
            // ASCII: [a-zA-Z0-9_-]
            if ((cp >= 'a' && cp <= 'z') || (cp >= 'A' && cp <= 'Z') || (cp >= '0' && cp <= '9') || cp == '_' || cp == '-')
                return true;

            // Exact Unicode Script=Han ranges matching Node.js /[^\p{Script=Han}a-zA-Z0-9_-]/gu in server/plaza.ts
            if ((cp >= 0x2E80 && cp <= 0x2E99) ||
                (cp >= 0x2E9B && cp <= 0x2EF3) ||
                (cp >= 0x2F00 && cp <= 0x2FD5) ||
                cp == 0x3005 || cp == 0x3007 ||
                (cp >= 0x3021 && cp <= 0x3029) ||
                (cp >= 0x3038 && cp <= 0x303B) ||
                (cp >= 0x3400 && cp <= 0x4DBF) ||
                (cp >= 0x4E00 && cp <= 0x9FFF) ||
                (cp >= 0xF900 && cp <= 0xFA6D) ||
                (cp >= 0xFA70 && cp <= 0xFAD9) ||
                (cp >= 0x16FE2 && cp <= 0x16FE3) ||
                (cp >= 0x16FF0 && cp <= 0x16FF1) ||
                (cp >= 0x20000 && cp <= 0x2A6DF) ||
                (cp >= 0x2A700 && cp <= 0x2B739) ||
                (cp >= 0x2B740 && cp <= 0x2B81D) ||
                (cp >= 0x2B820 && cp <= 0x2CEA1) ||
                (cp >= 0x2CEB0 && cp <= 0x2EBE0) ||
                (cp >= 0x2EBF0 && cp <= 0x2EE5D) ||
                (cp >= 0x2F800 && cp <= 0x2FA1D) ||
                (cp >= 0x30000 && cp <= 0x3134A) ||
                (cp >= 0x31350 && cp <= 0x323AF))
                return true;

            return false;
        }

        /// <summary>
        /// Produces a readable display string for the active font without modifying stored/transmitted raw nicknames.
        /// Consumes surrogate pairs atomically as single Unicode code points so Ext-B..I characters never split or render blank/tofu.
        /// Zero-allocation fast path when every code point is renderable.
        /// </summary>
        public static string SanitizeForFontDisplay(string text, Func<int, bool> hasGlyph, out bool hadFallback)
        {
            hadFallback = false;
            if (string.IsNullOrEmpty(text) || hasGlyph == null) return text ?? string.Empty;

            // Zero-allocation fast path: scan first and return original string if every code point has a glyph.
            bool needsReplacement = false;
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                int cp;
                if (char.IsHighSurrogate(ch))
                {
                    if (i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                    {
                        cp = char.ConvertToUtf32(ch, text[i + 1]);
                        i++;
                    }
                    else
                    {
                        needsReplacement = true;
                        break;
                    }
                }
                else if (char.IsLowSurrogate(ch))
                {
                    needsReplacement = true;
                    break;
                }
                else
                {
                    cp = ch;
                }

                if (!hasGlyph(cp))
                {
                    needsReplacement = true;
                    break;
                }
            }

            if (!needsReplacement) return text;

            hadFallback = true;
            var sb = new System.Text.StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (char.IsHighSurrogate(ch))
                {
                    if (i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                    {
                        int cp = char.ConvertToUtf32(ch, text[i + 1]);
                        if (hasGlyph(cp))
                        {
                            sb.Append(ch);
                            sb.Append(text[i + 1]);
                        }
                        else
                        {
                            sb.Append(MissingGlyphFallbackChar);
                        }
                        i++;
                    }
                    else
                    {
                        sb.Append(MissingGlyphFallbackChar);
                    }
                }
                else if (char.IsLowSurrogate(ch))
                {
                    sb.Append(MissingGlyphFallbackChar);
                }
                else
                {
                    sb.Append(hasGlyph(ch) ? ch : MissingGlyphFallbackChar);
                }
            }
            return sb.ToString();
        }

        public static string TruncateByGraphemes(string text, int maxGraphemes, out bool wasTruncated)
        {
            wasTruncated = false;
            if (string.IsNullOrEmpty(text) || maxGraphemes <= 0) return string.Empty;
            var si = new StringInfo(text);
            if (si.LengthInTextElements <= maxGraphemes) return text;
            wasTruncated = true;
            if (maxGraphemes == 1) return "…";
            return si.SubstringByTextElements(0, maxGraphemes - 1) + "…";
        }
    }

    public readonly struct ReadyHudViewModel
    {
        public readonly string RoomBarText;
        public readonly string StatusLineText;
        public readonly string ReadyButtonText;
        public readonly bool ReadyButtonEnabled;
        public readonly bool TargetReadyOnClick;
        public readonly bool ShowReadyComplete;
        public readonly bool IsSyncing;
        public readonly bool SelfIsSeated;
        public readonly int SelfReadySeatIndex;
        public readonly int TownCount;
        public readonly int ReadyCount;

        public ReadyHudViewModel(
            string roomBarText,
            string statusLineText,
            string readyButtonText,
            bool readyButtonEnabled,
            bool targetReadyOnClick,
            bool showReadyComplete,
            bool isSyncing,
            bool selfIsSeated,
            int selfReadySeatIndex,
            int townCount,
            int readyCount)
        {
            RoomBarText = roomBarText;
            StatusLineText = statusLineText;
            ReadyButtonText = readyButtonText;
            ReadyButtonEnabled = readyButtonEnabled;
            TargetReadyOnClick = targetReadyOnClick;
            ShowReadyComplete = showReadyComplete;
            IsSyncing = isSyncing;
            SelfIsSeated = selfIsSeated;
            SelfReadySeatIndex = selfReadySeatIndex;
            TownCount = townCount;
            ReadyCount = readyCount;
        }
    }

    /// <summary>
    /// Pure snapshot-to-UI mapper for 8-player town + independent 2-seat north gate readiness.
    /// Strict rules:
    /// - Top-left shows "小镇 {n}/8" (or "小镇 —/8" when unsynced; never estimates).
    /// - Bottom-center shows strict 3-state seat copy independently of self ready/spectator status:
    ///   unsynced -> "北门席位 —/2 · 状态同步中",
    ///   0/2 -> "北门席位 0/2 · 等待入席",
    ///   1/2 -> "北门席位 1/2 · 等待另一人",
    ///   2/2 (readyCount >= readyRequired) -> "北门席位 2/2 已到齐".
    /// - Whenever self.ready == true (EVEN AT readyCount == 2 / phase == "ready_complete"),
    ///   player MUST remain allowed to actively click "取消准备" -> setReady { ready: false }.
    /// </summary>
    public static class PixeliveReadyStateEvaluator
    {
        public static string FormatSeatCountStatus(int readyCount, int required)
        {
            int safeRequired = required > 0 ? required : PixeliveProtocol.ReadyRequiredDefault;
            if (readyCount < 0)
            {
                return $"北门席位 —/{safeRequired}";
            }
            if (readyCount >= safeRequired)
            {
                return $"北门席位 {readyCount}/{safeRequired} 已到齐";
            }
            return readyCount == 0
                ? $"北门席位 0/{safeRequired} · 等待入席"
                : $"北门席位 {readyCount}/{safeRequired} · 等待另一人";
        }

        public static ReadyHudViewModel Evaluate(WorldSnapshot snapshot, string selfSessionId, string roomIdFallback, bool busy)
        {
            if (snapshot == null || !snapshot.HasValidPlayers)
            {
                string unsyncedRoom = string.IsNullOrEmpty(roomIdFallback)
                    ? $"小镇 —/{PixeliveProtocol.MaxPlayers}"
                    : $"小镇 —/{PixeliveProtocol.MaxPlayers} · {roomIdFallback}";
                return new ReadyHudViewModel(
                    roomBarText: unsyncedRoom,
                    statusLineText: $"{FormatSeatCountStatus(-1, PixeliveProtocol.ReadyRequiredDefault)} · 状态同步中",
                    readyButtonText: "状态同步中",
                    readyButtonEnabled: false,
                    targetReadyOnClick: false,
                    showReadyComplete: false,
                    isSyncing: true,
                    selfIsSeated: false,
                    selfReadySeatIndex: -1,
                    townCount: -1,
                    readyCount: -1);
            }

            string roomId = string.IsNullOrEmpty(snapshot.roomId) ? roomIdFallback : snapshot.roomId;
            int maxTown = snapshot.ResolvedMaxClients;
            int townCount = snapshot.ResolvedTownCount;
            string townCountText = townCount >= 0 ? townCount.ToString(CultureInfo.InvariantCulture) : "—";
            string roomBar = string.IsNullOrEmpty(roomId)
                ? $"小镇 {townCountText}/{maxTown}"
                : $"小镇 {townCountText}/{maxTown} · {roomId}";

            PlayerState self = null;
            for (int i = 0; i < snapshot.players.Length; i++)
            {
                var p = snapshot.players[i];
                if (p == null) continue;
                if (p.id == selfSessionId)
                {
                    self = p;
                    break;
                }
            }

            if (!snapshot.HasValidReadyProtocol || self == null)
            {
                return new ReadyHudViewModel(
                    roomBarText: roomBar,
                    statusLineText: $"{FormatSeatCountStatus(-1, PixeliveProtocol.ReadyRequiredDefault)} · 状态同步中",
                    readyButtonText: "状态同步中",
                    readyButtonEnabled: false,
                    targetReadyOnClick: false,
                    showReadyComplete: false,
                    isSyncing: true,
                    selfIsSeated: false,
                    selfReadySeatIndex: -1,
                    townCount: townCount,
                    readyCount: -1);
            }

            int required = snapshot.readyRequired;
            int readyCount = snapshot.readyCount;
            int selfReadySeat = snapshot.ResolveReadySeatIndex(self);
            bool selfIsReady = self.ready;
            bool seatsFull = readyCount >= required || snapshot.phase == PixelivePhases.ReadyComplete;
            string seatSummary = FormatSeatCountStatus(readyCount, required);

            string selfBadge = selfIsReady
                ? (selfReadySeat >= 0 ? $"你：已准备（席 {selfReadySeat + 1}）" : "你：已准备")
                : (self.inReadyZone ? "你：未准备（准备区内）" : "你：未准备（旁观）");

            string statusLine = (seatsFull && !selfIsReady)
                ? $"{seatSummary} · 满席旁观（你未准备）"
                : $"{seatSummary} · {selfBadge}";

            // CRITICAL RULE (never regress):
            // Whenever self.ready == true (INCLUDING readyCount == 2 / phase == "ready_complete"),
            // player MUST be able to actively click "取消准备" to send setReady { ready: false }.
            if (selfIsReady)
            {
                return new ReadyHudViewModel(
                    roomBarText: roomBar,
                    statusLineText: statusLine,
                    readyButtonText: "取消准备",
                    readyButtonEnabled: !busy,
                    targetReadyOnClick: false,
                    showReadyComplete: seatsFull,
                    isSyncing: false,
                    selfIsSeated: true,
                    selfReadySeatIndex: selfReadySeat,
                    townCount: townCount,
                    readyCount: readyCount);
            }

            // Spectator when both north-gate seats are occupied.
            if (seatsFull)
            {
                return new ReadyHudViewModel(
                    roomBarText: roomBar,
                    statusLineText: statusLine,
                    readyButtonText: "北门席位已满（旁观中）",
                    readyButtonEnabled: false,
                    targetReadyOnClick: false,
                    showReadyComplete: true,
                    isSyncing: false,
                    selfIsSeated: false,
                    selfReadySeatIndex: -1,
                    townCount: townCount,
                    readyCount: readyCount);
            }

            if (self.inReadyZone)
            {
                return new ReadyHudViewModel(
                    roomBarText: roomBar,
                    statusLineText: statusLine,
                    readyButtonText: "准备",
                    readyButtonEnabled: !busy,
                    targetReadyOnClick: true,
                    showReadyComplete: false,
                    isSyncing: false,
                    selfIsSeated: false,
                    selfReadySeatIndex: -1,
                    townCount: townCount,
                    readyCount: readyCount);
            }

            return new ReadyHudViewModel(
                roomBarText: roomBar,
                statusLineText: statusLine,
                readyButtonText: "进入北门准备区后可准备",
                readyButtonEnabled: false,
                targetReadyOnClick: false,
                showReadyComplete: false,
                isSyncing: false,
                selfIsSeated: false,
                selfReadySeatIndex: -1,
                townCount: townCount,
                readyCount: readyCount);
        }
    }
}
