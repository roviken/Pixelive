# Character Selection v1 — Design Spec and Concept Archive

> **IMPORTANT NOTICE:** The images archived in this directory are **AI-generated concept images, NOT runtime screenshots**. They document visual direction, composition, and UI layout intent for Character Selection v1 and its winter town destination. They do not represent finished Unity runtime builds, final pixel-art sprites, or live multiplayer captures.

## Concept Images

### Character Selection Concept

![Character selection v1 concept image](./exec-37aaed1b-d9d1-43fc-8dea-95450ed092aa.png)

*Source filename: `exec-37aaed1b-d9d1-43fc-8dea-95450ed092aa.png`*

Shows the proposed twilight winter-square backdrop, semicircular lantern-lit stone stage, top-left back button (`<-`), two sample pixel-art characters (`冬野` and `小莓`), active selection halo and checkmark, and the right-hand framed navy-and-gold selection panel (`选择角色`).

### Town Scene Reference

![Winter town scene reference concept image](./exec-f0b88b84-14e6-43d0-b044-1b511e5b3163.png)

*Source filename: `exec-f0b88b84-14e6-43d0-b044-1b511e5b3163.png`*

Shows the target in-world winter plaza aesthetic that players enter after confirming their character: matching twilight palette, cobblestone square, central holiday tree with gifts, arched stone North Gate, bakery and post-office cabins, warm street lamps, matching character silhouettes (`冬野` with an overhead active-player triangle marker and `小莓`), and minimal corner HUD cues (`2/8` room occupancy portraits and audio toggle).

## Functional Design Specification (v1)

### 1. Character Slot & Pagination Indicator (`01/06`)

- The v1 design targets a roster of **6 character slots**, surfaced with a compact `01/06` slot/pagination indicator (zero-padded current slot index over total slot count).
- Because the concept image displays only two starter examples (`冬野` and `小莓`) side by side, the `01/06` counter and slot navigation controls (e.g., previous/next arrows or page selector) must be added explicitly in the production UI layout without crowding the stage or panel.
- Switching slots updates both the stage focus and the portrait/nameplate inside the right-hand selection panel.
- Slots that are not yet authored or unlocked should remain visibly distinguishable from selectable characters (e.g., locked or coming-soon state) rather than disappearing and shifting indices.

### 2. Selected State

- **Stage feedback:** As illustrated on `冬野` in the concept image, the currently selected character stands inside a warm golden glowing ground ring with subtle snowflake sparkles and displays a circular gold checkmark badge centered above the nameplate.
- **Nameplate treatment:** Every character on stage carries a framed wooden/bronze-and-gold snow-dusted nameplate below the feet. The selected character's plate pairs with the active checkmark indicator; unselected characters remain clearly legible without the ring or checkmark.
- **Panel synchronization:** The right-hand `选择角色` panel mirrors the active selection by displaying the matching gold-bordered pixel portrait thumbnail flanked by laurel accents beside the character name badge.
- **Confirmation clarity:** Changing selection immediately moves focus ring, checkmark, portrait thumbnail, and displayed character name as a single atomic UI state change so the player always knows which avatar will enter town.

### 3. Nickname Input

- **Placement and visual style:** A dedicated row inside the right-hand panel labeled `昵称`, containing a high-contrast cream text field with a visible cursor caret (sample text `小雪人` in the concept image) and a dice-icon randomizer button attached to its right edge.
- **Entry behavior:** Players can type a custom temporary nickname or click the dice button to cycle/generate a friendly preset nickname.
- **Display and validation:** Nicknames must preserve crisp legibility for both CJK and Latin characters, trim leading/trailing whitespace, enforce the server-configured length limit, and display clear inline feedback if empty or rejected before entry.
- **In-world handoff:** The confirmed nickname is passed into the town join flow so the same name appears consistently for the player and other participants in the room.

### 4. Try-On / Preview

- **Entry point:** A secondary outlined button inside the selection panel marked with a coat-hanger icon and the label `试穿搭配`.
- **Purpose:** Opens a live character preview mode (or expandable drawer/modal over the same lit winter stage) allowing players to inspect how the selected character looks before committing to enter the town.
- **Scope for v1:** While full wardrobe catalogs may roll out incrementally, the try-on flow should establish a non-destructive preview state (try changes on the stage character, reset/cancel cleanly back to defaults, or confirm back into the main selection panel) without altering the selected nickname or leaving the character-selection screen.

### 5. Enter Town Action

- **Primary CTA:** A prominent warm gold, snow-dusted button anchored at the bottom of the right-hand panel reading `进入小镇 →`.
- **Confirmation flow:** Clicking `进入小镇 →` locks the button briefly to prevent duplicate join submissions, validates the selected character ID and nickname, submits the join request, and transitions the player into the winter town plaza referenced above.
- **Failure recovery:** If connection or validation fails, the UI must re-enable the button, preserve the player's selected slot and nickname, and present an actionable inline error message instead of silently stalling.
- **Back navigation:** The top-left `<-` button provides an explicit exit back to the previous screen without triggering a town join.

### 6. Layered Outfit / Modular Dress-Up Slot Reservation

To avoid reworking character prefabs, rendering pipelines, or selection state later, v1 reserves architectural slots for future **layered outfit / modular dress-up** support even if initial playable characters ship with fixed outfits:

- **Logical equipment layers (back-to-front / anchor order):**
  1. `base_body` — base character silhouette, skin tone, and animation skeleton
  2. `bottom` — trousers, skirts, or tights
  3. `footwear` — boots or shoes
  4. `top` — inner shirt, sweater, or base torso layer
  5. `outerwear` — coats, capes, or jackets (e.g., toggle coat, fur-trimmed red coat)
  6. `neck_accessory` — scarves, ties, or collars (e.g., yellow winter scarf)
  7. `hair` — hairstyle base (with optional front/back sub-layers for depth sorting)
  8. `headwear` — berets, hats, or ribbons
  9. `bag_or_back` — crossbody satchels, backpacks, or back props
  10. `hand_or_held` — optional held seasonal props (reserved for future events)
- **Data contract rule:** Each character preset stores an outfit loadout referencing stable layer keys so the selection panel, `试穿搭配` preview, and town world sprite renderer can consume the same loadout shape.
- **Fallback behavior:** Missing optional layers render cleanly as empty; unauthored layers remain hidden in the v1 UI rather than showing broken placeholders.
- **Sorting consistency:** Any future layered sprites must follow the same foot-anchor depth sorting and palette constraints as the town plaza scene so characters integrate cleanly behind props, lanterns, and other players.

## Provenance and File Integrity

Both PNGs are archived verbatim from the original AI-generated concept outputs without re-encoding or resizing. Per the repository root `.gitattributes` rule (`*.png lfs`), both PNGs are stored as **Git LFS pointers** in Git history; the hashes below match the original raw PNG byte streams byte-for-byte.

| Role | Filename | Size (bytes) | SHA-256 | Git Storage |
| --- | --- | ---: | --- | --- |
| Character selection concept | `exec-37aaed1b-d9d1-43fc-8dea-95450ed092aa.png` | `2425579` | `8d0e324e2f30c680bdf1f4fbd09e7cf832173220567432f32065876c0d2b7c92` | Git LFS (`*.png lfs`) |
| Winter town scene reference | `exec-f0b88b84-14e6-43d0-b044-1b511e5b3163.png` | `3130037` | `a6fd9219781c8b793ba2498f35c659e85e85fa872ff64c63f73bd3649dcb2d81` | Git LFS (`*.png lfs`) |
