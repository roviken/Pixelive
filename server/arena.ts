import { release, returned } from "./snowQueue.js";
import { Room, type Client } from "@colyseus/core";
import { ARENA_CONFIG, type BattleConfig, type PowerupKind } from "./arena_config.js";
import {
  isValidBattleReadyPayload,
  parseThrowPayload,
  type BattleObservation,
  type BattlePhase,
  type LeaderboardEntry,
  type PublicBattlePlayer,
  type PublicPowerup,
  type PublicSnowball,
  type ThrowPayload,
} from "./controller.js";
import {
  allocateSeat,
  createSeatTable,
  createTickScheduler,
  normalizeActorKind,
  normalizeName,
  normalizeRoleId,
  parseMoveInput,
  releaseSeat,
  roundCoord,
  type ActorKind,
  type Obstacle,
  type RoleId,
  type SeatIndex,
  type TickSchedulerHandle,
  type Vec2,
} from "./plaza.js";

type BattleJoinOptions = {
  name?: unknown;
  roleId?: unknown;
  actorKind?: unknown;
};

type BattlePlayerInternal = {
  id: string;
  name: string;
  seatIndex: SeatIndex;
  roleId: RoleId;
  actorKind: ActorKind;
  x: number;
  y: number;
  dx: number;
  dy: number;
  moveUntil: number;
  hp: number;
  ammo: number;
  nextAmmoAt: number;
  lastThrowAt: number;
  alive: boolean;
  ready: boolean;
  rematch: boolean;
  respawnAt: number;
  invulnUntil: number;
  shieldUntil: number;
  rapidUntil: number;
  score: number;
  hits: number;
  kos: number;
  deaths: number;
};

type SnowballInternal = {
  id: string;
  ownerId: string;
  x: number;
  y: number;
  vx: number;
  vy: number;
  distanceTraveled: number;
  expiresAt: number;
};

type PowerupInternal = {
  id: string;
  kind: PowerupKind;
  x: number;
  y: number;
  spawnedAt: number;
};

export type BattleEvent =
  | { type: "matchStart"; at: number; players: number }
  | { type: "matchEnd"; at: number; reason: "time_up" | "insufficient_players"; winnerId: string | null }
  | { type: "throw"; at: number; id: string; ownerId: string; x: number; y: number; vx: number; vy: number }
  | { type: "hit"; at: number; snowballId: string; attackerId: string; targetId: string; x: number; y: number; damage: number }
  | { type: "shieldBreak"; at: number; snowballId: string; attackerId: string; targetId: string; x: number; y: number }
  | { type: "ko"; at: number; attackerId: string; targetId: string; x: number; y: number }
  | { type: "respawn"; at: number; playerId: string; x: number; y: number }
  | { type: "powerupSpawn"; at: number; id: string; kind: PowerupKind; x: number; y: number }
  | { type: "powerupPickup"; at: number; id: string; kind: PowerupKind; playerId: string; x: number; y: number };

export type BattleSnapshot = {
  blue: number; red: number;
  roomId: string;
  stateVersion: number;
  phase: BattlePhase;
  minPlayers: number;
  maxPlayers: number;
  playerCount: number;
  phaseEndsAt: number;
  timeRemainingMs: number;
  config: {
    arenaSize: number;
    mapRevision: string;
    maxHp: number;
    maxAmmo: number;
    ammoRegenMs: number;
    respawnMs: number;
    matchDurationMs: number;
    countdownMs: number;
    throwCooldownMs: number;
  };
  players: PublicBattlePlayer[];
  snowballs: PublicSnowball[];
  powerups: PublicPowerup[];
  leaderboard: LeaderboardEntry[];
};

