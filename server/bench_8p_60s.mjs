import { Client } from "@colyseus/sdk";
import assert from "node:assert/strict";
import { performance } from "node:perf_hooks";
import { setTimeout as delay } from "node:timers/promises";

const host = process.env.HOST || "127.0.0.1";
const port = process.env.PORT || "2581";
const endpoint = process.env.WS_URL || `ws://${host}:${port}`;
const durationMs = Number(process.env.DURATION_MS || 60000);

function quantile(sorted, q) {
  if (sorted.length === 0) return 0;
  const idx = Math.min(sorted.length - 1, Math.floor((sorted.length - 1) * q));
  return sorted[idx];
}

function summarizeClient(rec) {
  const sorted = [...rec.intervals].sort((a, b) => a - b);
  const sum = rec.intervals.reduce((a, b) => a + b, 0);
  const elapsedSec = rec.elapsedMs / 1000;
  const hz = elapsedSec > 0 ? rec.intervals.length / elapsedSec : 0;
  const minBytes = rec.bytes.length ? Math.min(...rec.bytes) : 0;
  const maxBytes = rec.bytes.length ? Math.max(...rec.bytes) : 0;
  const avgBytes = rec.bytes.length
    ? rec.bytes.reduce((a, b) => a + b, 0) / rec.bytes.length
    : 0;
  return {
    seat: rec.seat,
    name: rec.name,
    actorKind: rec.actorKind,
    roleId: rec.roleId,
    frames: rec.frames,
    hz: Number(hz.toFixed(2)),
    minMs: Number((sorted[0] ?? 0).toFixed(2)),
    avgMs: Number((rec.intervals.length ? sum / rec.intervals.length : 0).toFixed(2)),
    p50Ms: Number(quantile(sorted, 0.5).toFixed(2)),
    p95Ms: Number(quantile(sorted, 0.95).toFixed(2)),
    p99Ms: Number(quantile(sorted, 0.99).toFixed(2)),
    maxMs: Number((sorted.at(-1) ?? 0).toFixed(2)),
    lt25: rec.intervals.filter((x) => x < 25).length,
    gt150: rec.intervals.filter((x) => x > 150).length,
    minBytes,
    avgBytes: Number(avgBytes.toFixed(1)),
    maxBytes,
    versionMin: rec.versionMin,
    versionMax: rec.versionMax,
    monotonicViolations: rec.monotonicViolations,
    errors: rec.errors,
    disconnects: rec.disconnects,
  };
}

function checkCrossClientConsistency(records) {
  // Compare every stateVersion observed by >= 2 clients: payload digest must match identically
  const byVersion = new Map();
  let sharedComparisons = 0;
  let mismatches = 0;
  for (const rec of records) {
    for (const [ver, digest] of rec.versionDigests.entries()) {
      const existing = byVersion.get(ver);
      if (existing === undefined) {
        byVersion.set(ver, digest);
      } else {
        sharedComparisons += 1;
        if (existing !== digest) mismatches += 1;
      }
    }
  }
  return { uniqueVersions: byVersion.size, sharedComparisons, mismatches };
}

function makeDigest(snap) {
  const ps = snap.players
    .map((p) => `${p.id}:${p.seatIndex}:${p.x},${p.y}:${p.inReadyZone?1:0}:${p.ready?1:0}:${p.readySeatIndex}`)
    .join("|");
  return `${snap.phase}|${snap.townCount}|${snap.readyCount}|${snap.readySeats.join(",")}|${ps}`;
}

