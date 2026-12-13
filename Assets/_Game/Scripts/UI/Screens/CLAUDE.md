# CLAUDE.md — Assets/_Game/Scripts/UI/Screens

> Screen management contract, full-screen tab panels, the Esc Game Menu (save / load / options / quit), death screen
> and loading overlay.
> The Skills tab panel lives in `Scripts/UI/Skills/`, the Factions tab in `Scripts/UI/Factions/`, the Map tab in `Scripts/UI/Map/`. `IScreenPanel` contract, cursor and input lifecycle: `Scripts/UI/CLAUDE.md`.

---

## Scripts

| Script | Purpose |
|--------|---------|
| `UIScreenManager` | Opens/closes full-screen tabs. Owns `InputSystem_Actions`; listens to `InventoryToggle` (I), `QuestLogToggle` (J, the Journal), `CharacterStatsToggle` (P), `SkillsToggle` (K), `FactionsToggle` (O), `GlossaryToggle` (G) and `MapToggle` (M) input actions. `OpenFactions(faction)` opens the Factions tab with that faction selected (stats-screen rank line). Reads `PlayerStateManager` (never writes it) to refuse `OpenTab` while `IsInDialogue` / `IsDead` / `IsIncapacitated` / `IsExecuting`; wires the tab buttons. |
| `IScreenPanel` | Interface every full-screen tab panel implements — contract in `Scripts/UI/CLAUDE.md` → IScreenPanel Contract. |
| `ITabGate` | Optional on a tab root (spec-map-tab): `CanOpen(out refusal)`. See Gated tabs below. |
| `CharacterStatsUI` | Stats tab (P, Slate & Bone pick 18B): Progression / Vitals / Attributes / Factions name–value rows; attribute rows are pickable and fill the card beside them; one rank row per faction membership (heading hidden when unaligned; a click opens the Factions tab). Text from the pure `StatsScreenModel`. Implements `IScreenPanel`. |
| `StatsScreenModel` (static, pure) | Row texts (`Experience`, `Pair`, `Total` — Defense shows its lowest value), the attribute card (`Card`: "does" text, Trained / From equipment / Total, or for Defense Trained 0 + Slash / Blunt / Pierce) and Asked for by (unlearned catalog skills needing the stat, then carried / worn weapons scaling with it). Tested by `StatsScreenModelTests`. |
| `OptionsUI` | Game Menu sub-panel (not a tab), implements `IScreenPanel` (the Game Menu owns the cursor). `MusicVolumeRow` / `SfxVolumeRow` sliders → `MusicVolumeSettings.Set` / `SfxVolumeSettings.Set` live; `OnScreenOpen` syncs the slider without notify, `OnScreenClose` flushes PlayerPrefs. Add new settings as rows that are siblings of `Title` under `OptionsUI`. |
| `GameMenuUI` | Esc menu (UX 26A: slate column on the left, PAUSED top right, word rows with `SlateMenuRowUI`, Esc key cap on Resume and Back; save / load and Options open in the same column): Resume / Save Game / Load Game / Options / Quit (confirm, `permanent`). Pauses (`timeScale = 0`) + unlocks cursor; Close restores both. Save button disabled with `SaveSystem.CanSave` reason. Hides (without touching timeScale / cursor) on `OnLoadStarted`. |
| `SaveSlotListUI` / `SaveSlotEntryUI` | Slot list sub-panel (UX 27C, `Prefabs/UI/SaveSlotList.prefab`, shared by the Game Menu and the start menu). Save · Load words on a hairline (Save refused while `!CanSave`); rows = picture well, slot name, "region · Level n · date · played h:mm". A click picks a row; the picked row shows its verbs (Save / Load, Delete in danger colour); double-click runs the verb. Save mode: manual slots, overwrite confirm. Load mode: all slots, in-game load confirm. `Show(mode, onLoad)`: with `onLoad` (start menu) the list is Load only and a load runs at once with the slot id. Delete confirm is `permanent`. Thumbnails are decoded per refresh and destroyed on refresh / hide. Static `FormatSlotLabel` / `RegionName` / `FormatDetails(slot, catalog)` / `FormatTimestamp` / `FormatPlaytime` (tested by `SaveSlotListFormatTests`). |
| `SlateMenuRowUI` | One Esc-menu word row: lit (fill + bar, bone label) on hover / select, idle bone 85 %, `SetInteractable(false)` greys the label (Save blocked). |
| `MainMenuUI` | Start menu on `MainMenuCanvas` in `Scenes/MainMenu.unity`: New Game / Continue (newest valid slot via `SaveFileStore.MostRecentValid`, detail line under it, disabled with "No saved game") / Load Game (shared `SaveSlotList` with `onLoad`) / Quit. New Game opens `OriginPickUI`; Begin calls `GameSession.SetOrigin(id)` then loads `Core` (Single); Continue / Load call `GameSession.RequestLoad(slot)` first. Esc: confirm → list → nothing. Sets `timeScale = 1` and unlocks the cursor on start. |
| `OriginPickUI` | New Game origin pick (`Window/OriginPick` in `MainMenu.unity`): one `ActionButton` per `OriginCatalogSO` origin (built in `Awake`, label auto-sized, selected one tinted), the origin's artwork (`Artwork` Image left of `Details`, `OriginSO.artwork`, hidden when null; images in `Art/UI/Origins/`), name + detail text (`FormatDetails`: description, bonuses, skill, belongings "Sent ahead with the Company baggage cart:" or "You arrive with nothing.", tested by `PlayerOriginTests`), Begin. `Show(onBegin)` selects the default origin; `MainMenuUI` hides it in `ShowMain` (Back / Esc). |
| `ConfirmDialogUI` | Shared confirm card (`Prefabs/UI/ConfirmDialog.prefab`): `Show(message, verb, onYes, onNo, permanent)`, `Cancel`, `Hide`, `IsOpen`. The verb is the Yes label (Overwrite, Load, Delete, Quit); No is Cancel with an Esc cap. Owns its own `InputSystem_Actions` `UI.Submit`: Enter confirms unless `permanent` (`EnterConfirms`), and then the Enter cap is hidden — a permanent loss (Delete save, Quit without saving) needs a click. `Show` clears the EventSystem selection and the buttons have Navigation None, so Enter never re-clicks a selected button. Esc reaches it through the host's Back routing. `SaveSystem` ignores F9 while it's open. |
| `DeathScreenUI` | On `OnPlayerDied` waits 2 s (realtime), pauses, unlocks the cursor: Load last save (newest valid slot) / Load quicksave (if valid) / Restart (only with no valid save → `SaveSystem.RestartNewGame`) / Quit. Re-shows if a load finishes with the player still dead. |
| `SleepUI` | Bed sleep panel (`SleepScreen`, always active): hour picker + sleep fade — see SleepUI below |
| `LoadingOverlayUI` | Black "Loading…" panel on its own Canvas (sort 100), driven by `OnLoadStarted` / `OnLoadFinished`. |