export function resolveArenaPosition(x: number, y: number, config: BattleConfig = ARENA_CONFIG): Vec2 {
  const { bounds, playerRadius, obstacles } = config;
  let px = Math.min(bounds.maxX, Math.max(bounds.minX, x));
  let py = Math.min(bounds.maxY, Math.max(bounds.minY, y));

  for (let pass = 0; pass < 3; pass++) {
    for (const obs of obstacles) {
      if (obs.kind === "circle") {
        const dx = px - obs.x;
        const dy = py - obs.y;
        const minDist = obs.radius + playerRadius;
        const distSq = dx * dx + dy * dy;
        if (distSq < minDist * minDist) {
          const dist = Math.sqrt(distSq);
          if (dist < 1e-6) {
            px = obs.x + minDist;
            py = obs.y;
          } else {
            const scale = minDist / dist;
            px = obs.x + dx * scale;
            py = obs.y + dy * scale;
          }
        }
      } else {
        const nearestX = Math.min(obs.maxX, Math.max(obs.minX, px));
        const nearestY = Math.min(obs.maxY, Math.max(obs.minY, py));
        const dx = px - nearestX;
        const dy = py - nearestY;
        const distSq = dx * dx + dy * dy;
        if (distSq === 0) {
          const penLeft = px - obs.minX;
          const penRight = obs.maxX - px;
          const penBottom = py - obs.minY;
          const penTop = obs.maxY - py;
          const minPen = Math.min(penLeft, penRight, penBottom, penTop);
          if (minPen === penLeft) px = obs.minX - playerRadius;
          else if (minPen === penRight) px = obs.maxX + playerRadius;
          else if (minPen === penBottom) py = obs.minY - playerRadius;
          else py = obs.maxY + playerRadius;
        } else if (distSq < playerRadius * playerRadius) {
          const dist = Math.sqrt(distSq);
          const scale = playerRadius / dist;
          px = nearestX + dx * scale;
          py = nearestY + dy * scale;
        }
      }
    }
    px = Math.min(bounds.maxX, Math.max(bounds.minX, px));
    py = Math.min(bounds.maxY, Math.max(bounds.minY, py));
  }

  return { x: px, y: py };
}

export function snowballHitsObstacle(
  x: number,
  y: number,
  radius: number,
  obstacles: readonly Obstacle[],
): boolean {
  for (const obs of obstacles) {
    if (obs.kind === "circle") {
      const dx = x - obs.x;
      const dy = y - obs.y;
      const minDist = obs.radius + radius;
      if (dx * dx + dy * dy <= minDist * minDist) return true;
    } else {
      const nearestX = Math.min(obs.maxX, Math.max(obs.minX, x));
      const nearestY = Math.min(obs.maxY, Math.max(obs.minY, y));
      const dx = x - nearestX;
      const dy = y - nearestY;
      if (dx * dx + dy * dy <= radius * radius) return true;
    }
  }
  return false;
}

function snowballPathHitsObstacle(
  fromX: number,
  fromY: number,
  dx: number,
  dy: number,
  radius: number,
  obstacles: readonly Obstacle[],
): boolean {
  // Sample from the release position so a delayed tick cannot skip a wall.
  const segments = Math.max(1, Math.ceil(Math.hypot(dx, dy) / radius));
  for (let sample = 0; sample <= segments; sample++) {
    const t = sample / segments;
    if (snowballHitsObstacle(fromX + dx * t, fromY + dy * t, radius, obstacles)) return true;
  }
  return false;
}

export class BattleEngine {
  readonly config: BattleConfig;
  readonly roomId: string;
  readonly sides = new Map<string, number>();
  private totals = [0,0,0];
  private players = new Map<string, BattlePlayerInternal>();
  private seats: (string | null)[];
  private snowballs = new Map<string, SnowballInternal>();
  private powerups = new Map<string, PowerupInternal>();
  private phase: BattlePhase = "waiting";
  private phaseEndsAt = 0;
  private finalStandings: LeaderboardEntry[] | null = null;
  private nextPowerupAt = 0;
  private stateVersion = 1;
  private seq = 1;
  private pendingEvents: BattleEvent[] = [];
  private rng: () => number;

  constructor(roomId: string, config: BattleConfig = ARENA_CONFIG, rng: () => number = Math.random) {
    this.roomId = roomId;
    this.config = config;
    this.seats = createSeatTable(config.maxPlayers);
    this.rng = rng;
  }

  getPlayerCount(): number {
    return this.players.size;
  }

  getPhase(): BattlePhase {
    return this.phase;
  }

  getStateVersion(): number {
    return this.stateVersion;
  }

  drainEvents(): BattleEvent[] {
    if (this.pendingEvents.length === 0) return [];
    const out = this.pendingEvents;
    this.pendingEvents = [];
    return out;
  }

  addPlayer(id: string, options: BattleJoinOptions = {}, now: number = Date.now()): PublicBattlePlayer | null {
    const seat = allocateSeat(this.seats, id);
    if (seat === null) return null;

    const spawn = this.pickSafeSpawn(seat);
    const p: BattlePlayerInternal = {
      id,
      name: normalizeName(options.name, id),
      seatIndex: seat,
      roleId: normalizeRoleId(options.roleId),
      actorKind: normalizeActorKind(options.actorKind),
      x: spawn.x,
      y: spawn.y,
      dx: 0,
      dy: 0,
      moveUntil: 0,
      hp: this.config.maxHp,
      ammo: this.config.maxAmmo,
      nextAmmoAt: 0,
      lastThrowAt: 0,
      alive: true,
      ready: false,
      rematch: false,
      respawnAt: 0,
      invulnUntil: 0,
      shieldUntil: 0,
      rapidUntil: 0,
      score: 0,
      hits: 0,
      kos: 0,
      deaths: 0,
    };
    this.players.set(id, p);
    this.stateVersion += 1;
    this.evaluateWaitingTransition(now);
    return this.toPublicPlayer(p, now);
  }