async function runPhase(label, rooms, phaseDurationMs, onActiveTick) {
  const records = rooms.map((r, idx) => ({
    seat: idx,
    name: r._meta.name,
    actorKind: r._meta.actorKind,
    roleId: r._meta.roleId,
    frames: 0,
    lastAt: 0,
    intervals: [],
    bytes: [],
    versionMin: Infinity,
    versionMax: -Infinity,
    lastVersion: -1,
    monotonicViolations: 0,
    versionDigests: new Map(),
    errors: r._errors,
    disconnects: r._disconnects,
    elapsedMs: 0,
  }));

  let collecting = true;
  const startAt = performance.now();

  const handlers = rooms.map((r, idx) => {
    const rec = records[idx];
    return (json) => {
      if (!collecting) return;
      const now = performance.now();
      const b = Buffer.byteLength(json, "utf8");
      const snap = JSON.parse(json);
      rec.frames += 1;
      rec.bytes.push(b);
      if (rec.lastAt > 0) {
        rec.intervals.push(now - rec.lastAt);
      }
      rec.lastAt = now;
      const v = snap.stateVersion;
      if (v < rec.versionMin) rec.versionMin = v;
      if (v > rec.versionMax) rec.versionMax = v;
      if (rec.lastVersion !== -1 && v < rec.lastVersion) {
        rec.monotonicViolations += 1;
      }
      rec.lastVersion = v;
      if (!rec.versionDigests.has(v)) {
        rec.versionDigests.set(v, makeDigest(snap));
      }
    };
  });

  rooms.forEach((r, i) => {
    r._benchHandler = handlers[i];
  });

  let stopDriver = false;
  const driverPromise = onActiveTick
    ? (async () => {
        let step = 0;
        while (!stopDriver) {
          onActiveTick(rooms, step++);
          await delay(100);
        }
      })()
    : Promise.resolve();

  while (performance.now() - startAt < phaseDurationMs) {
    await delay(100);
  }
  stopDriver = true;
  await driverPromise;
  const endAt = performance.now();
  collecting = false;
  rooms.forEach((r) => {
    r._benchHandler = null;
  });
  for (const rec of records) {
    rec.elapsedMs = endAt - startAt;
    rec.errors = rooms[rec.seat]._errors;
    rec.disconnects = rooms[rec.seat]._disconnects;
  }

  const summaries = records.map(summarizeClient);
  const consistency = checkCrossClientConsistency(records);
  return {
    label,
    elapsedMs: Number((endAt - startAt).toFixed(1)),
    consistency,
    clients: summaries,
  };
}

const specs = [
  { name: "Human_0", roleId: "boy", actorKind: "human" },
  { name: "Human_1", roleId: "girl", actorKind: "human" },
  { name: "Bot_2", roleId: "boy", actorKind: "bot" },
  { name: "Agent_3", roleId: "girl", actorKind: "agent" },
  { name: "Human_4", roleId: "boy", actorKind: "human" },
  { name: "Bot_5", roleId: "girl", actorKind: "bot" },
  { name: "Agent_6", roleId: "boy", actorKind: "agent" },
  { name: "Human_7", roleId: "girl", actorKind: "human" },
];

