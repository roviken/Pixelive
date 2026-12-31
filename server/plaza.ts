import { performance } from "node:perf_hooks";

export type RoleId = "boy" | "girl";
export type ActorKind = "human" | "bot" | "agent";
export type SeatIndex = 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7;
export type ReadySeatIndex = SeatIndex;
export type WorldPhase = "plaza" | "ready_complete";
export type LandmarkId =
  | "central_tree"
  | "cabin"
  | "gift_stall"
  | "post_office"
  | "candy_house"
  | "coffee_shop"
  | "north_gate";
export type LandmarkKind = "tree" | "building" | "gate";

export type Bounds = {
  minX: number;
  maxX: number;
  minY: number;
  maxY: number;
};

export type CircleObstacle = {
  id: string;
  kind: "circle";
  x: number;
  y: number;
  radius: number;
};

export type AabbObstacle = {
  id: string;
  kind: "aabb";
  minX: number;
  maxX: number;
  minY: number;
  maxY: number;
};

export type Obstacle = CircleObstacle | AabbObstacle;

export type LandmarkDef = {
  id: LandmarkId;
  kind: LandmarkKind;
  x: number;
  y: number;
  minRange?: number;
  maxRange: number;
  action: string;
  label: string;
};

export type MapConfig = {
  size: number;
  bounds: Bounds;
  outerBounds: Bounds;
  playerRadius: number;
  obstacles: readonly Obstacle[];
  landmarks: readonly LandmarkDef[];
};

export type ReadyZoneConfig = {
  shape: "iso_band";
  absDiffMax: number;
  minSum: number;
  maxSum: number;
  minX: number;
  maxX: number;
  minY: number;
  maxY: number;
};

export type WorldFeatures = {
  snowballCombat: boolean;
  aiAgents: boolean;
};

export type Vec2 = {
  x: number;
  y: number;
};

export type PublicPlayer = {
  id: string;
  name: string;
  seatIndex: SeatIndex;
  roleId: RoleId;
  actorKind: ActorKind;
  appearance: string;
  x: number;
  y: number;
  inReadyZone: boolean;
  ready: boolean;
  readySeatIndex: ReadySeatIndex | null;
};

export type PlayerState = PublicPlayer & {
  dx: number;
  dy: number;
  until: number;
  lastInteractAt: number;
  lastActionAt: number;
};

export type WorldSnapshot = {
  roomId: string;
  stateVersion: number;
  phase: WorldPhase;
  maxClients: number;
  townCount: number;
  readyCount: number;
  readyRequired: number;
  portalSeconds: number;
  readySeats: (string | null)[];
  features: WorldFeatures;
  map: MapConfig;
  readyZone: ReadyZoneConfig;
  players: PublicPlayer[];
};

export type ReadyNoticeCode = "NOT_IN_READY_ZONE" | "READY_SEATS_FULL";

export type ReadyNotice = {
  code: ReadyNoticeCode;
};

export type LandmarkInteractEvent = {
  playerId: string;
  name: string;
  seatIndex: SeatIndex;
  landmarkId: LandmarkId;
  action: string;
  at: number;
};

export type SnowballActionStub = {
  type: "snowball_throw";
  dx?: number;
  dy?: number;
  seq?: number;
};

export type ActionCommand =
  | SnowballActionStub
  | {
      type: "interact";
      landmarkId: LandmarkId;
      action?: string;
      seq?: number;
    }
  | {
      type: "setReady";
      ready: boolean;
      seq?: number;
    };

export type ActionAckCode =
  | "COMBAT_DISABLED"
  | "UNKNOWN_ACTION"
  | "INVALID_PAYLOAD"
  | "UNKNOWN_LANDMARK"
  | "COOLDOWN"
  | "NORTH_GATE_PRIORITY"
  | "OUT_OF_RANGE";

export type ActionAck = {
  accepted: boolean;
  code?: ActionAckCode;
  type?: string;
  landmarkId?: string;
  action?: string;
  seq?: number;
};

export type ActorObservation = {
  self: PublicPlayer;
  snapshot: WorldSnapshot;
  now: number;
};

