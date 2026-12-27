# CLAUDE.md — Art/UI

> Loaded when Claude accesses files in this folder. UI art: AI-generated **UI sprites** (`Sprites/`), layout
> previews (`Previews/`), item icons (`Items/`, own CLAUDE.md), inventory filter glyphs (`Inventory/`, own CLAUDE.md) and
> the parchment map art (`Maps/`, drawn by `Tools/UI/build_map_art.py` — `Scripts/UI/Map/CLAUDE.md`) and the main menu
> key art (`MainMenu/`, see Main menu key art below).
> Covers the sprite catalog, the sprite prompt template and the Unity import recipe. Use `/ui:create <element|screen>` to get ready-to-use prompts. Art direction (palette, materials,
> banned words): `Art/ART_DIRECTION.md`. UI **code** rules: `Scripts/UI/CLAUDE.md`; `UICanvas` hierarchy:
> `Prefabs/UI/CLAUDE.md`.

---

## Topic Files

| File | Read when |
|------|-----------|
| `UI_METRICS.md` | Sizing a sprite for a screen, resolving a screen name into its sprites, or re-measuring the layout (UI metrics + screen catalog) |

---

## Goal: Implementable Sprites, Not Screenshots

Every generation produces **one reusable sprite** that drops into an existing `Image` — never a screen
mockup. A full-screen restyle test (`Mockups/action bar mockup test.png`) comes back as a
painted scene — UI baked into the background, items painted into slots, layout ignored, Gemini watermark —
nothing in it can be sliced or reused.

What makes a sprite implementable:

- **Full-bleed** — the element fills the whole image edge to edge. Gemini has no alpha, so there must be
  no background to cut out; a rectangular full-bleed sprite needs none.
- **9-slice ready** — even border on all four sides, plain uniform centre. One square source then
  stretches to any `RectTransform` (a 64×64 slot, a 420×72 button, a 768×800 panel) — **the aspect ratio of
  the generated image doesn't matter**, only the border.
- **Empty** — no icons, items, text, numbers: content comes from child `Image` / `TMP_Text`.
- **Flat, even light** — Unity tints it (`Image.color`, Button Color Tint) and stretches it; baked highlights
  and shadows break both.
- **Shared** — a small set reused across screens (the slot well serves the action bar, inventory and
  equipment), not per-screen art.

### Who owns what

| Concern | Owner |
|---------|-------|
| Exact sizes, layout, fonts | The **prefab** `RectTransform`s — mirrored in `UI_METRICS.md` |
| Look of each element | The **sprite** (this folder) |
| Border thickness on screen | **Sprite border** (Sprite Editor) + `Image.pixelsPerUnitMultiplier` |
| States (hover / selected / pressed / disabled) | **Unity tint** by default (one sprite); a variant sprite only when the shape must change (Sprite Swap) |

---

## Sprite Catalog

Shared sprites, file `Sprites/UI_<Sprite>.png` (variants `UI_<Sprite>_<State>.png`). "On-screen border" is
the border thickness wanted in game; the import step converts it.

| Sprite | Used by (prefab → `Image`) | In-game sizes | On-screen border | Image type | States |
|--------|---------------------------|---------------|------------------|------------|--------|
| `SlotWell` ✅ | `ActionBarSlot` background (formerly `ItemSlot` and `EquipmentSlot` too) (border 128/134 src px) | 64×64, 80×80, 88×88 | 6 (action bar, icon 52), 4 (item / equipment slot, multiplier 32) | Sliced | Tint — `_normalColor` 0.85 gray, `_hoverColor` warm (1, .95, .85), `_selectedColor` brass (1, .82, .5); optional `SlotWell_Selected` |
| `Panel` | Inventory / detail / quest / skills / stats panels, container & trade columns, dialogue band, game-menu window, confirm window | 384×800 … 1100×300 | 16 | Sliced | — |
| `Card` | Interaction prompt card, notification toast, speech bubble | ~147×61, toast rows | 6 | Sliced | — |
| `Button` | `Common/ActionButton` (menus, death screen, confirm, detail actions) | 420×72, 220×72, 160×80 | 8 | Sliced | Tint (`ActionButton` uses Color Tint) |
| `Tab` | Unused since the Slate & Bone strip (tabs and the Journal words are plain words on a hairline) | 243×100, 160×80 | 8 | Sliced | Tint; optional `Tab_Active` |
| `KeyBadge` | Interaction prompt `KeyBadge`, action-bar key label backing | 32×32, 20×16 | 4 | Sliced | — |
| `BarTrack` | Health / stamina / XP bar background | 384×22, 384×6 | 3 (XP: 1) | Sliced | — |
| `BarFill` | Health / stamina / XP fill — **one neutral sprite tinted per bar** (dull red, ochre, brass) | 384×22 inset 2 | none | Health: **Filled** horizontal (`fillAmount`); stamina / XP: Simple (scaled by `localScale.x`) | — |

