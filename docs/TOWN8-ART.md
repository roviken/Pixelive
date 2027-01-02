# Town8 art handoff

Place manifest.json and PNGs under client/Assets/Pixelive/Resources/Town8. Include Unity .meta pairs. The loader is optional. An absent manifest, missing item, conflicting draw order or invalid dimensions keeps the full V3 composite fallback. The prototype boot deformation is never treated as finished eight-way art.

Use one transparent RGBA PNG per item or split part. Use the same geometry for every layer. The default is 96 by 144 pixels per cell, 1152 by 1152 per texture. Each row starts at the left. Rows from the top are N, NE, E, SE, S, SW, W, NW in screen space. Columns 0 through 7 are a complete walk, 8 through 11 are idle. Start walk with the same leading foot for every row. Keep a fixed foot origin (48,132) in top-left coordinates, with the last opaque shoe row at y=131. Target about 115 visible pixels at 144 PPU. Place shadows on the existing ground decal only.

Example manifest for the male default follows. Measure top per layer across all poses from the top of its cell. The smallest value determines head clearance. Assign unique order values across simultaneously worn parts. Optional orderByDirection has eight integer values and overrides order. Repeat item with distinct paths for rear and front pieces. Dye layers use white or neutral shaded input multiplied by the selected V3 hair palette. Supply a fitted variant if hat clipping requires it, and review the overlap before accepting that outfit.

```json
{
  "cellWidth":96, "cellHeight":144, "footX":48, "footY":132,
  "ppu":144, "cycle":0.8, "idleFps":4,
  "layers":[
    {"item":"m_body_0","path":"Town8/m_body_0","order":20,"top":24},
    {"item":"m_face_0","path":"Town8/m_face_0","order":40,"top":30},
    {"item":"m_hair_0","path":"Town8/m_hair_0","order":60,"top":17,"dye":true},
    {"item":"m_shoe_0","path":"Town8/m_shoe_0","order":25,"top":105},
    {"item":"m_coat_0","path":"Town8/m_coat_0","order":30,"top":48},
    {"item":"u_scarf_0","path":"Town8/u_scarf_0","order":50,"top":43}
  ]
}
```

The example cycle 0.8 is the C# field default on PixeliveTownAtlas, in projected world units. The shipped Resources/Town8/manifest.json uses cycle 0.45. A missing or invalid manifest does not use that atlas cycle: Load returns null and the composite fallback uses PixeliveTownStride, one cycle per 0.8 projected units and four phases.

The female default requires f_body_0, f_face_0, f_hair_3, f_hat_0, f_shoe_0 and f_coat_0. Existing slot IDs come from PixeliveAppearanceCatalog.ItemId. The same appearance string is used in multiplayer. Additional outfits activate only when every selected layer is present. The importer keeps NPOT size, point sampling, no mipmaps and no CPU texture copy. The importer limit is 4096 per side. Each uncompressed 1152-square RGBA layer costs about 5.06 MiB before overhead. Six unique layers cost about 30.4 MiB. The shared library requests one texture at a time, creates only visited sprite cells and releases sheets after their last actor. Distinct multiplayer wardrobes can still be expensive. Measure VRAM and turn latency in actual players.

Run python tools/town-check/art.py client/Assets/Pixelive/Resources/Town8 to validate PNG geometry, default completeness, static walks, head clearance and soles. Run PixeliveAtlasCheck.Run in Unity batch mode to check row selection, all 96 cells per role, direction changes and incomplete fallback. The checker rejected a deliberate eight-pixel pivot error on temporary masks. The shipped 04-facing manifest covers 32 male, 32 female and 18 shared IDs. Run `python -B art/TownV3/build.py` to regenerate into the art directory, compare PNGs and manifest with Resources/Town8, then run `python -B art/TownV3/verify.py`. Preserve Unity metadata when refreshing. The old six-layer generator under tools/town8-male is historical.

The 2,952 west/east cell comparisons include no equal nonempty reflections. Three west caps use independently drawn profiles. The right-side tassel of f_hat_3 is hidden behind the crown in left profile. All twelve shoe layers have eight distinct north-facing walk cells, including columns 1 and 5. Body, coat and shoe together give eight distinct walk poses per direction. Hats draw above hair. Across 36 hair and hat pairs per sex, hats cover 50.25% to 77.38% of male hair pixels and 9.34% to 54.12% of female hair pixels (alpha > 0, summed across all 96 cells per pair). Visual fit, dye appearance and planted-foot motion still require art review. At most 82 simultaneous uncompressed sheets account for 415.125 MiB before other assets and driver overhead. This is an estimate, not measured resident memory.

## Historical male sample calibration

The sample manifest uses cycle 0.45. A side-view planted step travels 32 source pixels over half a cycle, so 64/144 = 0.444 units per cycle agrees within 1.3%. A full-speed horizontal 50 ms server sample moves about 0.1414 units, or 2.51 cells. The presentation root now consumes that distance over 50 ms instead of jumping 2 or 3 cells in a snapshot. Network position remains authoritative. Four samples at 60 fps in the editor captured indices 24,25,26,27,28,29,29,30,31,24,25,26. This is a controlled input sequence. Check uneven network arrival and low frame rates with a live player.

Cycle is a distance, not a duration. Town8 advances the atlas column from walked projection length, the same units as the plaza projection. Logical walk speed stays 0.004 per millisecond in every direction. Projected speed does not: at 16 ms, east and west walk 0.045255 projection units, diagonals walk 0.035777, and north and south walk 0.022627. Opposite directions match. Correction and settle can move the body, and they do not add walk-cycle distance.

One shipped 0.45 cycle therefore lasts about 0.159 seconds east or west, 0.201 seconds on a diagonal, and 0.318 seconds north or south. Those preview seconds are cycle divided by projected speed. They are not stored in the manifest. The 0.8 fallback cycle would last about 0.283, 0.358, and 0.566 seconds on the same three speeds. The 0.45 sample stays, because 64/144 still matches that sample and this pass did not remeasure planted feet in Unity. The C# default and the composite fallback stay 0.8.

The default male appearance string is 0.0.0.-.-.-.0.-.0.0 including u_scarf_0. The same dark hair, purple coat, brown boots and gold scarf are represented, but the authored art has a larger head, broader silhouette and shorter scarf than the tailor preview. Style and anatomy still need art review. Other unavailable outfits use the previous composited art. In the graphics-enabled Unity scene check the camera used the runtime plaza builder with a default boy and girl. The boy used the supplied six resources via an editor loader, the girl the composite fallback. Disabling the atlas group removed 3,676 pixels at the cabin and north gate. Walking captures changed 3,356 to 3,905 pixels each. The test asserts visibility in addition to frame index. There was no multiplayer session or live NPC in that controlled scene.
