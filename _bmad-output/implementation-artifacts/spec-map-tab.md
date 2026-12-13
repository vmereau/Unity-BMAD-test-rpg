---
title: 'Map tab (owned parchment maps, no markers)'
type: 'feature'
created: '2026-12-13'
status: 'done'
baseline_commit: 'b048d6bd489b25d62df10d112e9eef7af2ad2f3e'
context:
  - '{project-root}/_bmad-output/planning-artifacts/ux-designs/ux-Unity-BMAD-test-rpg-2026-12-11/EXPERIENCE.md'
  - '{project-root}/_bmad-output/planning-artifacts/ux-designs/ux-Unity-BMAD-test-rpg-2026-12-11/DESIGN.md'
  - '{project-root}/_bmad-output/planning-artifacts/ux-designs/ux-Unity-BMAD-test-rpg-2026-12-11/.working/build_map_sheet.py'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** MAP is a dead greyed word in the hub strip and M does nothing. The UX (23A, 24A, 25A, mockup b-compare-8) asks for a Map tab where the hero looks at the maps they own, Gothic-style: an item on parchment, never a minimap or a marker.

**Approach:** A map item type holding its art; a Slate & Bone tab (column "Maps I carry" + key hints, the picked map framed on the right) with wheel zoom, drag and Home; M toggles it, refused with a toast while no map is carried. One placeholder Area 1 map drawn by a Python script, sold by the Storekeeper.

## Boundaries & Constraints

**Always:** `MapItemSO : ItemSO` (menu Items/Map) with a map art sprite; detail category "Map", Misc filter; tradable / droppable like any item. Strip keeps INVENTORY · JOURNAL · GLOSSARY · STATS · SKILLS · FACTIONS · MAP; MAP becomes `ScreenTab.Map = 6` (appended). Column: heading MAPS I CARRY, one row per distinct carried map in inventory order (owned maps only), key hints at the bottom "Wheel zoom · Drag move · Home whole map · M close" with key caps. Map frame at x 968, y 120, 880 × 690 map inside a slate frame (2 px bone edge + hairline 6 px out). Picked map: kept while still carried, else the first. Opening the tab or picking a map shows the whole map. Wheel zooms around the cursor between the whole map and 3×; drag moves; the map never leaves the frame; Home (new UI action `MapHome`, both input files) shows the whole map. MAP word in `UiSlate.Disabled` while no map is carried (refreshed on inventory change and load finish), normal tab colours otherwise; M or a click on MAP with no map → refusal toast "I have no map." (NOT POSSIBLE card), no tab opens, the open tab stays. Art = ink on parchment as `build_map_sheet.py` 23A: hatched mountains outside the rim, trees as rings, dashed roads, river and lake in map-water over map-water-fill, names and title in IM Fell English Italic (`Art/UI/Fonts/IMFellEnglish-Italic.ttf`); colours from DESIGN.md. Item "Map of the Valley", buy 60, sell 15, in the Storekeeper's stock (count 1). Icon drawn by the same script. Colours `UiSlate`, fonts `SlateFonts`, texts under `UiTextScaleGroup`, `GameLog` only, layout from an idempotent builder (no hand-edited prefab YAML).

**Ask First:** Any Meshy call (final map art or icon), with its cost. Any change to the Storekeeper beyond adding the one stock line.

**Never:** A position / hero mark, markers, fog or anything updated by play; a minimap or compass; `generate_image` / OpenRouter; new save data (maps are plain inventory items); pausing the game while the tab is open.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| No map | M pressed in play, no map carried | Toast NOT POSSIBLE / "I have no map."; cursor stays locked | Same from a click on MAP inside the hub |
| First map | Buy Map of the Valley | MAP word turns grey→normal; M opens the tab, row picked, whole map shown | N/A |
| Two maps | Carry A then B, pick B | B shown at whole-map view; reopen → B still picked | B sold/dropped → A picked |
| Stack | Same map ×2 | One row | N/A |
| Zoom bounds | Wheel past 3× or below whole | Clamped; map edges stay at or outside the frame | N/A |
| Missing art | Map item without a sprite | Row listed, frame shows plain parchment | One warning per item |

</frozen-after-approval>

## Code Map

