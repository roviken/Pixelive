import { Client } from "@colyseus/sdk";
import assert from "node:assert/strict";
import { setTimeout as delay } from "node:timers/promises";
import { runTickRegressionTests } from "./tick_regression.mjs";
import {
  ACTION_COOLDOWN_MS,
  BOUND_HALF,
  INTERACT_COOLDOWN_MS,
  LANDMARKS,
  MAP_CONFIG,
  MAX_TOWN_CLIENTS,
  MAX_WORLD_BYTES,
  MIN_SPAWN_DISTANCE,
  OBSTACLES,
  PLAYER_RADIUS,
  READY_ZONE,
  SEAT_SPAWN_POINTS,
  WORLD_FEATURES,
  allocateReadySeat,
  allocateSeat,
  computeReadyState,
  createSeatTable,
  evaluateActionStub,
  evaluateInteract,
  isInReadyZone,
  isSetReadyPayload,
  normalizeActorKind,
  normalizeName,
  normalizeAppearance,
  normalizeRoleId,
  parseActionPayload,
  parseInteractPayload,
  parseMoveInput,
  pickSpawnPoint,
  projectIso,
  releaseReadySeat,
  releaseSeat,
  resolvePosition,
  stepPlayerPosition,
} from "./dist/plaza.js";

const host = process.env.HOST || "127.0.0.1";
const port = process.env.PORT || "2567";
const endpoint = process.env.WS_URL || process.env.ENDPOINT || `ws://${host}:${port}`;

const NEAR = 1e-3;

function assertNear(actual, expected, eps = NEAR, msg) {
  assert.ok(
    Math.abs(actual - expected) <= eps,
    `${msg ? msg + ": " : ""}expected ${actual} to be within ${eps} of ${expected}`,
  );
}

function minDistanceToObstacle(x, y, obs) {
  if (obs.kind === "circle") {
    return Math.hypot(x - obs.x, y - obs.y) - obs.radius;
  }
  const nx = Math.max(obs.minX, Math.min(obs.maxX, x));
  const ny = Math.max(obs.minY, Math.min(obs.maxY, y));
  const inside = x >= obs.minX && x <= obs.maxX && y >= obs.minY && y <= obs.maxY;
  const dist = Math.hypot(x - nx, y - ny);
  return inside ? -dist : dist;
}

function walkSteps(start, dx, dy, steps, dtMs = 50) {
  let pos = { ...start };
  const trace = [pos];
  for (let i = 0; i < steps; i++) {
    pos = stepPlayerPosition(pos.x, pos.y, dx, dy, dtMs);
    trace.push(pos);
  }
  return { end: pos, trace };
}