  removePlayer(id: string, now: number = Date.now()): boolean {
    const p = this.players.get(id);
    if (!p) return false;
    this.players.delete(id);
    releaseSeat(this.seats, id, p.seatIndex);
    this.stateVersion += 1;

    if (this.phase === "countdown" && this.players.size < this.config.minPlayers) {
      this.phase = "waiting";
      this.phaseEndsAt = 0;
    } else if (this.phase === "playing" && this.players.size < this.config.minPlayers) {
      this.finishMatch(now, "insufficient_players");
    } else if (this.phase === "waiting" && this.players.size < this.config.minPlayers) {
      this.phaseEndsAt = 0;
    }
    return true;
  }

  setMove(id: string, input: unknown, now: number = Date.now()): boolean {
    const p = this.players.get(id);
    if (!p) return false;
    const parsed = parseMoveInput(input);
    if (!parsed) return false;
    p.dx = parsed.dx;
    p.dy = parsed.dy;
    p.moveUntil = now + this.config.moveLeaseMs;
    return true;
  }

  setReady(id: string, ready: boolean, now: number = Date.now()): boolean {
    const p = this.players.get(id);
    if (!p || this.phase === "playing" || this.phase === "results") return false;
    if (p.ready === ready) return false;
    p.ready = ready;
    this.stateVersion += 1;

    if (this.phase === "waiting") {
      this.evaluateWaitingTransition(now);
    } else if (this.phase === "countdown" && !ready && this.countReady() < this.config.minPlayers) {
      this.phase = "waiting";
      this.phaseEndsAt = 0;
    }
    return true;
  }

  requestRematch(id: string, now: number = Date.now()): boolean {
    const p = this.players.get(id);
    if (!p || this.phase !== "results") return false;
    if (p.rematch) return false;
    p.rematch = true;
    this.stateVersion += 1;

    if (this.players.size >= this.config.minPlayers && this.countRematch() === this.players.size) {
      this.resetToWaiting(now);
      for (const player of this.players.values()) {
        player.ready = true;
      }
      this.evaluateWaitingTransition(now);
    }
    return true;
  }

  throwSnowball(id: string, payload: unknown, now: number = Date.now()): ThrowPayload | null {
    if (this.phase !== "playing") return null;
    const p = this.players.get(id);
    if (!p || !p.alive || p.ammo <= 0) return null;
    const parsed = parseThrowPayload(payload);
    if (!parsed) return null;

    const cooldown =
      p.rapidUntil > now
        ? Math.round(this.config.throwCooldownMs * this.config.rapidThrowCooldownMultiplier)
        : this.config.throwCooldownMs;
    if (p.lastThrowAt > 0 && now - p.lastThrowAt < cooldown) {
      return null;
    }

    p.ammo -= 1;
    if (p.nextAmmoAt === 0) {
      p.nextAmmoAt = now + this.config.ammoRegenMs;
    }
    p.lastThrowAt = now;

    const ballId = `sb_${this.seq++}`;
    const vx = parsed.dx * this.config.snowballSpeedPerMs;
    const vy = parsed.dy * this.config.snowballSpeedPerMs;
    const startX = p.x + parsed.dx * (this.config.playerRadius + this.config.snowballRadius + 0.08);
    const startY = p.y + parsed.dy * (this.config.playerRadius + this.config.snowballRadius + 0.08);

    const ball: SnowballInternal = {
      id: ballId,
      ownerId: p.id,
      x: startX,
      y: startY,
      vx,
      vy,
      distanceTraveled: 0,
      expiresAt: now + this.config.snowballTtlMs,
    };
    this.snowballs.set(ballId, ball);
    this.stateVersion += 1;
    this.pendingEvents.push({
      type: "throw",
      at: now,
      id: ballId,
      ownerId: p.id,
      x: roundCoord(startX),
      y: roundCoord(startY),
      vx: roundCoord(vx),
      vy: roundCoord(vy),
    });
    return parsed;
  }

