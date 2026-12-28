import assert from "node:assert/strict";
import { pathToFileURL } from "node:url";
import * as plaza from "./dist/plaza.js";

const WIN_QUANTUM_MS = 15.625;

function quantizeWakeTime(nowMs, delayMs, quantumMs = WIN_QUANTUM_MS) {
  const target = nowMs + Math.max(0, delayMs);
  const steps = Math.ceil(target / quantumMs);
  const wake = steps * quantumMs;
  return wake <= nowMs ? nowMs + quantumMs : wake;
}

function simulateLegacyIntervalHz(ticks, tickMs = 50, quantumMs = WIN_QUANTUM_MS) {
  let now = 0;
  for (let i = 0; i < ticks; i++) {
    now = quantizeWakeTime(now, tickMs, quantumMs);
  }
  return (ticks / now) * 1000;
}

function createVirtualTimerHarness(quantumMs = WIN_QUANTUM_MS) {
  let now = 0;
  let nextHandleId = 1;
  let pending = null;
  let clearedCount = 0;

  return {
    getNow: () => now,
    advanceTo(t) {
      now = t;
    },
    setTimer(fn, delayMs) {
      const id = nextHandleId++;
      const wakeAt = quantizeWakeTime(now, delayMs, quantumMs);
      pending = { id, fn, delayMs, wakeAt };
      return id;
    },
    clearTimer(handle) {
      clearedCount += 1;
      if (pending && pending.id === handle) {
        pending = null;
      }
    },
    getPending: () => pending,
    getClearedCount: () => clearedCount,
    fireNext(overrideNow) {
      if (!pending) return false;
      const task = pending;
      pending = null;
      now = overrideNow !== undefined ? overrideNow : task.wakeAt;
      task.fn();
      return true;
    },
  };
}

