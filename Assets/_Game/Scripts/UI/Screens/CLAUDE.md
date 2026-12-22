# CLAUDE.md — Assets/_Game/Scripts/UI/Screens

> Screen management contract, full-screen tab panels, the Esc Game Menu (save / load / options / quit), death screen,
> start menu and origin pick, sleep card and loading overlay.
> The Skills tab panel lives in `Scripts/UI/Skills/`, the Factions tab in `Scripts/UI/Factions/`, the Map tab in `Scripts/UI/Map/`. `IScreenPanel` contract, cursor and input lifecycle: `Scripts/UI/CLAUDE.md`.

---

## Scripts

| Script | Purpose |
|--------|---------|
| `UIScreenManager` | Opens/closes full-screen tabs. Owns `InputSystem_Actions`; listens to `InventoryToggle` (I), `QuestLogToggle` (J, the Journal), `CharacterStatsToggle` (P), `SkillsToggle` (K), `FactionsToggle` (O), `GlossaryToggle` (G) and `MapToggle` (M) input actions. `OpenFactions(faction)` opens the Factions tab with that faction selected (stats-screen rank line). Reads `PlayerStateManager` (never writes it) to refuse `OpenTab` while `IsInDialogue` / `IsDead` / `IsIncapacitated` / `IsExecuting`; wires the tab buttons. |
| `IScreenPanel` | Interface every full-screen tab panel implements — contract in `Scripts/UI/CLAUDE.md` → IScreenPanel Contract. |
| `ITabGate` | Optional on a tab root (spec-map-tab): `CanOpen(out refusal)`. See Gated tabs below. |
| `CharacterStatsUI` | Stats tab (P, Slate & Bone pick 18B): Progression / Vitals / Attributes / Factions name–value rows; attribute rows are pickable and fill the card beside them; one rank row per faction membership (heading hidden when unaligned; a click opens the Factions tab). Text from the pure `StatsScreenModel`. Implements `IScreenPanel`. |
| `StatsScreenModel` (static, pure) | Row texts (`Experience`, `Pair`, `RowValue` — null for Defense, whose Slash / Blunt / Pierce stand in indented sub-rows from `DefenseLines`), the attribute card (`Card`: "does" text, Trained / From equipment / Total, or for Defense Trained 0 + Slash / Blunt / Pierce) and Asked for by (unlearned catalog skills needing the stat, then carried / worn weapons scaling with it). Tested by `StatsScreenModelTests`. |
| `OptionsUI` | Options (spec-options-screen, UX 38A): Game Menu sub-panel and the start menu's column, not a tab; implements `IScreenPanel` (the host owns the cursor). Category words Game · Display · Audio · Controls · Interface · Accessibility, `OptionRow` rows pooled in a clamped scroll, the framed card beside the picked row (steps, description, text-size sample or a live `SpeechBubble` entry, note), footer "Changes apply at once." + Restore defaults (asks through the host's `ConfirmDialogUI`, Enter allowed; none on Controls). Rows come from `OptionsCatalog` (pure: rows per category, `StepValue`, `Cycle`, `FormatKeys`); a change applies at once through the owning settings class, `OnScreenClose` writes PlayerPrefs to disk. Controls rows are read-only (Keyboard&Mouse bindings, "Keys can't be changed yet."; remapping is deferred, `deferred-work.md`). `OptionRowUI`: one 46 px row (slider / ‹ value › / key cap), Up / Down move the pick, Left / Right step. Public `Paint(category, pick)` for the previews. |
| `GameMenuUI` | Esc menu (UX 26A: slate column on the left, PAUSED top right, word rows with `SlateMenuRowUI`, no key caps on Resume and Back (playtest 2026-12-14 note 10-2); save / load and Options open in the same column): Resume / Save Game / Load Game / Options / Quit (confirm, `permanent`). Pauses (`timeScale = 0`) + unlocks cursor; Close restores both. Save button disabled with `SaveSystem.CanSave` reason. Hides (without touching timeScale / cursor) on `OnLoadStarted`. |
| `SaveSlotListUI` / `SaveSlotEntryUI` | Slot list sub-panel (UX 27C, `Prefabs/UI/SaveSlotList.prefab`, shared by the Game Menu and the start menu). Save · Load words on a hairline (Save refused while `!CanSave`); rows = picture well, slot name, "region · Level n · date · played h:mm". A click picks a row; the picked row shows its verbs (Save / Load, Delete in danger colour); double-click runs the verb. Save mode: manual slots, overwrite confirm. Load mode: all slots, in-game load confirm. `Show(mode, onLoad)`: with `onLoad` (start menu) the list is Load only and a load runs at once with the slot id. Delete confirm is `permanent`. Thumbnails are decoded per refresh and destroyed on refresh / hide. Static `FormatSlotLabel` / `RegionName` / `FormatDetails(slot, catalog)` / `FormatTimestamp` / `FormatPlaytime`, and the death screen's `FormatAge` ("just now" / "N minutes ago" / hours / days, null on a bad timestamp) / `FormatLastSave` (tested by `SaveSlotListFormatTests`). |
| `SlateMenuRowUI` | One word row (Esc menu, death column, start menu, origin rows): lit (fill + bar, bone label) on hover / select / `SetPicked(true)` (the picked origin), idle bone 85 %, `SetInteractable(false)` greys the label (Save blocked, Continue with no save). Origin rows are `Prefabs/UI/SlateMenuRow.prefab`. |
| `MainMenuUI` | Start menu on `MainMenuCanvas` in `Scenes/MainMenu.unity` (UX 29B): the game's name and bare word rows on the key art, no panel — Continue (newest valid slot via `SaveFileStore.MostRecentValid`, its line under it, greyed with "No saved game") · New game · Load game · Options · Quit. Load game and Options open in a slate `Column` (shared `SaveSlotList` with `onLoad`; its own `OptionsUI`, built by the same builder method as the Esc menu's) with a Back row. New game opens `OriginPickUI`; Begin calls `GameSession.SetOrigin(id)` then loads `Core` (Single); Continue / Load call `GameSession.RequestLoad(slot)` first. Esc: confirm → Options / list / origin pick → nothing. A missing key art sprite warns once and leaves the slate colour. Sets `timeScale = 1` and unlocks the cursor on start. |
| `OriginPickUI` | New Game origin pick (UX 30B, `MainMenuCanvas/OriginPick`): a `Rows` column titled "New game" with one `SlateMenuRow` per `OriginCatalogSO` origin (built in `Awake`, the picked one lit with `SetPicked`), and a framed `Page`: the origin's painting (`OriginSO.artwork`, hidden when null; `Art/UI/Origins/`), name, description, Bonus / Skill lines, belongings under "Sent ahead with the Company baggage cart:" (one "• item" line each, gold last) or italic "You arrive with nothing.", Begin. Statics `FormatBonus` / `FormatSkill` / `BelongingLines` (tested by `PlayerOriginTests`). `Show(onBegin)` picks the default origin; `MainMenuUI` hides it in `ShowMain` (Back / Esc). |
| `ConfirmDialogUI` | Shared confirm card (`Prefabs/UI/ConfirmDialog.prefab`): `Show(message, verb, onYes, onNo, permanent)`, `Cancel`, `Hide`, `IsOpen`. The verb is the Yes label (Overwrite, Load, Delete, Quit); No is Cancel. The buttons carry their word only, no Enter / Esc key caps (spec-drop-esc-enter-caps-from-buttons). Owns its own `InputSystem_Actions` `UI.Submit`: Enter confirms unless `permanent` (`EnterConfirms`) — a permanent loss (Delete save, Quit without saving) needs a click. `Show` clears the EventSystem selection and the buttons have Navigation None, so Enter never re-clicks a selected button. Esc reaches it through the host's Back routing. `SaveSystem` ignores F9 while it's open. |
| `DeathScreenUI` | UX 28A: dark red wash (`UiSlate.DeathWash` 65 %) over the frozen world, HUD hidden (`HideHudWhileOpen`), slate column with YOU ARE DEAD, the "Last save: Slot 1 · Alderath Camp · 4 minutes ago" line (`SaveSlotListUI.FormatLastSave`; "No saved game"), then Load last save / Load quicksave (if valid) / Restart (only with no valid save → `SaveSystem.RestartNewGame`) / Quit to main menu (`MainMenuReturn.Go`). On `OnPlayerDied` waits 2 s (realtime), pauses, unlocks the cursor. Re-shows if a load finishes with the player still dead. |
| `SleepUI` | Bed sleep card (`SleepScreen`, always active): hour picker + sleep fade — see SleepUI below |
| `LoadingOverlayUI` | Black panel on its own Canvas (sort 100) with "Loading…" bottom right (heading 28 grey, UX 31A), nothing else; driven by `OnLoadStarted` / `OnLoadFinished`. |