  step(dtMs: number, now: number = Date.now()): void {
    const clampedDt = Math.max(0, Math.min(250, dtMs));

    if (this.phase === "waiting") {
      if (this.phaseEndsAt > 0 && now >= this.phaseEndsAt) {
        if (this.players.size >= this.config.minPlayers) {
          this.phase = "countdown";
          this.phaseEndsAt = now + this.config.countdownMs;
          this.stateVersion += 1;
        } else {
          this.phaseEndsAt = 0;
        }
      }
      this.stepMovement(clampedDt, now);
      return;
    }

    if (this.phase === "countdown") {
      this.stepMovement(clampedDt, now);
      if (now >= this.phaseEndsAt) {
        this.startMatch(now);
      }
      return;
    }

    if (this.phase === "results") {
      if (now >= this.phaseEndsAt) {
        this.resetToWaiting(now);
      }
      return;
    }

    // phase === "playing"
    this.stepMovement(clampedDt, now);
    this.stepRespawnsAndAmmo(now);
    this.stepPowerups(now);
    this.stepSnowballs(clampedDt, now);

    if (now >= this.phaseEndsAt) {
      this.finishMatch(now, "time_up");
    }
  }

  getObservation(id: string, now: number = Date.now()): BattleObservation | null {
    const p = this.players.get(id);
    if (!p) return null;
    const snap = this.buildSnapshot(now);
    const self = snap.players.find((pl) => pl.id === id);
    if (!self) return null;
    return {
      roomId: snap.roomId,
      phase: snap.phase,
      timeRemainingMs: snap.timeRemainingMs,
      self,
      players: snap.players,
      snowballs: snap.snowballs,
      powerups: snap.powerups,
      obstacles: this.config.obstacles,
      map: {
        revision: this.config.mapRevision,
        bounds: this.config.bounds,
        playerRadius: this.config.playerRadius,
        spawnPoints: this.config.spawnPoints,
        powerupAnchors: this.config.powerupAnchors,
      },
      leaderboard: snap.leaderboard,
    };
  }

  buildSnapshot(now: number = Date.now()): BattleSnapshot {
    const players = Array.from(this.players.values(), (p) => this.toPublicPlayer(p, now));
    const snowballs = Array.from(this.snowballs.values(), (b) => ({
      id: b.id,
      ownerId: b.ownerId,
      x: roundCoord(b.x),
      y: roundCoord(b.y),
      vx: roundCoord(b.vx),
      vy: roundCoord(b.vy),
    }));
    const powerups = Array.from(this.powerups.values(), (pu) => ({
      id: pu.id,
      kind: pu.kind,
      x: roundCoord(pu.x),
      y: roundCoord(pu.y),
    }));
    const leaderboard = this.finalStandings ?? this.buildLeaderboard();
    const timeRemainingMs = this.phaseEndsAt > 0 ? Math.max(0, Math.round(this.phaseEndsAt - now)) : 0;

    return {
      blue: this.totals[1], red: this.totals[2],
      roomId: this.roomId,
      stateVersion: this.stateVersion,
      phase: this.phase,
      minPlayers: this.config.minPlayers,
      maxPlayers: this.config.maxPlayers,
      playerCount: this.players.size,
      phaseEndsAt: this.phaseEndsAt,
      timeRemainingMs,
      config: {
        arenaSize: this.config.arenaSize,
        mapRevision: this.config.mapRevision,
        maxHp: this.config.maxHp,
        maxAmmo: this.config.maxAmmo,
        ammoRegenMs: this.config.ammoRegenMs,
        respawnMs: this.config.respawnMs,
        matchDurationMs: this.config.matchDurationMs,
        countdownMs: this.config.countdownMs,
        throwCooldownMs: this.config.throwCooldownMs,
      },
      players,
      snowballs,
      powerups,
      leaderboard,
    };
  }

  private evaluateWaitingTransition(now: number): void {
    if (this.phase !== "waiting") return;
    if (this.players.size < this.config.minPlayers) {
      this.phaseEndsAt = 0;
      return;
    }
    const readyCount = this.countReady();
    if (readyCount >= this.config.minPlayers && readyCount === this.players.size) {
      this.phase = "countdown";
      this.phaseEndsAt = now + this.config.countdownMs;
      this.stateVersion += 1;
    } else if (this.phaseEndsAt === 0) {
      this.phaseEndsAt = now + this.config.waitAutoStartMs;
    }
  }

  private startMatch(now: number): void {
    this.phase = "playing";
    this.phaseEndsAt = now + this.config.matchDurationMs;
    this.nextPowerupAt = now + this.config.powerupSpawnIntervalMs;
    this.snowballs.clear();
    this.powerups.clear();

    for (const p of this.players.values()) {
      const spawn = this.config.spawnPoints[p.seatIndex % this.config.spawnPoints.length];
      p.x = spawn.x;
      p.y = spawn.y;
      p.hp = this.config.maxHp;
      p.ammo = this.config.maxAmmo;
      p.nextAmmoAt = 0;
      p.alive = true;
      p.respawnAt = 0;
      p.invulnUntil = now + this.config.invulnAfterRespawnMs;
      p.shieldUntil = 0;
      p.rapidUntil = 0;
      p.score = 0;
      p.hits = 0;
      p.kos = 0;
      p.deaths = 0;
      p.rematch = false;
    }

    this.stateVersion += 1;
    this.pendingEvents.push({ type: "matchStart", at: now, players: this.players.size });
  }