- `Assets/_Game/ScriptableObjects/Items/ItemSO.cs`, `KeyItemSO.cs` -- item base / small subclass pattern
- `Assets/_Game/Scripts/UI/Inventory/ItemDetailFormatter.cs`, `ItemFilter.cs` -- category + filter switches (concrete before base)
- `Assets/_Game/Scripts/UI/Screens/UIScreenManager.cs` -- `ScreenTab`, `OpenTab`, toggle handlers, `UpdateTabButtonStates`
- `Assets/_Game/Scripts/UI/Glossary/GlossaryUI.cs` -- `IScreenPanel` tab pattern; `HubListRowUI` / `HubListPool` rows
- `Assets/_Game/Editor/UI/GlossarySlateLayoutBuilder.cs`, `InventorySlateLayoutBuilder.cs` -- builder, `ClonedTabButtons` / `GreyedTabWords`, `WireCanvas`
- `Assets/_Game/Scripts/UI/HUD/NotificationToastUI.cs` -- refusal channels → `HandleRefused`
- `Assets/_Game/InputSystem_Actions.inputactions` + `.cs` -- `MapToggle` exists; add UI `MapHome`
- `Assets/_Game/Editor/NPCs/NpcShopEditor.cs` -- `SetStock(npc, item, count)` on the scene shop inventory
- `Assets/_Game/Data/Events/OnPlayerInventoryChanged.asset`, `OnLoadFinished.asset` -- refresh signals

## Tasks & Acceptance

**Execution:**
- [x] `Tools/UI/build_map_art.py` (new) -- PIL port of `valley_svg(…, "parch")` at 2816 × 2208 (2× supersampled), no hero mark, plus a 256 px icon; writes `Assets/_Game/Art/UI/Maps/Map_Area1_Valley.png` and the icon in `Art/UI/Items/` -- placeholder art
- [x] `ScriptableObjects/Items/MapItemSO.cs` (new) + formatter / filter cases + tests -- item type
- [x] `Scripts/UI/Map/MapScreenModel.cs` (new, static) -- `CarriedMaps`, `PickAfterRefresh`, `NoMapLine`, zoom / pan clamp math -- testable rules
- [x] `Scripts/UI/Map/MapScreenUI.cs`, `MapViewUI.cs` (new) -- `IScreenPanel` + `ITabGate`; rows, pick, view reset; `MapViewUI` scroll / drag handlers; `MapHome` input with the UI input lifecycle -- behaviour
- [x] `Scripts/UI/Screens/ITabGate.cs` (new) + `UIScreenManager.cs` -- `ScreenTab.Map`, M handler, gate check in `OpenTab` raising `_onTabRefused`, grey word refresh on inventory / load -- navigation
- [x] `Data/Events/OnTabRefused.asset` (new `GameEventSO_String`) + `NotificationToastUI` `_onTabRefused` → `HandleRefused` -- toast
- [x] `Editor/UI/MapSlateLayoutBuilder.cs` (new, `Tools/UI/Build Slate Map`) -- `Prefabs/UI/Map/MapUI.prefab` (column, heading, rows, key hints, frame, viewport), nest under `UICanvas/Menus`, slot 6; `InventorySlateLayoutBuilder`: `TabButton_Map` replaces `TabWord_Map`; wires channels -- layout
- [x] `Data/Items/Item_MapOfTheValley.asset` + Storekeeper stock via `NpcShopEditor.SetStock`, StartingTown saved -- content
- [x] `Editor/UI/UILayoutCapture.cs` -- `Map` screen; capture `UI_Map_Preview.png` at 100 % and 200 % -- review image
- [x] `Assets/Tests/EditMode/MapScreenModelTests.cs` -- matrix rows -- tests
- [x] `Scripts/UI/Map/CLAUDE.md` (new), `Scripts/UI/Screens/CLAUDE.md`, `Scripts/UI/CLAUDE.md`, `ScriptableObjects/Items/CLAUDE.md`, `Assets/_Game/CLAUDE.md` (actions), `Scenes/STARTING_TOWN.md` (shop), root `CLAUDE.md` index -- docs

**Acceptance Criteria:**
- Given a map carried and no tab open, when M is pressed, then the Map tab opens with MAP bone over its bar; M again closes it; I / J / G / P / K / O still switch tabs.
- Given the Map tab open, when the wheel, a drag and Home are used, then the map zooms around the cursor, moves, and returns to the whole map.
- Given both builders run twice, then the second run changes nothing, and the preview matches 24A at 100 % and 200 % text.

## Design Notes

`ITabGate { bool CanOpen(out string refusal); }` on a tab root lets `UIScreenManager` refuse a tab without knowing about maps; it reads the gate on the inactive root, so `MapScreenUI` resolves the player inventory lazily (serialized ref, else `GetComponentInParent<InventorySystem>(true)`). Greying swaps the MAP button's colour block (kept from the builder) rather than disabling it, because a non-interactable tab button means "open" in the strip.

## Verification

**Commands:**
- `python Tools/UI/build_map_art.py` -- expected: both PNGs written
- Unity `run_tests` EditMode -- expected: all pass; console has no `error CS`

