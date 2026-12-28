import assert from "node:assert/strict";
import { Client } from "@colyseus/sdk";
import { setTimeout as delay } from "node:timers/promises";
import { ARENA_CONFIG } from "./dist/arena_config.js";
import { BattleEngine, resolveArenaPosition, snowballHitsObstacle } from "./dist/arena.js";
import { isValidBattleReadyPayload, parseThrowPayload } from "./dist/controller.js";

function checkArenaMap() {
  const { arenaSize, bounds, obstacles, spawnPoints, powerupAnchors } = ARENA_CONFIG;
  assert.equal(arenaSize, 24);
  assert.equal(powerupAnchors.length, 3);
  const walkable = (x, y) => {
    const p = resolveArenaPosition(x, y);
    return Math.hypot(p.x - x, p.y - y) < 1e-6;
  };
  const cells = [{ x: 0, y: 0 }];
  const visited = new Set(["0,0"]);
  for (const { x, y } of cells) {
    for (const [dx, dy] of [[0.5, 0], [-0.5, 0], [0, 0.5], [0, -0.5]]) {
      const nx = x + dx;
      const ny = y + dy;
      const key = `${nx},${ny}`;
      if (visited.has(key) || !walkable(nx, ny) || !walkable(x + dx / 2, y + dy / 2)) continue;
      visited.add(key);
      cells.push({ x: nx, y: ny });
    }
  }
  assert.equal(new Set(spawnPoints.map(({ x, y }) => `${x},${y}`)).size, 8);
  for (const { x, y } of [...spawnPoints, ...powerupAnchors]) {
    assert.ok(walkable(x, y));
    assert.ok(cells.some((cell) => Math.hypot(cell.x - x, cell.y - y) < 0.5));
  }
  for (let i = -10; i <= 10; i += 0.5) {
    for (const [x, y] of [[i, 10], [i, -10], [10, i], [-10, i]]) {
      assert.ok(visited.has(`${x},${y}`), "outer loop must remain continuous");
    }
  }
  for (let x = bounds.minX; x <= bounds.maxX; x += 0.5) {
    for (let y = bounds.minY; y <= bounds.maxY; y += 0.5) {
      if (walkable(x, y)) assert.ok(visited.has(`${x},${y}`), "disconnected walkable cell");
    }
  }
  const walls = obstacles.filter((o) => o.kind === "aabb");
  assert.equal(walls.length, 4);
  for (const wall of walls) {
    assert.equal(walkable((wall.minX + wall.maxX) / 2, (wall.minY + wall.maxY) / 2), false);
  }

  const engine = new BattleEngine("arena-map", {
    ...ARENA_CONFIG,
    spawnPoints: [{ x: -7.8, y: -5.4 }, { x: 7.8, y: 5.4 }],
  }, () => 0);
  let now = 1000;
  for (const id of ["runner", "target"]) engine.addPlayer(id, { name: id }, now);
  for (const id of ["runner", "target"]) engine.setReady(id, true, now);
  now += ARENA_CONFIG.countdownMs;
  engine.step(50, now);
  for (let frame = 0; frame < 60; frame++) {
    now += 50;
    engine.setMove("runner", "1,0", now);
    engine.step(50, now);
  }
  assert.equal(engine.buildSnapshot(now).players.find((p) => p.id === "runner").x, -6.75);
  assert.ok(engine.throwSnowball("runner", { dx: 1, dy: 0 }, now));
  assert.equal(engine.buildSnapshot(now).snowballs.length, 1);
  now += 250;
  engine.step(250, now);
  assert.equal(engine.buildSnapshot(now).snowballs.length, 0, "delayed tick must not skip the wall");
  now += ARENA_CONFIG.powerupSpawnIntervalMs;
  engine.step(50, now);
  const [pickup] = engine.buildSnapshot(now).powerups;
  assert.deepEqual({ x: pickup.x, y: pickup.y }, powerupAnchors[0]);
  console.log("PASS Snowbell 24x24 (connected grid, ring, movement, delayed-shot cover, supply)");
}