---

## Esc menu layout (`Editor/UI/MenusSlateLayoutBuilder`)

`Tools/UI/Build Slate Menus` (idempotent; MCP `return Game.Editor.MenusSlateLayoutBuilder.Build();`) builds the
Game Menu column in `UICanvas`, `SaveSlotEntry` / `SaveSlotList` / `ConfirmDialog` prefabs, the region catalog, and
wires `SaveSystem._regionCatalog` (Core) and `MainMenuUI._regionCatalog` + the list's place in the start-menu window
(MainMenu). The Game Menu `Panel` carries a `HideHudWhileOpen` (the HUD clock would cover PAUSED). Previews:
`GameMenu`, `SaveLoad`, `ConfirmDialog`, `Options`.

---

## ScreenTab Enum

- `ScreenTab` is declared in `UIScreenManager.cs`; `_tabPanelRoots[]` and `_tabButtons[]` in `UIScreenManager` are
  indexed by it and must have the same length, ordered by `ScreenTab` value — a mismatch causes
  `IndexOutOfRangeException` at runtime.
- Adding a new tab requires: new enum value + new entry in both arrays (on `UICanvas.prefab`) + a `TabButton_*` in
  `TabBar.prefab`. Inserting before an existing value shifts it — reorder both arrays in the same change. Values today:
  Inventory 0, QuestLog 1, CharacterStats 2, Skills 3, Factions 4, Glossary 5, Map 6 (Glossary and Map appended, so their
  strip positions come from sibling order, not the value).