**Manual checks (if no CLI):**
- `UI_Map_Preview.png`: column with one row and key hints, framed parchment on the right; nothing overlaps at 200 %.
- Play: M with no map → toast; buy the map from the Storekeeper; M → map, zoom / drag / Home.

## Spec Change Log

- Review (iteration 1, patches only, no loopback): the open tab now repaints when the carried maps change and closes
  when its gate starts refusing; picking the shown map shows it whole; a failed inventory lookup is retried; the wheel
  step is floored at 1.01; the detail category checks maps before the item flags (as the filter does). Deferred: none.
  Rejected: the art script's open-curve ends (faithful to the mockup's SVG), scroll-delta magnitude (one step per
  wheel event, a mouse game), more than ~17 maps overflowing the column.

## Suggested Review Order

**The gate: a tab that can refuse**

- Entry point: the gate is asked after the silent refusals, toasts, and keeps the open tab.
  [`UIScreenManager.cs:146`](../../Assets/_Game/Scripts/UI/Screens/UIScreenManager.cs#L146)

- Greyed word by ColorBlock swap; stays clickable since non-interactable means "open".
  [`UIScreenManager.cs:351`](../../Assets/_Game/Scripts/UI/Screens/UIScreenManager.cs#L351)

- Inventory / load events re-grey the word and close an open tab that now refuses.
  [`UIScreenManager.cs:336`](../../Assets/_Game/Scripts/UI/Screens/UIScreenManager.cs#L336)

- The contract: must work with the root inactive or open.
  [`ITabGate.cs:12`](../../Assets/_Game/Scripts/UI/Screens/ITabGate.cs#L12)

- M routed like the other toggles.
  [`UIScreenManager.cs:311`](../../Assets/_Game/Scripts/UI/Screens/UIScreenManager.cs#L311)

**The Map tab**

- Gate reads the inventory lazily: the root is inactive when asked.
  [`MapScreenUI.cs:86`](../../Assets/_Game/Scripts/UI/Map/MapScreenUI.cs#L86)

- Open: carried maps, pick kept while carried, whole map shown.
  [`MapScreenUI.cs:94`](../../Assets/_Game/Scripts/UI/Map/MapScreenUI.cs#L94)

- Pooled rows (no destroy on repaint), public for the edit-mode preview.
  [`MapScreenUI.cs:114`](../../Assets/_Game/Scripts/UI/Map/MapScreenUI.cs#L114)

- Picking (even the shown map) resets to the whole map.
  [`MapScreenUI.cs:134`](../../Assets/_Game/Scripts/UI/Map/MapScreenUI.cs#L134)

- Repaint only when the carried list really changed.
  [`MapScreenUI.cs:154`](../../Assets/_Game/Scripts/UI/Map/MapScreenUI.cs#L154)

**View math (pure, tested)**

- Zoom 1–3× around the cursor, edges never inside the frame.
  [`MapScreenModel.cs:75`](../../Assets/_Game/Scripts/UI/Map/MapScreenModel.cs#L75)

- Clamp keeps a narrower axis centred.
  [`MapScreenModel.cs:60`](../../Assets/_Game/Scripts/UI/Map/MapScreenModel.cs#L60)

- Wheel and drag handlers feed the model; Apply sizes and places the art.
  [`MapViewUI.cs:54`](../../Assets/_Game/Scripts/UI/Map/MapViewUI.cs#L54)

**Data, input, art**

- The map item: an ItemSO holding its art.
  [`MapItemSO.cs:10`](../../Assets/_Game/ScriptableObjects/Items/MapItemSO.cs#L10)

- Home action hand-added to both input files.
  [`InputSystem_Actions.inputactions:1088`](../../Assets/_Game/InputSystem_Actions.inputactions#L1088)

- Placeholder parchment map ported from the UX sheet generator.
  [`build_map_art.py:168`](../../Tools/UI/build_map_art.py#L168)

- Storekeeper sells the one Area 1 map.
  [`STARTING_TOWN.md:786`](../../Assets/_Game/Scenes/STARTING_TOWN.md#L786)

**Layout and peripherals**

- Idempotent builder: prefab, frame, hints, canvas wiring, strip.
  [`MapSlateLayoutBuilder.cs:43`](../../Assets/_Game/Editor/UI/MapSlateLayoutBuilder.cs#L43)

- MAP word turned from a greyed label into a cloned tab button.
  [`InventorySlateLayoutBuilder.cs:59`](../../Assets/_Game/Editor/UI/InventorySlateLayoutBuilder.cs#L59)

- Model tests: carried maps, pick rule, zoom / clamp / zoom-around.
  [`MapScreenModelTests.cs:1`](../../Assets/Tests/EditMode/MapScreenModelTests.cs#L1)
