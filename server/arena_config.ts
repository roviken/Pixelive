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
  readonly arenaSize: number;
  readonly bounds: Bounds;
  readonly playerRadius: number;
  readonly spawnPoints: readonly Vec2[];
  readonly powerupAnchors: readonly Vec2[];
  readonly obstacles: readonly Obstacle[];
  readonly maxBattleBytes: number;
};

const BOUND_HALF = 13.5;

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
  arenaSize: 28,
  bounds: {
    minX: -BOUND_HALF,
    maxX: BOUND_HALF,
    minY: -BOUND_HALF,
    maxY: BOUND_HALF,
  },
  playerRadius: 0.35,
  spawnPoints: [
    { x: -10.5, y: -10.5 },
    { x: 10.5, y: 10.5 },
    { x: -10.5, y: 10.5 },
    { x: 10.5, y: -10.5 },
    { x: 0, y: -11.5 },
    { x: 0, y: 11.5 },
    { x: -11.5, y: 0 },
    { x: 11.5, y: 0 },
  ],
  powerupAnchors: [
    { x: 0, y: 0 },
    { x: -5.5, y: 0 },
    { x: 5.5, y: 0 },
    { x: 0, y: -5.5 },
    { x: 0, y: 5.5 },
  ],
  obstacles: [
    { id: "cover_nw", kind: "circle", x: -5.5, y: 5.5, radius: 1.15 },
    { id: "cover_ne", kind: "circle", x: 5.5, y: 5.5, radius: 1.15 },
    { id: "cover_sw", kind: "circle", x: -5.5, y: -5.5, radius: 1.15 },
    { id: "cover_se", kind: "circle", x: 5.5, y: -5.5, radius: 1.15 },
    { id: "crate_n", kind: "aabb", minX: -1.1, maxX: 1.1, minY: 7.4, maxY: 8.6 },
    { id: "crate_s", kind: "aabb", minX: -1.1, maxX: 1.1, minY: -8.6, maxY: -7.4 },
  ],
  maxBattleBytes: 8192,
};
