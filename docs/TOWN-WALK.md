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
