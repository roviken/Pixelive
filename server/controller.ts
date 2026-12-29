import type { ActorKind, Bounds, Obstacle, RoleId, SeatIndex, Vec2 } from "./plaza.js";
import type { PowerupKind } from "./arena_config.js";

export type BattlePhase = "waiting" | "countdown" | "playing" | "results";

export type PublicBattlePlayer = {
  side: number;
  id: string;
  name: string;
  seatIndex: SeatIndex;
  roleId: RoleId;
  actorKind: ActorKind;
  x: number;
  y: number;
  hp: number;
  maxHp: number;
  ammo: number;
  maxAmmo: number;
  alive: boolean;
  ready: boolean;
  rematch: boolean;
  shieldActive: boolean;
  rapidActive: boolean;
  invulnActive: boolean;
  score: number;
  hits: number;
  kos: number;
  deaths: number;
  respawnInMs: number;
};

export type PublicSnowball = {
  id: string;
  ownerId: string;
  x: number;
  y: number;
  vx: number;
  vy: number;
};

export type PublicPowerup = {
  id: string;
  kind: PowerupKind;
  x: number;
  y: number;
};

export type LeaderboardEntry = {
  side: number;
  rank: number;
  id: string;
  name: string;
  seatIndex: SeatIndex;
  score: number;
  kos: number;
  deaths: number;
  hits: number;
};

export type BattleObservation = {
  roomId: string;
  phase: BattlePhase;
  timeRemainingMs: number;
  self: PublicBattlePlayer;
  players: readonly PublicBattlePlayer[];
  snowballs: readonly PublicSnowball[];
  powerups: readonly PublicPowerup[];
  obstacles: readonly Obstacle[];
  map: {
    revision: string;
    bounds: Bounds;
    playerRadius: number;
    spawnPoints: readonly Vec2[];
    powerupAnchors: readonly Vec2[];
  };
  leaderboard: readonly LeaderboardEntry[];
};

export type BattleAction =
  | { type: "move"; dx: -1 | 0 | 1; dy: -1 | 0 | 1 }
  | { type: "throw"; dx: number; dy: number; seq?: number }
  | { type: "ready"; ready: boolean }
  | { type: "rematch" };

/**
 * Unified combat control contract shared by human clients, future rule-based Bots,
 * and future AI Agents. All controllers submit identical BattleAction payloads and
 * go through the exact same authoritative validation, cooldowns, ammo, and physics.
 *
 * Phase 03 only defines and enforces this interface; no Bot AI or LLM agent is wired yet.
 */
export interface ICombatController {
  readonly id: string;
  readonly kind: ActorKind;
  decide(observation: BattleObservation): BattleAction[];
}

export type ThrowPayload = {
  dx: number;
  dy: number;
  seq?: number;
};

export function parseThrowPayload(payload: unknown): ThrowPayload | null {
  if (!payload || typeof payload !== "object" || Array.isArray(payload)) {
    return null;
  }
  const record = payload as Record<string, unknown>;
  const dx = record.dx;
  const dy = record.dy;
  if (typeof dx !== "number" || typeof dy !== "number" || !Number.isFinite(dx) || !Number.isFinite(dy)) {
    return null;
  }
  const len = Math.hypot(dx, dy);
  if (len < 1e-4) {
    return null;
  }
  const out: ThrowPayload = { dx: dx / len, dy: dy / len };
  if (record.seq !== undefined) {
    if (typeof record.seq !== "number" || !Number.isFinite(record.seq)) {
      return null;
    }
    out.seq = Math.trunc(record.seq);
  }
  return out;
}

export function isValidBattleReadyPayload(payload: unknown): payload is { ready: boolean } {
  return (
    !!payload &&
    typeof payload === "object" &&
    !Array.isArray(payload) &&
    typeof (payload as Record<string, unknown>).ready === "boolean"
  );
}