export interface IActorController {
  readonly actorKind: ActorKind;
  decideMove(observation: ActorObservation): { dx: -1 | 0 | 1; dy: -1 | 0 | 1 } | null;
  decideAction?(observation: ActorObservation): ActionCommand | null;
}

export type TickScheduleStep = {
  dtMs: number;
  nextDeadline: number;
  delayMs: number;
  stalled: boolean;
};

export type TickSchedulerHandle = {
  start(): void;
  stop(): void;
  isRunning(): boolean;
};

export type TickSchedulerOptions = {
  tickMs?: number;
  minDelayMs?: number;
  maxDtMs?: number;
  now?: () => number;
  setTimer?: (fn: () => void, delayMs: number) => ReturnType<typeof setTimeout>;
  clearTimer?: (handle: ReturnType<typeof setTimeout>) => void;
};

export const MAP_SIZE = 32;
export const OUTER_HALF = MAP_SIZE / 2; // 16
export const PLAYER_RADIUS = 0.35;
export const MIN_SPAWN_DISTANCE = PLAYER_RADIUS * 2; // 0.7
export const BOUND_HALF = OUTER_HALF - PLAYER_RADIUS; // 15.65

export const MOVE_LEASE_MS = 350;
export const TICK_MS = 50;
export const MIN_TICK_DELAY_MS = TICK_MS / 2; // 25ms guard prevents burst catch-up frames
export const MAX_DT_MS = 100;
export const MOVE_SPEED_PER_MS = 0.004; // 4 cells/s
export const COLLISION_ITERATIONS = 3;
export const POSITION_EPSILON = 1e-9;
export const READY_REQUIRED = 2;
export const MAX_TOWN_CLIENTS = 8;
export const MAX_CLIENTS = MAX_TOWN_CLIENTS;
export const MAX_WORLD_BYTES = 4096;
export const INTERACT_COOLDOWN_MS = 500;
export const ACTION_COOLDOWN_MS = 600;

export const ALLOWED_ROLES: readonly RoleId[] = ["boy", "girl"];
export const ALLOWED_ACTOR_KINDS: readonly ActorKind[] = ["human", "bot", "agent"];

export const WORLD_FEATURES: Readonly<WorldFeatures> = {
  snowballCombat: false,
  aiAgents: false,
};

export const OBSTACLES: readonly Obstacle[] = [
  { id: "central_tree_trunk", kind: "circle", x: 0, y: 0, radius: 1.25 },
  { id: "arch_pillar_west", kind: "circle", x: 10, y: 14, radius: 0.4 },
  { id: "arch_pillar_east", kind: "circle", x: 14, y: 10, radius: 0.4 },
  { id: "cabin", kind: "aabb", minX: -12, maxX: -8, minY: -4, maxY: 0 },
  { id: "gift_stall", kind: "aabb", minX: -8, maxX: -5, minY: 4, maxY: 6 },
  { id: "post_office", kind: "aabb", minX: -5, maxX: 0, minY: 8, maxY: 12 },
  { id: "candy_house", kind: "aabb", minX: 8, maxX: 12, minY: -4, maxY: 0 },
  { id: "coffee_shop", kind: "aabb", minX: -4, maxX: 0, minY: -12, maxY: -8 },
];

export const LANDMARKS: readonly LandmarkDef[] = [
  {
    id: "central_tree",
    kind: "tree",
    x: 0,
    y: 0,
    minRange: 1.6,
    maxRange: 3.0,
    action: "blessing",
    label: "查看节日祝福",
  },
  {
    id: "cabin",
    kind: "building",
    x: -10,
    y: -2,
    maxRange: 1.0,
    action: "inspect",
    label: "暖灯木屋",
  },
  {
    id: "gift_stall",
    kind: "building",
    x: -6.5,
    y: 5,
    maxRange: 1.0,
    action: "inspect",
    label: "礼物小摊",
  },
  {
    id: "post_office",
    kind: "building",
    x: -2.5,
    y: 10,
    maxRange: 1.0,
    action: "inspect",
    label: "圣诞邮局",
  },
  {
    id: "candy_house",
    kind: "building",
    x: 10,
    y: -2,
    maxRange: 1.0,
    action: "inspect",
    label: "糖果屋",
  },
  {
    id: "coffee_shop",
    kind: "building",
    x: -2,
    y: -10,
    maxRange: 1.0,
    action: "inspect",
    label: "咖啡屋",
  },
  {
    id: "north_gate",
    kind: "gate",
    x: 12,
    y: 12,
    maxRange: 3.0,
    action: "inspect",
    label: "北门准备区",
  },
];

