---
title: 'Death screen, main menu, origin pick, sleep card and loading in Slate & Bone'
type: 'feature'
created: '2026-12-13'
status: 'done'
baseline_commit: 'd98b0e711e6131ddcfb217fea9adbd7e59b825a2'
context:
  - '{project-root}/_bmad-output/planning-artifacts/ux-designs/ux-Unity-BMAD-test-rpg-2026-12-11/DESIGN.md'
  - '{project-root}/_bmad-output/planning-artifacts/ux-designs/ux-Unity-BMAD-test-rpg-2026-12-11/mockups/b-compare-9.html'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The death screen, main menu, origin pick, sleep panel and loading screen are still grey buttons in centred boxes. UX picks 28A, 29B, 30B, the sleep card and 31A (decision log entries 24 / 26, mockup b-compare-9) ask for Slate & Bone; death's last choice is "Quit to main menu", which does not exist (it quits the game).

**Approach:** Extend `MenusSlateLayoutBuilder` to rebuild the five screens with the Esc menu's parts (word rows, column, framed card, key caps), add a real return to the main menu from Core, an Options word on the main menu, and a placeholder key art captured from the valley.

## Boundaries & Constraints

**Always:**
- Death (28A): flat `death-wash` over the frozen world (no HUD: `HideHudWhileOpen`), column x 70 / 850 with YOU ARE DEAD (heading 64), "Last save: Slot 1 · Alderath Camp · 4 minutes ago" (body 18, grey; "No saved game" when none), then word rows Load last save · Load quicksave · Restart (only with no save) · Quit to main menu. Visibility rules of today kept.
- Quit to main menu: timeScale 1, the `DontDestroyOnLoad` managers (`SaveSystem`, `WorldStateManager`) destroyed, session statics reset (save blockers, `StolenGoodsLedger`, `AttackTokenRegistry`, `TheftPursuitRegistry`, `GameSession`), `MainMenu` loaded Single. A New game / Continue after it behaves as from a fresh launch.
- Main menu (29B): full-screen key art (envelope fit) + light flat scrim; game name "Echoes of the Fallen" (heading 72) at x 110, y 220; bare word rows (heading 34, 64 tall, 520 wide, Esc-menu row look) Continue · New game · Load game · Options · Quit; the newest-save line (body 18, grey) directly under Continue; Continue greyed with "No saved game" when none.
- Main-menu sub-screens open in a slate column with a title (LOAD GAME / OPTIONS / NEW GAME) and a Back row with [ESC]; Esc routing kept (confirm → sub-screen → nothing). Options = the Esc menu's music / SFX block, built in the same look.
- Key art: a 1920 × 1080 capture of StartingTown from an area vista, saved under `Art/UI/MainMenu/`; never `generate_image` / OpenRouter.
- Origin pick (30B): origins as word rows in the column (picked row stays lit); a page (x 968, y 60, 880 × 960, framed) with the painting (`OriginSO.artwork`, hidden when null) beside the text: name (heading 40), description (prose 20), Bonus / Skill lines (label grey, value bone), belongings heading over a hairline + list or "You arrive with nothing.", Begin button. Default origin selected on open.
- Sleep: framed card centred: "Day 3 · 22:40" (grey), − / + key-cap squares around SLEEP UNTIL 06:00 (heading 34) with "7 hours" under it ("1 hour", "under an hour"), buttons [ENTER] Sleep · [ESC] Get up. All current input and fade behaviour kept.
- Loading (31A): black, "Loading…" bottom right (right 80, bottom 70, heading 28, grey, 4 px tracking), nothing else.
- Colours `UiSlate`, fonts `SlateFonts`, texts under `UiTextScaleGroup`, `GameLog` only, layout only from the builder (idempotent, refuses Play mode).

**Ask First:** Any Meshy repaint of the key art (present prompt + cost first). Any change to save data or the Esc menu.

