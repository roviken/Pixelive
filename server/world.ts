import { matchMaker, Room, Server, type Client } from "@colyseus/core";
import { WebSocketTransport } from "@colyseus/ws-transport";
import * as snow from "./snowQueue.js";
import { BattleRoom, PortalBattleRoom } from "./arena.js";
import {
  MAP_CONFIG,
  MAX_TOWN_CLIENTS,
  MOVE_LEASE_MS,
  POSITION_EPSILON,
  READY_REQUIRED,
  READY_ZONE,
  TICK_MS,
  WORLD_FEATURES,
  allocateReadySeat,
  allocateSeat,
  computeReadyState,
  createSeatTable,
  createTickScheduler,
  evaluateActionStub,
  evaluateInteract,
  isInReadyZone,
  isSetReadyPayload,
  normalizeActorKind,
  normalizeName,
  normalizeAppearance,
  normalizeRoleId,
  parseMoveInput,
  pickSpawnPoint,
  releaseReadySeat,
  releaseSeat,
  resolvePosition,
  stepPlayerPosition,
  toPublicPlayer,
  type LandmarkInteractEvent,
  type PlayerState,
  type ReadyNotice,
  type TickSchedulerHandle,
  type WorldPhase,
  type WorldSnapshot,
} from "./plaza.js";

type JoinOptions = {
  name?: unknown;
  roleId?: unknown;
  actorKind?: unknown;
  appearance?: unknown;
};

class World extends Room {
  maxClients = MAX_TOWN_CLIENTS;
  private players = new Map<string, PlayerState>();
  private seats: (string | null)[] = createSeatTable(MAX_TOWN_CLIENTS);
  private readySeats = createSeatTable(MAX_TOWN_CLIENTS);
  private talkAt = new Map<string, number>();
  private portalDeadline = 0;
  private portalSeconds = 0;
  private transferring = false;
  private stateVersion = 1;
  private readyCount = 0;
  private phase: WorldPhase = "plaza";
  private tickScheduler: TickSchedulerHandle | null = null;
  private tickCount = 0;