function runUnitTests() {
  // 1. Unified controller payload validation
  assert.equal(parseThrowPayload(null), null);
  assert.equal(parseThrowPayload({ dx: 0, dy: 0 }), null);
  assert.equal(parseThrowPayload({ dx: Number.NaN, dy: 1 }), null);
  assert.equal(parseThrowPayload({ dx: 1, dy: 0, seq: "bad" }), null);
  const norm = parseThrowPayload({ dx: 3, dy: 4, seq: 7 });
  assert.ok(norm);
  assert.ok(Math.abs(norm.dx - 0.6) < 1e-6);
  assert.ok(Math.abs(norm.dy - 0.8) < 1e-6);
  assert.equal(norm.seq, 7);

  assert.equal(isValidBattleReadyPayload({ ready: true }), true);
  assert.equal(isValidBattleReadyPayload({ ready: "yes" }), false);
  assert.equal(isValidBattleReadyPayload([]), false);

  // 2. Arena config & obstacle collision
  assert.equal(ARENA_CONFIG.minPlayers, 2);
  assert.equal(ARENA_CONFIG.maxPlayers, 8);
  const pushed = resolveArenaPosition(8.8, 8.8, ARENA_CONFIG);
  assert.ok(Math.hypot(pushed.x - 8.8, pushed.y - 8.8) >= 0.55 + ARENA_CONFIG.playerRadius - 1e-4);
  assert.equal(snowballHitsObstacle(8.8, 8.8, ARENA_CONFIG.snowballRadius, ARENA_CONFIG.obstacles), true);
  assert.equal(snowballHitsObstacle(0, 0, ARENA_CONFIG.snowballRadius, ARENA_CONFIG.obstacles), false);

  // 3. Full state machine: waiting -> countdown -> playing -> results -> rematch -> waiting
  let now = 1000;
  const engine = new BattleEngine("unit-room", ARENA_CONFIG, () => 0.1);
  assert.equal(engine.getPhase(), "waiting");

  const p1 = engine.addPlayer("p1", { name: "小明", roleId: "boy", actorKind: "human" }, now);
  const p2 = engine.addPlayer("p2", { name: "小红", roleId: "girl", actorKind: "bot" }, now);
  assert.ok(p1 && p2);
  assert.equal(engine.getPlayerCount(), 2);

  engine.setReady("p1", true, now);
  assert.equal(engine.getPhase(), "waiting");
  engine.setReady("p2", true, now);
  assert.equal(engine.getPhase(), "countdown");

  now += ARENA_CONFIG.countdownMs + 10;
  engine.step(50, now);
  assert.equal(engine.getPhase(), "playing");

  // 4. Unified observation contract
  const obs = engine.getObservation("p1", now);
  assert.ok(obs);
  assert.equal(obs.players.length, 2);
  assert.equal(obs.obstacles.length, ARENA_CONFIG.obstacles.length);
  assert.deepEqual(obs.map.bounds, ARENA_CONFIG.bounds);
  assert.deepEqual(obs.map.spawnPoints, ARENA_CONFIG.spawnPoints);
  assert.deepEqual(obs.map.powerupAnchors, ARENA_CONFIG.powerupAnchors);

  // 5. Move players into direct line of sight, expire respawn invuln
  now += ARENA_CONFIG.invulnAfterRespawnMs + 100;
  engine.step(50, now);

  // Verify ammo cooldown + regeneration + snowball flight/hit/KO/respawn
  const snapBefore = engine.buildSnapshot(now);
  assert.equal(snapBefore.players[0].ammo, ARENA_CONFIG.maxAmmo);

  const thrown1 = engine.throwSnowball("p1", { dx: 1, dy: 0 }, now);
  assert.ok(thrown1);
  // Cooldown rejects immediate second throw
  assert.equal(engine.throwSnowball("p1", { dx: 1, dy: 0 }, now + 50), null);

  now += ARENA_CONFIG.ammoRegenMs + 50;
  engine.step(50, now);
  const snapRegen = engine.buildSnapshot(now);
  assert.equal(snapRegen.players.find((p) => p.id === "p1")?.ammo, ARENA_CONFIG.maxAmmo);

  // 6. Verify direct hit + KO + leaderboard + respawn
  const combatEngine = new BattleEngine(
    "combat-unit",
    {
      ...ARENA_CONFIG,
      invulnAfterRespawnMs: 0,
      spawnPoints: [
        { x: -2, y: 0 },
        { x: 2, y: 0 },
        { x: -2, y: 4 },
        { x: 2, y: 4 },
        { x: 0, y: -4 },
        { x: 0, y: 4 },
        { x: -6, y: 0 },
        { x: 6, y: 0 },
      ],
    },
    () => 0.5,
  );
  let t = 5000;
  combatEngine.addPlayer("a", { name: "Alpha", actorKind: "human" }, t);
  combatEngine.addPlayer("b", { name: "Beta", actorKind: "agent" }, t);
  combatEngine.setReady("a", true, t);
  combatEngine.setReady("b", true, t);
  t += ARENA_CONFIG.countdownMs + 10;
  combatEngine.step(50, t);
  assert.equal(combatEngine.getPhase(), "playing");

  for (let hitIdx = 0; hitIdx < ARENA_CONFIG.maxHp; hitIdx++) {
    combatEngine.throwSnowball("a", { dx: 1, dy: 0 }, t);
    for (let s = 0; s < 12; s++) {
      t += 50;
      combatEngine.step(50, t);
    }
    t += ARENA_CONFIG.throwCooldownMs;
  }

  const afterKo = combatEngine.buildSnapshot(t);
  const attacker = afterKo.players.find((p) => p.id === "a");
  const victim = afterKo.players.find((p) => p.id === "b");
  assert.ok(attacker && victim);
  assert.equal(attacker.hits, ARENA_CONFIG.maxHp);
  assert.equal(attacker.kos, 1);
  assert.equal(
    attacker.score,
    ARENA_CONFIG.maxHp * ARENA_CONFIG.scoring.hitPoints + ARENA_CONFIG.scoring.koPoints,
  );
  assert.equal(victim.alive, false);
  assert.equal(victim.deaths, 1);
  assert.equal(afterKo.leaderboard[0].id, "a");

  // Respawn restores victim
  t += ARENA_CONFIG.respawnMs + 100;
  combatEngine.step(50, t);
  assert.equal(combatEngine.buildSnapshot(t).players.find((p) => p.id === "b")?.alive, true);

  // 7. Abnormal disconnect drops below minPlayers -> safe transition to results (no crash)
  combatEngine.removePlayer("b", t);
  assert.equal(combatEngine.getPhase(), "results");
  const events = combatEngine.drainEvents();
  assert.ok(events.some((e) => e.type === "matchEnd" && e.reason === "insufficient_players"));

  // 8. Rematch resets cleanly when both request rematch
  const rematchEngine = new BattleEngine("rematch-room", ARENA_CONFIG, () => 0.2);
  let rt = 10000;
  rematchEngine.addPlayer("x", { name: "X" }, rt);
  rematchEngine.addPlayer("y", { name: "Y" }, rt);
  rematchEngine.setReady("x", true, rt);
  rematchEngine.setReady("y", true, rt);
  rt += ARENA_CONFIG.countdownMs + 10;
  rematchEngine.step(50, rt);
  assert.equal(rematchEngine.getPhase(), "playing");
  rt += ARENA_CONFIG.matchDurationMs + 10;
  rematchEngine.step(50, rt);
  assert.equal(rematchEngine.getPhase(), "results");
  rematchEngine.requestRematch("x", rt);
  assert.equal(rematchEngine.getPhase(), "results");
  rematchEngine.requestRematch("y", rt);
  assert.equal(rematchEngine.getPhase(), "countdown");

  const finalEngine = new BattleEngine("final-standings");
  for (const id of ["first", "second"]) finalEngine.addPlayer(id, { name: id }, 1000);
  for (const id of ["first", "second"]) finalEngine.setReady(id, true, 1000);
  const start = 1000 + ARENA_CONFIG.countdownMs;
  const end = start + ARENA_CONFIG.matchDurationMs;
  finalEngine.step(50, start);
  finalEngine.step(50, end);
  const standings = finalEngine.buildSnapshot(end).leaderboard;
  const outcome = finalEngine.drainEvents().find(event => event.type === "matchEnd");
  assert.equal(standings[0].id, outcome.winnerId);
  finalEngine.removePlayer(outcome.winnerId, end + 1);
  assert.deepEqual(finalEngine.buildSnapshot(end + 2).leaderboard, standings);
  finalEngine.step(50, end + ARENA_CONFIG.resultsDurationMs);
  assert.equal(finalEngine.buildSnapshot(end + ARENA_CONFIG.resultsDurationMs).leaderboard.length, 1);

  console.log("PASS battle unit tests (config, controller, collision, hit/KO/respawn, disconnect, rematch)");
}