const LANDMARK_BY_ID = new Map<string, LandmarkDef>(LANDMARKS.map((l) => [l.id, l]));
const AABB_BY_ID = new Map<string, AabbObstacle>(
  OBSTACLES.filter((o): o is AabbObstacle => o.kind === "aabb").map((o) => [o.id, o]),
);

export const MAP_CONFIG: MapConfig = {
  size: MAP_SIZE,
  bounds: { minX: -BOUND_HALF, maxX: BOUND_HALF, minY: -BOUND_HALF, maxY: BOUND_HALF },
  outerBounds: { minX: -OUTER_HALF, maxX: OUTER_HALF, minY: -OUTER_HALF, maxY: OUTER_HALF },
  playerRadius: PLAYER_RADIUS,
  obstacles: OBSTACLES,
  landmarks: LANDMARKS,
};

export const READY_ZONE: ReadyZoneConfig = {
  shape: "iso_band",
  absDiffMax: 3,
  minSum: 16,
  maxSum: 21,
  minX: 6.5,
  maxX: 12,
  minY: 6.5,
  maxY: 12,
};

export const SEAT_SPAWN_POINTS: readonly Vec2[] = [
  { x: -12.5, y: -9.5 },
  { x: -9.5, y: -12.5 },
  { x: -10.5, y: -7.5 },
  { x: -7.5, y: -10.5 },
  { x: -14.5, y: -11.5 },
  { x: -11.5, y: -14.5 },
  { x: -10.5, y: -10.5 },
  { x: -13.5, y: -13.5 },
];

const MOVE_PATTERN = /^(-?1|0),(-?1|0)$/;
const INTERACT_ACTION_PATTERN = /^[a-zA-Z0-9_-]{1,24}$/;
const DISALLOWED_NAME_CHARS = /[^\p{Script=Han}a-zA-Z0-9_-]/gu;
export const MAX_NAME_CODE_POINTS = 12;

export function projectIso(x: number, y: number): { u: number; v: number } {
  return { u: (x - y) / 2, v: (x + y) / 4 };
}

export function clampCoord(n: number): number {
  return Math.max(-BOUND_HALF, Math.min(BOUND_HALF, n));
}

export function roundCoord(n: number): number {
  const rounded = Math.round(n * 10000) / 10000;
  return rounded === 0 ? 0 : rounded;
}

export function normalizeName(raw: unknown, id: string): string {
  if (typeof raw !== "string") {
    return `Guest-${id.slice(0, 4)}`;
  }
  const cleaned = raw.replace(DISALLOWED_NAME_CHARS, "");
  const alias = Array.from(cleaned).slice(0, MAX_NAME_CODE_POINTS).join("");
  return alias || `Guest-${id.slice(0, 4)}`;
}

export function normalizeRoleId(raw: unknown): RoleId {
  return raw === "girl" || raw === "boy" ? raw : "boy";
}

const DEFAULT_APPEARANCE: Record<RoleId, string> = {
  boy: "0.0.0.-.-.-.0.-.0.0",
  girl: "1.3.1.0.-.-.0.-.0.-",
};

function parseSlotToken(raw: string, allowEmpty: boolean, fallback: number): number {
  if (raw === "-" || raw === "") return allowEmpty ? -1 : fallback;
  const value = Number(raw);
  if (!Number.isInteger(value) || value < 0 || value > 5) return fallback;
  return value;
}

export function defaultAppearance(roleId: RoleId): string {
  return DEFAULT_APPEARANCE[roleId];
}