  private finishMatch(now: number, reason: "time_up" | "insufficient_players"): void {
    this.phase = "results";
    this.phaseEndsAt = now + this.config.resultsDurationMs;
    this.snowballs.clear();
    this.finalStandings = this.buildLeaderboard();
    this.stateVersion += 1;
    this.pendingEvents.push({
      type: "matchEnd",
      at: now,
      reason,
      winnerId: this.finalStandings[0]?.id ?? null,
    });
  }

  private resetToWaiting(now: number): void {
    this.finalStandings = null;
    this.phase = "waiting";
    this.phaseEndsAt = 0;
    this.snowballs.clear();
    this.powerups.clear();
    for (const p of this.players.values()) {
      const spawn = this.config.spawnPoints[p.seatIndex % this.config.spawnPoints.length];
      p.x = spawn.x;
      p.y = spawn.y;
      p.hp = this.config.maxHp;
      p.ammo = this.config.maxAmmo;
      p.nextAmmoAt = 0;
      p.alive = true;
      p.ready = false;
      p.rematch = false;
      p.respawnAt = 0;
      p.invulnUntil = 0;
      p.shieldUntil = 0;
      p.rapidUntil = 0;
    }
    this.stateVersion += 1;
    this.evaluateWaitingTransition(now);
  }

  private stepMovement(dtMs: number, now: number): void {
    if (dtMs <= 0) return;
    let moved = false;
    for (const p of this.players.values()) {
      if (!p.alive) continue;
      if (p.moveUntil < now || (p.dx === 0 && p.dy === 0)) continue;
      const speedMult = p.rapidUntil > now ? this.config.speedBoostMultiplier : 1;
      const dist = (dtMs * this.config.moveSpeedPerMs * speedMult) / Math.max(1, Math.hypot(p.dx, p.dy));
      const next = resolveArenaPosition(p.x + p.dx * dist, p.y + p.dy * dist, this.config);
      if (Math.abs(next.x - p.x) > 1e-4 || Math.abs(next.y - p.y) > 1e-4) {
        p.x = next.x;
        p.y = next.y;
        moved = true;
      }
    }
    if (moved) {
      this.stateVersion += 1;
    }
  }

  private stepRespawnsAndAmmo(now: number): void {
    for (const p of this.players.values()) {
      if (!p.alive && p.respawnAt > 0 && now >= p.respawnAt) {
        const spawn = this.pickSafeSpawn(p.seatIndex);
        p.x = spawn.x;
        p.y = spawn.y;
        p.hp = this.config.maxHp;
        p.ammo = this.config.maxAmmo;
        p.nextAmmoAt = 0;
        p.alive = true;
        p.respawnAt = 0;
        p.invulnUntil = now + this.config.invulnAfterRespawnMs;
        this.stateVersion += 1;
        this.pendingEvents.push({
          type: "respawn",
          at: now,
          playerId: p.id,
          x: roundCoord(p.x),
          y: roundCoord(p.y),
        });
      } else if (p.alive && p.ammo < this.config.maxAmmo && p.nextAmmoAt > 0 && now >= p.nextAmmoAt) {
        p.ammo += 1;
        p.nextAmmoAt = p.ammo < this.config.maxAmmo ? now + this.config.ammoRegenMs : 0;
        this.stateVersion += 1;
      }
    }
  }

  private stepPowerups(now: number): void {
    if (this.powerups.size < this.config.maxActivePowerups && now >= this.nextPowerupAt) {
      this.spawnPowerup(now);
      this.nextPowerupAt = now + this.config.powerupSpawnIntervalMs;
    }

    const pickupDistSq = this.config.powerupPickupRadius * this.config.powerupPickupRadius;
    for (const [puId, pu] of Array.from(this.powerups.entries())) {
      for (const p of this.players.values()) {
        if (!p.alive) continue;
        const dx = p.x - pu.x;
        const dy = p.y - pu.y;
        if (dx * dx + dy * dy <= pickupDistSq) {
          this.applyPowerup(p, pu, now);
          this.powerups.delete(puId);
          this.stateVersion += 1;
          this.pendingEvents.push({
            type: "powerupPickup",
            at: now,
            id: pu.id,
            kind: pu.kind,
            playerId: p.id,
            x: roundCoord(pu.x),
            y: roundCoord(pu.y),
          });
          break;
        }
      }
    }
  }