  onCreate() {
    this.onMessage("agentTalk", (client, raw: unknown) => {
      if (!raw || typeof raw !== "object") return;
      const {to,text,address = ""} = raw as Record<string,unknown>;
      if (typeof address !== "string" || typeof to !== "string" || typeof text !== "string" || text.length > 120) return;
      const from = client.sessionId;
      const a = this.players.get(from);
      if (!a || a.actorKind==="bot") return;
      const now = Date.now();
      const notify = (text:string) => client.send("agentTalk",JSON.stringify({channel:"system",text}));
      const line = Array.from(text.replace(/[\p{Cc}\p{Cf}]/gu,"").trim()).slice(0,60).join("");
      if (!line) return;
      if (now-(this.talkAt.get(from) ?? 0)<500) {
        if(a.actorKind==="human") notify("发得太快了，请稍后再试。");
        return;
      }
      this.talkAt.set(from,now);
      const label = (p:PlayerState) => (p.actorKind==="agent"?"[AI] ":"")+p.name;
      const packet={from,name:label(a),to,text:line};
      // An empty target explicitly selects lobby. Never broadcast a failed whisper.
      if(to===""){
        const target=address ? this.players.get(address) : undefined;
        if(address && (!target || address===from || target.actorKind==="bot"))
          return notify("对方已经离开或无法对话。");
        const json=JSON.stringify({...packet,channel:"hall",address,target:target && label(target)});
        for(const member of this.clients){
          const p=this.players.get(member.sessionId);
          if(!p || p.actorKind==="bot") continue;
          if(p.actorKind==="agent" && (a.actorKind!=="human" || (address ? address!==member.sessionId : Math.hypot(p.x-a.x,p.y-a.y)>5))) continue;
          member.send("agentTalk",json);
        }
        return;
      }
      const b=this.players.get(to);
      const recipient=this.clients.find(c=>c.sessionId===to);
      if(!b || !recipient || from===to || b.actorKind==="bot" ||
          (a.actorKind==="agent" && b.actorKind==="agent")) return notify("对方暂时无法接收私聊。");
      if((a.actorKind==="agent" || b.actorKind==="agent") && Math.hypot(a.x-b.x,a.y-b.y)>5)
        return notify("请靠近 AI 角色后再私聊。");
      const json=JSON.stringify({...packet,target:label(b),channel:"private"});
      recipient.send("agentTalk",json);
      if(a.actorKind==="human") client.send("agentTalk",json);
    });
    this.onMessage("snow", snow.action);
    this.onMessage("move", (client, input: unknown) => {
      const p = this.players.get(client.sessionId);
      if (!p) return;
      const parsed = parseMoveInput(input);
      if (!parsed) return;
      p.dx = parsed.dx;
      p.dy = parsed.dy;
      p.until = Date.now() + MOVE_LEASE_MS;
    });

    this.onMessage("setReady", (client, payload: unknown) => {
      const p = this.players.get(client.sessionId);
      if (!p || snow.occupied(client) || this.transferring || !isSetReadyPayload(payload)) return;

      if (payload.ready) {
        if (!p.inReadyZone) {
          const notice: ReadyNotice = { code: "NOT_IN_READY_ZONE" };
          client.send("readyNotice", notice);
          return;
        }
        if (p.readySeatIndex !== null) {
          return;
        }
        const slot = allocateReadySeat(this.readySeats, p.id);
        if (slot === null) {
          const notice: ReadyNotice = { code: "READY_SEATS_FULL" };
          client.send("readyNotice", notice);
          return;
        }
        p.readySeatIndex = slot;
        p.ready = true;
        this.recomputeAggregate();
        this.stateVersion += 1;
        return;
      }

      // ready: false -> only release this player's own ready seat; spectators are a no-op
      if (p.readySeatIndex === null) {
        return;
      }
      releaseReadySeat(this.readySeats, p.id, p.readySeatIndex);
      p.readySeatIndex = null;
      p.ready = false;
      this.recomputeAggregate();
      this.stateVersion += 1;
    });

    this.onMessage("interact", (client, payload: unknown) => {
      const p = this.players.get(client.sessionId);
      if (!p) return;
      const now = Date.now();
      const result = evaluateInteract(p, payload, now);
      if (!result.ok) {
        client.send("actionAck", result.ack);
        return;
      }
      p.lastInteractAt = now;
      const evt: LandmarkInteractEvent = {
        playerId: p.id,
        name: p.name,
        seatIndex: p.seatIndex,
        landmarkId: result.landmark.id,
        action: result.action,
        at: now,
      };
      this.broadcast("landmarkInteract", evt);
      client.send("actionAck", {
        accepted: true,
        landmarkId: result.landmark.id,
        action: result.action,
      });
    });

    this.onMessage("action", (client, payload: unknown) => {
      const p = this.players.get(client.sessionId);
      if (!p) return;
      const now = Date.now();
      const { ack, updateCooldown } = evaluateActionStub(p, payload, now);
      if (updateCooldown) {
        p.lastActionAt = now;
      }
      client.send("actionAck", ack);
    });

    this.tickScheduler = createTickScheduler(
      (dt) => {
        this.stepSimulation(dt);
      },
      { tickMs: TICK_MS },
    );
    this.tickScheduler.start();
  }

  onDispose() {
    this.tickScheduler?.stop();
    this.tickScheduler = null;
    console.log("dispose", this.roomId, "ticks", this.tickCount, "version", this.stateVersion);
  }

  onJoin(client: Client, options?: JoinOptions) {
    const id = client.sessionId;
    const seatIndex = allocateSeat(this.seats, id);
    if (seatIndex === null) {
      throw new Error("room_full");
    }

    const rawSpawn = pickSpawnPoint(seatIndex, this.players.values());
    const spawn = resolvePosition(rawSpawn.x, rawSpawn.y);
    const fitted = normalizeAppearance(options?.roleId, options?.appearance);
    const player: PlayerState = {
      id,
      name: normalizeName(options?.name, id),
      seatIndex,
      roleId: fitted.roleId,
      actorKind: normalizeActorKind(options?.actorKind),
      appearance: fitted.appearance,
      x: spawn.x,
      y: spawn.y,
      inReadyZone: isInReadyZone(spawn.x, spawn.y),
      ready: false,
      readySeatIndex: null,
      dx: 0,
      dy: 0,
      until: 0,
      lastInteractAt: 0,
      lastActionAt: 0,
    };

    this.players.set(id, player);
    snow.register(client, this.roomId, player);
    this.recomputeAggregate();
    this.stateVersion += 1;
    console.log(
      "join",
      this.roomId,
      id,
      "seat",
      seatIndex,
      "role",
      player.roleId,
      "actor",
      player.actorKind,
      "size",
      this.players.size,
    );
  }

  onLeave(client: Client) {
    const removed = this.players.get(client.sessionId);
    if (!removed) return;
    this.talkAt.delete(client.sessionId);
    snow.unregister(client);
    this.players.delete(client.sessionId);
    releaseSeat(this.seats, client.sessionId, removed.seatIndex);
    if (removed.readySeatIndex !== null) {
      releaseReadySeat(this.readySeats, client.sessionId, removed.readySeatIndex);
    }
    this.recomputeAggregate();
    this.stateVersion += 1;
    console.log(
      "leave",
      this.roomId,
      client.sessionId,
      "seat",
      removed.seatIndex,
      "readySeat",
      removed.readySeatIndex,
      "size",
      this.players.size,
    );
  }