- `UICanvas` overrides each tab button's width on its `TabBar` instance (the layout group doesn't drive widths): a
  width change must be made on the `UICanvas` instance, not only in `TabBar.prefab`. **Seven words** INVENTORY · JOURNAL ·
  GLOSSARY · STATS · SKILLS · FACTIONS · MAP (UX picks 11A / 17C, entries 22 / 30; built by `InventorySlateLayoutBuilder`,
  also run by `JournalSlateLayoutBuilder` through `BuildTabStrip`): heading 24 px, each as wide as its word, height 54,
  gap 26, on a hairline. A screen announced before it exists is a greyed label in `GreyedTabWords` (no `Button`, no
  `ScreenTab`; empty since MAP became a tab). Turning one into a tab: an entry in
  `InventorySlateLayoutBuilder.ClonedTabButtons` (clones `TabButton_QuestLog`, deletes the greyed word it replaces; how
  `TabButton_Glossary` and `TabButton_Map` were made), a `ScreenTab` value, its removal from `GreyedTabWords`, and the
  tab root wired at the new index (the screen's own builder, as `GlossarySlateLayoutBuilder.WireCanvas`). The button tints its **label** (grey, bone on hover, bone when disabled = the open tab); `UpdateTabButtonStates` shows the open tab's `ActiveBar` child. `Player.prefab` overrides the strip's `sizeDelta` on its nested `UICanvas`: the strip keeps a `ContentSizeFitter` and a left pivot so nothing depends on that size.
- `Menus` is a **zero-size** rect at the screen centre (its children's positions are centre-relative): a tab root with stretch anchors needs `sizeDelta` 1920 × 1080 (as `QuestLogUI` and
  `FactionScreenUI` have), or its top-left-anchored panels end up around the screen centre.

---

## Gated tabs (`ITabGate`, spec-map-tab)

- A tab root with an `ITabGate` (today only `MapScreenUI`: no map carried) may refuse. `OpenTab` asks it **after** the
  dialogue / dead / Game Menu / world-screen refusals (no toast there), raises the refusal on `_onTabRefused`
  (`Data/Events/OnTabRefused`, a NOT POSSIBLE toast through `NotificationToastUI`) and returns false; the open tab stays.
- The gated word is greyed by swapping the button's `ColorBlock` (normal / highlighted / pressed / selected →
  `UiSlate.Disabled`; the builder's own colours are kept from the first refresh). It stays interactable: a click toasts
  the refusal, and non-interactable means "open" in the strip. Refreshed on `_onInventoryChanged`
  (`OnPlayerInventoryChanged`), `_onLoadFinished`, `OnEnable`, `Start` (starting items raise no event) and every
  `UpdateTabButtonStates`.
- The gate is read while the tab root is **inactive** (before opening) and while it is open (strip refresh): never
  depend on its `Awake` / `OnEnable`. When the open tab's gate starts refusing (the last map sold while M is open),
  `HandleGateInputsChanged` closes it without a toast.

---

## UIScreenManager — Open/Close Flow

`OpenJournal(QuestSO)` opens the Journal tab on one quest (`QuestLogUI.ShowQuest` → `QuestListPanelUI.Reveal`: switches
to the word holding it, then selects it); the Glossary's "Appears in" links use it. `OpenFactions(faction)` is the same
pattern for the stats screen's rank lines.

1. Input action fires (or tab button clicked).
2. If the requested tab is already active → close it (toggle).
3. Otherwise → close current tab, open new tab.
4. `OnScreenOpen()` / `OnScreenClose()` are called on the panel's `IScreenPanel` implementation.
5. No player state is set — `OpenTab` only reads `PlayerStateManager` (`IsInDialogue` / `IsDead` / `IsIncapacitated` / `IsExecuting` → refuse).

---

## CharacterStatsUI Notes

- Holds direct MonoBehaviour refs (`LevelSystem`, `XPSystem`, etc.) — intentional prototype shortcut; no dedicated event
  channel exposes all needed values yet. They are **`Player.prefab` overrides**; the newer `_inventory`, `_equipment`,
  `_playerSkills` fall back to `GetComponent` on `_playerStats` (all on the Player root). Worn items come from
  `EquipmentSystem.Equipped` (equipping removes an item from the inventory).
- Repaints on open and, coalesced in `LateUpdate`, on `_onLevelUp`, `_onLPChanged`, `_onXPGained`, health / stamina,
  `_onStatsChanged`, `_onPlayerFactionChanged` and `_onLoadFinished` (a load raises no stat event).
- Layout (`HubTabsSlateLayoutBuilder`): `HubListPool` rows in the slate column (`Prefabs/UI/Stats/StatsRow.prefab`,
  Glossary heading prefab), `HubCardUI` card at x 944 kept level with the picked row by `DetailCardFollowerUI`. The first
  open picks Strength; rank rows call `_screenManager.OpenFactions(faction)` (`_screenManager` is wired on the
  `UICanvas` instance). Public `Paint(StatsSnapshot)` / `Select(stat)` for the edit-mode preview.
- `static FormatDefense` is kept for `DamageDefenseTests`.

---

## Input Handling

- `UIScreenManager` owns the `InputSystem_Actions` instance for menu toggles (lifecycle: `Scripts/UI/CLAUDE.md` → Input).
- `UI.Cancel` (Esc) routing in `UIScreenManager.HandleCancel`: open tab → close it; Game Menu open →
  `GameMenuUI.HandleBack()` (confirm → sub-panel → Resume); otherwise open the Game Menu **only if**
  `_wasGameplayLastFrame` (sampled in `LateUpdate`: cursor locked, not dead, not loading). The previous-frame sample is
  what stops the Esc that closes dialogue / container / trade (their own Cancel handlers re-lock the cursor in the same
  frame, in undefined order) from also opening the menu.
- Tab toggles and `OpenTab` are ignored while the Game Menu is open or the player is dead / in dialogue, and **whenever no
  tab is open but the cursor is already unlocked** — a world screen (container, cooking, sleep incl. fade, trade) owns it.
  This gate is generic: a new world screen needs no wiring as long as it unlocks the cursor while open.
- `OnLoadStarted` closes every tab.

---

## SleepUI

- `Open(clock, defaultHour, onConfirm(int))` (default = `TimeConfigSO.morningHour`).
- `−` / `+` buttons and horizontal `UI.Navigate` (arrows / A-D; stepped only when the direction changes from 0 — Navigate
  is a PassThrough Vector2 that performs on every value change) step the target with `SleepRules.StepHour`.
- The panel buttons have Navigation None and `SleepButton` is re-selected on open and after each step, so Enter / Space
  always confirm.
- `TargetText` "Sleep until HH:00 (N h)" ("under 1 h" for a sub-hour gap) and the "Day N, HH:MM" header refresh in
  `Update` only when the minute / target / hour count changes (the clock runs while open); Sleep → `onConfirm(targetHour)`.
- `PlaySleep(atBlack)` (unscaled fade out → callback → fade in → `Close`), `Cancel` (Esc, ignored mid-fade), closes on
  `OnPlayerDied` / `OnPlayerKnockedOut`. `IsOpen` covers the fade (save / load blocked).

---

## Pause Rule

Only the Game Menu and the death screen set `Time.timeScale = 0`; character tabs never pause. Every exit path restores
it (Resume / Esc, load finish / fail). Coroutines and fades used while paused must use realtime waits.
The parry slow-mo (`Combat/ParrySlowMotion`, ~0.4 s at 0.3×) is the only other writer: it backs off as soon as a screen
writes `timeScale`, so the screens keep writing plain 0 / 1 and need no change (`Scripts/Combat/CLAUDE.md` → Perfect parry).

---

## Gotchas

- `UIScreenManager` does **not** implement `IScreenPanel` itself — it is the controller, not a panel.