export function normalizeAppearance(roleIdRaw: unknown, appearanceRaw: unknown): { roleId: RoleId; appearance: string } {
  const roleId = normalizeRoleId(roleIdRaw);
  if (typeof appearanceRaw !== "string" || appearanceRaw.length === 0 || appearanceRaw.length > 48) {
    return { roleId, appearance: defaultAppearance(roleId) };
  }
  const parts = appearanceRaw.split(".");
  if (parts.length < 10) {
    return { roleId, appearance: defaultAppearance(roleId) };
  }
  const character = roleId === "girl" ? 1 : 0;
  if ((parts[0] === "1" ? 1 : 0) !== character) {
    return { roleId, appearance: defaultAppearance(roleId) };
  }
  const defaults = defaultAppearance(roleId).split(".");
  const hair = parseSlotToken(parts[1], false, Number(defaults[1]));
  const colorRaw = Number(parts[2]);
  const color = Number.isInteger(colorRaw) && colorRaw >= 0 && colorRaw <= 6 ? colorRaw : Number(defaults[2]);
  const hat = parseSlotToken(parts[3], true, -1);
  const pin = parseSlotToken(parts[4], true, -1);
  const glass = parseSlotToken(parts[5], true, -1);
  const coat = parseSlotToken(parts[6], true, Number(defaults[6]));
  const bag = parseSlotToken(parts[7], true, -1);
  const shoe = parseSlotToken(parts[8], true, Number(defaults[8]));
  const scarf = parseSlotToken(parts[9], true, -1);
  return {
    roleId,
    appearance: [character, hair, color, hat < 0 ? "-" : hat, pin < 0 ? "-" : pin, glass < 0 ? "-" : glass, coat < 0 ? "-" : coat, bag < 0 ? "-" : bag, shoe < 0 ? "-" : shoe, scarf < 0 ? "-" : scarf].join("."),
  };
}

export function normalizeActorKind(raw: unknown): ActorKind {
  return raw === "human" || raw === "bot" || raw === "agent" ? raw : "human";
}

export function parseMoveInput(input: unknown): { dx: number; dy: number } | null {
  if (typeof input !== "string") return null;
  const match = MOVE_PATTERN.exec(input);
  if (!match) return null;
  return { dx: Number(match[1]), dy: Number(match[2]) };
}

export function isSetReadyPayload(payload: unknown): payload is { ready: boolean } {
  return (
    typeof payload === "object" &&
    payload !== null &&
    !Array.isArray(payload) &&
    typeof (payload as Record<string, unknown>).ready === "boolean"
  );
}

export function parseInteractPayload(
  payload: unknown,
): { landmarkId: string; action?: string } | null {
  if (typeof payload !== "object" || payload === null || Array.isArray(payload)) {
    return null;
  }
  const obj = payload as Record<string, unknown>;
  if (typeof obj.landmarkId !== "string" || obj.landmarkId.length === 0) {
    return null;
  }
  if (obj.action !== undefined) {
    if (typeof obj.action !== "string" || !INTERACT_ACTION_PATTERN.test(obj.action)) {
      return null;
    }
    return { landmarkId: obj.landmarkId, action: obj.action };
  }
  return { landmarkId: obj.landmarkId };
}

export function parseActionPayload(
  payload: unknown,
): { type: string; dx?: number; dy?: number; seq?: number } | null {
  if (typeof payload !== "object" || payload === null || Array.isArray(payload)) {
    return null;
  }
  const obj = payload as Record<string, unknown>;
  if (typeof obj.type !== "string" || obj.type.length === 0) {
    return null;
  }
  const result: { type: string; dx?: number; dy?: number; seq?: number } = { type: obj.type };
  if (obj.dx !== undefined) {
    if (typeof obj.dx !== "number" || !Number.isFinite(obj.dx)) return null;
    result.dx = obj.dx;
  }
  if (obj.dy !== undefined) {
    if (typeof obj.dy !== "number" || !Number.isFinite(obj.dy)) return null;
    result.dy = obj.dy;
  }
  if (obj.seq !== undefined) {
    if (typeof obj.seq !== "number" || !Number.isFinite(obj.seq)) return null;
    result.seq = obj.seq;
  }
  return result;
}

export function isInReadyZone(x: number, y: number, zone: ReadyZoneConfig = READY_ZONE): boolean {
  const sum = x + y;
  return Math.abs(x - y) <= zone.absDiffMax && sum >= zone.minSum && sum <= zone.maxSum;
}

export function createSeatTable(size: number = MAX_TOWN_CLIENTS): (string | null)[] {
  return Array<string | null>(size).fill(null);
}

