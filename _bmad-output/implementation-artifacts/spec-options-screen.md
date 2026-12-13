---
title: 'Options screen: six categories, explaining card, settings applied in game'
type: 'feature'
created: '2026-12-13'
status: 'done'
baseline_commit: '91b3787eb639f125a732c22076878dc7b47927cf'
context:
  - '{project-root}/_bmad-output/planning-artifacts/ux-designs/ux-Unity-BMAD-test-rpg-2026-12-11/EXPERIENCE.md'
  - '{project-root}/_bmad-output/planning-artifacts/ux-designs/ux-Unity-BMAD-test-rpg-2026-12-11/DESIGN.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Options holds only two volume sliders. Text size and HUD scale can only be set from editor menus, and the HUD switches, subtitle settings, menu pause and display settings that UX picked (38A, 37B, 42C) do not exist.

**Approach:** Rebuild Options (Esc menu column and main menu) as category words Game · Display · Audio · Controls · Interface · Accessibility, rows with sliders and ‹ value › choices, and a card beside the picked row that explains the setting and gives a live preview where it helps. Every setting is a device setting (PlayerPrefs), applied at once and wired to its effect in game. Controls lists the keys read-only: remapping is the next spec (deferred-work.md).

## Boundaries & Constraints

**Always:**
- Rows: Game: Mouse sensitivity 25–200 % (100), Invert camera Y Off/On (Off). Display: Resolution (the screen's distinct sizes), Window mode Fullscreen / Exclusive fullscreen / Windowed, Text size 100–200 %, HUD scale 75–150 %. Audio: Music, Effects (existing). Interface: Vitals, Quick bar, Toasts, Focus names, Prompts, Quest banner, Status icons, Clock (all On). Accessibility: Subtitles On, Subtitle size Small 20 · Medium 25 · Large 32 · Huge 40 (Large), Subtitle background 0–100 % (85), Speaker names On, Show barks On, Pause while menus are open Off.
- A change applies at once; values are written to disk when Options closes. Restore defaults resets the shown category after the confirm card ("Restore the default <category> settings?", verb Restore, Enter allowed). Controls has no Restore.
- Keys: Up / Down move the pick; Left / Right move a slider by one step or cycle a choice; drag and click also work. Esc closes the confirm card, then Options.
- Slate & Bone look (DESIGN.md: hub column, framed card, sliders and choices, category sub-words). Layout comes from `MenusSlateLayoutBuilder`; both Options panels come from the same build, never a one-time copy.
- A HUD element switched off is hidden without disabling its scripts. Focus names = `EntityUI` name and health bar; Prompts = the [E] card. Subtitles Off hides every line; Show barks Off hides ambient barks only; lines from `EntityBrain.Say` (story sequences) are marked story and stay.
- Pause while menus are open also pauses the hub tabs and the container, trade, give and crafting screens. Dialogue, the sleep card and the death screen are never paused by it.

**Ask First:** Any new setting or category not listed here. Changing a 100 % size, a colour or the menu layout outside Options.

**Never:** Key rebinding or saving binding overrides (next spec). Controller settings. Settings in save files. A confirmation countdown after a resolution change. generate_image / OpenRouter.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Drag a slider | Text size 100 → 160 % | Options and the card preview grow while dragging; saved on close | N/A |
| Subtitle preview | Subtitle size row picked, Huge, background 30 % | The card's sample line is 40 px with a 30 % well; a live bark looks the same | N/A |
| Barks off | Witness warning, then an arrival guard line | The warning is not shown; the guard line is shown | N/A |
| Subtitles off | Any line | Nothing is shown | N/A |
| Pause option on | Open Inventory, then close it | Time stops while open, runs again on close | Load or death closing the tab also resumes |
| Pause option on | Dialogue open | Time keeps running | N/A |
| HUD switch off | Quick bar Off, Inventory open | Quick bar hidden in play and in the dock | N/A |
| Restore | Accessibility → Restore → Cancel / Restore | Cancel changes nothing; Restore resets only that category, rows refresh | N/A |
| Bad stored value | Prefs hold NaN / out of range / unknown enum | Clamped, or the default | N/A |
| Editor | Resolution / window mode changed in the editor | Stored and shown; Unity applies it only in a build | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/UI/Screens/OptionsUI.cs` -- today two sliders; becomes the category / row / card controller
- `Assets/_Game/Scripts/UI/Screens/GameMenuUI.cs`, `MainMenuUI.cs` -- open Options, route Esc (confirm → panel), own the `ConfirmDialogUI`
- `Assets/_Game/Editor/UI/MenusSlateLayoutBuilder.cs` (+ `.Screens.cs`) -- `StyleOptions`, `CopyOptions` (the one-time copy to replace)
- `Assets/_Game/Scripts/Audio/MusicVolumeSettings.cs`, `SfxVolumeSettings.cs`, `Scripts/UI/UiScaleSettings.cs` -- the settings contract to follow (Get / Set clamps + event / Save)
- `Assets/_Game/Scripts/Player/CameraController.cs` -- `_mouseSensitivity`, pitch sign (line ~170)
- `Assets/_Game/Scripts/UI/HUD/SpeechBubbleUI.cs`, `SpeechBubbleEntryUI.cs`, `SpeechBubbleRules.cs` -- bark subtitles (25 px line, 20 px name, well 85 %)
- `Assets/_Game/ScriptableObjects/Events/GameEventSO_SpeechBubbleRequest.cs`, `Scripts/AI/EntityBrain.cs` (`Say`, `RaiseSpeechBubble`) -- request payload, story lines
- `Assets/_Game/Editor/UI/HudSlateLayoutBuilder.cs` -- owns the HUD prefabs and `UICanvas/Game` layout (Vitals, ActionBar, StatusEffectBar, NotificationContainer, InteractionPrompt, QuestBanner, Clock)
- `Assets/_Game/Scripts/UI/EntityUI.cs` -- world name tag; `Show` called by `InteractionSystem`
- `Assets/_Game/Scripts/UI/HUD/HideHudWhileOpen.cs` -- the opt-in component pattern for the pause component
- `Assets/_Game/Editor/UI/UiScaleSetup.cs` -- `RowPrefabs` / text-scale groups for new UI prefabs
- `Assets/_Game/InputSystem_Actions.cs` -- action names for the read-only Controls list

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Scripts/Player/CameraSettings.cs`, `Scripts/UI/DisplaySettings.cs`, `Scripts/UI/HudElementSettings.cs`, `Scripts/UI/SubtitleSettings.cs`, `Scripts/UI/MenuPauseSettings.cs` -- static device settings on the `UiScaleSettings` contract, `settings.*` keys, defaults above, `ResetStatics`; `DisplaySettings` builds the distinct resolution list and applies through `Screen`.
- [x] `Assets/_Game/Scripts/UI/Screens/OptionsCatalog.cs` -- pure list of rows per category (label, kind, steps, default, description, preview kind, get / set / restore); one source for the screen and the tests.
- [x] `Assets/_Game/Scripts/UI/Screens/OptionsUI.cs`, new `OptionRowUI.cs` -- category words, rows pooled from `OptionRow.prefab`, card beside the picked row (title, steps line, description, preview: subtitle sample / text sample / none), Controls rows read from the Keyboard&Mouse bindings with display names, Restore through the owner's confirm card, Save on close.
- [x] `Assets/_Game/Scripts/UI/Screens/GameMenuUI.cs`, `MainMenuUI.cs` -- give Options their confirm card; Esc order unchanged.
- [x] `Assets/_Game/Editor/UI/MenusSlateLayoutBuilder.cs` (+ `.Screens.cs`) -- build `OptionRow.prefab` and the Options block (title, category words, row list, Restore line, card) in both canvases from one method; drop `CopyOptions`; register the row prefab in `UiScaleSetup`.
- [x] `Assets/_Game/Scripts/Player/CameraController.cs` -- sensitivity × setting, invert Y.
- [x] `Assets/_Game/Scripts/UI/HUD/HudElementToggle.cs` + `HudSlateLayoutBuilder.cs` -- toggle on the seven HUD elements (hides by its own nested `Canvas.enabled`, keeps raycasts working when on); `EntityUI.Show` honours Focus names.
- [x] `GameEventSO_SpeechBubbleRequest.cs`, `EntityBrain.cs`, `SpeechBubbleRules.cs`, `SpeechBubbleUI.cs`, `SpeechBubbleEntryUI.cs` -- `story` flag set by `Say`; visibility adds subtitles on / barks; entry applies size (name = max(18, line × 26/32)), backing alpha and name on/off, live on change.
- [x] `Assets/_Game/Scripts/UI/PauseWhileOpen.cs` -- registers in OnEnable / OnDisable; pauses (`timeScale` 0) while ≥ 1 registered and the setting is on, restores 1 only if it paused; added by the builders to the hub tab roots and the four world screens.
- [x] `Assets/Tests/EditMode/` -- settings clamps / defaults / restore, catalog (every category has rows, Controls has no restore), subtitle visibility and name size, pause counting, resolution dedupe.
- [x] Folder CLAUDE.md files (`UI/Screens`, `UI/HUD`, `UI`) and `Art/UI/UI_METRICS.md` -- Options contract, new settings, pause rule amended; update the `Options` preview capture.

**Acceptance Criteria:**
- Given the Esc menu or the main menu, when Options opens, then Game is shown with its rows and the first row picked, and its card beside it.
- Given any row, when its value changes, then the game reflects it before Options closes (volume heard, HUD resized or hidden, camera turns at the new speed).
- Given the game is restarted, when Options opens, then every value is the one last set.
- Given Controls, when it is shown, then every Player and UI keyboard / mouse action is listed with its current key, and the card says remapping is not available yet.
- Given EditMode tests, when run, then all pass with no `error CS` in the console.

## Spec Change Log

## Design Notes

Hiding by a nested `Canvas.enabled` rather than a `CanvasGroup`: several elements already fade their own `CanvasGroup` (prompt, banner, clock, dock), and a GameObject holds one. A nested canvas needs its own `GraphicRaycaster` where the element takes clicks (quick bar drag and drop). Never `SetActive(false)` a HUD element: it would miss event raises.

## Verification

**Commands:**
- Unity `run_tests` EditMode -- expected: all green, console free of `error CS`

**Manual checks (if no CLI):**
- `Tools/UI/Build Slate Menus` and `Build Slate HUD` run twice with no change on the second run; Play: each category from the Esc menu and from the main menu, previews captured with `UILayoutCapture`.

## Suggested Review Order

**Rows and the screen**

- Entry point: every category's rows, their defaults, get / set / restore in one pure list.
  [`OptionsCatalog.cs:140`](../../Assets/_Game/Scripts/UI/Screens/OptionsCatalog.cs#L140)

- Category switch: pools rows, keeps the pick, selects it in the EventSystem.
  [`OptionsUI.cs:117`](../../Assets/_Game/Scripts/UI/Screens/OptionsUI.cs#L117)

- Card follows the picked row, fitted to the screen height at any text size.
  [`OptionsUI.cs:239`](../../Assets/_Game/Scripts/UI/Screens/OptionsUI.cs#L239)

- Restore asks through the host's confirm card; Enter allowed, never on Controls.
  [`OptionsUI.cs:294`](../../Assets/_Game/Scripts/UI/Screens/OptionsUI.cs#L294)

- Bind guards the slider's min / max re-clamp, which would overwrite the setting.
  [`OptionRowUI.cs:62`](../../Assets/_Game/Scripts/UI/Screens/OptionRowUI.cs#L62)

- Left / Right step the value; Up / Down stay the row's own navigation.
  [`OptionRowUI.cs:128`](../../Assets/_Game/Scripts/UI/Screens/OptionRowUI.cs#L128)

- Controls: read-only key names from Keyboard&Mouse bindings, no interactions.
  [`OptionsUI.cs:325`](../../Assets/_Game/Scripts/UI/Screens/OptionsUI.cs#L325)

- The action list shown in Controls (every action tested against the input asset).
  [`OptionsCatalog.cs:367`](../../Assets/_Game/Scripts/UI/Screens/OptionsCatalog.cs#L367)

**Pause while menus are open**

- Writes 0 on the first holder, 1 only if it was the one that paused.
  [`PauseWhileOpen.cs:61`](../../Assets/_Game/Scripts/UI/PauseWhileOpen.cs#L61)

- Added to the seven tab roots and four world screens, never dialogue or death.
  [`HudSlateLayoutBuilder.cs:684`](../../Assets/_Game/Editor/UI/HudSlateLayoutBuilder.cs#L684)

**HUD switches**

- Hides through the element's own nested canvas, never SetActive or its fading group.
  [`HudElementToggle.cs:45`](../../Assets/_Game/Scripts/UI/HUD/HudElementToggle.cs#L45)

- Canvas + raycaster where clicks matter; Vitals on the bars so status icons stay separate.
  [`HudSlateLayoutBuilder.cs:652`](../../Assets/_Game/Editor/UI/HudSlateLayoutBuilder.cs#L652)

- Focus names: a check in Show, re-applied when the switch changes.
  [`EntityUI.cs:64`](../../Assets/_Game/Scripts/UI/EntityUI.cs#L64)

**Subtitles**

- Hidden requests dropped on arrival: barks off never displaces a story line.
  [`SpeechBubbleUI.cs:116`](../../Assets/_Game/Scripts/UI/HUD/SpeechBubbleUI.cs#L116)

- Size, backing alpha and name row applied live (layer ignores text size).
  [`SpeechBubbleEntryUI.cs:67`](../../Assets/_Game/Scripts/UI/HUD/SpeechBubbleEntryUI.cs#L67)

- Story lines flagged at the one raise site behind EntityBrain.Say.
  [`EntityBrain.cs:1174`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L1174)

- Name size scales with the line, floored at 18 px.
  [`SubtitleSettings.cs:110`](../../Assets/_Game/Scripts/UI/SubtitleSettings.cs#L110)

**Game and display settings**

- Sensitivity is a multiplier on the serialized feel; invert flips look Y.
  [`CameraController.cs:167`](../../Assets/_Game/Scripts/Player/CameraController.cs#L167)

- A build reads the live screen (Alt+Enter); the editor uses stored values.
  [`DisplaySettings.cs:44`](../../Assets/_Game/Scripts/UI/DisplaySettings.cs#L44)

**Layout builders and previews**

- One method builds the Options block for the Esc menu and the main menu.
  [`MenusSlateLayoutBuilder.Options.cs:198`](../../Assets/_Game/Editor/UI/MenusSlateLayoutBuilder.Options.cs#L198)

- The main menu now calls it instead of keeping a one-time copy.
  [`MenusSlateLayoutBuilder.Screens.cs:352`](../../Assets/_Game/Editor/UI/MenusSlateLayoutBuilder.Screens.cs#L352)

- OptionRow.prefab: name, slider / ‹ value › / key cap.
  [`MenusSlateLayoutBuilder.Options.cs:35`](../../Assets/_Game/Editor/UI/MenusSlateLayoutBuilder.Options.cs#L35)

- Previews paint a category and pick after layout, so the card is placed.
  [`UILayoutCapture.cs:229`](../../Assets/_Game/Editor/UI/UILayoutCapture.cs#L229)

**Tests**

- Pause counting through the seams, then the catalog and settings helpers.
  [`OptionsSettingsTests.cs:89`](../../Assets/Tests/EditMode/OptionsSettingsTests.cs#L89)