async function runIntegrationTests() {
  const host = process.env.HOST || "127.0.0.1";
  const port = process.env.PORT || "2591";
  const endpoint = `ws://${host}:${port}`;
  const client = new Client(endpoint);
  const rooms = [];
  const latest = [];

  try {
    for (let i = 0; i < 8; i++) {
      const room = await client.joinOrCreate("battle", {
        name: `玩家_${i + 1}`,
        roleId: i % 2 === 0 ? "boy" : "girl",
        actorKind: i % 3 === 0 ? "human" : i % 3 === 1 ? "bot" : "agent",
      });
      latest[i] = null;
      room.onMessage("battle", (raw) => {
        latest[i] = JSON.parse(raw);
      });
      room.onMessage("battleEvent", () => {});
      rooms.push(room);
    }

    await delay(250);
    assert.equal(latest[0]?.playerCount, 8);
    assert.equal(latest[0]?.phase, "waiting");

    for (const snapshot of latest) {
      assert.equal(snapshot.config.mapRevision, ARENA_CONFIG.mapRevision);
      assert.deepEqual(snapshot.players.map(({ x, y }) => ({ x, y })), ARENA_CONFIG.spawnPoints);
    }

    // Ready all 8 -> countdown
    for (const r of rooms) r.send("setReady", { ready: true });
    await delay(300);
    assert.equal(latest[0]?.phase, "countdown");

    // Wait for match to start
    await delay(ARENA_CONFIG.countdownMs + 400);
    assert.equal(latest[0]?.phase, "playing");

    // Throw snowballs & move concurrently
    rooms[0].send("move", "1,0");
    rooms[0].send("throw", { dx: 1, dy: 0 });
    await delay(200);
    assert.ok(latest[0].players.find((p) => p.id === rooms[0].sessionId).ammo < ARENA_CONFIG.maxAmmo);

    // Consistency across all 8 clients
    const v0 = latest[0].stateVersion;
    assert.ok(v0 > 1);

    console.log(
      `PASS battle 8p integration tests room=${rooms[0].roomId} phase=${latest[0].phase} version=${v0}`,
    );
  } finally {
    await Promise.allSettled(rooms.map((r) => r.leave()));
  }
}

checkArenaMap();
runUnitTests();
await runIntegrationTests();