function runUnitTests() {
  // 1. Map, capacity, features, landmarks & projection formula sanity
  assert.equal(MAX_TOWN_CLIENTS, 8);
  assert.equal(MAP_CONFIG.size, 32);
  assertNear(MAP_CONFIG.bounds.minX, -15.65, 1e-9);
  assertNear(MAP_CONFIG.bounds.maxX, 15.65, 1e-9);
  assert.equal(OBSTACLES.length, 8);
  assert.equal(LANDMARKS.length, 7);
  assert.deepEqual(
    LANDMARKS.map((l) => l.id),
    ["central_tree", "cabin", "gift_stall", "post_office", "candy_house", "coffee_shop", "north_gate"],
  );
  assert.deepEqual(WORLD_FEATURES, { snowballCombat: false, aiAgents: false });
  assert.deepEqual(projectIso(4, 2), { u: 1, v: 1.5 });
  assert.deepEqual(READY_ZONE, {
    shape: "iso_band",
    absDiffMax: 3,
    minSum: 16,
    maxSum: 21,
    minX: 6.5,
    maxX: 12,
    minY: 6.5,
    maxY: 12,
  });

  // 2. Name (Han + ASCII whitelist, Unicode code-point truncation, control/markup/fallback), roleId, actorKind, move, setReady, interact, action validation
  // Existing ASCII compatibility
  assert.equal(normalizeName("Alice_01-ok", "abcd1234"), "Alice_01-ok");
  assert.equal(normalizeName("Alice_01-test", "abcd1234"), "Alice_01-tes");
  assert.equal(normalizeName("Alice_01-xyz!@#EXTRA", "abcd1234"), "Alice_01-xyz");
  assert.equal(normalizeName("", "abcd1234"), "Guest-abcd");
  assert.equal(normalizeName("!!!", "wxyz9999"), "Guest-wxyz");
  // Pure Han & exact 12 Han characters
  assert.equal(normalizeName("小明", "abcd1234"), "小明");
  assert.equal(normalizeName("圣诞小镇玩家", "abcd1234"), "圣诞小镇玩家");
  assert.equal(normalizeName("一二三四五六七八九十甲乙", "abcd1234"), "一二三四五六七八九十甲乙");
  // Mixed Han + ASCII
  assert.equal(normalizeName("圣诞Boy_01-雪", "abcd1234"), "圣诞Boy_01-雪");
  assert.equal(normalizeName("Player小明123", "abcd1234"), "Player小明123");
  // Over-length Han & mixed truncation by Unicode code points (including CJK Extension B surrogate pairs)
  assert.equal(normalizeName("一二三四五六七八九十甲乙丙丁", "abcd1234"), "一二三四五六七八九十甲乙");
  assert.equal(normalizeName("圣诞Boy_01-雪人小镇居民", "abcd1234"), "圣诞Boy_01-雪人小");
  const extBName = normalizeName("一二三四五六七八九十甲\u{20000}乙", "abcd1234");
  assert.equal(extBName, "一二三四五六七八九十甲\u{20000}", "Extension B Han surrogate pair must not be split");
  assert.equal(Array.from(extBName).length, 12, "truncated strictly to 12 Unicode code points");
  assert.equal(extBName.isWellFormed(), true, "no lone UTF-16 surrogates produced");
  const loneSurrogateCleaned = normalizeName("\uD840小明\uDC00", "abcd1234");
  assert.equal(loneSurrogateCleaned, "小明", "lone surrogate inputs stripped cleanly");
  assert.equal(loneSurrogateCleaned.isWellFormed(), true);
  // Control chars, zero-width/BiDi chars, HTML/script markup stripping & fallback
  assert.equal(
    normalizeName("\u0000\n\r\t\u001b\u007f\u200b\u202e圣诞小明\u200b", "abcd1234"),
    "圣诞小明",
  );
  const scriptClean = normalizeName("<script>小明</script>", "abcd1234");
  assert.equal(scriptClean, "script小明scri");
  assert.ok(!/[<>"'&/\\;`]/.test(scriptClean), "no HTML/markup characters remain");
  const boldClean = normalizeName("<b>圣诞</b>", "abcd1234");
  assert.equal(boldClean, "b圣诞b");
  assert.ok(!/[<>"'&/\\;`]/.test(boldClean));
  // Pure invalid / punctuation / emoji / non-string fallbacks
  for (const invalidRaw of [
    "<>!\"'&/\\;`",
    "   \t\r\n",
    "\u0000\u001b\u200b\u202e",
    "🎄❄️☃️",
    "，。！？（）【】",
    null,
    undefined,
    123,
    {},
    [],
  ]) {
    assert.equal(normalizeName(invalidRaw, "ef901234"), "Guest-ef90");
  }
  assert.equal(normalizeRoleId("boy"), "boy");
  assert.equal(normalizeRoleId("girl"), "girl");
  assert.equal(normalizeRoleId("invalid"), "boy");
  assert.equal(normalizeRoleId(undefined), "boy");
  assert.deepEqual(normalizeAppearance("boy", undefined), { roleId: "boy", appearance: "0.0.0.-.-.-.0.-.0.0" });
  assert.deepEqual(normalizeAppearance("girl", undefined), { roleId: "girl", appearance: "1.3.1.0.-.-.0.-.0.-" });
  assert.deepEqual(normalizeAppearance("boy", "0.2.4.1.3.5.2.0.4.1"), {
    roleId: "boy",
    appearance: "0.2.4.1.3.5.2.0.4.1",
  });
  assert.deepEqual(normalizeAppearance("girl", "0.2.4.1.3.5.2.0.4.1"), {
    roleId: "girl",
    appearance: "1.3.1.0.-.-.0.-.0.-",
  }, "male compact look is remapped when joining as girl");
  assert.deepEqual(normalizeAppearance("boy", "0.9.9.9.9.9.9.9.9.9"), {
    roleId: "boy",
    appearance: "0.0.0.-.-.-.0.-.0.-",
  });
  assert.deepEqual(normalizeAppearance("boy", "0.0.0.-.-.-.-.-.-.0"), {
    roleId: "boy",
    appearance: "0.0.0.-.-.-.-.-.-.0",
  }, "coat and shoe may be unequipped");
  assert.equal(normalizeActorKind("human"), "human");
  assert.equal(normalizeActorKind("bot"), "bot");
  assert.equal(normalizeActorKind("agent"), "agent");
  assert.equal(normalizeActorKind("admin"), "human");
  assert.equal(normalizeActorKind(undefined), "human");
  assert.deepEqual(parseMoveInput("1,-1"), { dx: 1, dy: -1 });
  assert.equal(parseMoveInput("999,0"), null);
  assert.equal(parseMoveInput("2,0"), null);
  assert.equal(parseMoveInput("1;0"), null);
  assert.equal(parseMoveInput(""), null);
  assert.equal(parseMoveInput({ x: 1, y: 0 }), null);
  assert.equal(isSetReadyPayload({ ready: true }), true);
  assert.equal(isSetReadyPayload({ ready: false }), true);
  assert.equal(isSetReadyPayload({ ready: "true" }), false);
  assert.equal(isSetReadyPayload(true), false);
  assert.equal(isSetReadyPayload(null), false);
  assert.equal(isSetReadyPayload([]), false);
  assert.deepEqual(parseInteractPayload({ landmarkId: "central_tree" }), { landmarkId: "central_tree" });
  assert.deepEqual(parseInteractPayload({ landmarkId: "cabin", action: "inspect_01" }), {
    landmarkId: "cabin",
    action: "inspect_01",
  });
  assert.equal(parseInteractPayload({ landmarkId: "cabin", action: "bad action!" }), null);
  assert.equal(parseInteractPayload([]), null);
  assert.deepEqual(parseActionPayload({ type: "snowball_throw", dx: 1, dy: -0.5, seq: 3 }), {
    type: "snowball_throw",
    dx: 1,
    dy: -0.5,
    seq: 3,
  });
  assert.equal(parseActionPayload({ type: "snowball_throw", dx: Number.NaN }), null);
  assert.equal(parseActionPayload({ type: "snowball_throw", dy: Number.POSITIVE_INFINITY }), null);
  assert.equal(parseActionPayload([]), null);

  // 3. Geometric assertions for all 8 standard spawn points
  assert.equal(SEAT_SPAWN_POINTS.length, 8);
  const expectedSpawns = [
    { x: -12.5, y: -9.5 },
    { x: -9.5, y: -12.5 },
    { x: -10.5, y: -7.5 },
    { x: -7.5, y: -10.5 },
    { x: -14.5, y: -11.5 },
    { x: -11.5, y: -14.5 },
    { x: -10.5, y: -10.5 },
    { x: -13.5, y: -13.5 },
  ];
  assert.deepEqual(SEAT_SPAWN_POINTS, expectedSpawns);

  for (let i = 0; i < SEAT_SPAWN_POINTS.length; i++) {
    const pt = SEAT_SPAWN_POINTS[i];
    // (1) Inside [-15.65, 15.65]
    assert.ok(pt.x >= -BOUND_HALF && pt.x <= BOUND_HALF, `spawn ${i} x in bounds`);
    assert.ok(pt.y >= -BOUND_HALF && pt.y <= BOUND_HALF, `spawn ${i} y in bounds`);
    // (2) Clear of all 8 obstacles with margin >= playerRadius + 0.05
    for (const obs of OBSTACLES) {
      const dist = minDistanceToObstacle(pt.x, pt.y, obs);
      assert.ok(
        dist >= PLAYER_RADIUS + 0.05 - 1e-9,
        `spawn ${i} (${pt.x},${pt.y}) clear of ${obs.id}: dist=${dist.toFixed(4)} >= ${PLAYER_RADIUS + 0.05}`,
      );
    }
    // (4) Outside north gate ready zone
    assert.equal(isInReadyZone(pt.x, pt.y), false, `spawn ${i} must be outside readyZone`);
  }
  // (3) Pairwise minimum distance >= sqrt(5) - 1e-6 (and >> 2 * playerRadius = 0.7)
  let minPairDist = Infinity;
  for (let i = 0; i < SEAT_SPAWN_POINTS.length; i++) {
    for (let j = i + 1; j < SEAT_SPAWN_POINTS.length; j++) {
      const d = Math.hypot(
        SEAT_SPAWN_POINTS[i].x - SEAT_SPAWN_POINTS[j].x,
        SEAT_SPAWN_POINTS[i].y - SEAT_SPAWN_POINTS[j].y,
      );
      if (d < minPairDist) minPairDist = d;
      assert.ok(
        d >= Math.sqrt(5) - 1e-6,
        `spawn pair (${i},${j}) dist=${d.toFixed(6)} must be >= sqrt(5)`,
      );
      assert.ok(d > MIN_SPAWN_DISTANCE * 3, `spawn pair (${i},${j}) well above 2*playerRadius`);
    }
  }
  assertNear(minPairDist, Math.sqrt(5), 1e-6, "exact minimum spawn spacing");

  // 4. Seat allocation (0..7) without reorder + anti-overlap fallback scan for 8th player
  const seats = createSeatTable(8);
  assert.equal(seats.length, 8);
  for (let i = 0; i < 8; i++) {
    assert.equal(allocateSeat(seats, `P${i}`), i);
  }
  assert.equal(allocateSeat(seats, "P8"), null);
  assert.equal(releaseSeat(seats, "P0", 0), true);
  assert.equal(releaseSeat(seats, "P5", 5), true);
  assert.equal(seats[1], "P1");
  assert.equal(seats[7], "P7");
  assert.equal(allocateSeat(seats, "P9"), 0);
  assert.equal(allocateSeat(seats, "P10"), 5);
  assert.deepEqual(seats, ["P9", "P1", "P2", "P3", "P4", "P10", "P6", "P7"]);

  // Anti-overlap scan: 7 existing players occupy seats 0..6 (with one sitting on seat 7's primary),
  // leaving only seat 3's point free -> 8th player (seatIndex 7) must land on seat 3's point!
  const sevenOccupied = [
    SEAT_SPAWN_POINTS[0],
    SEAT_SPAWN_POINTS[1],
    SEAT_SPAWN_POINTS[2],
    { x: SEAT_SPAWN_POINTS[7].x + 0.1, y: SEAT_SPAWN_POINTS[7].y - 0.1 }, // occupies seat 7 primary
    SEAT_SPAWN_POINTS[4],
    SEAT_SPAWN_POINTS[5],
    SEAT_SPAWN_POINTS[6],
  ];
  const fallback8th = pickSpawnPoint(7, sevenOccupied);
  assert.deepEqual(fallback8th, SEAT_SPAWN_POINTS[3], "8th player scans to sole remaining free spawn point");
  for (const occ of sevenOccupied) {
    assert.ok(
      Math.hypot(fallback8th.x - occ.x, fallback8th.y - occ.y) >= MIN_SPAWN_DISTANCE,
      "8th player fallback point is >= 0.7 from all 7 players",
    );
  }

  // 5. Ready seats isolation (length 2, independent of 8 town seats)
  const readySeats = [null, null];
  assert.deepEqual(computeReadyState(readySeats), { readyCount: 0, phase: "plaza" });
  assert.equal(allocateReadySeat(readySeats, "A"), 0);
  assert.deepEqual(computeReadyState(readySeats), { readyCount: 1, phase: "plaza" });
  assert.equal(allocateReadySeat(readySeats, "A"), 0, "idempotent for existing ready holder");
  assert.equal(allocateReadySeat(readySeats, "B"), 1);
  assert.deepEqual(computeReadyState(readySeats), { readyCount: 2, phase: "ready_complete" });
  assert.equal(allocateReadySeat(readySeats, "C"), null, "3rd player rejected when 2 ready seats full");
  assert.deepEqual(readySeats, ["A", "B"]);
  assert.equal(releaseReadySeat(readySeats, "C", null), false, "spectator release is a strict no-op");
  assert.deepEqual(readySeats, ["A", "B"]);
  assert.equal(releaseReadySeat(readySeats, "A", 0), true);
  assert.deepEqual(readySeats, [null, "B"]);
  assert.deepEqual(computeReadyState(readySeats), { readyCount: 1, phase: "plaza" });
  assert.equal(allocateReadySeat(readySeats, "C"), 0);
  assert.deepEqual(computeReadyState(readySeats), { readyCount: 2, phase: "ready_complete" });
  assert.equal(releaseReadySeat(readySeats, "B", 1), true);
  assert.deepEqual(readySeats, ["C", null]);
  assert.deepEqual(computeReadyState(readySeats), { readyCount: 1, phase: "plaza" });

  // 6. Boundary clamp & diagonal normalization
  const clampedHigh = resolvePosition(50, -50);
  assertNear(clampedHigh.x, BOUND_HALF, 1e-9);
  assertNear(clampedHigh.y, -BOUND_HALF, 1e-9);
  const diag = stepPlayerPosition(-14, -14, 1, 1, 100);
  assertNear(Math.hypot(diag.x - -14, diag.y - -14), 0.4, 1e-6, "diagonal normalized step");
  const cardinal = stepPlayerPosition(-14, -14, 1, 0, 100);
  assertNear(cardinal.x - -14, 0.4, 1e-6, "cardinal step");

  // 7. Central tree, AABB obstacles & north gate pillars collision
  const exactTree = resolvePosition(0, 0);
  assert.ok(Math.hypot(exactTree.x, exactTree.y) >= 1.6 - NEAR, "tree center deterministic push-out");
  const hitTree = walkSteps({ x: -3, y: 0 }, 1, 0, 30);
  assert.ok(Math.hypot(hitTree.end.x, hitTree.end.y) >= 1.6 - NEAR, "head-on tree no penetration");
  const slideTree = walkSteps({ x: -1.65, y: 0.4 }, 1, 1, 15);
  assert.ok(slideTree.end.y > 1.2, "diagonal slide along tree trunk");
  for (const pt of slideTree.trace) {
    assert.ok(Math.hypot(pt.x, pt.y) >= 1.6 - NEAR, "no tree penetration while sliding");
  }

  const cabin = OBSTACLES.find((o) => o.id === "cabin");
  const insideCabin = resolvePosition(-10, -2);
  assert.ok(minDistanceToObstacle(insideCabin.x, insideCabin.y, cabin) >= PLAYER_RADIUS - NEAR);
  const hitCabin = walkSteps({ x: -13.5, y: -2 }, 1, 0, 30);
  assert.ok(hitCabin.end.x <= -12 - PLAYER_RADIUS + NEAR);
  const postOffice = OBSTACLES.find((o) => o.id === "post_office");
  const hitPost = walkSteps({ x: -2.5, y: 6 }, 0, 1, 30);
  assert.ok(hitPost.end.y <= 8 - PLAYER_RADIUS + NEAR);

  const westPillar = OBSTACLES.find((o) => o.id === "arch_pillar_west");
  const eastPillar = OBSTACLES.find((o) => o.id === "arch_pillar_east");
  const hitWest = walkSteps({ x: 8, y: 14 }, 1, 0, 20);
  assert.ok(Math.hypot(hitWest.end.x - westPillar.x, hitWest.end.y - westPillar.y) >= westPillar.radius + PLAYER_RADIUS - NEAR);
  const hitEast = walkSteps({ x: 14, y: 8 }, 0, 1, 20);
  assert.ok(Math.hypot(hitEast.end.x - eastPillar.x, hitEast.end.y - eastPillar.y) >= eastPillar.radius + PLAYER_RADIUS - NEAR);

  // 8. Left & Right corridors + (+3,+3) north gate + (+1,+1) behind gate assertions
  const leftCorridor = [
    { x: -5, y: -1 },
    { x: -1, y: 3 },
    { x: 8.5, y: 9.5 },
    { x: 11.5, y: 12.5 }, // (+3,+3) through north gate
    { x: 12.5, y: 13.5 }, // (+1,+1) behind north gate
  ];
  const rightCorridor = [
    { x: -1, y: -5 },
    { x: 3, y: -1 },
    { x: 9.5, y: 8.5 },
    { x: 12.5, y: 11.5 }, // (+3,+3) through north gate
    { x: 13.5, y: 12.5 }, // (+1,+1) behind north gate
  ];
  for (const [label, wps] of [
    ["left-corridor", leftCorridor],
    ["right-corridor", rightCorridor],
  ]) {
    let minTreeDist = Infinity;
    for (let i = 0; i < wps.length - 1; i++) {
      const a = wps[i];
      const b = wps[i + 1];
      for (let t = 0; t <= 50; t++) {
        const s = t / 50;
        const px = a.x + (b.x - a.x) * s;
        const py = a.y + (b.y - a.y) * s;
        const d = Math.hypot(px, py);
        if (d < minTreeDist) minTreeDist = d;
        assert.ok(px >= -BOUND_HALF && px <= BOUND_HALF && py >= -BOUND_HALF && py <= BOUND_HALF);
        for (const obs of OBSTACLES) {
          assert.ok(
            minDistanceToObstacle(px, py, obs) >= PLAYER_RADIUS - NEAR,
            `${label} seg ${i} clears ${obs.id} at (${px.toFixed(2)}, ${py.toFixed(2)})`,
          );
        }
      }
    }
    assert.ok(minTreeDist >= 2.83 - 0.01, `${label} minTreeDist=${minTreeDist.toFixed(4)} >= 2.82`);
  }

  // 9. Ready zone boundary checks & pillar non-overlap
  assert.equal(isInReadyZone(9, 9), true);
  assert.equal(isInReadyZone(8.5, 9.5), true);
  assert.equal(isInReadyZone(9.5, 8.5), true);
  assert.equal(isInReadyZone(6.5, 9.5), true);
  assert.equal(isInReadyZone(12, 9), true);
  assert.equal(isInReadyZone(6.49, 9.5), false);
  assert.equal(isInReadyZone(12.01, 9), false);
  assert.equal(isInReadyZone(6.4, 9.6), false);
  assert.equal(isInReadyZone(10, 14), false);
  assert.equal(isInReadyZone(14, 10), false);

  // 10. Landmark interact valid standing spots, range, cooldown & north gate priority
  const landmarkStandingSpots = [
    { id: "central_tree", x: 2.0, y: 0, expectedAction: "blessing" },
    { id: "cabin", x: -7.4, y: -2, expectedAction: "inspect" },
    { id: "gift_stall", x: -4.4, y: 5, expectedAction: "inspect" },
    { id: "post_office", x: -2.5, y: 7.4, expectedAction: "inspect" },
    { id: "candy_house", x: 7.4, y: -2, expectedAction: "inspect" },
    { id: "coffee_shop", x: -2, y: -7.4, expectedAction: "inspect" },
    { id: "north_gate", x: 9.0, y: 9.0, expectedAction: "inspect" },
  ];
  for (const spot of landmarkStandingSpots) {
    assert.ok(spot.x >= -BOUND_HALF && spot.x <= BOUND_HALF && spot.y >= -BOUND_HALF && spot.y <= BOUND_HALF);
    for (const obs of OBSTACLES) {
      assert.ok(
        minDistanceToObstacle(spot.x, spot.y, obs) >= PLAYER_RADIUS - 1e-6,
        `standing spot for ${spot.id} clear of ${obs.id}`,
      );
    }
    const res = evaluateInteract(
      { x: spot.x, y: spot.y, inReadyZone: isInReadyZone(spot.x, spot.y), lastInteractAt: 0 },
      { landmarkId: spot.id },
      1000,
    );
    assert.equal(res.ok, true, `landmark ${spot.id} must be interactable from (${spot.x},${spot.y})`);
    assert.equal(res.action, spot.expectedAction);
  }

  // Range failures, unknown landmark, cooldown, north gate priority
  const treeTooFar = evaluateInteract({ x: 3.2, y: 0, inReadyZone: false, lastInteractAt: 0 }, { landmarkId: "central_tree" }, 1000);
  assert.equal(treeTooFar.ok, false);
  assert.equal(treeTooFar.ack.code, "OUT_OF_RANGE");
  const treeTooClose = evaluateInteract({ x: 1.5, y: 0, inReadyZone: false, lastInteractAt: 0 }, { landmarkId: "central_tree" }, 1000);
  assert.equal(treeTooClose.ok, false);
  assert.equal(treeTooClose.ack.code, "OUT_OF_RANGE");
  const cabinTooFar = evaluateInteract({ x: -6.9, y: -2, inReadyZone: false, lastInteractAt: 0 }, { landmarkId: "cabin" }, 1000);
  assert.equal(cabinTooFar.ok, false);
  assert.equal(cabinTooFar.ack.code, "OUT_OF_RANGE");
  const unknownLm = evaluateInteract({ x: 2, y: 0, inReadyZone: false, lastInteractAt: 0 }, { landmarkId: "unicorn" }, 1000);
  assert.equal(unknownLm.ok, false);
  assert.equal(unknownLm.ack.code, "UNKNOWN_LANDMARK");
  const cooldownLm = evaluateInteract({ x: 2, y: 0, inReadyZone: false, lastInteractAt: 800 }, { landmarkId: "central_tree" }, 800 + INTERACT_COOLDOWN_MS - 1);
  assert.equal(cooldownLm.ok, false);
  assert.equal(cooldownLm.ack.code, "COOLDOWN");
  const gatePriority = evaluateInteract({ x: 9, y: 9, inReadyZone: true, lastInteractAt: 0 }, { landmarkId: "central_tree" }, 1000);
  assert.equal(gatePriority.ok, false);
  assert.equal(gatePriority.ack.code, "NORTH_GATE_PRIORITY");

  // 11. Snowball action stub unit checks
  const sbOk = evaluateActionStub({ lastActionAt: 0 }, { type: "snowball_throw", dx: 1, dy: 0, seq: 1 }, 1000);
  assert.equal(sbOk.updateCooldown, true);
  assert.deepEqual(sbOk.ack, { accepted: false, code: "COMBAT_DISABLED", type: "snowball_throw", seq: 1 });
  const sbCd = evaluateActionStub({ lastActionAt: 1000 }, { type: "snowball_throw", seq: 2 }, 1000 + ACTION_COOLDOWN_MS - 1);
  assert.equal(sbCd.updateCooldown, false);
  assert.equal(sbCd.ack.code, "COOLDOWN");
  const sbUnknown = evaluateActionStub({ lastActionAt: 0 }, { type: "dash", seq: 3 }, 2000);
  assert.equal(sbUnknown.ack.code, "UNKNOWN_ACTION");
  const sbBad = evaluateActionStub({ lastActionAt: 0 }, { type: "snowball_throw", dx: Infinity }, 2000);
  assert.equal(sbBad.ack.code, "INVALID_PAYLOAD");

  console.log("PASS unit tests (8p spawns, seats, readySeats, collision, corridors, landmarks, snowball stub)");
}

const activeRooms = [];

async function connect(options, joinRoomId) {
  const client = new Client(endpoint);
  const r = joinRoomId
    ? await client.joinById(joinRoomId, options)
    : await client.joinOrCreate("world", options);
  r.frames = 0;
  r.world = null;
  r.rawBytes = 0;
  r.maxBytes = 0;
  r.readyNotices = [];
  r.onMessage("portalSeat", raw => { r.portalSeat = JSON.parse(raw); });
  r.actionAcks = [];
  r.landmarkEvents = [];
  r.onMessage("snow", () => {});
  r.onMessage("agentTalk", () => {});
  r.onMessage("world", (json) => {
    const bytes = Buffer.byteLength(json, "utf8");
    assert.ok(bytes < MAX_WORLD_BYTES, `world payload bytes ${bytes} must be < ${MAX_WORLD_BYTES}`);
    r.rawBytes = bytes;
    if (bytes > r.maxBytes) r.maxBytes = bytes;
    r.world = JSON.parse(json);
    r.frames += 1;
  });
  r.onMessage("readyNotice", (msg) => {
    r.readyNotices.push(msg);
  });
  r.onMessage("actionAck", (msg) => {
    r.actionAcks.push(msg);
  });
  r.onMessage("landmarkInteract", (msg) => {
    r.landmarkEvents.push(msg);
  });
  activeRooms.push(r);
  return r;
}

function getPlayer(room, id) {
  return room.world?.players?.find((p) => p.id === id);
}

async function until(fn, label = "condition", maxTries = 240, stepMs = 50) {
  for (let i = 0; i < maxTries; i++) {
    if (fn()) return;
    await delay(stepMs);
  }
  throw new Error(`timeout: ${label}`);
}

async function driveToward(room, observerRoom, targetX, targetY, tolerance = 0.28) {
  const id = room.sessionId;
  for (let i = 0; i < 450; i++) {
    const p = getPlayer(observerRoom, id);
    if (!p) throw new Error(`player ${id} missing`);
    const ex = targetX - p.x;
    const ey = targetY - p.y;
    if (Math.hypot(ex, ey) <= tolerance) {
      room.send("move", "0,0");
      return p;
    }
    const dx = Math.abs(ex) > 0.12 ? Math.sign(ex) : 0;
    const dy = Math.abs(ey) > 0.12 ? Math.sign(ey) : 0;
    room.send("move", `${dx},${dy}`);
    await delay(70);
  }
  room.send("move", "0,0");
  throw new Error(`driveToward timed out at (${targetX}, ${targetY})`);
}

async function drivePath(room, observerRoom, waypoints, tolerance = 0.32) {
  for (const [x, y] of waypoints) {
    await driveToward(room, observerRoom, x, y, tolerance);
  }
}

async function leaveRoom(room) {
  const idx = activeRooms.indexOf(room);
  if (idx >= 0) activeRooms.splice(idx, 1);
  await room.leave();
}

async function runIntegrationTests() {
  // 1. 8 real clients join same room with mixed human/bot/agent & duplicate boy/girl
  const specs = [
    { name: "Alice_01-xyzEXTRA!!", roleId: "boy", actorKind: "human" },
    { name: "Bob", roleId: "boy", actorKind: "human" },
    { name: "Bot_01", roleId: "girl", actorKind: "bot" },
    { name: "Agent_01", roleId: "girl", actorKind: "agent" },
    { name: "Carol", roleId: "boy", actorKind: "human" },
    { name: "Bot_02", roleId: "invalid_role", actorKind: "bot" },
    { name: "Agent_02", roleId: "girl", actorKind: "agent" },
    { name: "Dave", roleId: "boy", actorKind: "invalid_actor" },
  ];

  const r0 = await connect(specs[0]);
  const roomId = r0.roomId;
  const rooms = [r0];
  for (let i = 1; i < specs.length; i++) {
    rooms.push(await connect(specs[i], roomId));
  }

  await until(
    () => rooms.every((r) => r.world?.players?.length === 8 && r.world.townCount === 8),
    "all 8 clients observe full town",
  );

  // Verify contract fields, seats 0..7, non-overlapping spawns, actorKind/roleId normalization
  const snap0 = r0.world;
  assert.equal(snap0.roomId, roomId);
  assert.equal(snap0.maxClients, 8);
  assert.equal(snap0.townCount, 8);
  assert.equal(snap0.phase, "plaza");
  assert.equal(snap0.readyCount, 0);
  assert.equal(snap0.readyRequired, 2);
  assert.deepEqual(snap0.readySeats, Array(8).fill(null));
  assert.deepEqual(snap0.features, { snowballCombat: false, aiAgents: false });
  assert.equal(snap0.map.size, 32);
  assert.equal(snap0.map.obstacles.length, 8);
  assert.equal(snap0.map.landmarks.length, 7);
  assert.deepEqual(snap0.readyZone, READY_ZONE);

  const seenSeats = new Set();
  for (let i = 0; i < rooms.length; i++) {
    const p = getPlayer(r0, rooms[i].sessionId);
    assert.ok(p, `player ${i} present`);
    seenSeats.add(p.seatIndex);
    assert.equal(p.ready, false);
    assert.equal(p.readySeatIndex, null);
    assert.equal(p.inReadyZone, false);
    assertNear(p.x, SEAT_SPAWN_POINTS[p.seatIndex].x, 1e-4);
    assertNear(p.y, SEAT_SPAWN_POINTS[p.seatIndex].y, 1e-4);
  }
  assert.equal(seenSeats.size, 8, "seatIndex covers 0..7 uniquely");
  assert.equal(getPlayer(r0, rooms[0].sessionId).name, "Alice_01-xyz");
  assert.equal(getPlayer(r0, rooms[0].sessionId).roleId, "boy");
  assert.equal(getPlayer(r0, rooms[1].sessionId).roleId, "boy");
  assert.equal(getPlayer(r0, rooms[2].sessionId).actorKind, "bot");
  assert.equal(getPlayer(r0, rooms[3].sessionId).actorKind, "agent");
  assert.equal(getPlayer(r0, rooms[5].sessionId).roleId, "boy", "invalid roleId fallback to boy");
  assert.equal(getPlayer(r0, rooms[7].sessionId).actorKind, "human", "invalid actorKind fallback to human");
  assert.equal(getPlayer(r0, rooms[0].sessionId).appearance, "0.0.0.-.-.-.0.-.0.0", "legacy join without appearance falls back to boy default");
  assert.equal(getPlayer(r0, rooms[2].sessionId).appearance, "1.3.1.0.-.-.0.-.0.-", "legacy girl join falls back to girl default");

  // Pairwise non-overlap check
  for (let i = 0; i < snap0.players.length; i++) {
    for (let j = i + 1; j < snap0.players.length; j++) {
      const a = snap0.players[i];
      const b = snap0.players[j];
      assert.ok(Math.hypot(a.x - b.x, a.y - b.y) >= MIN_SPAWN_DISTANCE, "8 players spawned non-overlapping");
    }
  }

  // 2. 9th client targeted joinById rejected without stateVersion bump; joinOrCreate opens new room
  const vBeforeReject = r0.world.stateVersion;
  let rejectErr = null;
  try {
    const intruder = await new Client(endpoint).joinById(roomId, { name: "Intruder" });
    await intruder.leave();
  } catch (err) {
    rejectErr = err;
  }
  assert.ok(rejectErr !== null, "9th client targeted joinById must be rejected when room has 8 clients");
  await delay(150);
  assert.equal(r0.world.townCount, 8);
  assert.equal(r0.world.stateVersion, vBeforeReject, "rejected 9th join must not bump stateVersion");

  const overflowRoom = await connect({ name: "Overflow9" });
  assert.notEqual(overflowRoom.roomId, roomId, "joinOrCreate opens a fresh room when existing room is full");
  await leaveRoom(overflowRoom);

  // 3. Idle heartbeat >= 650ms: frames keep arriving (~20Hz), stateVersion constant
  const framesIdleStart = r0.frames;
  const vIdle = r0.world.stateVersion;
  await delay(650);
  assert.ok(r0.frames - framesIdleStart >= 10, `expected >= 10 idle frames in 650ms, got ${r0.frames - framesIdleStart}`);
  assert.equal(r0.world.stateVersion, vIdle, "stateVersion must not increment while idle");

  // 4. Ignored inputs & NOT_IN_READY_ZONE notice
  const noticeBefore = r0.readyNotices.length;
  r0.send("move", "999,0");
  r0.send("setReady", { ready: true }); // outside readyZone -> NOT_IN_READY_ZONE
  r0.send("setReady", { ready: "true" });
  r0.send("setReady", []);
  await until(() => r0.readyNotices.length > noticeBefore, "NOT_IN_READY_ZONE notice received");
  assert.equal(r0.readyNotices.at(-1).code, "NOT_IN_READY_ZONE");
  await delay(120);
  assert.equal(r0.world.stateVersion, vIdle, "ignored inputs and out-of-zone setReady must not bump stateVersion");

  // 5. Seat 0 reclaim & anti-overlap fallback: move seat 1 onto (-12.5, -9.5), seat 0 leaves, new client joins
  await driveToward(rooms[1], rooms[0], SEAT_SPAWN_POINTS[0].x, SEAT_SPAWN_POINTS[0].y, 0.22);
  await leaveRoom(rooms[0]);
  await until(
    () => rooms[1].world.townCount === 7 && !getPlayer(rooms[1], rooms[0].sessionId),
    "seat 0 removed immediately on leave",
  );
  // Remaining seats 1..7 strictly unchanged (no reorder)
  for (let i = 1; i < 8; i++) {
    assert.equal(getPlayer(rooms[1], rooms[i].sessionId).seatIndex, i, `seat ${i} must not reorder`);
  }
  const r0New = await connect({ name: "AliceRejoin", roleId: "boy", actorKind: "human" }, roomId);
  rooms[0] = r0New;
  await until(() => rooms[1].world.townCount === 8 && r0New.world?.townCount === 8, "rejoin filled seat 0");
  const pNew0 = getPlayer(rooms[1], r0New.sessionId);
  assert.equal(pNew0.seatIndex, 0, "new client reclaims lowest free seat 0");
  // Seat 0 primary (-12.5, -9.5) was occupied by rooms[1], so pNew0 must have shifted to another standard spawn >= 0.7 away
  const distToPrimary0 = Math.hypot(pNew0.x - SEAT_SPAWN_POINTS[0].x, pNew0.y - SEAT_SPAWN_POINTS[0].y);
  assert.ok(distToPrimary0 >= MIN_SPAWN_DISTANCE, "shifted away from occupied primary spawn");
  for (let i = 1; i < 8; i++) {
    const other = getPlayer(rooms[1], rooms[i].sessionId);
    assert.ok(
      Math.hypot(pNew0.x - other.x, pNew0.y - other.y) >= MIN_SPAWN_DISTANCE,
      `rejoined seat 0 non-overlapping with seat ${i}`,
    );
  }
  // Confirm seats 1..7 never reordered
  for (let i = 1; i < 8; i++) {
    assert.equal(getPlayer(r0New, rooms[i].sessionId).seatIndex, i);
  }

  // 6. Drive players 0 (left corridor), 1 (right corridor), and 2 (left corridor) into north gate readyZone,
  //    and also verify unobstructed passage through north gate (+3,+3) and behind (+1,+1)
  await Promise.all([
    drivePath(rooms[0], rooms[3], [
      [-6, -5],
      [-5, -1],
      [-1, 3],
      [8.5, 9.5],
      [11.5, 12.5], // (+3,+3) through north gate
      [12.5, 13.5], // (+1,+1) behind gate
      [8.5, 9.5],   // back into readyZone
    ]),
    drivePath(rooms[1], rooms[3], [
      [-6, -6],
      [-1, -5],
      [3, -1],
      [9.5, 8.5],
      [12.5, 11.5], // (+3,+3) through north gate
      [13.5, 12.5], // (+1,+1) behind gate
      [9.5, 8.5],   // back into readyZone
    ]),
    drivePath(rooms[2], rooms[3], [
      [-6, -5],
      [-5, -1],
      [-1, 3],
      [9.0, 9.0],
    ]),
  ]);

  await until(
    () =>
      getPlayer(rooms[3], rooms[0].sessionId).inReadyZone &&
      getPlayer(rooms[3], rooms[1].sessionId).inReadyZone &&
      getPlayer(rooms[3], rooms[2].sessionId).inReadyZone,
    "3 players inside north gate readyZone",
  );
  assert.equal(rooms[3].world.readyCount, 0);
  assert.equal(rooms[3].world.phase, "plaza");

  // All three players can join. Cancelling the third leaves the countdown running.
  const trio = rooms.slice(0, 3);
  for (const member of trio) member.send("setReady", { ready: true });
  await until(() => rooms[3].world.readyCount === 3 && rooms[3].world.portalSeconds > 0, "three players queued");
  const ordered = rooms[3].world.readySeats.filter(Boolean).map(id => trio.find(r => r.sessionId === id));
  const seatedRooms = ordered.slice(0, 2);
  const spectatorInZone = ordered[2];
  spectatorInZone.send("setReady", { ready: false });
  await until(() => rooms[3].world.readyCount === 2, "third player cancelled");
  const readySeatPair = [...seatedRooms.map(r => r.sessionId), ...Array(6).fill(null)];
  assert.deepEqual(rooms[3].world.readySeats, readySeatPair);

  // Spectator walks out of readyZone and back in; another spectator (rooms[4]) walks in and out; rooms[7] disconnects & rejoins
  await driveToward(spectatorInZone, rooms[3], 6.0, 6.0, 0.35);
  assert.deepEqual(rooms[3].world.readySeats, readySeatPair);
  assert.equal(rooms[3].world.phase, "ready_complete");
  await driveToward(spectatorInZone, rooms[3], 9.0, 9.0, 0.35);
  assert.deepEqual(rooms[3].world.readySeats, readySeatPair);
  assert.equal(rooms[3].world.phase, "ready_complete");

  // Other spectators send setReady(false) and move briefly
  for (const s of [rooms[3], rooms[4], rooms[5], rooms[6]]) {
    s.send("setReady", { ready: false });
    s.send("move", "1,0");
  }
  await delay(200);
  for (const s of [rooms[3], rooms[4], rooms[5], rooms[6]]) {
    s.send("move", "0,0");
  }
  assert.deepEqual(rooms[3].world.readySeats, readySeatPair);
  assert.equal(rooms[3].world.readyCount, 2);
  assert.equal(rooms[3].world.phase, "ready_complete");

  // Spectator rooms[7] disconnects and rejoins while 2/2 holds uninterrupted
  const oldSpec7Id = rooms[7].sessionId;
  await leaveRoom(rooms[7]);
  await until(() => rooms[3].world.townCount === 7 && !getPlayer(rooms[3], oldSpec7Id), "spectator 7 left");
  assert.deepEqual(rooms[3].world.readySeats, readySeatPair);
  assert.equal(rooms[3].world.readyCount, 2);
  assert.equal(rooms[3].world.phase, "ready_complete");
  rooms[7] = await connect({ name: "DaveBack", roleId: "girl", actorKind: "human" }, roomId);
  await until(() => rooms[3].world.townCount === 8, "spectator 7 rejoined");
  assert.deepEqual(rooms[3].world.readySeats, readySeatPair);
  assert.equal(rooms[3].world.readyCount, 2);
  assert.equal(rooms[3].world.phase, "ready_complete");

  // 9. Symmetric cancel at 2/2 (dad714d regression) + NO auto-fill for waiting spectator in readyZone!
  assert.equal(getPlayer(rooms[3], spectatorInZone.sessionId).inReadyZone, true);

  // (a) Ready seat 0 cancels -> only seat 0 released, seat 1 stays ready, waiting spectator NOT auto-filled
  seatedRooms[0].send("setReady", { ready: false });
  await until(
    () => !getPlayer(rooms[3], seatedRooms[0].sessionId).ready && rooms[3].world.readyCount === 1,
    "ready seat 0 cancelled at 2/2",
  );
  assert.equal(getPlayer(rooms[3], seatedRooms[0].sessionId).readySeatIndex, null);
  assert.equal(getPlayer(rooms[3], seatedRooms[1].sessionId).ready, true);
  assert.equal(getPlayer(rooms[3], seatedRooms[1].sessionId).readySeatIndex, 1);
  assert.equal(rooms[3].world.phase, "plaza");
  await delay(150);
  assert.equal(getPlayer(rooms[3], spectatorInZone.sessionId).ready, false, "waiting spectator must NOT auto-fill");
  assert.equal(rooms[3].world.readyCount, 1);

  // (b) Seat 0 re-confirms -> 2/2, then SYMMETRIC: ready seat 1 cancels -> only seat 1 released, seat 0 stays ready!
  seatedRooms[0].send("setReady", { ready: true });
  await until(() => rooms[3].world.phase === "ready_complete" && rooms[3].world.readyCount === 2, "re-confirmed 2/2");
  seatedRooms[1].send("setReady", { ready: false });
  await until(
    () => !getPlayer(rooms[3], seatedRooms[1].sessionId).ready && rooms[3].world.readyCount === 1,
    "ready seat 1 symmetrically cancelled at 2/2 (dad714d regression)",
  );
  assert.equal(getPlayer(rooms[3], seatedRooms[1].sessionId).readySeatIndex, null);
  assert.equal(getPlayer(rooms[3], seatedRooms[0].sessionId).ready, true);
  assert.equal(getPlayer(rooms[3], seatedRooms[0].sessionId).readySeatIndex, 0);
  assert.equal(rooms[3].world.phase, "plaza");
  assert.equal(getPlayer(rooms[3], spectatorInZone.sessionId).ready, false, "waiting spectator still must NOT auto-fill");

  // (c) Seat 1 re-confirms -> 2/2, then seat 0 walks OUT of readyZone -> only seat 0 auto-unready, no auto-fill
  seatedRooms[1].send("setReady", { ready: true });
  await until(() => rooms[3].world.phase === "ready_complete", "2/2 before exit-zone check");
  await driveToward(seatedRooms[0], rooms[3], 6.0, 6.0, 0.35);
  await until(
    () => !getPlayer(rooms[3], seatedRooms[0].sessionId).inReadyZone && !getPlayer(rooms[3], seatedRooms[0].sessionId).ready,
    "ready seat 0 exited zone -> auto-unready",
  );
  assert.equal(rooms[3].world.readyCount, 1);
  assert.equal(rooms[3].world.phase, "plaza");
  assert.equal(getPlayer(rooms[3], seatedRooms[1].sessionId).ready, true, "ready seat 1 unaffected when seat 0 exits");
  assert.equal(getPlayer(rooms[3], spectatorInZone.sessionId).ready, false, "no auto-fill on zone exit");

  // Re-enter -> still ready=false, then re-confirm -> 2/2, then disconnect seatedRooms[0] -> 1/2, no auto-fill
  await driveToward(seatedRooms[0], rooms[3], 8.5, 9.5, 0.35);
  await until(() => getPlayer(rooms[3], seatedRooms[0].sessionId).inReadyZone, "seat 0 re-entered zone");
  assert.equal(getPlayer(rooms[3], seatedRooms[0].sessionId).ready, false, "re-entering zone does not auto-ready");
  seatedRooms[0].send("setReady", { ready: true });
  await until(() => rooms[3].world.phase === "ready_complete", "2/2 before ready-holder disconnect");

  const leavingHolderId = seatedRooms[0].sessionId;
  await leaveRoom(seatedRooms[0]);
  await until(() => rooms[3].world.townCount === 7 && !getPlayer(rooms[3], leavingHolderId), "ready holder removed on leave");
  assert.equal(rooms[3].world.readyCount, 1);
  assert.equal(rooms[3].world.phase, "plaza");
  assert.equal(getPlayer(rooms[3], seatedRooms[1].sessionId).ready, true, "other ready holder stays ready on leave");
  assert.equal(getPlayer(rooms[3], spectatorInZone.sessionId).ready, false, "no auto-fill on ready holder disconnect");

  // Waiting spectator explicitly sends setReady({ ready: true }) -> claims freed slot 0 -> 2/2!
  spectatorInZone.send("setReady", { ready: true });
  await until(() => rooms[3].world.readyCount === 2 && rooms[3].world.phase === "ready_complete", "waiting spectator explicitly claims freed seat");
  assert.equal(getPlayer(rooms[3], spectatorInZone.sessionId).readySeatIndex, 0);

  // Only the queued clients receive single-use reservations. No battle ready action is sent.
  const party = [spectatorInZone, seatedRooms[1]];
  await until(() => party.every(member => member.portalSeat), "portal seats", 400);
  assert.equal(rooms[3].portalSeat, undefined);
  assert.equal(party[0].portalSeat.roomId, party[1].portalSeat.roomId);
  const battles = [];
  try {
    for (const member of party) {
      const battle = await new Client(endpoint).consumeSeatReservation(member.portalSeat);
      battles.push(battle);
      battle.onMessage("battle", raw => { battle.snapshot = JSON.parse(raw); });
      battle.onMessage("battleEvent", () => {});
    }
    await until(() => battles.every(b => b.snapshot?.phase === "playing"), "portal auto-start");
    assert.equal(battles[0].snapshot.config.countdownMs, 3000);
    assert.equal(rooms[3].world.readyCount, 0);
    for (const [i, member] of party.entries()) {
      const before = getPlayer(rooms[3], member.sessionId);
      const after = battles[0].snapshot.players.find(p => p.id === battles[i].sessionId);
      assert.equal(after.name, before.name);
      assert.equal(after.roleId, before.roleId);
    }
    console.log("PASS portal party, 3s automatic start, identity and spectator isolation");
  } finally {
    await Promise.allSettled(battles.map(b => b.leave()));
  }

  // 10. Landmark interactions (NORTH_GATE_PRIORITY, north_gate, OUT_OF_RANGE, central_tree broadcast, COOLDOWN)
  const vBeforeInteract = rooms[3].world.stateVersion;
  spectatorInZone.actionAcks.length = 0;
  spectatorInZone.send("interact", { landmarkId: "central_tree" });
  await until(() => spectatorInZone.actionAcks.length >= 1, "NORTH_GATE_PRIORITY ack");
  assert.equal(spectatorInZone.actionAcks.at(-1).accepted, false);
  assert.equal(spectatorInZone.actionAcks.at(-1).code, "NORTH_GATE_PRIORITY");

  // Out of range from southwest plaza
  const explorer = rooms[3];
  explorer.actionAcks.length = 0;
  explorer.send("interact", { landmarkId: "central_tree" });
  await until(() => explorer.actionAcks.length >= 1, "OUT_OF_RANGE ack");
  assert.equal(explorer.actionAcks.at(-1).accepted, false);
  assert.equal(explorer.actionAcks.at(-1).code, "OUT_OF_RANGE");

  // Drive explorer near cabin (-7.4, -2) -> interact succeeds, all clients receive landmarkInteract, rapid repeat -> COOLDOWN
  await drivePath(explorer, rooms[4], [
    [-7.4, -7.5],
    [-7.4, -2.0],
  ]);
  await delay(120);
  const vBeforeCabin = rooms[4].world.stateVersion;
  explorer.actionAcks.length = 0;
  rooms[4].landmarkEvents.length = 0;
  explorer.send("interact", { landmarkId: "cabin" });
  await until(
    () => explorer.actionAcks.length >= 1 && rooms[4].landmarkEvents.length >= 1,
    "cabin interact ack and room broadcast",
  );
  assert.equal(explorer.actionAcks.at(-1).accepted, true);
  assert.equal(explorer.actionAcks.at(-1).landmarkId, "cabin");
  assert.equal(explorer.actionAcks.at(-1).action, "inspect");
  assert.equal(rooms[4].landmarkEvents.at(-1).playerId, explorer.sessionId);
  assert.equal(rooms[4].landmarkEvents.at(-1).landmarkId, "cabin");
  assert.equal(rooms[4].world.stateVersion, vBeforeCabin, "interact must not bump stateVersion");

  // Rapid repeat triggers COOLDOWN
  explorer.send("interact", { landmarkId: "cabin" });
  await until(() => explorer.actionAcks.length >= 2, "interact cooldown ack");
  assert.equal(explorer.actionAcks.at(-1).accepted, false);
  assert.equal(explorer.actionAcks.at(-1).code, "COOLDOWN");

  // 11. Snowball action stub: COMBAT_DISABLED + COOLDOWN + UNKNOWN_ACTION without stateVersion change
  const vBeforeStub = rooms[4].world.stateVersion;
  explorer.actionAcks.length = 0;
  explorer.send("action", { type: "snowball_throw", dx: 1, dy: 0, seq: 11 });
  await until(() => explorer.actionAcks.length >= 1, "snowball_throw stub ack");
  assert.deepEqual(explorer.actionAcks.at(-1), {
    accepted: false,
    code: "COMBAT_DISABLED",
    type: "snowball_throw",
    seq: 11,
  });
  explorer.send("action", { type: "snowball_throw", dx: 0, dy: 1, seq: 12 });
  await until(() => explorer.actionAcks.length >= 2, "snowball_throw cooldown ack");
  assert.equal(explorer.actionAcks.at(-1).code, "COOLDOWN");
  explorer.send("action", { type: "unknown_skill", seq: 13 });
  await until(() => explorer.actionAcks.length >= 3, "unknown action ack");
  assert.equal(explorer.actionAcks.at(-1).code, "UNKNOWN_ACTION");
  await delay(120);
  assert.equal(rooms[4].world.stateVersion, vBeforeStub, "action stub must not mutate world stateVersion");

  console.log(
    "PASS integration tests",
    roomId,
    `endpoint=${endpoint}`,
    `maxWorldBytes=${Math.max(...rooms.map((r) => r.maxBytes))}`,
    `finalVersion=${rooms[4].world.stateVersion}`,
  );

  // Clean up integration test room before running dedicated CJK nickname regression
  await Promise.all(activeRooms.splice(0).map((r) => r.leave().catch(() => {})));
}

async function runCjkNicknameIntegrationTests() {
  // Part A: Cross-session live verification of pure Han, mixed Han/ASCII, over-length Han, and invalid fallback
  const cases = [
    { raw: "圣诞小明", expected: "圣诞小明" },
    { raw: "雪宝Player_1", expected: "雪宝Player_1" },
    { raw: "一二三四五六七八九十甲乙丙丁", expected: "一二三四五六七八九十甲乙" },
    { raw: "<>\u0000\n   ", expected: null }, // Guest-<sessionId.slice(0,4)>
  ];

  const cjkRooms = [];
  const first = await connect({ name: cases[0].raw, roleId: "boy", actorKind: "human" });
  cjkRooms.push(first);
  for (let i = 1; i < cases.length; i++) {
    cjkRooms.push(await connect({ name: cases[i].raw, roleId: i % 2 ? "girl" : "boy", actorKind: "human" }, first.roomId));
  }

  await until(
    () => cjkRooms.every((r) => r.world?.townCount === cases.length),
    "all 4 CJK nickname clients joined",
  );

  const observedSummary = [];
  // Verify from a PEER session (not self) that every player's name matches strictly with valid UTF-8
  for (let i = 0; i < cjkRooms.length; i++) {
    const peer = cjkRooms[(i + 1) % cjkRooms.length];
    const target = cjkRooms[i];
    const p = getPlayer(peer, target.sessionId);
    assert.ok(p, `peer observes player ${i}`);
    const expected = cases[i].expected ?? `Guest-${target.sessionId.slice(0, 4)}`;
    assert.equal(p.name, expected, `peer-observed name mismatch for case ${i}`);
    assert.equal(p.name.includes("\uFFFD"), false, `no UTF-8 replacement char in ${p.name}`);
    assert.equal(p.name.isWellFormed(), true, `well-formed UTF-16 in ${p.name}`);
    if (cases[i].expected !== null) {
      assert.equal(p.name.startsWith("Guest-"), false, `valid CJK name must not fall back to Guest-`);
    }
    observedSummary.push(`${cases[i].raw.replace(/\s|\u0000/g, "?")}->${p.name}`);
  }

  await Promise.all(activeRooms.splice(0).map((r) => r.leave().catch(() => {})));

  // Part B: 8-player full room where ALL 8 players use 12-character Han nicknames -> verify frame bytes < 4096
  const full12HanNames = [
    "圣诞小镇守望者冬夜雪宝王",
    "北门广场热可可暖灯木屋主",
    "雪夜麋鹿驯鹿铃铛星光树影",
    "糖果屋圣诞邮局礼物小摊主",
    "银色雪花晶莹冰雕冬日梦境",
    "冬至暖炉姜饼人热红酒杯盏",
    "霓虹灯彩带礼盒许愿星辰阁",
    "极光雪原松果花环圣诞夜曲",
  ];
  for (const n of full12HanNames) {
    assert.equal(Array.from(n).length, 12, `fixture ${n} must be 12 Han code points`);
  }

  const fullRooms = [];
  const f0 = await connect({ name: full12HanNames[0], roleId: "boy", actorKind: "human" });
  fullRooms.push(f0);
  for (let i = 1; i < full12HanNames.length; i++) {
    fullRooms.push(
      await connect(
        {
          name: full12HanNames[i],
          roleId: i % 2 ? "girl" : "boy",
          actorKind: i % 3 === 0 ? "human" : i % 3 === 1 ? "bot" : "agent",
        },
        f0.roomId,
      ),
    );
  }

  await until(
    () => fullRooms.every((r) => r.world?.townCount === 8),
    "all 8 full-12-Han clients joined",
  );
  // Move briefly so coords carry decimal fractions too, measuring realistic worst-case frame size
  for (const r of fullRooms) r.send("move", "1,1");
  await delay(250);
  for (const r of fullRooms) r.send("move", "0,0");
  await delay(150);

  for (let i = 0; i < fullRooms.length; i++) {
    const peer = fullRooms[(i + 1) % fullRooms.length];
    const p = getPlayer(peer, fullRooms[i].sessionId);
    assert.equal(p.name, full12HanNames[i], `8p full-room peer sees exact 12-Han name ${i}`);
  }
  const maxHanWorldBytes = Math.max(...fullRooms.map((r) => r.maxBytes));
  const lastHanWorldBytes = fullRooms[0].rawBytes;
  assert.ok(maxHanWorldBytes < MAX_WORLD_BYTES, `8p 12-Han world bytes ${maxHanWorldBytes} < ${MAX_WORLD_BYTES}`);

  const lookA = await connect({
    name: "冬野甲",
    roleId: "boy",
    actorKind: "human",
    appearance: "0.2.4.1.3.5.2.0.4.1",
  });
  const lookB = await connect({
    name: "小莓乙",
    roleId: "girl",
    actorKind: "human",
    appearance: "1.1.5.2.4.0.3.1.2.4",
  }, lookA.roomId);
  await until(() => lookA.world?.townCount === 2 && lookB.world?.townCount === 2, "appearance pair joined");
  assert.equal(getPlayer(lookB, lookA.sessionId).appearance, "0.2.4.1.3.5.2.0.4.1");
  assert.equal(getPlayer(lookA, lookB.sessionId).appearance, "1.1.5.2.4.0.3.1.2.4");
  const unfit = await connect({
    name: "错款",
    roleId: "girl",
    actorKind: "human",
    appearance: "0.5.6.5.5.5.5.5.5.5",
  }, lookA.roomId);
  await until(() => unfit.world?.townCount === 3, "unfit appearance remapped");
  assert.equal(getPlayer(lookA, unfit.sessionId).roleId, "girl");
  assert.equal(getPlayer(lookA, unfit.sessionId).appearance, "1.3.1.0.-.-.0.-.0.-");
  await leaveRoom(unfit);
  await leaveRoom(lookB);
  await leaveRoom(lookA);

  console.log(
    "PASS CJK nickname integration tests",
    `crossSession=[${observedSummary.join(", ")}]`,
    `8p12HanBytes=${lastHanWorldBytes}`,
    `8p12HanMaxBytes=${maxHanWorldBytes}`,
    `headroom=${MAX_WORLD_BYTES - maxHanWorldBytes}B`,
  );
}

try {
  runUnitTests();
  runTickRegressionTests();
  await runIntegrationTests();
  await runCjkNicknameIntegrationTests();
} finally {
  await Promise.all(activeRooms.splice(0).map((r) => r.leave().catch(() => {})));
}