export function allocateSeat(seats: (string | null)[], sessionId: string): SeatIndex | null {
  for (let i = 0; i < seats.length; i++) {
    if (seats[i] === null) {
      seats[i] = sessionId;
      return i as SeatIndex;
    }
  }
  return null;
}

export function releaseSeat(
  seats: (string | null)[],
  sessionId: string,
  hint?: number | null,
): boolean {
  if (typeof hint === "number" && hint >= 0 && hint < seats.length && seats[hint] === sessionId) {
    seats[hint] = null;
    return true;
  }
  for (let i = 0; i < seats.length; i++) {
    if (seats[i] === sessionId) {
      seats[i] = null;
      return true;
    }
  }
  return false;
}

export function allocateReadySeat(
  readySeats: (string | null)[],
  sessionId: string,
): ReadySeatIndex | null {
  for (let i = 0; i < readySeats.length; i++) {
    if (readySeats[i] === sessionId) {
      return i as ReadySeatIndex;
    }
  }
  for (let i = 0; i < readySeats.length; i++) {
    if (readySeats[i] === null) {
      readySeats[i] = sessionId;
      return i as ReadySeatIndex;
    }
  }
  return null;
}

export function releaseReadySeat(
  readySeats: (string | null)[],
  sessionId: string,
  hint?: ReadySeatIndex | null,
): boolean {
  if (hint != null && hint >= 0 && hint < readySeats.length) {
    if (readySeats[hint] === sessionId) {
      readySeats[hint] = null;
      return true;
    }
  }
  for (let i = 0; i < readySeats.length; i++) {
    if (readySeats[i] === sessionId) {
      readySeats[i] = null;
      return true;
    }
  }
  return false;
}

export function isPointClearOfPlayers(point: Vec2, existingPlayers: readonly Vec2[]): boolean {
  for (const p of existingPlayers) {
    if (Math.hypot(p.x - point.x, p.y - point.y) < MIN_SPAWN_DISTANCE) {
      return false;
    }
  }
  return true;
}

export function pickSpawnPoint(seatIndex: SeatIndex, existingPlayers: Iterable<Vec2>): Vec2 {
  const occupied = Array.from(existingPlayers);
  const primary = SEAT_SPAWN_POINTS[seatIndex];
  if (isPointClearOfPlayers(primary, occupied)) {
    return { ...primary };
  }
  for (let offset = 1; offset < SEAT_SPAWN_POINTS.length; offset++) {
    const idx = (seatIndex + offset) % SEAT_SPAWN_POINTS.length;
    const candidate = SEAT_SPAWN_POINTS[idx];
    if (isPointClearOfPlayers(candidate, occupied)) {
      return { ...candidate };
    }
  }
  return { ...primary };
}

export function findLandmark(landmarkId: string): LandmarkDef | undefined {
  return LANDMARK_BY_ID.get(landmarkId);
}

export function distanceToAabbEdge(x: number, y: number, obs: AabbObstacle): number {
  const nearestX = Math.max(obs.minX, Math.min(obs.maxX, x));
  const nearestY = Math.max(obs.minY, Math.min(obs.maxY, y));
  return Math.hypot(x - nearestX, y - nearestY);
}

export function isWithinLandmarkRange(
  x: number,
  y: number,
  inReadyZone: boolean,
  landmark: LandmarkDef,
): boolean {
  const eps = 1e-6;
  if (landmark.kind === "tree") {
    const dist = Math.hypot(x - landmark.x, y - landmark.y);
    const minRange = landmark.minRange ?? 1.6;
    return dist >= minRange - eps && dist <= landmark.maxRange + eps;
  }
  if (landmark.kind === "building") {
    const aabb = AABB_BY_ID.get(landmark.id);
    if (!aabb) return false;
    return distanceToAabbEdge(x, y, aabb) <= landmark.maxRange + eps;
  }
  return inReadyZone || Math.hypot(x - landmark.x, y - landmark.y) <= landmark.maxRange + eps;
}

