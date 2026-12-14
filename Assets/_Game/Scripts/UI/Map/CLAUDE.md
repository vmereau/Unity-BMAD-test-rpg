# CLAUDE.md — Assets/_Game/Scripts/UI/Map

> Loaded when Claude accesses files in this folder. The Map tab (M, `ScreenTab.Map` = 6; spec-map-tab, UX picks 23A /
> 24A / 25A): the maps the hero carries, drawn on parchment. Hub rules (strip, `IScreenPanel`, `ITabGate`):
> `Scripts/UI/Screens/CLAUDE.md`.

---

## Files

| File | Role |
|------|------|
| `MapScreenModel` | Pure rules (tested by `MapScreenModelTests`): `CarriedMaps` (distinct maps in inventory order), `HasMap`, `PickAfterRefresh`, `NoMapLine` ("I have no map."), view math `FitScale` / `ClampZoom` (1 = whole map, `MAX_ZOOM` 3) / `ClampOffset` (edges stay outside the frame, a narrower axis stays centred) / `ZoomAround` (keeps the point under the cursor) |
| `MapScreenUI` | `IScreenPanel` + `ITabGate` on the tab root: one row per map, no heading (spec-map-tab-drop-heading; `HubListPool` with no heading prefab, `StatsRow` prefab), the pick kept while still carried, else the first; open / pick (even of the shown map) → whole map; repainted on `_onInventoryChanged` while open when the carried maps change (none left: the manager closes the tab). Owns an `InputSystem_Actions` for `UI.MapHome` (Home → whole map; UI input lifecycle). `CanOpen` reads the inventory on the **inactive** root: `_inventory` is resolved lazily (`GetComponentInParent<InventorySystem>(true)`: UICanvas is nested under the Player root). Public `Paint(maps, pick)` for the edit-mode preview |
| `MapViewUI` | On the masked viewport (parchment fill, catches the pointer): `IScrollHandler` (one zoom step of ×1.2 per wheel event, around the cursor), `IDragHandler` (left drag moves), `ShowWhole`. The art `Image` is anchored / pivoted at the viewport centre; size = art size × fit × zoom |

Data: `ScriptableObjects/Items/MapItemSO` (`_mapArt` sprite). Asset `Data/Items/Item_MapOfTheValley.asset` (buy 60 /
sell 15, sold by the Storekeeper, world prefab `Prefabs/Items/Item_MapOfTheValley.prefab`: a flat cube with the map
material `Art/Items/MapOfTheValley/M_MapOfTheValley.mat`).

Layout: `Editor/UI/MapSlateLayoutBuilder` (`Tools/UI/Build Slate Map`, idempotent) builds `Prefabs/UI/Map/MapUI.prefab`
(column 70 / 850; list at 126,122; hairline + key hints at y 980 with fixed-width caps and words so larger text sizes
auto-size inside them; frame 968,120, 904 × 714 = an 880 × 690 viewport in a 12 px slate frame with a 2 px bone edge and
a hairline 6 px out), nests it under `UICanvas/Menus`, fills slot 6, wires the gate channels and the toast, rebuilds the
strip, imports the map art. Preview: `UILayoutCapture` `Map`.

---

## Map art (placeholder)

`Tools/UI/build_map_art.py` (Pillow, no Unity) draws `Art/UI/Maps/Map_Area1_Valley.png` (2816 × 2208, the 880 × 690
frame × 3.2, so the whole-map view matches the mockup and 3× zoom stays sharp) and the item icon
`Art/UI/Items/Item_MapOfTheValley_Icon.png`. It ports `valley_svg(…, "parch")` of the UX sheet generator
(`ux-…-2026-12-11/.working/build_map_sheet.py`): shapes and names are that sheet's constants (from `spatial.json`), the
font `Art/UI/Fonts/IMFellEnglish-Italic.ttf`. Re-run it after editing the shapes, then re-import. Import: Sprite,
mipmaps on, Trilinear, Clamp, Max Size 4096 (set by the builder). **Final art is a later task**: ask before any Meshy
call, with its cost.

---

## Rules

- Never a position mark, marker, fog or anything updated by play (25A, EXPERIENCE → HUD → Never shown).
- A new map = a new `MapItemSO` asset with its art; nothing else to wire (the column lists every carried map).
- The tab never pauses the game.

---

## Code Review Checklist — Map

| Severity | Pattern |
|----------|---------|
| HIGH | Anything on the map that follows the player or game state (marker, position, revealed area) |
| MEDIUM | `CanOpen` depending on something set in `Awake` / `OnEnable` — the gate is read while the tab root is inactive |