const rooms = [];
try {
  const c0 = await new Client(endpoint).joinOrCreate("world", specs[0]);
  rooms.push(c0);
  for (let i = 1; i < specs.length; i++) {
    rooms.push(await new Client(endpoint).joinById(c0.roomId, specs[i]));
  }

  rooms.forEach((r, i) => {
    r._meta = specs[i];
    r._errors = 0;
    r._disconnects = 0;
    r._lastWorld = null;
    r._benchHandler = null;
    r.onError(() => {
      r._errors += 1;
    });
    r.onLeave(() => {
      r._disconnects += 1;
    });
    r.onMessage("world", (json) => {
      r._lastWorld = JSON.parse(json);
      if (r._benchHandler) r._benchHandler(json);
    });
    r.onMessage("readyNotice", () => {});
    r.onMessage("actionAck", () => {});
    r.onMessage("landmarkInteract", () => {});
  });

  // Wait until all 8 observe townCount === 8 and stabilize
  for (let i = 0; i < 100; i++) {
    if (rooms.every((r) => r._lastWorld?.townCount === 8)) break;
    await delay(50);
  }
  assert.ok(rooms.every((r) => r._lastWorld?.townCount === 8), "all 8 clients joined");
  await delay(300);

  // Phase 1: 60s stationary
  const stationary = await runPhase("stationary", rooms, durationMs, null);

  // Phase 2: 60s 8-player concurrent movement (obstacle bypass, edge slides, north-gate ready contention)
  const movePatterns = [
    ["1,1", "1,1", "0,1", "1,0", "-1,-1", "-1,0"],  // heads toward tree/north gate & back
    ["1,1", "1,0", "1,1", "0,1", "-1,-1", "0,-1"],
    ["1,1", "0,1", "1,1", "-1,0", "-1,-1", "1,-1"],
    ["-1,0", "0,-1", "1,0", "0,1", "1,1", "-1,-1"], // boundary clamp + southwest patrol
    ["1,0", "1,0", "0,1", "0,1", "-1,0", "0,-1"],   // cabin/coffee_shop skirt
    ["0,1", "1,0", "0,-1", "-1,0", "1,1", "-1,1"],
    ["-1,-1", "1,0", "0,1", "1,1", "-1,0", "0,-1"],
    ["1,-1", "0,1", "-1,1", "1,0", "0,-1", "-1,0"],
  ];

  const moving = await runPhase("concurrent_move", rooms, durationMs, (rs, step) => {
    const phaseIdx = Math.floor(step / 25) % 6; // switch direction every 2.5s
    for (let i = 0; i < rs.length; i++) {
      // First 3 clients drive steadily toward north gate for first 25s, then patrol & toggle ready!
      if (i < 3 && step < 240) {
        const me = rs[i]._lastWorld?.players?.find((p) => p.id === rs[i].sessionId);
        if (me) {
          const target = i === 0 ? [8.5, 9.5] : i === 1 ? [9.5, 8.5] : [9.0, 9.0];
          const wp =
            me.x < -2 && me.y < 1
              ? i === 1
                ? [3, -1]
                : [-1, 3]
              : target;
          const ex = wp[0] - me.x;
          const ey = wp[1] - me.y;
          if (Math.hypot(ex, ey) <= 0.45) {
            rs[i].send("move", "0,0");
            if (step % 15 === i * 5) {
              rs[i].send("setReady", { ready: !me.ready });
            }
          } else {
            const dx = Math.abs(ex) > 0.15 ? Math.sign(ex) : 0;
            const dy = Math.abs(ey) > 0.15 ? Math.sign(ey) : 0;
            rs[i].send("move", `${dx},${dy}`);
          }
          continue;
        }
      }
      if (i < 3 && step >= 240 && step % 20 === i * 6) {
        const me = rs[i]._lastWorld?.players?.find((p) => p.id === rs[i].sessionId);
        if (me?.inReadyZone) {
          rs[i].send("setReady", { ready: !me.ready });
        }
      }
      rs[i].send("move", movePatterns[i][phaseIdx]);
    }
  });

  // Stop movement
  rooms.forEach((r) => r.send("move", "0,0"));

  // Assertions
  for (const c of stationary.clients) {
    assert.equal(c.versionMin, c.versionMax, `stationary client ${c.seat} stateVersion must stay constant`);
    assert.equal(c.monotonicViolations, 0);
    assert.equal(c.errors, 0);
    assert.equal(c.disconnects, 0);
    assert.ok(c.maxBytes < 4096, `stationary client ${c.seat} maxBytes ${c.maxBytes} < 4096`);
    assert.ok(c.hz >= 19.0 && c.hz <= 21.0, `stationary client ${c.seat} hz=${c.hz} in [19,21]`);
  }
  assert.equal(stationary.consistency.mismatches, 0, "stationary cross-8-client version consistency 0 mismatches");

  for (const c of moving.clients) {
    assert.ok(c.versionMax > c.versionMin, `moving client ${c.seat} stateVersion must advance`);
    assert.equal(c.monotonicViolations, 0);
    assert.equal(c.errors, 0);
    assert.equal(c.disconnects, 0);
    assert.ok(c.maxBytes < 4096, `moving client ${c.seat} maxBytes ${c.maxBytes} < 4096`);
    assert.ok(c.hz >= 19.0 && c.hz <= 21.0, `moving client ${c.seat} hz=${c.hz} in [19,21]`);
  }
  assert.equal(moving.consistency.mismatches, 0, "moving cross-8-client version consistency 0 mismatches");

  const report = {
    roomId: c0.roomId,
    endpoint,
    durationMs,
    stationary,
    moving,
  };
  console.log(JSON.stringify(report, null, 2));
} finally {
  await Promise.all(rooms.map((r) => r.leave().catch(() => {})));
}