  private spawnPowerup(now: number): void {
    const freeAnchors = this.config.powerupAnchors.filter((anchor) => {
      for (const existing of this.powerups.values()) {
        if (Math.hypot(existing.x - anchor.x, existing.y - anchor.y) < 1.0) return false;
      }
      return true;
    });
    if (freeAnchors.length === 0) return;

    const anchor = freeAnchors[Math.floor(this.rng() * freeAnchors.length)];
    const kind = this.pickPowerupKind();
    const id = `pu_${this.seq++}`;
    this.powerups.set(id, { id, kind, x: anchor.x, y: anchor.y, spawnedAt: now });
    this.stateVersion += 1;
    this.pendingEvents.push({
      type: "powerupSpawn",
      at: now,
      id,
      kind,
      x: roundCoord(anchor.x),
      y: roundCoord(anchor.y),
    });
  }

  private pickPowerupKind(): PowerupKind {
    const entries = Object.entries(this.config.powerupWeights) as [PowerupKind, number][];
    const total = entries.reduce((sum, [, weight]) => sum + weight, 0);
    let r = this.rng() * total;
    for (const [kind, weight] of entries) {
      r -= weight;
      if (r <= 0) return kind;
    }
    return entries[0][0];
  }

  private applyPowerup(p: BattlePlayerInternal, pu: PowerupInternal, now: number): void {
    p.score += this.config.scoring.powerupPoints;
    this.totals[this.sides.get(p.id) ?? 0] += this.config.scoring.powerupPoints;
    switch (pu.kind) {
      case "ammo_pack":
        p.ammo = this.config.maxAmmo;
        p.nextAmmoAt = 0;
        break;
      case "ice_shield":
        p.shieldUntil = now + this.config.shieldDurationMs;
        break;
      case "rapid_snow":
        p.rapidUntil = now + this.config.rapidBuffDurationMs;
        break;
      case "medkit":
        p.hp = Math.min(this.config.maxHp, p.hp + this.config.medkitHealAmount);
        break;
    }
  }

  private stepSnowballs(dtMs: number, now: number): void {
    const { bounds, snowballRadius, playerRadius, snowballMaxRange, snowballDamage, scoring } = this.config;
    const hitDistSq = (snowballRadius + playerRadius) * (snowballRadius + playerRadius);

    for (const [id, ball] of Array.from(this.snowballs.entries())) {
      const stepX = ball.vx * dtMs;
      const stepY = ball.vy * dtMs;
      const fromX = ball.x;
      const fromY = ball.y;
      ball.x += stepX;
      ball.y += stepY;
      ball.distanceTraveled += Math.hypot(stepX, stepY);

      if (
        now >= ball.expiresAt ||
        ball.distanceTraveled >= snowballMaxRange ||
        ball.x < bounds.minX - 0.5 ||
        ball.x > bounds.maxX + 0.5 ||
        ball.y < bounds.minY - 0.5 ||
        ball.y > bounds.maxY + 0.5 ||
        snowballPathHitsObstacle(fromX, fromY, stepX, stepY, snowballRadius, this.config.obstacles)
      ) {
        this.snowballs.delete(id);
        this.stateVersion += 1;
        continue;
      }

      let removed = false;
      for (const target of this.players.values()) {
        if (this.sides.get(target.id) && this.sides.get(target.id) === this.sides.get(ball.ownerId)) continue;
        if (!target.alive || target.id === ball.ownerId || target.invulnUntil > now) continue;
        const dx = target.x - ball.x;
        const dy = target.y - ball.y;
        if (dx * dx + dy * dy > hitDistSq) continue;

        const attacker = this.players.get(ball.ownerId);
        if (target.shieldUntil > now) {
          target.shieldUntil = 0;
          this.pendingEvents.push({
            type: "shieldBreak",
            at: now,
            snowballId: ball.id,
            attackerId: ball.ownerId,
            targetId: target.id,
            x: roundCoord(ball.x),
            y: roundCoord(ball.y),
          });
        } else {
          target.hp = Math.max(0, target.hp - snowballDamage);
          if (attacker) {
            attacker.hits += 1;
            attacker.score += scoring.hitPoints;
            this.totals[this.sides.get(attacker.id) ?? 0] += scoring.hitPoints;
          }
          this.pendingEvents.push({
            type: "hit",
            at: now,
            snowballId: ball.id,
            attackerId: ball.ownerId,
            targetId: target.id,
            x: roundCoord(ball.x),
            y: roundCoord(ball.y),
            damage: snowballDamage,
          });
          if (target.hp === 0) {
            target.alive = false;
            target.deaths += 1;
            target.respawnAt = now + this.config.respawnMs;
            target.dx = 0;
            target.dy = 0;
            if (attacker) {
              attacker.kos += 1;
              attacker.score += scoring.koPoints;
              this.totals[this.sides.get(attacker.id) ?? 0] += scoring.koPoints;
            }
            this.pendingEvents.push({
              type: "ko",
              at: now,
              attackerId: ball.ownerId,
              targetId: target.id,
              x: roundCoord(target.x),
              y: roundCoord(target.y),
            });
          }
        }
        this.snowballs.delete(id);
        this.stateVersion += 1;
        removed = true;
        break;
      }
      if (removed) continue;
    }
  }

