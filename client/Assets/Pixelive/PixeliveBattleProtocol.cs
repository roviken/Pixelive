using System;
using System.Collections.Generic;
using UnityEngine;

namespace Pixelive
{
    public static class PixeliveBattlePhases
    {
        public const string Waiting = "waiting";
        public const string Countdown = "countdown";
        public const string Playing = "playing";
        public const string Results = "results";

        public static string DisplayLabel(string phase)
        {
            return phase switch
            {
                Waiting => "等待中",
                Countdown => "倒计时",
                Playing => "战斗中",
                Results => "结算",
                _ => "连接中",
            };
        }
    }

    [Serializable]
    public sealed class BattleConfigDto
    {
        public float arenaSize;
        public string mapRevision;
        public int maxHp;
        public int maxAmmo;
        public int ammoRegenMs;
        public int respawnMs;
        public int matchDurationMs;
        public int countdownMs;
        public int throwCooldownMs;
    }

    [Serializable]
    public sealed class BattlePlayerDto
    {
        public int side;
        public string id;
        public string name;
        public int seatIndex;
        public string roleId;
        public string actorKind;
        public float x;
        public float y;
        public int hp;
        public int maxHp;
        public int ammo;
        public int maxAmmo;
        public bool alive;
        public bool ready;
        public bool rematch;
        public bool shieldActive;
        public bool rapidActive;
        public bool invulnActive;
        public int score;
        public int hits;
        public int kos;
        public int deaths;
        public int respawnInMs;
    }

    [Serializable]
    public sealed class BattleSnowballDto
    {
        public string id;
        public string ownerId;
        public float x;
        public float y;
        public float vx;
        public float vy;
    }

    [Serializable]
    public sealed class BattlePowerupDto
    {
        public string id;
        public string kind;
        public float x;
        public float y;
    }

    [Serializable]
    public sealed class BattleLeaderboardEntryDto
    {
        public int side;
        public int rank;
        public string id;
        public string name;
        public int seatIndex;
        public int score;
        public int kos;
        public int deaths;
        public int hits;
    }

    [Serializable]
    public sealed class BattleSnapshotDto
    {
        public int blue, red;
        public string roomId;
        public int stateVersion;
        public string phase;
        public int minPlayers;
        public int maxPlayers;
        public int playerCount;
        public long phaseEndsAt;
        public int timeRemainingMs;
        public BattleConfigDto config;
        public BattlePlayerDto[] players;
        public BattleSnowballDto[] snowballs;
        public BattlePowerupDto[] powerups;
        public BattleLeaderboardEntryDto[] leaderboard;
    }

    [Serializable]
    public sealed class BattleEventDto
    {
        public string type;
        public string id;
        public string ownerId;
        public string attackerId;
        public string targetId;
        public string playerId;
        public string kind;
        public string reason;
        public string winnerId;
        public float x;
        public float y;
        public int damage;
    }

    public static class PixeliveBattleProtocol
    {
        public static Vector2 IsoProject(float x, float y)
        {
            return new Vector2((x - y) * 0.5f, (x + y) * 0.25f);
        }

        public static Vector2 IsoUnproject(Vector2 worldPos)
        {
            // Inverse of (x-y)/2 = wx, (x+y)/4 = wy => x = wx + 2*wy, y = 2*wy - wx
            return new Vector2(worldPos.x + 2f * worldPos.y, 2f * worldPos.y - worldPos.x);
        }

        public static string PowerupDisplayName(string kind)
        {
            return kind switch
            {
                "ammo_pack" => "雪球补给",
                "ice_shield" => "冰晶护盾",
                "rapid_snow" => "疾速连发",
                "medkit" => "热可可(+1血)",
                _ => "补给",
            };
        }

        public static Color PowerupTint(string kind)
        {
            return kind switch
            {
                "ammo_pack" => new Color(0.55f, 0.85f, 1f, 1f),
                "ice_shield" => new Color(0.45f, 0.95f, 1f, 1f),
                "rapid_snow" => new Color(1f, 0.78f, 0.35f, 1f),
                "medkit" => new Color(0.55f, 1f, 0.65f, 1f),
                _ => Color.white,
            };
        }
    }
}
