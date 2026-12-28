import { createHash } from "node:crypto";
import { readFileSync } from "node:fs";
import map from "./snowbell_arena.json" with { type: "json" };
import type { Bounds, Obstacle, Vec2 } from "./plaza.js";

export type PowerupKind = "ammo_pack" | "ice_shield" | "rapid_snow" | "medkit";

export type BattleConfig = {
  readonly minPlayers: number;
  readonly maxPlayers: number;
  readonly tickMs: number;
  readonly moveLeaseMs: number;
  readonly waitAutoStartMs: number;
  readonly countdownMs: number;
  readonly matchDurationMs: number;
  readonly resultsDurationMs: number;
  readonly maxHp: number;
  readonly snowballDamage: number;
  readonly respawnMs: number;
  readonly invulnAfterRespawnMs: number;
  readonly maxAmmo: number;
  readonly ammoRegenMs: number;
  readonly throwCooldownMs: number;
  readonly rapidThrowCooldownMultiplier: number;
  readonly snowballSpeedPerMs: number;
  readonly snowballRadius: number;
  readonly snowballMaxRange: number;
  readonly snowballTtlMs: number;
  readonly moveSpeedPerMs: number;
  readonly speedBoostMultiplier: number;
  readonly powerupSpawnIntervalMs: number;
  readonly maxActivePowerups: number;
  readonly powerupPickupRadius: number;
  readonly shieldDurationMs: number;
  readonly rapidBuffDurationMs: number;
  readonly medkitHealAmount: number;
  readonly powerupWeights: Readonly<Record<PowerupKind, number>>;
  readonly scoring: {
    readonly hitPoints: number;
    readonly koPoints: number;
    readonly powerupPoints: number;
  };
  readonly mapRevision: string;
  readonly arenaSize: number;
  readonly bounds: Bounds;
  readonly playerRadius: number;
  readonly spawnPoints: readonly Vec2[];
  readonly powerupAnchors: readonly Vec2[];
  readonly obstacles: readonly Obstacle[];
  readonly maxBattleBytes: number;
};

const mapSource = readFileSync(new URL("./snowbell_arena.json", import.meta.url), "utf8");
// TypeScript reformats imported JSON when emitting it. Keep whitespace inside strings.
const mapTokens = mapSource.replace(/"(?:\\.|[^"\\])*"|\s+/g, (token) => token.startsWith('"') ? token : "");
const mapRevision = createHash("sha256").update(mapTokens).digest("hex");

export const ARENA_CONFIG: BattleConfig = {
  minPlayers: 2,
  maxPlayers: 8,
  tickMs: 50,
  moveLeaseMs: 350,
  waitAutoStartMs: 15000,
  countdownMs: 5000,
  matchDurationMs: 90000,
  resultsDurationMs: 8000,
  maxHp: 3,
  snowballDamage: 1,
  respawnMs: 3000,
  invulnAfterRespawnMs: 1500,
  maxAmmo: 5,
  ammoRegenMs: 1800,
  throwCooldownMs: 450,
  rapidThrowCooldownMultiplier: 0.5,
  snowballSpeedPerMs: 0.016,
  snowballRadius: 0.35,
  snowballMaxRange: 14,
  snowballTtlMs: 950,
  moveSpeedPerMs: 0.0055,
  speedBoostMultiplier: 1.35,
  powerupSpawnIntervalMs: 10000,
  maxActivePowerups: 3,
  powerupPickupRadius: 0.9,
  shieldDurationMs: 8000,
  rapidBuffDurationMs: 6000,
  medkitHealAmount: 1,
  powerupWeights: {
    ammo_pack: 30,
    ice_shield: 25,
    rapid_snow: 25,
    medkit: 20,
  },
  scoring: {
    hitPoints: 10,
    koPoints: 50,
    powerupPoints: 5,
  },
  mapRevision,
  arenaSize: map.arenaSize,
  bounds: map.bounds,
  playerRadius: map.playerRadius,
  spawnPoints: map.spawnPoints,
  powerupAnchors: map.powerupAnchors,
  obstacles: map.obstacles.map((obstacle): Obstacle => {
    if (obstacle.kind === "circle" &&
        typeof obstacle.x === "number" && typeof obstacle.y === "number" && typeof obstacle.radius === "number") {
      return { id: obstacle.id, kind: "circle", x: obstacle.x, y: obstacle.y, radius: obstacle.radius };
    }
    if (obstacle.kind === "aabb" &&
        typeof obstacle.minX === "number" && typeof obstacle.maxX === "number" &&
        typeof obstacle.minY === "number" && typeof obstacle.maxY === "number") {
      return {
        id: obstacle.id, kind: "aabb",
        minX: obstacle.minX, maxX: obstacle.maxX, minY: obstacle.minY, maxY: obstacle.maxY,
      };
    }
    throw new Error(`Unsupported Snowbell obstacle: ${obstacle.id}`);
  }),
  maxBattleBytes: 8192,
};