export function evaluateInteract(
  player: Pick<PlayerState, "x" | "y" | "inReadyZone" | "lastInteractAt">,
  payload: unknown,
  now: number,
): { ok: true; landmark: LandmarkDef; action: string } | { ok: false; ack: ActionAck } {
  const parsed = parseInteractPayload(payload);
  if (!parsed) {
    return { ok: false, ack: { accepted: false, code: "INVALID_PAYLOAD" } };
  }
  const landmark = findLandmark(parsed.landmarkId);
  if (!landmark) {
    return {
      ok: false,
      ack: { accepted: false, code: "UNKNOWN_LANDMARK", landmarkId: parsed.landmarkId },
    };
  }
  const action = parsed.action ?? landmark.action;
  if (now - player.lastInteractAt < INTERACT_COOLDOWN_MS) {
    return {
      ok: false,
      ack: { accepted: false, code: "COOLDOWN", landmarkId: landmark.id, action },
    };
  }
  if (player.inReadyZone && landmark.id !== "north_gate") {
    return {
      ok: false,
      ack: { accepted: false, code: "NORTH_GATE_PRIORITY", landmarkId: landmark.id, action },
    };
  }
  if (!isWithinLandmarkRange(player.x, player.y, player.inReadyZone, landmark)) {
    return {
      ok: false,
      ack: { accepted: false, code: "OUT_OF_RANGE", landmarkId: landmark.id, action },
    };
  }
  return { ok: true, landmark, action };
}

export function evaluateActionStub(
  player: Pick<PlayerState, "lastActionAt">,
  payload: unknown,
  now: number,
): { ack: ActionAck; updateCooldown: boolean } {
  const parsed = parseActionPayload(payload);
  if (!parsed) {
    return { ack: { accepted: false, code: "INVALID_PAYLOAD" }, updateCooldown: false };
  }
  const seqField = parsed.seq !== undefined ? { seq: parsed.seq } : {};
  if (parsed.type !== "snowball_throw") {
    return {
      ack: { accepted: false, code: "UNKNOWN_ACTION", type: parsed.type, ...seqField },
      updateCooldown: false,
    };
  }
  if (now - player.lastActionAt < ACTION_COOLDOWN_MS) {
    return {
      ack: { accepted: false, code: "COOLDOWN", type: parsed.type, ...seqField },
      updateCooldown: false,
    };
  }
  return {
    ack: { accepted: false, code: "COMBAT_DISABLED", type: parsed.type, ...seqField },
    updateCooldown: true,
  };
}

export function resolvePosition(
  x: number,
  y: number,
  obstacles: readonly Obstacle[] = OBSTACLES,
  iterations: number = COLLISION_ITERATIONS,
): Vec2 {
  let px = clampCoord(x);
  let py = clampCoord(y);

  for (let iter = 0; iter < iterations; iter++) {
    px = clampCoord(px);
    py = clampCoord(py);

    for (const obs of obstacles) {
      if (obs.kind === "circle") {
        const dx = px - obs.x;
        const dy = py - obs.y;
        const dist = Math.hypot(dx, dy);
        const minDist = obs.radius + PLAYER_RADIUS;
        if (dist < minDist) {
          if (dist === 0) {
            px = obs.x + minDist;
            py = obs.y;
          } else {
            const scale = minDist / dist;
            px = obs.x + dx * scale;
            py = obs.y + dy * scale;
          }
        }
      } else {
        const nearestX = Math.max(obs.minX, Math.min(obs.maxX, px));
        const nearestY = Math.max(obs.minY, Math.min(obs.maxY, py));
        const dx = px - nearestX;
        const dy = py - nearestY;
        const distSq = dx * dx + dy * dy;

        if (distSq === 0) {
          const penLeft = px - obs.minX;
          const penRight = obs.maxX - px;
          const penBottom = py - obs.minY;
          const penTop = obs.maxY - py;
          const minPen = Math.min(penLeft, penRight, penBottom, penTop);
          if (minPen === penLeft) px = obs.minX - PLAYER_RADIUS;
          else if (minPen === penRight) px = obs.maxX + PLAYER_RADIUS;
          else if (minPen === penBottom) py = obs.minY - PLAYER_RADIUS;
          else py = obs.maxY + PLAYER_RADIUS;
        } else if (distSq < PLAYER_RADIUS * PLAYER_RADIUS) {
          const dist = Math.sqrt(distSq);
          const scale = PLAYER_RADIUS / dist;
          px = nearestX + dx * scale;
          py = nearestY + dy * scale;
        }
      }
    }
  }

  return { x: clampCoord(px), y: clampCoord(py) };
}