---

## Menu layouts (`Editor/UI/MenusSlateLayoutBuilder` + `.Screens.cs`)

`Tools/UI/Build Slate Menus` (idempotent; MCP `return Game.Editor.MenusSlateLayoutBuilder.Build();`) builds the
Game Menu column in `UICanvas`, `SaveSlotEntry` / `SaveSlotList` / `ConfirmDialog` / `SlateMenuRow` prefabs, the region
catalog, wires `SaveSystem._regionCatalog` (Core), and (spec-death-main-menu-origin-sleep-loading-slate-and-bone) the `DeathScreen`, `SleepScreen` and
`LoadingOverlay` of `UICanvas` and the whole `MainMenuCanvas` (key art, bare words, column with the list / options,
origin pick). It destroys the old hand-made children it replaces (death `Column`, sleep `Window`, menu `Window`) on the
first run only. The Game Menu `Panel` carries a `HideHudWhileOpen` (the HUD clock would cover PAUSED). Previews:
`GameMenu`, `SaveLoad`, `ConfirmDialog`, `Options`, `DeathScreen`, `DeathNoSave`, `Sleep`, `Loading`, and `MainMenu` /
`OriginPick` (copied from the MainMenu scene, `UILayoutCapture.ScreenDef.SceneCanvas`).

