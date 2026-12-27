# CLAUDE.md — Assets/_Game/Scripts/UI

> Loaded when Claude accesses files in this folder. Project rules shared by all UI scripts.
> Sub-folder CLAUDE.md files (`HUD/`, `Inventory/`, `Crafting/`, `Quest/`, `Skills/`, `Factions/`, `Glossary/`, `Map/`, `Dialogue/`, `Screens/`) cover
> each UI subsystem; the `UICanvas` hierarchy is in `Prefabs/UI/CLAUDE.md`.

---

## Sub-folder Index

| Folder | What's inside |
|--------|--------------|
| `HUD/` | Health / stamina / XP bars, action bar, interaction prompt card, notification toasts |
| `Inventory/` | Inventory grid, item detail panel + formatter, equipment, container (incl. loot) and trade screens |
| `Crafting/` | Cooking / smithing screen in the two-list Slate & Bone layout (`CookingUI` Experiment / Recipes words, smithing = Recipes only, three pot wells, CAN MAKE / MISSING recipe rows, card with NEEDS + quantity stepper, materials list adapter, `CraftingScreenRules`) — see `Scripts/UI/Crafting/CLAUDE.md` |
| `Quest/` | Journal tab (J): quest column, diary page, NEW ENTRY seen counts |
| `Skills/` | Skills tab (K): rows grouped by skill line, skill card, formatter |
| `Factions/` | Factions tab (O): faction rows + page, pure card model (`FactionScreenModel`) also used for the stats-screen rank lines |
| `Glossary/` | Glossary tab (G): People · Places in the hero's voice, rows under group headings, page with "Appears in" quest links (`GlossaryModel` rules) |
| `Map/` | Map tab (M): one row per carried map, the picked map on parchment with wheel zoom / drag / Home, refused with "I have no map." while none is carried (`MapScreenModel` rules) |
| `Dialogue/` | NPC dialogue panel, topic / choice display, keyboard shortcuts |
| `Screens/` | `UIScreenManager`, `IScreenPanel` contract, character stats, Game Menu (save / load / options), death screen, loading overlay |

`EntityUI` (this folder) is the world-space name / HP display shown when an entity is hovered.

**Hub list pieces** (this folder, spec-stats-skills-factions-slate-and-bone; used by the Stats, Skills and Factions tabs):
`HubListRowUI` (one 46 px row: optional emblem, name, right value / word; pickable only when bound with a pick
callback), `HubListPool` (pools group headings and rows under a list root, ordered by sibling index, so a repaint
never destroys anything: the edit-mode previews call the tabs' public `Paint`), `HubCardUI` (the framed card's body:
title, sub line, italic, body, label / value lines, a closing section with a heading and an empty line; `ColorFor`
maps `StatPolarity` to moss / danger / grey / bone). Layout: `Editor/UI/HubTabsSlateLayoutBuilder`
(`Tools/UI/Build Slate Stats Skills Factions`, idempotent, edits the tab roots in place). The Map tab's column uses them too.

---

## Canvas