Made locally, not AI-generated (spec-inventory-equipment-paper-doll):

| Sprite | What | How |
|--------|------|-----|
| `EquipmentSilhouette` | Paper-doll hero figure, 520×1400 (2× its 260×700 `Image`), fill `#352B21` + 2 px `#5E4C38` outline baked in, transparent | `Tools/Blender/make_equipment_silhouette.py` (base hero canonical head + body, ortho front, arms lowered until the hands sit ±100 px from the centre line). Sprite, no mipmaps, Simple `Image`, white tint |
| `LeaderDash` | 11×4 white dash (columns 0–5 opaque, 6–10 clear) | Written once from a `Texture2D` (`EncodeToPNG`); Wrap **Repeat**, Point, no mipmaps; `Image` **Tiled** = 6 px dash / 5 px gap on screen, colour = line state |
| `QuestDivider` | **Unused since spec-hud-slate-and-bone** (lozenge banned; the banner has a flat bar). Quest banner ornament (spec-quest-banner): centre lozenge, dots, tapered rules, end curls; 2048×192 warm near-white, transparent, imported at 1024 | `Tools/Blender/make_quest_banner_sprites.py` (round-bevelled curves, ortho top render, Workbench studio). Sprite, no mipmaps, Clamp, Simple `Image` + `preserveAspect`, **tinted per banner kind** |
| `EyeOpen` / `EyeClosed` | Witness eye (spec-pickpocket-core): almond with corner curls, iris ring, lozenge pupil / the shut lid with three lashes; 256×160 warm near-white, transparent | `Tools/Blender/make_pickpocket_sprites.py` (the banner script's vocabulary; strokes sized for ~4× downscale). Sprite, no mipmaps, Clamp, Simple `Image` + `preserveAspect` (64×40), tinted torch (seen) / TextSecond 75 % (unseen) |
| `ReachTrack` | **Unused since spec-hud-slate-and-bone** (flat well track). Pickpocket meter track: two thin parallel rules with an end curl each side, 1024×96; the fill runs between the rules (inner span x 52–972 px) | Same script. Simple `Image` 340×32, tinted brass (dried blood on the twitch) |
| `ReachNotch` | **Unused since spec-hud-slate-and-bone** (flat 3×20 bars). Small lozenge (outline + raised core), 64×64 — one per pocket layer on the track | Same script. Simple `Image` + `preserveAspect` 16×16, tinted brass / torch / dried blood |
| `QuestBackdrop` | Soft dark elliptical alpha gradient behind the banner texts, 1024×256 | Same script (numpy). Simple `Image`, white tint |
| `AbilityKick` | Placeholder kick glyph (spec-hud-kick-cooldown-icon): a boot in a front thrust (sole to the right, toe up) with three speed streaks; 256×256 white on transparent | `Tools/UI/make_ability_glyphs.py` (PIL, drawn at 4× and downsampled; a new ability adds its glyph there). Import set by `HudSlateLayoutBuilder.EnsureGlyphSprite`: Sprite, no mipmaps, Clamp, max 256. Simple `Image` + `preserveAspect` (30×30 in the 40 px well) tinted TextSecond 30 % under a radial copy (bone ready, TextSecond 60 % cooling). Replace with a drawn glyph only through Meshy, after Valentin approves the prompt and cost |
| `SlateWell` | 16×16, 2 px white edge around a near-black centre (Slate & Bone flat well) | Created by `InventorySlateLayoutBuilder.EnsureWellSprite`; Sliced, Point, no mipmaps. The `Image` tint colours the edge (bone / torch / moss), the centre stays dark. Used by the paper-doll slots, list icon wells, filter lozenges and the inventory detail buttons |
| `SlateWellDashed` | 16×16, 2 px white edge in 4 px dashes, clear centre | Created by `CraftingSlateLayoutBuilder.EnsureDashedWellSprite`; border 4, `Image` **Tiled**, Point, no mipmaps, tinted bone at 45 % alpha: the edge of an empty crafting-pot well (22A) |
| `OutlineFrame` | 9×9 white, border 3 | Created by `InventoryEquipmentLayoutBuilder`; Sliced with `fillCenter` off = the 3 px outer ring of a selected / valid equipment slot |

Not 9-slice sprites — **filter glyph icons** `Inventory/UI_Filter_<Name>.png` (inventory filter tabs): own
prompt and import in `Inventory/CLAUDE.md`.

Sprites not worth generating: crosshair (8×8), dividers / hairlines (use a 1-px tinted `Image`), scrollbars
(tinted `Panel` / `Button` at small size).

---

## Fonts (`Fonts/`)

`BarlowCondensed-SemiBold.ttf` (SIL OFL, licence beside it) + `BarlowCondensed-SemiBold SDF.asset` (**static** TMP asset
holding the characters `SlateFonts.EnsureHeadingFont` lists; a new character: add it there, run
`Tools/UI/Complete Slate Heading Font`): the Slate & Bone heading face, always
in capitals. `BarlowCondensed-SemiBold SDF Shadow.mat` (made by `HudSlateLayoutBuilder.EnsureShadowMaterial`: the same
atlas with a black 85 % underlay) is for heading text over the open world (`EntityUI` names).
`BarlowCondensed-SemiBold SDF Sign.mat` (made by `CampMarksPlacer`: the same look with TMP's Overlay shader, so nothing cuts it) is for the camp signs' names (`SignNames`).

`SourceSans3-Regular.ttf` (+ `SourceSans3-OFL.txt`) → `SourceSans3-Regular SDF.asset`: the body face of every Slate &
Bone screen and the HUD (UX DESIGN.md → Typography). A **static** atlas (2048², sampling 90, so play never rewrites the
asset in git) holding ASCII, Latin-1, Latin Extended-A and `– — ‘ ’ “ ” • … − × ± ≈ ≤ ≥ ° → ← ↑ ↓ ↔`; anything else
falls back to `LiberationSans SDF`. A character added to UI strings outside that set: add it to `SlateFonts.BodyExtras`
and rerun the tool, which completes the atlas in place. **Never delete the asset to rebuild it**: every Slate text
points at its GUID, and a new asset gets a new one. `IMFellEnglish-Italic SDF.asset` (static, 1024², ASCII + Latin-1 +
`‘ ’ “ ” … – —`, Liberation fallback) is the parchment map's hand only.
Both are built by `SlateFonts` (`Editor/UI/`), whose `Tools/UI/Apply Slate Body Font` also swaps Liberation Sans for
the body face in the Slate & Bone prefabs and `UICanvas` subtrees (idempotent; the builders' body constant points to
it). A shared prefab that non-Slate screens also use (`Common/ActionButton`) stays on Liberation; its instances inside
Slate prefabs carry the body font as an override. A new Slate prefab with body text goes into `SlateFonts.ScopePrefabs`.
Every screen is on the Slate faces now (death, sleep, loading and the start menu since
spec-death-main-menu-origin-sleep-loading-slate-and-bone); `LiberationSans SDF` is still the TMP default font and the
fallback. No face has ❖ ◆ ◊ ▲ ● ✕ ✓: draw such marks as a rotated `Image`,
not as text.
**An italic or bold text never uses Ellipsis.** TMP looks the "…" up with the text's style and, for a styled text,
searches only the font weight table (empty; filling it with the regular asset would draw italic upright), so it logs
"The character used for Ellipsis is not available" and truncates anyway. Builders set a style with
`InventorySlateLayoutBuilder.Style` (Truncate for a styled Ellipsis text); code that switches a text's style at runtime
sets `overflowMode = UiSlate.EllipsisCut(text)` beside it (`CookingUI` result line, `SaveSlotEntryUI` details). Test:
`UiSlateTextTests`.

---

## AI Generation (done by the user, outside Unity)

The user generates sprites in their own image tool from the prompt — Claude does **not** call
`generate_image`. Save the result as `Sprites/UI_<Sprite>.png`. Assume no real alpha (Gemini-class models
paint a background) — hence full-bleed sprites. Ask for a **square** image in the prompt.

State variant: attach the base sprite `Sprites/UI_<Sprite>.png` as the reference image and save as
`Sprites/UI_<Sprite>_<State>.png` — image-to-image from the base keeps the two consistent.

### Prompt template

Keep every unslotted line **verbatim** across sprites — that is what makes the set read as one UI.

```
A single game UI texture tile for a dark medieval fantasy RPG in the style of Gothic 1 and 2, square image.
Subject: {ELEMENT}.
The element fills the entire image edge to edge: its outer border touches all four edges of the image.
No background, no margin, no drop shadow, no scene around it.
Seen perfectly flat and straight-on, orthographic, no perspective, no tilt, perfectly symmetrical,
rectangular outer edge with square corners.
{BORDER}
Materials: {MATERIALS}.
Even, flat, soft lighting with no strong highlights, no cast shadows, no vignette, no glow.
Muted earthy palette: near-black brown, charcoal, aged iron, dark leather, weathered wood, bone and
parchment tones. No saturated colors, no gloss.
No text, no letters, no numbers, no icons, no items, no symbols, no ornaments in the centre, no watermark.
{STATE}
```

| Slot | Fill |
|------|------|
| `{ELEMENT}` | One line from *Writing `{ELEMENT}`* |
| `{BORDER}` | Framed sprites: `A frame of even thickness on all four sides, about one eighth of the image width, with identical corners; inside it a plain, uniform, low-detail centre that can be stretched without visible distortion.` — `BarFill`: `No frame and no border at all: a uniform surface texture that looks the same at the left and right edges, so it can be stretched or cropped horizontally.` |
| `{MATERIALS}` | From `ART_DIRECTION.md` *Materials Vocabulary*, 2–3 materials + one wear cue (per-sprite defaults below) |
| `{STATE}` | Empty for the base sprite. Variant: `Same tile as the reference image, identical shape, materials and proportions; only change: <state change>.` |

### Writing `{ELEMENT}`

Material + form, no quality words, nothing that would end up in the stretched centre.

| Sprite | `{ELEMENT}` | `{MATERIALS}` default |
|--------|-------------|------------------------|
| `SlotWell` | `a square recessed inventory slot: a raised frame around a sunken, dark, plain well` | `blackened iron frame with four small rivets at the corners, dark worn leather well, light scratches` |
| `Panel` | `a large panel background: a narrow frame around a plain dark surface` | `dark weathered oak frame, aged dark leather surface, faint grain and wear` |
| `Card` | `a small information card: a thin frame around a plain dark surface` | `thin blackened iron edge, dark aged parchment surface, soot-darkened` |
| `Button` | `a flat rectangular button plate: a bevelled frame around a plain surface` | `dark weathered wood plate, blackened iron edging, scuffed` |
| `Tab` | `a tab button plate: a frame on all four sides around a plain surface` | `dark leather over wood, stitched edge, worn` |
| `KeyBadge` | `a small square key badge: a thick frame around a plain dark centre` | `tarnished bronze frame, near-black centre, chipped` |
| `BarTrack` | `an empty recessed track for a status bar: a frame around a dark sunken groove` | `blackened iron frame, near-black groove, rust spots` |
| `BarFill` | `a status bar fill texture, light neutral beige-gray so it can be tinted any color` | `brushed, slightly mottled matte paint with faint grain` |

Variant `<state change>` examples: `SlotWell_Selected` → `the frame is dull brass instead of black iron`;
`Tab_Active` → `the surface is slightly lighter and the edge is dull brass`.

---

## Import Into Unity (Unity side)

1. **Texture importer:** Texture Type *Sprite (2D and UI)*, Sprite Mode *Single*, **Mesh Type Full Rect**
   (required for Sliced / Tiled), Max Size **256** (1024 source is overkill for UI), Filter Bilinear,
   Wrap Clamp.
2. **Border — in source-image pixels.** `TextureImporter.spriteBorder` (and the Sprite Editor) use the
   **source** resolution, not the Max-Size-downscaled one: on a 1024 source, measure the frame's inner edge
   (~128) and enter that — entering 32 gives a border of 8 at 256. `BarFill`: 0. Verify with
   `sprite.border` (reported at the imported size: 128 → 32 at 256).
3. **`Image`:** assign the sprite, set the type from the catalog. The importer scales pixels-per-unit with
   the downscale (100 → 25 at 256), so on-screen border = **source border ÷ `pixelsPerUnitMultiplier`** →
   multiplier = `source border / on-screen border` (`SlotWell`: 128 / 6 = 21.33 in `ActionBarSlot`,
   128 / 4 = 32 in the retired `ItemSlot`).
4. **States:** keep the existing tint (`Image.color`, Button Color Tint). Tints **multiply** the sprite, so
   the old near-black placeholder colors (`_normalColor` ≈ 0.15–0.2 gray) hide it — set normal to ~0.85 gray
   (leaves room for a brighter hover) and use warm / brass tints for hover / selected, both on the script
   fields and on the `Image.color` itself. Sprite Swap only for generated variants.
5. **Preview:** `UILayoutCapture.Capture("<Screen>")` → `Previews/UI_<Screen>_Preview.png` to check the
   result in layout without entering play mode.

---

## Document pages (`Documents/`)

**Handwriting:** one face per `DocumentHand`, each a static SDF (ASCII, curly quotes, dashes) built by `SlateFonts.EnsureHandFont`: `NothingYouCouldDo`
(Neat), `ReenieBeanie` (Rough), `LaBelleAurore` (`Voss`, the Warden's hand), `CedarvilleCursive` (the clerk), all SIL OFL, and `Schoolbell` (Chalk, Apache 2.0), licences beside
them. Size and line pitch per hand: `DocumentWindowBuilder.Hands`. `Schoolbell SDF Chalk.mat` eats the letters with `Documents/T_ChalkGrain.png` (full
`TextMeshPro/Distance Field` shader, the mobile one has no face texture); it is made once, tune it by hand.

`UI_Document_Sheet` / `_Book` / `_Slate.png`: blank pages of the reading window, drawn by `Tools/UI/build_document_art.py` (Pillow). A painted page can replace
one in place: same proportions, **no writing in the picture** (Unity draws the text), sides a multiple of 4 px, transparent round the shape. If its margins
differ, change the text boxes in `Editor/UI/DocumentWindowBuilder` and run `Tools/UI/Build Document Window`. Text colours: `UiSlate.Ink`, `UiSlate.Chalk`.

---

## Main menu key art (`MainMenu/`)

- `MainMenu/MainMenu_KeyArt.png` (1920 × 1080): the full-screen picture behind the start menu's bare words (UX 29B), on
  `MainMenuCanvas/KeyArt` (envelope 16:9, a 45 % slate scrim over it). Today a **Meshy repaint** (2026-12-13,
  `image_to_image` nano-banana-pro, task `01a2716c-48ce-7415-94a8-693efd0dcdc2`, 9 credits; output 1376 × 768 scaled to
  1920 × 1080): river valley, log palisade and tower on the right, dark forest under the menu words. It came back with a
  hard-edged dark band over the left third, removed locally (the band was a flat ×0.62 darkening: the pixels left of
  x 340 multiplied back by ~1.6, seam blended). Its source was a game capture of StartingTown from vista V6 "Tooth top"
  (`docs/World/Areas/area-001/spatial.json`) made by `Tools/UI/Capture Main Menu Key Art`
  (`Editor/UI/MainMenuKeyArtCapture`) — **running that tool again overwrites the painting** with a new capture (MCP
  `return Game.Editor.MainMenuKeyArtCapture.Capture();`, edit mode). It opens Core + StartingTown additively and makes
  Core active while rendering (its sun, sky and fog). Over MCP the call times out while StartingTown loads, but finishes:
  wait, then check the PNG.
- Import: Sprite (Single), no mipmaps, max size 2048, compressed HQ (set by the tool).
- A painted version replaces the PNG in place (same path, same GUID: nothing to rewire). It was a Meshy
  `image_to_image` repaint of the capture; a new one is made in Tripo Studio (`.claude/rules/tripo-studio.md`), **only
  after the user approves the prompt and its cost**; never `generate_image` / OpenRouter.
- With no sprite, `MainMenuUI` warns once and shows the slate colour.

## Layout Tools (`Editor/UI/UILayoutCapture`)

- `UILayoutCapture.Measure("<Screen>", depth)` — the screen's rects at 1920×1080 (x,y top-left, w×h, grid
  cells, font sizes). Use it to refresh `UI_METRICS.md` and to read the in-game size of an element.
- `UILayoutCapture.Capture("<Screen>")` — renders the screen of `UICanvas.prefab` (or, for `MainMenu` / `OriginPick`,
  a copy of `MainMenuCanvas` in a preview scene, MainMenu opened additively for the copy and put back) offscreen (edit
  mode; those two need MainMenu open in Play mode) to `Previews/UI_<Screen>_Preview.png`; runtime-toggled panels are shown, every `Image` rect is outlined. A **preview of the implemented UI**, not
  a generation input.
- `UILayoutCapture.Capture(screen, width, height, textScale, hudScale)` — the same at a resolution (the canvas's
  `CanvasScaler` factor) and a text size / HUD scale, to `Temp/UiScaleCaptures/UI_<Screen>_<w>x<h>_t<pct>_h<pct>.png`.
- `UILayoutCapture.Check(screen, width, height, textScale, hudScale)` — list of problems: text past its box (15 % of
  its size), a cut label showing nothing but "…", a button label cut, a graphic leaving the screen (masks counted), HUD
  corner groups overlapping each other / the subtitles / the dialogue band. **`CheckMatrix()`** (`Tools/UI/Check UI Scale
  Matrix`) runs every screen × 100 / 140 / 200 % × 1280×720 / 2560×1440 / 3840×2160 (HUD × 75 / 100 / 150 %), writes
  `Temp/UiScaleCaptures/matrix.txt` and a 4K 200 % capture per screen. Must report 0 issues. It takes ~2 min: over MCP
  the call can drop while Unity keeps running — wait for `matrix.txt`.
- Screens: `HUD`, `Inventory` (filter tabs built via `InventoryFilterBarUI.BuildTabs`, shared `header` hidden), `Journal` (sample Counted Twice rows and page), `Glossary` (every person met, Aldo Serra's page), `Map` (Map of the Valley listed, picked and shown whole), `Character`, `Factions`, `Skills`, `Container`, `Trade`, `Give` (these three: real items in the rows, third row of the left list picked, card placed), `Crafting` (Recipes
  view: real cooking recipes, first one picked, its materials "in use", NEEDS + stepper), `CraftingExperiment` (two
  ingredients in the pot, the bread row picked with "Add to the pot"), `Dialogue` (8A sample rows), `DialogueLine` (a line + Continue), `GameMenu`, `SaveLoad` (sample Load rows, Slot 1 picked), `Options` / `OptionsControls` / `OptionsDisplay` (Game Menu Options: Accessibility with Subtitle size picked, Controls with Interact picked, Display with Text size picked; `ScreenDef.OptionsCategory` / `OptionsPick`), `Sleep`, `DeathScreen` (a last-save
  line, Restart hidden), `DeathNoSave` ("No saved game", Restart + Quit), `MainMenu`, `OriginPick` (the Joiner picked),
  `ConfirmDialog`, `Loading` (`UILayoutCapture.Screens` — update it when the
  hierarchy changes). Menu: `Tools/UI/Capture All Layout Previews`. MCP: `execute_code` →
  `return Game.Editor.UILayoutCapture.Capture("Inventory");`.

---

## Constraints From the Implementation

- **1920×1080 reference** — `UICanvas` is Screen Space Overlay with a `CanvasScaler` (Scale With Screen Size,
  1920×1080, Expand): sizes are 1080p pixels at every resolution. Text grows with the text-size setting (up to 200 %).
- **Item icons are square with a flat mid-gray background baked in** (`Items/CLAUDE.md`) — the `SlotWell`
  centre must read well around a gray square: dark and plain.
- **Stat polarity colors** (`StatPolarity`) and the **illegal (theft) prompt red** are text tints — use the
  palette's muted green / dried-blood red, never saturated.
- Tab strip words: **Inventory · Journal · Glossary · Stats · Skills · Factions · Map** (keys I · J · G · P · K · O · M;
  Map greyed at runtime while no map is carried).
