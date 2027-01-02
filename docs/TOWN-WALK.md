# Town walk QA notes

Compare the follow-up commit to 1366de8. The earlier checkpoints are 009dff7 and GitHub master f873abe with V3. The original client stays on 6000.3.28f1.

## What changed

A dressed actor on master bypassed sheet walking and the absolute root position overwrote its bob. The legacy visible first frames were 46 to 52 pixels tall at 64 PPU. The layered hair and cap tops are 429 to 540 pixels above the origin, or 1.53 to 1.93 units at 280 PPU. The 576 PPU town scale from 009dff7 gives 0.74 to 0.94 units before sampling. These are asset measurements and estimates. NPC and doorway comparisons require rendered scenes.

The world now passes decoded player position, role and appearance into PixeliveTownActor.Snapshot. A cache miss queues one request per actor. Only Update advances the shared queue. It allows at most one finished job and 24 slices per tick, checking a 2 ms target between slices. Layer reads, tint creation and GPU uploads are indivisible and can exceed that target. Compositing and frame sampling yield every 32 rows. A turn may temporarily show the previous facing of the same outfit. A new outfit immediately uses the role sheet or placeholder until ready. Superseded jobs release partial frames. Removing an actor twice cannot release another actor's reference. A failed resource load leaves the fallback until the key changes.

The cache retains live poses plus up to 16 unused poses. Tint trimming runs after completion or cancellation and keeps at most 32. The separate shop preview composer has its own lifetime. The legacy animator detaches on a dressed draw. The marker sits at HeadHeight. The self nickname anchor sits at HeadHeight + 0.25 world units. A remote nickname uses HeadHeight. On the composite fallback, HeadHeight uses the top alpha above 64 across all poses plus 0.05 units. Town8 uses the highest manifest layer plus 0.05 units.

The fallback 0.8 projected-unit cycle uses four phases. Horizontal, diagonal and vertical travel select different reach and depth. Contact shifts the farther boot upward, and passing lifts the trailing boot toward the center. Each half samples its visible sole instead of starting two rows higher. The art still comes from one idle drawing. An artist should assess the center split, depth, perspective, silhouette and cadence before visual acceptance.

## Reproduce

1. Run powershell -NoProfile -File tools/town-check/compile.ps1 from the repository root. It compiles the files listed in TOWN-WALK-check.txt with Roslyn against local 6000.7.1f1 assemblies. This partial check excludes PixeliveWorld and its network dependencies.
2. Run python tools/town-check/run.py with Pillow and .NET 11. The CPU shim uses source PNGs, the production actor, queue, composer, stride, animator and extracted projection/catalog code. The test feeds synthetic snapshots to the shared function. It bypasses JSON, transport, Unity rendering and lifecycle. The synchronous timing loop measures the direct test helper, separate from queued runtime work.
3. For Unity, copy client/Assets, Packages and ProjectSettings to a disposable client. Run the specified 6000.7.1f1 editor with -batchmode -nographics -quit -accept-apiupdate -projectPath <copy> -executeMethod PixeliveTownWalkCheck.Run -logFile <log>. Keep automatic migration in the copy only.

## Observed offline results

See TOWN-WALK-check.txt. The eight-actor case submitted zero synchronous bakes and produced four unique poses across 20 ticks. Three ticks exceeded 2 ms and the peak was 7.745 ms. The spawn/change case peaked at 13.570 ms. These numbers include host scheduling and cannot predict Unity frame time. The 48 real shoe layers were tested with three projections and four walking phases, with 6,012 source-to-idle bottom alpha checks. Red-channel side tags preserve the real shoe alpha masks for contact and pass ordering. Vertical travel is covered by grounding tests. The center overlap probes cover diagonal and horizontal travel.

## Player QA

| Target | Before | After |
| --- | --- | --- |
| Windows player | Untested by this worker | Untested by this worker |
| Real WebGL browser | Untested by this worker | Untested by this worker |

For both targets, compare the same NPC and door at fixed resolution. Record first entry, first turn and an eight-player burst with frame timings. Exercise male and female outfits, hats, bags, rapid changes, all eight directions, abrupt stops, reversals and network jitter. Check shadow contact, foot sliding, foreground occlusion, initial label position and a second client's view. Record the browser and player build IDs. No wire changes.

## 04-facing regression checks

Use Unity 6000.7.1f1 on an isolated copy. Run -batchmode -executeMethod PixeliveWorldSnapshotCheck.Run with graphics and without -quit. It runs the scene checks first, so the eight-player async test is warm. The JSON goes through HandleWorldSnapshot and the shared presentation tick with a stable room version. It bypasses connection, HUD and local input. The real server collision test is `node tools/town-check/collision.mjs` after building server.

| QA item from f873abe and 1366de8 | 04-facing result and remaining checks |
| --- | --- |
| 01 red door | Scene measurement 1.016 units versus default 0.77?0.83 visible actor. Four cabin edges block, tangent points pass, both rear edges fade. Recheck live NPC. |
| 02 label lag | Removed snapshot root jumps during interpolation and use translated UI labels. Face collision check passes. Moving player offset still needs measurement. |
| 03 cold tailor | Queue one thumbnail per tick and reuse previews. No verified cold-player frame budget. |
| 04 east direction | Both histories resolve to row 2 for eight JSON actors and stop at 32. |
| 05 WebQA | Increased Latin capital width and checked solver text. Browser font rendering unverified. |
| 06 flicker | Active Town8 bypasses reduced composite sampling. Inspect face stability in motion and during fallback. |
| 07 sliding | Camera observed all eight east cells. Eight distinct composite poses per direction. Foot slip under jitter unmeasured. |

The first 04-facing snapshot run before the hat correction took 60 editor updates (24,243 ms, peak sample 663.22 ms) on a machine running concurrent builds. This includes JSON and fallback work. It is neither a player timing nor evidence of a 33 ms budget.