  private pickSafeSpawn(seatIndex: number): Vec2 {
    const count = this.config.spawnPoints.length;
    for (let offset = 0; offset < count; offset++) {
      const candidate = this.config.spawnPoints[(seatIndex + offset) % count];
      let clear = true;
      for (const p of this.players.values()) {
        if (!p.alive) continue;
        if (Math.hypot(p.x - candidate.x, p.y - candidate.y) < 1.2) {
          clear = false;
          break;
        }
      }
      if (clear) return candidate;
    }
    return this.config.spawnPoints[seatIndex % count];
  }

  private countReady(): number {
    let n = 0;
    for (const p of this.players.values()) if (p.ready) n += 1;
    return n;
  }

  private countRematch(): number {
    let n = 0;
    for (const p of this.players.values()) if (p.rematch) n += 1;
    return n;
  }

  private buildLeaderboard(): LeaderboardEntry[] {
    const sorted = Array.from(this.players.values()).sort((a, b) => {
      if (b.score !== a.score) return b.score - a.score;
      if (b.kos !== a.kos) return b.kos - a.kos;
      if (a.deaths !== b.deaths) return a.deaths - b.deaths;
      return a.seatIndex - b.seatIndex;
    });
    return sorted.map((p, idx) => ({
      rank: idx + 1,
      id: p.id,
      side: this.sides.get(p.id) ?? 0,
      name: p.name,
      seatIndex: p.seatIndex,
      score: p.score,
      kos: p.kos,
      deaths: p.deaths,
      hits: p.hits,
    }));
  }

  private toPublicPlayer(p: BattlePlayerInternal, now: number): PublicBattlePlayer {
    return {
      id: p.id,
      side: this.sides.get(p.id) ?? 0,
      name: p.name,
      seatIndex: p.seatIndex,
      roleId: p.roleId,
      actorKind: p.actorKind,
      x: roundCoord(p.x),
      y: roundCoord(p.y),
      hp: p.hp,
      maxHp: this.config.maxHp,
      ammo: p.ammo,
      maxAmmo: this.config.maxAmmo,
      alive: p.alive,
      ready: p.ready,
      rematch: p.rematch,
      shieldActive: p.shieldUntil > now,
      rapidActive: p.rapidUntil > now,
      invulnActive: p.invulnUntil > now,
      score: p.score,
      hits: p.hits,
      kos: p.kos,
      deaths: p.deaths,
      respawnInMs: !p.alive && p.respawnAt > now ? Math.max(0, Math.round(p.respawnAt - now)) : 0,
    };
  }
}

export class BattleRoom extends Room {
  maxClients = ARENA_CONFIG.maxPlayers;
  protected engine!: BattleEngine;
  private tickScheduler: TickSchedulerHandle | null = null;

  protected get battleConfig(): BattleConfig { return ARENA_CONFIG; }

  onCreate() {
    this.engine = new BattleEngine(this.roomId, this.battleConfig);

    this.onMessage("move", (client, input: unknown) => {
      this.engine.setMove(client.sessionId, input, Date.now());
    });

    this.onMessage("throw", (client, payload: unknown) => {
      this.engine.throwSnowball(client.sessionId, payload, Date.now());
    });

    this.onMessage("setReady", (client, payload: unknown) => {
      if (!isValidBattleReadyPayload(payload)) return;
      this.engine.setReady(client.sessionId, payload.ready, Date.now());
    });

    this.onMessage("rematch", (client) => {
      this.engine.requestRematch(client.sessionId, Date.now());
    });

    this.tickScheduler = createTickScheduler(
      (dtMs) => {
        const now = Date.now();
        this.engine.step(dtMs, now);
        for (const ev of this.engine.drainEvents()) {
          this.broadcast("battleEvent", ev);
        }
        this.broadcast("battle", JSON.stringify(this.engine.buildSnapshot(now)));
      },
      { tickMs: ARENA_CONFIG.tickMs },
    );
    this.tickScheduler.start();
  }

  onJoin(client: Client, options?: BattleJoinOptions) {
    const joined = this.engine.addPlayer(client.sessionId, options ?? {}, Date.now());
    if (!joined) {
      throw new Error("Arena is full");
    }
    console.log("battle join", this.roomId, client.sessionId, "seat", joined.seatIndex, "size", this.engine.getPlayerCount());
    client.send("battle", JSON.stringify(this.engine.buildSnapshot(Date.now())));
  }

