## Town walk review on f873abe

GitHub master and the clean development checkout matched at f873abe. The separate winter animation checkout was read only. Its sheet changes do not drive V3 dressed actors.

Baseline from source and PNG measurements, without player reproduction. In HandleWorldSnapshot the dressed branch skipped Walk. Body and Root shared a transform, so the subsequent absolute position replaced the bob. Shoe layer bottoms are at -1 or 0. Hair and hat tops span 429 to 540 source pixels above the origin. At 280 PPU that is 1.53 to 1.93 world units. The legacy first frames span 46 to 52 opaque-bounds pixels at 64 PPU (0.72 to 0.81 units).

Expected after change. At 576 PPU the same range is 0.74 to 0.94 units before sampling. Town uses four cached procedural boot and lift poses per dressed facing. The idle pose returns on a stationary sample. Projected movement drives phase. Root, shadow and sort order still follow the network position. These are derived poses from idle layers. Check boot overlap, aliasing, cadence and sliding visually.

Independent Roslyn compilation against local 6000.7.1f1 assemblies covered the composer, role visual, related data classes and editor check only. Project version remains 6000.3.28f1. Run Unity with -batchmode -quit -projectPath client -executeMethod PixeliveTownWalkCheck.Run -logFile town-check.log using that version. Editor execution and full build pending.

| Target | Before | After |
| --- | --- | --- |
| Windows player | Untested | Untested |
| WebGL in browser | Untested | Untested |

Only 6000.7.1f1 was listed locally. No player screenshots or browser evidence. For both targets capture the same doorway and NPC reference at fixed resolution before and after. Create each sex with different hats, shoes and coats, join town with a second observer, verify remote outfit and nickname, walk eight directions with starts, stops and quick reversals, then cross behind and in front of trees and buildings. Compare foot contact against shadow, marker clearance, occlusion, stride and idle recovery. Record browser/version and build hash. No protocol change.

## Follow-up review of 009dff7

The original commit remains available for comparison. Use the next commit on roviken/fix-town-walk-animation for the following checks.

* The actor starts with the sheet animator disabled. The first snapshot owns sprite and marker placement. A dressed pose detaches the sheet renderer. Fallback binds the current role sheet again or uses the placeholder when fewer than 40 frames are present. Verify both transitions in a player by forcing the town composer to return null for one actor. The offline tests do not instantiate PixeliveWorld.
* Female shoe layer bottoms are at -1 and male bottoms at 0. The sampler now starts at the first visible source row, samples at texel centers and keeps the pivot on row zero. The nameplate uses the highest visible row across the cycle plus 0.05 units, excluding transparent texture margins. The local marker adds 0.25 units for the nameplate. Alpha above 64 counts as visible.
* At 4 logical units/s and a 50 ms sample, projected distances are 0.070711, 0.111803 or 0.141421. Each is below one 0.2-unit step. The 0.8-unit cycle was retained. All four phases were observed for every direction over 40 ticks with reversal halfway through, idle on stop and phase zero on restart. This does not establish behavior under dropped packets or actual foot sliding.
* The old overlap pass always painted the right half last. The leading half is now nearer when facing south and farther when facing north. A red-channel test checks actual overlap pixels for SE, SW, NE and NW. The trailing foot lifts after contact. These remain procedural halves of one idle drawing.
* A town actor retains one look until replacement, removal or room cleanup. The composer evicts only unused poses beyond 16, plus copied hair tints beyond 32. Each look owns five textures and five sprites. With eight distinct live poses the limit is 24 looks, or 120 textures and sprites each, excluding deferred destruction. Original layer resources remain cached by finite asset path. The tailor shop has its own composer and preview cache.

Run from repository root with PowerShell and .NET 11. Use powershell -File tools/town-check/compile.ps1 for the partial Roslyn check, then python tools/town-check/run.py with Pillow installed. See TOWN-WALK-check.txt. The compiler script uses the locally installed 6000.7.1f1 reference assemblies without opening or migrating the project. The offline harness copies the actual composer, stride and editor checks, extracts projection and catalog code, and replaces engine operations with CPU data structures and bottom-up PNG pixels. No GPU upload, importer settings, Unity destruction timing, networking or player lifecycle is reproduced.

One offline run measured 110.729 ms for the first dressed bake including JIT and file reads, 1.504 ms for 1,000 repeated lookups, and 54.332 ms median / 88.973 ms p95 for 48 further poses. The first snapshot no longer composes the same pose twice. Row offsets are calculated once per half-row. Cold bakes remain synchronous and could hitch. Profile first entry and the first four turns separately on Windows and browser before accepting performance. These measurements are CPU harness timings only.

The run covered both sexes, six shoe/coat combinations each, uncovered wide hair, bags and tall hats including male 4 and female 3, four facings, 240 frame contacts, cache churn and a shared retained pose. Windows player and real WebGL still untested before and after. Unity 6000.3.28f1 editor checks, full client compilation, live animator fallback, first nameplate placement, NPC/door scale, environmental occlusion and multiplayer observation remain pending. No server or wire changes.