export function stepPlayerPosition(x: number, y: number, dx: number, dy: number, dtMs: number): Vec2 {
  const clampedDt = Math.min(MAX_DT_MS, Math.max(0, dtMs));
  if (clampedDt === 0 || (dx === 0 && dy === 0)) {
    return { x, y };
  }
  const distance = (clampedDt * MOVE_SPEED_PER_MS) / Math.max(1, Math.hypot(dx, dy));
  return resolvePosition(x + dx * distance, y + dy * distance);
}

export function computeReadyState(readySeats: readonly (string | null)[]): {
  readyCount: number;
  phase: WorldPhase;
} {
  let readyCount = 0;
  for (const id of readySeats) {
    if (id !== null) readyCount += 1;
  }
  const phase: WorldPhase = readyCount >= READY_REQUIRED ? "ready_complete" : "plaza";
  return { readyCount, phase };
}

export function toPublicPlayer(p: PlayerState): PublicPlayer {
  return {
    id: p.id,
    name: p.name,
    seatIndex: p.seatIndex,
    roleId: p.roleId,
    actorKind: p.actorKind,
    appearance: p.appearance,
    x: roundCoord(p.x),
    y: roundCoord(p.y),
    inReadyZone: p.inReadyZone,
    ready: p.ready,
    readySeatIndex: p.readySeatIndex,
  };
}

/**
 * Pure deadline-anchored tick scheduling step (integrated from 4819923).
 * - Steady state: advances deadline by +tickMs to preserve average 20Hz phase under coarse OS timers.
 * - Stall state (behind by >= 1 full tick): drops backlog and re-anchors deadline to now + tickMs (no burst catch-up).
 * - Clamps dtMs to [0, maxDtMs] and enforces delayMs >= minDelayMs.
 */
export function computeNextTickSchedule(
  now: number,
  lastTickAt: number,
  nextDeadline: number,
  tickMs: number = TICK_MS,
  minDelayMs: number = MIN_TICK_DELAY_MS,
  maxDtMs: number = MAX_DT_MS,
): TickScheduleStep {
  const dtMs = Math.max(0, Math.min(maxDtMs, now - lastTickAt));
  const stalled = now - nextDeadline >= tickMs;
  const updatedDeadline = stalled ? now + tickMs : nextDeadline + tickMs;
  const delayMs = Math.max(minDelayMs, Math.round(updatedDeadline - now));
  return {
    dtMs,
    nextDeadline: updatedDeadline,
    delayMs,
    stalled,
  };
}

export function createTickScheduler(
  onTick: (dtMs: number, step: TickScheduleStep) => void,
  options: TickSchedulerOptions = {},
): TickSchedulerHandle {
  const tickMs = options.tickMs ?? TICK_MS;
  const minDelayMs = options.minDelayMs ?? MIN_TICK_DELAY_MS;
  const maxDtMs = options.maxDtMs ?? MAX_DT_MS;
  const nowFn = options.now ?? (() => performance.now());
  const setTimer = options.setTimer ?? ((fn, delay) => setTimeout(fn, delay));
  const clearTimer = options.clearTimer ?? ((handle) => clearTimeout(handle));

  let running = false;
  let timer: ReturnType<typeof setTimeout> | null = null;
  let lastTickAt = 0;
  let nextDeadline = 0;

  const tick = () => {
    timer = null;
    if (!running) return;

    const now = nowFn();
    const step = computeNextTickSchedule(now, lastTickAt, nextDeadline, tickMs, minDelayMs, maxDtMs);
    lastTickAt = now;
    nextDeadline = step.nextDeadline;

    onTick(step.dtMs, step);

    if (running) {
      timer = setTimer(tick, step.delayMs);
    }
  };

  return {
    start() {
      if (running) return;
      running = true;
      lastTickAt = nowFn();
      nextDeadline = lastTickAt + tickMs;
      timer = setTimer(tick, tickMs);
    },
    stop() {
      running = false;
      if (timer !== null) {
        clearTimer(timer);
        timer = null;
      }
    },
    isRunning() {
      return running;
    },
  };
}