  onLeave(client: Client) {
    this.engine.removePlayer(client.sessionId, Date.now());
    for (const ev of this.engine.drainEvents()) {
      this.broadcast("battleEvent", ev);
    }
    console.log("battle leave", this.roomId, client.sessionId, "size", this.engine.getPlayerCount());
  }

  onDispose() {
    this.tickScheduler?.stop();
    this.tickScheduler = null;
    console.log("battle dispose", this.roomId, "version", this.engine.getStateVersion());
  }
}

/** Only server-reserved seats may enter a portal party. */
export class PortalBattleRoom extends BattleRoom {
  private assembling = true;
  private mode?: string;
  private bots: string[] = [];

  override onDispose() {
    release(this.roomId);
    super.onDispose();
  }

  private fill() {
    const sides = this.engine.sides;
    const names = ["Milo","Maple","Pip","Coco","Finn","Luna"];
    for (let i=0; this.engine.getPlayerCount()<6; i++) {
      const id="cpu-"+i;
      const side=this.mode==="ffa"?0:[...sides.values()].filter(x=>x===1).length<3?1:2;
      if(!this.engine.addPlayer(id,{name:names[i],actorKind:"bot",roleId:i%2?"boy":"girl"})) break;
      sides.set(id,side);
      this.bots.push(id);
    }
    this.clock.setInterval(()=>{
      if(this.engine.getPhase()!=="playing") return;
      const {players}=this.engine.buildSnapshot();
      for(const bot of players.filter(p=>p.alive && this.bots.includes(p.id))) {
        const dist=(p:PublicBattlePlayer)=>Math.hypot(p.x-bot.x,p.y-bot.y);
        const enemy=players.filter(p=>p.alive && p.id!==bot.id && (!bot.side || p.side!==bot.side))
          .sort((a,b)=>dist(a)-dist(b))[0];
        if(!enemy) continue;
        const dx=enemy.x-bot.x,dy=enemy.y-bot.y;
        const turn=Math.sin(Date.now()/1150+bot.seatIndex)>0?1:-1;
        const sign=(v:number)=>Math.abs(v)<0.4?0:Math.sign(v);
        const flank=dist(enemy)<6 || Math.random()<0.28;
        this.engine.setMove(bot.id,flank?[turn*sign(dy),-turn*sign(dx)].join(","):[sign(dx),sign(dy)].join(","));
        if(dist(enemy)<12 && Math.random()<0.23) this.engine.throwSnowball(bot.id,{dx:dx+Math.random()*2-1,dy:dy+Math.random()*2-1});
      }
    },250);
  }

  protected override get battleConfig(): BattleConfig {
    return { ...ARENA_CONFIG, countdownMs: 3000, ...(this.mode ? {maxPlayers:6, matchDurationMs:120000} : {}) };
  }

  override async onCreate(options?: { partySize?: number; mode?: string }) {
    this.mode=options?.mode;
    const size = options?.partySize;
    if (!size || !Number.isInteger(size) || size < (this.mode==="ffa"?1:ARENA_CONFIG.minPlayers) || size > ARENA_CONFIG.maxPlayers) {
      throw new Error("Invalid portal party");
    }
    this.maxClients = size;
    await this.setPrivate(true);
    super.onCreate();
    this.clock.setInterval(() => {
      if (!this.assembling && this.engine.getPhase() === "waiting") void this.disconnect();
    }, 250);
    this.clock.setTimeout(() => {
      if (this.assembling) void this.disconnect();
    }, 12000);
  }

  override onJoin(client: Client, options?: BattleJoinOptions) {
    if (!this.assembling || !client.auth?.portal) throw new Error("Portal reservation required");
    this.engine.sides.set(client.sessionId,client.auth.side ?? 0);
    super.onJoin(client, options);
    if (this.engine.getPlayerCount() === this.maxClients) {
      this.assembling = false;
      if(this.mode) this.fill();
      for(const bot of this.bots) this.engine.setReady(bot,true);
      for (const member of this.clients) this.engine.setReady(member.sessionId, true);
    }
  }

  override onLeave(client: Client) {
    if(this.mode && this.engine.getPhase()==="results") release(this.roomId);
    if(this.mode && this.engine.getPhase()!=="waiting") returned(this.roomId,client.auth?.session);
    super.onLeave(client);
    if (this.engine.getPlayerCount() < ARENA_CONFIG.minPlayers && this.engine.getPhase() === "waiting") {
      void this.disconnect();
    }
  }
}