**Never:** New Options content; lore line on loading (31B); a confirm on death's Quit to main menu.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Last save age | saved 0 s / 90 s / 2 h / 3 days ago | "just now" / "1 minute ago" / "2 hours ago" / "3 days ago" | Bad timestamp → "Last save: Slot 1 · Alderath Camp" |
| Dead, no save | No valid slot, snapshot exists | "No saved game", rows Restart · Quit to main menu | N/A |
| Hours left | 0 / 1 / 7 | "under an hour" / "1 hour" / "7 hours" | N/A |
| Back to menu twice | Quit to main menu, New game, die, quit again | One SaveSystem / WorldStateManager each time, no duplicate warnings | N/A |
| Origin without art | `artwork` null | Painting hidden, text takes the page width | N/A |
| No key art file | Sprite missing | Solid slate background, words still readable | One warning |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/UI/Screens/DeathScreenUI.cs` -- death show / rows / Quit
- `Assets/_Game/Scripts/UI/Screens/MainMenuUI.cs`, `OriginPickUI.cs` -- start menu, origin pick, Esc routing
- `Assets/_Game/Scripts/UI/Screens/SleepUI.cs`, `Scripts/World/SleepRules.cs` (`FormatHours`) -- sleep labels
- `Assets/_Game/Scripts/UI/Screens/LoadingOverlayUI.cs`, `OptionsUI.cs`, `SlateMenuRowUI.cs`, `SaveSlotListUI.cs` (static formatters)
- `Assets/_Game/Scripts/Core/GameSession.cs`, `Core/Save/SaveSystem.cs`, `Core/State/WorldStateManager.cs` -- persistent managers, statics
- `Assets/_Game/Editor/UI/MenusSlateLayoutBuilder.cs` -- `MenuRow`, `TitleWord`, `VerbButton`, `KeyCap`, `StyleOptions`, `EditScene`, `WireMainMenu`
- `Assets/_Game/Editor/UI/UILayoutCapture.cs` -- previews (UICanvas prefab only today)
- `Prefabs/UI/UICanvas.prefab` (DeathScreen, SleepScreen, LoadingOverlay), `Scenes/MainMenu.unity` (MainMenuCanvas)
- `docs/World/Areas/area-001/spatial.json` -- vistas for the key-art camera

## Tasks & Acceptance

**Execution:**
- [x] `Scripts/Core/MainMenuReturn.cs` (new, static) -- `Go()`: reset statics, destroy persistent managers, load MainMenu -- death's Quit to main menu
- [x] `SaveSlotListUI.cs` -- static `FormatAge(savedAtUtc, nowUtc)` + `FormatLastSave(slot, catalog, nowUtc)` -- death line
- [x] `DeathScreenUI.cs` -- last-save text, `SlateMenuRowUI` rows, Quit → `MainMenuReturn.Go` -- 28A
- [x] `SlateMenuRowUI.cs` -- `SetPicked(bool)` keeps the row lit -- origin rows
- [x] `OriginPickUI.cs` -- word rows + page fields (name, description, bonus, skill, belongings heading / list); `FormatBonus` / `FormatSkill` / `BelongingLines` statics, `FormatDetails` composed from them -- 30B
- [x] `MainMenuUI.cs` -- Options word / panel, sub-screen title + column toggling, key art fallback -- 29B
- [x] `SleepRules.cs`, `SleepUI.cs` -- new hours wording, header "Day N · HH:MM", `_hoursText` -- sleep card
- [x] `Editor/UI/MainMenuKeyArtCapture.cs` (new, `Tools/UI/Capture Main Menu Key Art`) -- opens StartingTown with Core, renders a vista camera to `Art/UI/MainMenu/MainMenu_KeyArt.png` (Sprite import) -- placeholder art
- [x] `MenusSlateLayoutBuilder.cs` -- build DeathScreen, SleepScreen, LoadingOverlay (UICanvas) and MainMenuCanvas (key art, bare words, column with list / Options / origin pick / Back, page) -- layout
- [x] `UILayoutCapture.cs` -- restyled `DeathScreen`, `Sleep`, `Loading` previews; new `MainMenu`, `OriginPick` from the MainMenu scene -- review images
- [x] `Assets/Tests/EditMode/` -- `FormatAge` / `FormatLastSave`, hours wording (update `SleepRulesTests`), origin statics (`PlayerOriginTests`), `MainMenuReturn` static reset -- matrix rows
- [x] `Scripts/UI/Screens/CLAUDE.md`, `Scenes/CLAUDE.md` (boot flow: way back to the menu), `Art/UI/CLAUDE.md` (key art) -- docs

**Acceptance Criteria:**
- Given the builder run twice, then the second run changes nothing; previews at 100 % and 200 % text match 28A / 29B / 30B / sleep card / 31A with nothing overlapping.
- Given play from the main menu, when the hero dies, then after 2 s the red wash and death column show without HUD; Quit to main menu returns to the menu, and New game then starts a clean game.
- Given the main menu, when Options is used, then the volume sliders change music / SFX live and Back / Esc returns to the words.
- Given a bed, when the sleep card opens, then ← → / − + step the hour, Enter sleeps, Esc gets up, as before.

## Design Notes

The key art is a placeholder: a game-camera capture, not a painting. After it exists, offer a Meshy `image_to_image` repaint (nano-banana-pro, 9 credits) with the capture as first input and an accepted artwork as material reference; never run it without approval.

Destroying the persistent managers rather than resetting them in place keeps one source of truth: the next Core load builds them fresh exactly as a launch does.

## Spec Change Log

- **2026-12-13, review (patches, no loopback).** `OriginPickUI.FormatDetails` was removed rather than kept as a
  composition of `FormatBonus` / `FormatSkill` / `BelongingLines` (nothing calls it; tests ported). Outside the Code Map:
  `World/Story/ArrivalSequence.Release` unblocks saving first and skips NPCs / the Warden destroyed by a region unload
  (Quit to main menu during the arrival threw and left saving blocked). `MainMenuReturn` destroys the managers and resets
  the session **after** MainMenu has loaded, and ignores a second call. Previews gained `DeathNoSave`. Main-menu Options
  store the volumes; nothing in MainMenu plays sound to hear them live (deferred).

## Verification

**Commands:**
- Unity `run_tests` EditMode -- expected: all pass; console has no `error CS`

**Manual checks (if no CLI):**
- Previews `UI_DeathScreen_Preview.png`, `UI_MainMenu_Preview.png`, `UI_OriginPick_Preview.png`, `UI_Sleep_Preview.png`, `UI_Loading_Preview.png` against the mockup.
- Play scenario Main Menu: Options, New game → origin page → Begin; sleep at a bed; die → Quit to main menu → Continue.

## Suggested Review Order

**Back to the main menu**

- Entry point: load MainMenu first, then destroy the managers and reset the session.
  [`MainMenuReturn.cs:28`](../../Assets/_Game/Scripts/Core/MainMenuReturn.cs#L28)

- After the load, so region OnDisable still finds the managers; resets anything it wrote.
  [`MainMenuReturn.cs:38`](../../Assets/_Game/Scripts/Core/MainMenuReturn.cs#L38)

- The statics one session owns; id counters and warn-once sets deliberately kept.
  [`MainMenuReturn.cs:54`](../../Assets/_Game/Scripts/Core/MainMenuReturn.cs#L54)

- Unload during the arrival threw and left saving blocked; now unblocks first.
  [`ArrivalSequence.cs:561`](../../Assets/_Game/Scripts/World/Story/ArrivalSequence.cs#L561)

- Blocker reset exposed to the return path and tests.
  [`SaveSystem.cs:80`](../../Assets/_Game/Scripts/Core/Save/SaveSystem.cs#L80)

**Death screen (28A)**

- Quit to main menu wired to the return path, no confirm.
  [`DeathScreenUI.cs:62`](../../Assets/_Game/Scripts/UI/Screens/DeathScreenUI.cs#L62)

- Last-save line filled on show; button visibility rules unchanged.
  [`DeathScreenUI.cs:100`](../../Assets/_Game/Scripts/UI/Screens/DeathScreenUI.cs#L100)

- Age wording; zone-less timestamps read as UTC like FormatTimestamp.
  [`SaveSlotListUI.cs:245`](../../Assets/_Game/Scripts/UI/Screens/SaveSlotListUI.cs#L245)

- "Last save: slot · region · age", or "No saved game".
  [`SaveSlotListUI.cs:264`](../../Assets/_Game/Scripts/UI/Screens/SaveSlotListUI.cs#L264)

**Main menu (29B) and origin pick (30B)**

- Missing key art: one warning and the slate colour.
  [`MainMenuUI.cs:90`](../../Assets/_Game/Scripts/UI/Screens/MainMenuUI.cs#L90)

- Sub-screens swap the bare words for the slate column.
  [`MainMenuUI.cs:112`](../../Assets/_Game/Scripts/UI/Screens/MainMenuUI.cs#L112)

- Options reuses the Esc menu's volume panel; flushed on close.
  [`MainMenuUI.cs:126`](../../Assets/_Game/Scripts/UI/Screens/MainMenuUI.cs#L126)

- Picking an origin lights its row and fills the page.
  [`OriginPickUI.cs:91`](../../Assets/_Game/Scripts/UI/Screens/OriginPickUI.cs#L91)

- Header and list both follow the listed lines, never contradicting.
  [`OriginPickUI.cs:106`](../../Assets/_Game/Scripts/UI/Screens/OriginPickUI.cs#L106)

- Belongings as lines, gold last; pure and tested.
  [`OriginPickUI.cs:157`](../../Assets/_Game/Scripts/UI/Screens/OriginPickUI.cs#L157)

- Picked state keeps a row lit without hover or focus.
  [`SlateMenuRowUI.cs:55`](../../Assets/_Game/Scripts/UI/Screens/SlateMenuRowUI.cs#L55)

**Sleep card**

- Hour count wording: under an hour / 1 hour / N hours.
  [`SleepRules.cs:29`](../../Assets/_Game/Scripts/World/SleepRules.cs#L29)

- Header "Day N · HH:MM", target and hours split into two texts.
  [`SleepUI.cs:256`](../../Assets/_Game/Scripts/UI/Screens/SleepUI.cs#L256)

- Card header format.
  [`GameTime.cs:72`](../../Assets/_Game/Scripts/Core/Time/GameTime.cs#L72)

**Layout builder (prefab and scene from code)**

- UICanvas screens: death, sleep, loading; old children replaced on first run only.
  [`MenusSlateLayoutBuilder.Screens.cs:43`](../../Assets/_Game/Editor/UI/MenusSlateLayoutBuilder.Screens.cs#L43)

- Death column: wash, title, last-save line, word rows.
  [`MenusSlateLayoutBuilder.Screens.cs:55`](../../Assets/_Game/Editor/UI/MenusSlateLayoutBuilder.Screens.cs#L55)

- Sleep card with drawn minus / plus wells.
  [`MenusSlateLayoutBuilder.Screens.cs:125`](../../Assets/_Game/Editor/UI/MenusSlateLayoutBuilder.Screens.cs#L125)

- Loading: one word bottom right; kern features cleared.
  [`MenusSlateLayoutBuilder.Screens.cs:265`](../../Assets/_Game/Editor/UI/MenusSlateLayoutBuilder.Screens.cs#L265)

- MainMenuCanvas: key art, bare words, column, options copy.
  [`MenusSlateLayoutBuilder.Screens.cs:303`](../../Assets/_Game/Editor/UI/MenusSlateLayoutBuilder.Screens.cs#L303)

- Origin rows and framed page.
  [`MenusSlateLayoutBuilder.Screens.cs:447`](../../Assets/_Game/Editor/UI/MenusSlateLayoutBuilder.Screens.cs#L447)

- Hook into the existing MainMenu wiring.
  [`MenusSlateLayoutBuilder.cs:794`](../../Assets/_Game/Editor/UI/MenusSlateLayoutBuilder.cs#L794)

**Key art and previews**

- Placeholder capture from vista V6; Core active for sky and fog.
  [`MainMenuKeyArtCapture.cs:36`](../../Assets/_Game/Editor/UI/MainMenuKeyArtCapture.cs#L36)

- Start-menu previews copy the scene canvas into a preview scene.
  [`UILayoutCapture.cs:547`](../../Assets/_Game/Editor/UI/UILayoutCapture.cs#L547)

- New screen entries, including DeathNoSave.
  [`UILayoutCapture.cs:85`](../../Assets/_Game/Editor/UI/UILayoutCapture.cs#L85)

- Sample fills: lit first row, Joiner picked.
  [`UILayoutCapture.cs:741`](../../Assets/_Game/Editor/UI/UILayoutCapture.cs#L741)

**Tests and peripherals**

- Session reset, with setup asserted before the reset.
  [`MainMenuReturnTests.cs:30`](../../Assets/Tests/EditMode/MainMenuReturnTests.cs#L30)

- Age and last-save matrix rows.
  [`SaveSlotListFormatTests.cs:153`](../../Assets/Tests/EditMode/SaveSlotListFormatTests.cs#L153)

- Origin page statics.
  [`PlayerOriginTests.cs:180`](../../Assets/Tests/EditMode/PlayerOriginTests.cs#L180)

- Hours wording.
  [`SleepRulesTests.cs:81`](../../Assets/Tests/EditMode/SleepRulesTests.cs#L81)

- Origin row prefab in the Slate font scope.
  [`SlateFonts.cs:59`](../../Assets/_Game/Editor/UI/SlateFonts.cs#L59)