- A heading text reused from an old layout keeps its TMP font features: clear `fontFeatures` (the dynamic Barlow kern
  pairs spaced "LOADING…" unevenly).
- Options is built by `MenusSlateLayoutBuilder.Options.cs` (`BuildOptions(options, confirm)`) for **both** canvases, and
  `OptionRow.prefab` there too: change the block in that one method, never in one canvas. Previews `Options`
  (Accessibility, Subtitle size picked), `OptionsControls`, `OptionsDisplay`.
- Lines that can grow at 200 % text (death "Last save", the Continue line, origin Bonus / Skill) wrap with
  `LayoutElement.preferredHeight = -1` and a minimum height, rather than cutting with an ellipsis.

## Back to the main menu (`Core/MainMenuReturn`)

`MainMenuReturn.Go()` (death screen Quit) destroys the `DontDestroyOnLoad` `SaveSystem` and `WorldStateManager`, resets
the play-session statics (`ResetSession`: save blockers, `GameSession`, `StolenGoodsLedger`, `AttackTokenRegistry`,
`TheftPursuitRegistry`; id counters and warn-once sets keep running) **after** `MainMenu` has loaded (a one-shot
`sceneLoaded`), so the region's `OnDisable` still finds the managers and anything it writes is cleared too; the next Core
boot makes exactly one of each. A second call in the same frame is ignored. A new static holding play-session state must
be added to `ResetSession` by hand (`MainMenuReturnTests` checks the listed ones only). The Esc menu's Quit still quits
the application. Editor: the Play scenario snapshot is kept, so New game after the return starts what the scenario starts.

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
6. **HUD and scrim** (spec-menu-tabs-hide-hud-and-scrim): while any tab is open, `UIScreenManager` is a `HudVisibilityUI`
   hider (`_hud` → `UICanvas/Game`, wired by `InventorySlateLayoutBuilder.BuildTabStrip`): added in `OpenTab`, removed
   in `CloseAll` (Esc, toggle, load, death / knockout, gate) and `OnDisable`. Every tab root's first child is a
   full-screen `Scrim` (`UiSlate.Scrim` 55 %, no raycasts), made by `InventorySlateLayoutBuilder.EnsureTabScrim` from
   each tab's builder, called after the builder's own sibling moves. A new tab calls it too.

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

- `Open(clock, onConfirm(int))` opens on the next full hour (`SleepRules.DefaultHour`), which follows the clock until the
  player steps it: left on 10:00 past 10:00 it would mean a whole day of sleep.
- `−` / `+` buttons and horizontal `UI.Navigate` (arrows / A-D; stepped only when the direction changes from 0 — Navigate
  is a PassThrough Vector2 that performs on every value change) step the target with `SleepRules.StepHour`.
- The panel buttons have Navigation None and `SleepButton` is re-selected on open and after each step, so Enter / Space
  always confirm.
- Framed card (UX sleep card): `Header` "Day N · HH:MM" (`GameTime.FormatCard`), drawn − / + wells around `TargetText`
  "SLEEP UNTIL HH:00" with `HoursText` under it (`SleepRules.FormatHours`: "under an hour" / "1 hour" / "N hours"), then
  `Sleep` / `Cancel` (words only, no key caps; Enter / Esc still work). They refresh in `Update` only when the minute / target / hour count changes (the clock
  runs while open); Sleep → `onConfirm(targetHour)`.
- `PlaySleep(atBlack)` (unscaled fade out → callback → fade in → `Close`), `Cancel` (Esc, ignored mid-fade), closes on
  `OnPlayerDied` / `OnPlayerKnockedOut`. `IsOpen` covers the fade (save / load blocked).

---

## Pause Rule

Only the Game Menu and the death screen set `Time.timeScale = 0`; tabs and world screens pause only through the opt-in `MenuPause` below. Every exit path restores
it (Resume / Esc, load finish / fail). Coroutines and fades used while paused must use realtime waits.
The parry slow-mo (`Combat/ParrySlowMotion`, ~0.4 s at 0.3×) is the only other writer: it backs off as soon as a screen
writes `timeScale`, so the screens keep writing plain 0 / 1 and need no change (`Scripts/Combat/CLAUDE.md` → Perfect parry).

**Pause while menus are open** (Options → Accessibility, `MenuPauseSettings`, off by default, UX 42C): `PauseWhileOpen` on
each hub tab root and on `ContainerUI` / `NPCTradeUI` / `GiveItemUI` / `CookingUI` (added by `HudSlateLayoutBuilder`)
registers with the static `MenuPause` while enabled. `MenuPause` writes 0 when the first holder opens and 1 **only if it
was the one that paused**, so a tab closing never un-pauses the Game Menu or the death screen. Never on dialogue, the
sleep card or the death screen. A new world screen that should pause gets the component from its builder.

---

## Gotchas

- `UIScreenManager` does **not** implement `IScreenPanel` itself — it is the controller, not a panel.
