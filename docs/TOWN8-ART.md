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

The female default requires f_body_0, f_face_0, f_hair_3, f_hat_0, f_shoe_0 and f_coat_0. Existing slot IDs come from PixeliveAppearanceCatalog.ItemId. The same appearance string is used in multiplayer. Additional outfits activate only when every selected layer is present. The importer keeps NPOT size, point sampling, no mipmaps and no CPU texture copy. The importer limit is 4096 per side. Each uncompressed 1152-square RGBA layer costs about 5.06 MiB before overhead. Six unique layers cost about 30.4 MiB. The shared library requests one texture at a time, creates only visited sprite cells and releases sheets after their last actor. Distinct multiplayer wardrobes can still be expensive. Measure VRAM and turn latency in actual players.

Run python tools/town-check/art.py client/Assets/Pixelive/Resources/Town8 to validate PNG geometry, default completeness, static walks, head clearance and soles. Run PixeliveAtlasCheck.Run in Unity batch mode to check row selection, all 96 cells per role, direction changes and incomplete fallback. The standalone PNG checker has only seen temporary rectangular test masks. Those passed the two default grids and a deliberate eight-pixel pivot error was rejected. No art was supplied at implementation time. An artist still needs to inspect front and rear layers, fitted hats, readable contact poses and transitions. Check the same NPC and doorway and have a remote observer compare appearance and sorting on both targets.
