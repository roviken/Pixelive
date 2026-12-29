import config from "./npcs.json" with { type: "json" };
import { createRequire } from "node:module";
import { resolvePosition } from "../server/dist/plaza.js";

const { Client } = createRequire(new URL("../server/package.json", import.meta.url))("@colyseus/sdk");

const portArg = process.argv.find((a) => a.startsWith("--port="));
const port = Number(portArg ? portArg.slice(7) : process.env.PIXELIVE_LOCAL_PORT || config.defaultPort || 2567);
const host = process.env.HOST || "127.0.0.1";
const endpoint = `ws://${host}:${port}`;

const random = (lo, hi) => lo + Math.random() * (hi - lo);
const dist = (a, b) => Math.hypot(a.x - b.x, a.y - b.y);

function clear(a, b) {
  const n = Math.ceil(dist(a, b) * 5);
  for (let i = 1; i <= n; i++) {
    const x = a.x + ((b.x - a.x) * i) / n;
    const y = a.y + ((b.y - a.y) * i) / n;
    const r = resolvePosition(x, y);
    if (dist(r, { x, y }) > 0.001) return false;
  }
  return true;
}

function waypoint(self, target) {
  if (clear(self, target)) return target;
  const open = [self];
  const seen = new Set();
  for (let i = 0; i < open.length && i < 1000; i++) {
    const p = open[i];
    if (i && clear(p, target)) return p.first;
    for (const [dx, dy] of [
      [1, 0],
      [-1, 0],
      [0, 1],
      [0, -1],
    ]) {
      const q = { x: p.x + dx, y: p.y + dy };
      const k = `${Math.round(q.x)}:${Math.round(q.y)}`;
      if (seen.has(k) || !clear(p, q)) continue;
      seen.add(k);
      open.push({ ...q, first: p.first || q });
    }
  }
  return self;
}

function pickReply(spec, text, lastReply) {
  for (const rule of spec.keywords || []) {
    if (new RegExp(rule.pattern, "i").test(text)) {
      const fresh = rule.replies.filter((r) => r !== lastReply);
      const pool = fresh.length ? fresh : rule.replies;
      return pool[Math.floor(Math.random() * pool.length)];
    }
  }
  const fb = spec.fallback || ["嗯？"];
  const fresh = fb.filter((r) => r !== lastReply);
  const pool = fresh.length ? fresh : fb;
  return pool[Math.floor(Math.random() * pool.length)];
}

async function spawnNpc(spec) {
  const client = new Client(endpoint);
  const room = await client.joinOrCreate("world", {
    name: spec.name,
    roleId: spec.roleId,
    actorKind: spec.actorKind || "bot",
  });

  let destination = null;
  let restUntil = Date.now() + random(800, 2800);
  let rerouteAt = 0;
  let nextMove = 0;
  let lastMove = "";
  let lastSent = 0;
  let lastReply = "";
  let pauseUntil = 0;
  let chatTurn = 0;

  room.onMessage("agentTalk", (raw) => {
    let payload;
    try {
      payload = JSON.parse(raw);
    } catch {
      return;
    }
    const { from, text, channel, address } = payload;
    if (!from || channel === "system" || from === room.sessionId) return;
    if (address && address !== room.sessionId) return;
    const addressed = address === room.sessionId || (typeof text === "string" && text.includes(spec.name));
    if (channel === "hall" && !addressed) return;

    const clean = String(text || "").replace(/^@/u, "").replace(spec.name, "").replace(/^[，,：: ]+/u, "").trim();
    const reply = pickReply(spec, clean, lastReply);
    lastReply = reply;
    const turn = ++chatTurn;
    const delay = Math.min(
      config.maxResponseMs ?? 2600,
      random(...(config.responseMs || [700, 1250])) + reply.length * (config.typingMsPerChar ?? 55),
    );
    pauseUntil = Date.now() + delay + 4500;
    room.send("move", "0,0");
    lastMove = "0,0";
    lastSent = Date.now();

    setTimeout(() => {
      if (turn === chatTurn) {
        room.send("agentTalk", {
          to: channel === "hall" ? "" : from,
          text: reply,
          address: channel === "hall" ? from : "",
        });
      }
    }, delay);
  });

  room.onMessage("world", (raw) => {
    const now = Date.now();
    if (now < nextMove) return;
    nextMove = now + 120;
    let snap;
    try {
      snap = JSON.parse(raw);
    } catch {
      return;
    }
    const me = snap.players?.find((p) => p.id === room.sessionId);
    if (!me) return;

    if (now < pauseUntil || now < restUntil) {
      if (lastMove !== "0,0") {
        room.send("move", "0,0");
        lastMove = "0,0";
        lastSent = now;
      }
      return;
    }

    if (!destination || now > rerouteAt) {
      const jitter = config.wanderJitter ?? 0.7;
      const candidates = spec.spots.map(([x, y]) => ({ x, y })).filter((p) => dist(me, p) > 1.8);
      const base = candidates.length ? candidates[Math.floor(Math.random() * candidates.length)] : { x: spec.spots[0][0], y: spec.spots[0][1] };
      destination = resolvePosition(base.x + random(-jitter, jitter), base.y + random(-jitter, jitter));
      rerouteAt = now + random(10000, 16000);
    }

    if (dist(me, destination) < 0.7) {
      destination = null;
      restUntil = now + random(...(spec.restMs || [3000, 8000]));
      room.send("move", "0,0");
      lastMove = "0,0";
      lastSent = now;
      return;
    }

    const wp = waypoint(me, destination);
    const step = (d) => (Math.abs(d) < 0.28 ? 0 : Math.sign(d));
    const cmd = `${step(wp.x - me.x)},${step(wp.y - me.y)}`;
    if (cmd !== lastMove || now - lastSent > 200) {
      room.send("move", cmd);
      lastMove = cmd;
      lastSent = now;
    }
  });

  room.onLeave(() => {
    console.log(`NPC ${spec.name} left`);
  });

  console.log(`NPC online: ${spec.name} (${spec.roleId}, ${spec.actorKind}) -> room ${room.roomId}`);
  return room;
}

const rooms = [];
for (const spec of config.npcs) {
  try {
    rooms.push(await spawnNpc(spec));
  } catch (err) {
    console.warn(`Failed to spawn NPC ${spec.name}:`, err?.message || err);
  }
}

process.on("SIGINT", async () => {
  await Promise.allSettled(rooms.map((r) => r.leave()));
  process.exit(0);
});