- `UICanvas` (nested in `Player.prefab`) is **Screen Space - Overlay with a `CanvasScaler`**: Scale With Screen Size,
  reference **1920×1080**, match **Expand** (spec-ui-scale-text-size-hud-scale; the MainMenu canvases too). Layouts are
  authored in 1080p pixels and keep their proportions at 720p / 1440p / 4K. World Space only for diegetic UI (`EntityUI`, the camp signs' `SignNames`).
  Set up by `Editor/UI/UiScaleSetup` (`Tools/UI/Apply UI Scale Setup`, idempotent).
- Frequently changing elements get their **own nested Canvas** (e.g. `InteractionPrompt`) so they don't
  rebuild the whole `UICanvas`.
- Creating a Canvas via MCP: see the `renderMode` quirk in the root `CLAUDE.md`.

---

## UI scale settings (text size, HUD scale)

- **`UiScaleSettings`** (device settings, PlayerPrefs `settings.textScale` 1–2 / `settings.hudScale` 0.75–1.5, default
  1): `Get*` / `Set*` (clamp, NaN → default, raise `TextScaleChanged` / `HudScaleChanged`, applied live) + `Save()` when
  an edit ends. Options → Display rows; dev menus `Tools/UI/Text Size/…` and `Tools/UI/HUD Scale/…` (live in Play; in edit
  mode they only store the value).
- **Other device settings** (spec-options-screen; same pattern: static Get / Set with clamp + event, PlayerPrefs
  `settings.*`, `ResetStatics` at SubsystemRegistration): `SubtitleSettings`, `HudElementSettings` (one switch per
  `HudElement`), `DisplaySettings` (resolution / window mode, applied by `Screen.SetResolution`, real only in a build),
  `MenuPauseSettings`, and `Player/CameraSettings` (mouse sensitivity × the controller's own, invert Y). Never in save
  files. The Options rows that edit them: `Screens/OptionsCatalog`.
- **Text size** only grows text: **`UiTextScaleGroup`** on the root of every `Prefabs/UI` prefab with a TMP text
  (added by `UiScaleSetup`; nested groups own their own texts; **`UiTextScaleIgnore`** opts a subtree out — the bark
  subtitles). At 100 % authored values are restored exactly; above, `fontSize` = base × s with auto-size [base, base × s]
  (an authored auto-size range keeps its min). Ellipsis / Truncate texts (list names) get no auto-size: they grow and cut,
  capped by one line of their box; **button labels** (parent is a `Selectable`) always auto-size, never cut.
  `_growHeight` (list rows, `UiScaleSetup.RowPrefabs`) adds `UiScaleMath.RowHeightGrowth` to the row and its
  LayoutElement; `_maxWidth` widens a card up to a cap. Icons, wells and frames never scale.
- **Code that sets a font size at runtime** must use `UiTextScaleGroup.SetBaseSize` / `SetBaseAutoSize` (the group keeps
  the 100 % size in a hidden `UiTextBase`; a raw `fontSize` write is overwritten on the next apply). Code that adds texts
  under a group after `OnEnable` calls `group.Refresh()`. A text never scaled is not touched at 100 %. **Never
  `Instantiate` a scaled in-scene group as a template**: its row height / card width / column bases are read again
  from the grown rect (only text sizes travel, in `UiTextBase`) — clone the prefab asset. Fixed-height cards fit with `UiTextScaleGroup.FitTreeToHeight`
  (steps the scale down until the card fits; the inventory / two-list detail cards).
- **`UiRowColumns`** (inventory rows + column headers): fixed right-hand columns (value, type) widen up to `MaxGrow`,
  the flexible name column gives up the width. Built by the Slate layout builders.
- A fixed panel whose content outgrows it at 200 % becomes a clamped vertical scroll (`UiScaleSetup.OverflowPanels`,
  empty since the Stats tab got its scrolling list); add a panel there rather than shrinking text.
- **HUD scale**: `HUD/HudScaleUI` on the four corner groups (vitals, quick bar, toasts, clock) — see `HUD/CLAUDE.md`.
- **Body text is never under 18 px at 100 %** (`UiSlate.MIN_TEXT_SIZE`; auto-size minimums too) — only the quick-bar key
  digits are smaller (`UiScaleSetup.IsSmallTextAllowed`, test `UiScaleTests`).
- **Check** after any layout change: `UILayoutCapture.CheckMatrix()` (`Art/UI/CLAUDE.md` → Layout Tools).

---

## Cursor (HIGH)

Never touch `Cursor.lockState` / `Cursor.visible` / `CursorLockMode` — use `CursorManager.Lock()` /
`Unlock()` / `IsLocked`. Panels: `OnScreenOpen()` → `Unlock()`, `OnScreenClose()` → `Lock()`.

---

## IScreenPanel Contract

Every panel in the tab bar implements `IScreenPanel` (`Screens/IScreenPanel.cs`: `OnScreenOpen()` / `OnScreenClose()`,
called by `UIScreenManager` when the tab becomes active / is dismissed); the world screens `ContainerUI` / `NPCTradeUI`
implement it too.

- `OnScreenOpen()` is responsible for calling `CursorManager.Unlock()`; `OnScreenClose()` for `CursorManager.Lock()`.
- Do **not** call `SetActive` inside the panel — `UIScreenManager` handles panel root activation.

---

## Input

UI scripts that own an `InputSystem_Actions` (`UIScreenManager`, `MainMenuUI`, `SleepUI`, `DialogueUI`,
`ContainerUI`, `NPCTradeUI`, `GiveItemUI`, `CookingUI`, `MapScreenUI`) follow one lifecycle:

- create it in `Awake`; enable maps + subscribe in `OnEnable`; unsubscribe in `OnDisable`;
  **`Dispose()` in `OnDestroy`** so input survives disable/re-enable cycles;
- guard both `OnEnable` and `OnDisable` with `if (_input == null) return;` (the root `CLAUDE.md` lifecycle
  gotcha — `Awake` may bail out or disable the component first).

Action names (Cancel, Click, DialogueOption*, toggles): `Assets/_Game/CLAUDE.md`.

---

## Events & Updates

- Subscribe to `GameEventSO<T>` channels in `OnEnable` / unsubscribe in `OnDisable` — never in `Start`
  (missed first raises) and never poll game state in `Update`.
- Drag & drop ghosts (`ItemSlotUI`, `ActionBarSlotUI`, …) are parented to the root Canvas with `raycastTarget = false` (otherwise they block the
  drop target) and destroyed by whichever of `OnEndDrag` / `OnDrop` runs, null-guarded — **and in the slot's `OnDisable`**
  (`OnEndDrag` never reaches a slot disabled / destroyed mid-drag, so the ghost would leak).
- Text is `TMP_Text` only.
- `UiSlate` is the one source of Slate & Bone colours in code, but the `Editor/UI/*SlateLayoutBuilder`s **bake** them
  into serialized prefab fields (`InteractionPrompt._illegalColor`, `QuestBanner._failedColor`, `EquipmentSlot` valid
  colours, the pickpocket `_twitchColor`…). After changing a token, re-run the builders, then grep prefabs for the old
  float values.

---

## Code Review Checklist — UI Scripts

| Severity | Pattern |
|----------|---------|
| HIGH | `Cursor.lockState` / `Cursor.visible` used directly — must go through `CursorManager` |
| HIGH | `_input` used in `OnEnable` / `OnDisable` without the null guard |
| HIGH | Drag ghost missing `raycastTarget = false` |
| MEDIUM | `_input.Dispose()` in `OnDisable` instead of `OnDestroy` — input dead after the first re-enable |
| MEDIUM | `fontSize` written at runtime on a text under a `UiTextScaleGroup` — use `UiTextScaleGroup.SetBaseSize` (the next text-size apply undoes a raw write) |
| MEDIUM | New `Prefabs/UI` prefab with TMP text and no `UiTextScaleGroup` on its root — re-run `Tools/UI/Apply UI Scale Setup` |
| MEDIUM | `GetComponent*` in `Update` — cache in `Awake` |
| MEDIUM | Game-state polling in `Update` instead of a `GameEventSO` subscription |
| LOW | `new WaitForSeconds()` inside fade coroutines — cache per instance only, never in a `static` / shared field (concurrent coroutines would share one deadline — see `HUD/CLAUDE.md` toasts) |