export function runTickRegressionTests() {
  // 0. Legacy non-compensating setInterval(50) baseline demonstrates < 18 Hz drift under 15.625ms clock
  const legacyHz = simulateLegacyIntervalHz(1000, plaza.TICK_MS, WIN_QUANTUM_MS);
  assert.ok(
    legacyHz < 18,
    `expected legacy non-compensating 50ms interval under 15.625ms quantization to be < 18 Hz, got ${legacyHz.toFixed(3)} Hz`,
  );

  // 1. Scheduler exports must exist
  assert.equal(typeof plaza.computeNextTickSchedule, "function", "plaza.computeNextTickSchedule must be exported");
  assert.equal(typeof plaza.createTickScheduler, "function", "plaza.createTickScheduler must be exported");
  assert.equal(typeof plaza.MIN_TICK_DELAY_MS, "number", "plaza.MIN_TICK_DELAY_MS must be exported");
  assert.ok(
    plaza.MIN_TICK_DELAY_MS >= plaza.TICK_MS * 0.5,
    `MIN_TICK_DELAY_MS (${plaza.MIN_TICK_DELAY_MS}) must be >= TICK_MS * 0.5 (${plaza.TICK_MS * 0.5})`,
  );

  // 2. 1000-tick (50s virtual time) quantized 15.625ms clock: avg 19.8-20.2 Hz, zero <25ms burst frames
  {
    const harness = createVirtualTimerHarness(WIN_QUANTUM_MS);
    const intervals = [];
    const scheduledDelays = [];
    let prevNow = 0;

    const scheduler = plaza.createTickScheduler(
      (dtMs, step) => {
        const curNow = harness.getNow();
        intervals.push(curNow - prevNow);
        prevNow = curNow;
        scheduledDelays.push(step.delayMs);
        assert.ok(dtMs > 0 && dtMs <= plaza.MAX_DT_MS, `dtMs ${dtMs} out of bounds`);
      },
      {
        tickMs: plaza.TICK_MS,
        minDelayMs: plaza.MIN_TICK_DELAY_MS,
        maxDtMs: plaza.MAX_DT_MS,
        now: harness.getNow,
        setTimer: harness.setTimer,
        clearTimer: harness.clearTimer,
      },
    );

    scheduler.start();
    assert.equal(scheduler.isRunning(), true);
    for (let i = 0; i < 1000; i++) {
      assert.equal(harness.fireNext(), true, `tick ${i} should be scheduled`);
    }
    scheduler.stop();
    assert.equal(scheduler.isRunning(), false);

    const elapsedMs = harness.getNow();
    const avgHz = (intervals.length / elapsedMs) * 1000;
    const minInterval = Math.min(...intervals);
    const maxInterval = Math.max(...intervals);
    const shortFrames = intervals.filter((x) => x < 25).length;
    const shortDelays = scheduledDelays.filter((x) => x < 25).length;

    assert.ok(
      avgHz >= 19.8 && avgHz <= 20.2,
      `expected 1000-tick quantized avgHz in [19.8, 20.2], got ${avgHz.toFixed(4)} Hz (elapsed=${elapsedMs.toFixed(3)}ms)`,
    );
    assert.equal(shortFrames, 0, `expected 0 frames < 25ms, got ${shortFrames} (min=${minInterval})`);
    assert.equal(shortDelays, 0, `expected 0 scheduled delays < 25ms, got ${shortDelays}`);
    assert.ok(maxInterval <= 63, `expected max steady interval <= 63ms, got ${maxInterval}`);
  }

  // 3. 1000-tick high-resolution (1ms) clock sanity: avg 19.9-20.1 Hz
  {
    const harness = createVirtualTimerHarness(1);
    let ticks = 0;
    const scheduler = plaza.createTickScheduler(
      () => {
        ticks += 1;
      },
      {
        now: harness.getNow,
        setTimer: harness.setTimer,
        clearTimer: harness.clearTimer,
      },
    );
    scheduler.start();
    for (let i = 0; i < 1000; i++) {
      harness.fireNext();
    }
    scheduler.stop();
    const hz = (ticks / harness.getNow()) * 1000;
    assert.ok(hz >= 19.9 && hz <= 20.1, `expected 1ms-clock avgHz in [19.9, 20.1], got ${hz.toFixed(4)}`);
  }

  // 4. Stall recovery (300ms / 500ms / 1500ms): single tick only, re-anchor deadline, delay >= TICK_MS*0.5, dt <= 100ms
  for (const stallMs of [300, 500, 1500]) {
    const harness = createVirtualTimerHarness(WIN_QUANTUM_MS);
    const observed = [];
    const scheduler = plaza.createTickScheduler(
      (dtMs, step) => {
        observed.push({ at: harness.getNow(), dtMs, ...step });
      },
      {
        now: harness.getNow,
        setTimer: harness.setTimer,
        clearTimer: harness.clearTimer,
      },
    );
    scheduler.start();
    for (let i = 0; i < 5; i++) {
      harness.fireNext();
    }
    const beforeStallNow = harness.getNow();
    const countBefore = observed.length;

    const stallWake = beforeStallNow + stallMs;
    harness.fireNext(stallWake);

    assert.equal(observed.length, countBefore + 1, `stall ${stallMs}ms must execute exactly 1 tick (no catch-up burst)`);
    const recovery = observed[observed.length - 1];
    assert.equal(recovery.stalled, true, `stall ${stallMs}ms must be marked stalled`);
    assert.ok(recovery.dtMs <= plaza.MAX_DT_MS, `stall ${stallMs}ms dtMs (${recovery.dtMs}) must be <= ${plaza.MAX_DT_MS}`);
    assert.equal(recovery.dtMs, plaza.MAX_DT_MS, `stall ${stallMs}ms should clamp dtMs to ${plaza.MAX_DT_MS}`);
    assert.equal(recovery.nextDeadline, stallWake + plaza.TICK_MS, `stall ${stallMs}ms must re-anchor nextDeadline to now + TICK_MS`);
    assert.ok(
      recovery.delayMs >= plaza.TICK_MS * 0.5,
      `stall ${stallMs}ms next delay (${recovery.delayMs}) must be >= ${plaza.TICK_MS * 0.5}`,
    );
    const pendingAfter = harness.getPending();
    assert.ok(pendingAfter && pendingAfter.delayMs >= plaza.TICK_MS * 0.5, "scheduled timer delay after stall must be >= TICK_MS*0.5");

    let prev = stallWake;
    for (let i = 0; i < 10; i++) {
      harness.fireNext();
      const gap = harness.getNow() - prev;
      assert.ok(gap >= 25, `post-stall gap ${gap}ms must be >= 25ms`);
      prev = harness.getNow();
    }
    scheduler.stop();
  }

  // 5. Near-stall edge case (48ms late, just under 1 full tick): minDelay guard prevents <25ms burst
  {
    const step = plaza.computeNextTickSchedule(148, 50, 100, plaza.TICK_MS, plaza.MIN_TICK_DELAY_MS, plaza.MAX_DT_MS);
    assert.equal(step.stalled, false);
    assert.equal(step.dtMs, 98);
    assert.ok(step.delayMs >= plaza.MIN_TICK_DELAY_MS, `near-stall delayMs (${step.delayMs}) must be >= ${plaza.MIN_TICK_DELAY_MS}`);
  }

  // 6. stop() cancellation (outside callback & inside callback) prevents further ticks
  {
    const harness = createVirtualTimerHarness(WIN_QUANTUM_MS);
    let count = 0;
    let leakedCallback = null;
    const scheduler = plaza.createTickScheduler(
      () => {
        count += 1;
      },
      {
        now: harness.getNow,
        setTimer: (fn, delay) => {
          leakedCallback = fn;
          return harness.setTimer(fn, delay);
        },
        clearTimer: harness.clearTimer,
      },
    );
    scheduler.start();
    harness.fireNext();
    assert.equal(count, 1);
    scheduler.stop();
    assert.equal(scheduler.isRunning(), false);
    assert.equal(harness.getPending(), null, "stop() must clear pending timer");
    assert.ok(harness.getClearedCount() >= 1, "stop() must call clearTimer");
    leakedCallback();
    assert.equal(count, 1, "stale callback after stop() must not invoke onTick");
    assert.equal(harness.getPending(), null, "stale callback after stop() must not re-schedule");
  }

  // stop() invoked from inside onTick callback must not re-schedule
  {
    const harness = createVirtualTimerHarness(WIN_QUANTUM_MS);
    let count = 0;
    const scheduler = plaza.createTickScheduler(
      () => {
        count += 1;
        if (count === 2) scheduler.stop();
      },
      {
        now: harness.getNow,
        setTimer: harness.setTimer,
        clearTimer: harness.clearTimer,
      },
    );
    scheduler.start();
    harness.fireNext();
    harness.fireNext();
    assert.equal(count, 2);
    assert.equal(scheduler.isRunning(), false);
    assert.equal(harness.getPending(), null, "stop() inside onTick must not schedule another timer");
  }

  // 7. Movement speed & input lease expiry under alternating Windows dt [46.875 x4, 62.5]
  {
    const pattern = [46.875, 46.875, 46.875, 46.875, 62.5];
    const start = { x: -14, y: -14 };

    let pos = { ...start };
    let totalDt = 0;
    for (let i = 0; i < 20; i++) {
      const dt = pattern[i % pattern.length];
      totalDt += dt;
      pos = plaza.stepPlayerPosition(pos.x, pos.y, 1, 0, dt);
    }
    assert.equal(totalDt, 1000);
    assert.ok(Math.abs(pos.x - (start.x + 4.0)) <= 1e-9, `expected x=${start.x + 4.0}, got ${pos.x}`);
    assert.equal(pos.y, start.y);

    let diagPos = { ...start };
    for (let i = 0; i < 20; i++) {
      const dt = pattern[i % pattern.length];
      diagPos = plaza.stepPlayerPosition(diagPos.x, diagPos.y, 1, 1, dt);
    }
    const diagDist = Math.hypot(diagPos.x - start.x, diagPos.y - start.y);
    assert.ok(Math.abs(diagDist - 4.0) <= 1e-9, `expected diagonal distance 4.0, got ${diagDist}`);

    let leasePos = { ...start };
    let clockMs = 0;
    const untilMs = plaza.MOVE_LEASE_MS;
    let posAtExpiry = null;
    for (let i = 0; i < 20; i++) {
      const dt = pattern[i % pattern.length];
      clockMs += dt;
      if (clockMs <= untilMs) {
        leasePos = plaza.stepPlayerPosition(leasePos.x, leasePos.y, 1, 0, dt);
        posAtExpiry = { ...leasePos };
      } else {
        assert.deepEqual(leasePos, posAtExpiry);
      }
    }
    assert.ok(posAtExpiry !== null && posAtExpiry.x > start.x, "player moved before lease expiry");
    assert.ok(Math.abs(posAtExpiry.x - (start.x + 343.75 * plaza.MOVE_SPEED_PER_MS)) <= 1e-9);
    assert.deepEqual(leasePos, posAtExpiry, "position stays strictly frozen after 350ms lease expiry");
  }

  console.log(
    `PASS tick regression tests (legacy=${legacyHz.toFixed(2)}Hz, deadline-15.625ms=20.00Hz, stall-reanchor, stop-cancel, speed+lease)`,
  );
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  runTickRegressionTests();
}