  private stepSimulation(dt: number) {
    this.tickCount += 1;
    const now = Date.now();
    let changed = false;

    for (const p of this.players.values()) {
      if (now > p.until || (p.dx === 0 && p.dy === 0)) continue;
      const resolved = stepPlayerPosition(p.x, p.y, p.dx, p.dy, dt);
      const moved =
        Math.abs(resolved.x - p.x) > POSITION_EPSILON ||
        Math.abs(resolved.y - p.y) > POSITION_EPSILON;
      if (moved) {
        p.x = resolved.x;
        p.y = resolved.y;
        changed = true;
      }
      const nextInZone = isInReadyZone(p.x, p.y);
      if (nextInZone !== p.inReadyZone) {
        p.inReadyZone = nextInZone;
        changed = true;
      }
      if (!p.inReadyZone && p.readySeatIndex !== null) {
        releaseReadySeat(this.readySeats, p.id, p.readySeatIndex);
        p.readySeatIndex = null;
        p.ready = false;
        changed = true;
      }
    }

    if (this.recomputeAggregate()) {
      changed = true;
    }
    const seconds = Math.max(0, Math.ceil((this.portalDeadline - now) / 1000));
    if (seconds !== this.portalSeconds) {
      this.portalSeconds = seconds;
      changed = true;
    }
    if (!this.transferring && this.portalDeadline && (seconds === 0 || this.readyCount === MAX_TOWN_CLIENTS)) {
      void this.transferParty();
    }
    if (changed) {
      this.stateVersion += 1;
    }

    this.broadcast("world", this.serializeWorld());
  }

  private async transferParty() {
    this.transferring = true;
    const party = this.clients.filter(client => this.players.get(client.sessionId)?.ready);
    try {
      const room = await matchMaker.createRoom("portalBattle", { partySize: party.length });
      const seats = await Promise.all(party.map(client => {
        const player = this.players.get(client.sessionId);
        if (!player?.ready) throw new Error("party changed");
        const { name, roleId, actorKind } = player;
        return matchMaker.reserveSeatFor(room, { name, roleId, actorKind }, { portal: true });
      }));
      if (!party.every(client => this.players.get(client.sessionId)?.ready)) throw new Error("party changed");
      party.forEach((client, index) => client.send("portalSeat", JSON.stringify(seats[index])));
    } catch (error) {
      console.warn("Portal transfer cancelled", error);
      for (const client of party) {
        if (this.players.has(client.sessionId)) client.send("readyNotice", { message: "传送取消，请重新准备" });
      }
    } finally {
      for (const player of this.players.values()) {
        player.ready = false;
        player.readySeatIndex = null;
      }
      this.readySeats.fill(null);
      this.recomputeAggregate();
      this.stateVersion++;
      this.transferring = false;
    }
  }

  private recomputeAggregate(): boolean {
    const next = computeReadyState(this.readySeats);
    const changed = next.readyCount !== this.readyCount || next.phase !== this.phase;
    if (next.readyCount < READY_REQUIRED) this.portalDeadline = 0;
    else if (!this.portalDeadline) this.portalDeadline = Date.now() + 15000;
    this.readyCount = next.readyCount;
    this.phase = next.phase;
    return changed;
  }

  private serializeWorld(): string {
    const snapshot: WorldSnapshot = {
      roomId: this.roomId,
      stateVersion: this.stateVersion,
      phase: this.phase,
      maxClients: MAX_TOWN_CLIENTS,
      townCount: this.players.size,
      readyCount: this.readyCount,
      readyRequired: READY_REQUIRED,
      readySeats: this.readySeats,
      portalSeconds: this.portalSeconds,
      features: { ...WORLD_FEATURES },
      map: MAP_CONFIG,
      readyZone: READY_ZONE,
      players: Array.from(this.players.values(), toPublicPlayer),
    };
    return JSON.stringify(snapshot);
  }
}

const server = new Server({ transport: new WebSocketTransport({ maxPayload: 4096 }) });
server.define("world", World);
server.define("battle", BattleRoom);
server.define("portalBattle", PortalBattleRoom);
const port = Number(process.env.PORT || 2567);
const host = process.env.HOST || "127.0.0.1";
await server.listen(port, host);
console.log("Pixelive listening", `${host}:${port}`);
