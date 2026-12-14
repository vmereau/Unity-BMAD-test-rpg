---
title: 'Drop the Esc / Enter key caps from menu and card buttons'
type: 'feature'
created: '2026-12-14'
status: 'done'
baseline_commit: '5622bf73'
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Buttons on the confirm cards and menus carry an inline `[ESC]` / `[ENTER]` key cap (playtest note
`docs/Playtest/2026-12-14/010-2-drop-esc-cap-from-cancel-buttons.md`): the buttons look odd and cluttered, and Esc /
Enter are obvious enough not to need teaching.

**Approach:** Build those buttons without a key cap, so they show only their word ("Quit" / "Cancel", "Split" /
"Cancel", "Sleep" / "Get up", "Resume", "Back"). Esc and Enter keep working exactly as today.

## Boundaries & Constraints

**Always:** Change the layout builders (they own these prefabs and scenes, never hand-edit), then re-run them. A
rebuild over an existing layout must remove the old `Key` child. The confirm card's Enter rule stays: Enter confirms
unless `permanent`.

**Ask First:** If a builder re-run changes UI beyond the removed caps (unrelated layout churn in the diff), stop and show it.

**Never:** Remove the gameplay hotkey caps: container Take All `[R]`, dialogue Next `[Space]`, dialogue topic keys
`[1]`–`[9]`, the Options Controls key caps, the Map tab key hints. No change to input handling.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Quit confirm | Game Menu → Quit | Card shows "Quit" and "Cancel", no caps; Esc cancels; Enter does nothing (permanent) | N/A |
| Overwrite confirm | Save over a slot | "Overwrite" / "Cancel", no caps; Enter confirms, Esc cancels | N/A |
| Split card / Sleep card | Split a stack / use a bed | No caps on either button; Enter / Esc work as before | N/A |
| Game Menu | Esc | Resume row and Back row show their word only | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Editor/UI/MenusSlateLayoutBuilder.cs` -- `BuildConfirmPrefab` (Yes Enter / No Esc), Game Menu `ResumeButton` and `BackButton` (Esc), `VerbButton` (already removes `Key` when key is null), `StyleMenuRow` (doesn't remove a stale `Key`)
- `Assets/_Game/Editor/UI/MenusSlateLayoutBuilder.Screens.cs` -- Sleep card buttons (Enter / Esc), MainMenu column `BackButton` (Esc)
- `Assets/_Game/Editor/UI/ItemContextMenuLayoutBuilder.cs` -- `BuildSplitCard` + its own `VerbButton` that always builds a cap
- `Assets/_Game/Scripts/UI/Screens/ConfirmDialogUI.cs` -- `_yesKeyCap` field toggled by `permanent`
- `Assets/Tests/EditMode/SaveThumbnailTests.cs` -- `ConfirmCardPrefab_EnterCapAndEnter_FollowPermanent` asserts the Enter cap
- Docs: `Scripts/UI/Screens/CLAUDE.md` (GameMenuUI, ConfirmDialogUI rows), `Prefabs/UI/CLAUDE.md` (ConfirmDialog line)

## Tasks & Acceptance

**Execution:**
- [x] `Editor/UI/MenusSlateLayoutBuilder.cs` -- pass no key to Yes / No, Resume, Back; drop the `_yesKeyCap` wiring; `StyleMenuRow` removes an existing `Key` child when key is null -- caps gone on rebuild
- [x] `Editor/UI/MenusSlateLayoutBuilder.Screens.cs` -- no key on Sleep / Get up and the MainMenu Back row
- [x] `Editor/UI/ItemContextMenuLayoutBuilder.cs` -- split card `VerbButton` without a cap: remove a stale `Key`, even padding; update the `ButtonH` comment
- [x] `Scripts/UI/Screens/ConfirmDialogUI.cs` -- remove `_yesKeyCap` and its toggle; update the summary
- [x] `Tests/EditMode/SaveThumbnailTests.cs` -- the prefab test asserts neither button has a `Key` child; Enter rule test kept
- [x] Re-run `Tools/UI/Build Slate Menus` and `Tools/UI/Build Item Context Menu`; check no `Key` remains on those buttons (UICanvas, MainMenu scene, ConfirmDialog, SplitStackCard prefabs)
- [x] Docs above -- say the buttons carry no key cap

**Acceptance Criteria:**
- Given the rebuilt UI, when any listed button is inspected, then it has no `Key` child and its label sits centred
- Given the gameplay hotkey caps, when the UI is rebuilt, then they are unchanged

## Verification

**Commands:**
- EditMode tests (`run_tests`) -- expected: all pass, no `error CS` in the console

**Manual checks (if no CLI):**
- `UILayoutCapture` previews `ConfirmDialog`, `GameMenu`, `Sleep`, `MainMenu`: buttons show the word only, centred

## Suggested Review Order

**Builders stop drawing the caps**

- Confirm card: verb and Cancel built with no key; the `_yesKeyCap` wiring is gone
  [`MenusSlateLayoutBuilder.cs:387`](../../Assets/_Game/Editor/UI/MenusSlateLayoutBuilder.cs#L387)

- Game Menu Resume row passes no key (Back likewise)
  [`MenusSlateLayoutBuilder.cs:456`](../../Assets/_Game/Editor/UI/MenusSlateLayoutBuilder.cs#L456)

- Word rows now drop a stale `Key` on rebuild, so old layouts lose the cap
  [`MenusSlateLayoutBuilder.cs:557`](../../Assets/_Game/Editor/UI/MenusSlateLayoutBuilder.cs#L557)

- Sleep card and the main menu Back row
  [`MenusSlateLayoutBuilder.Screens.cs:207`](../../Assets/_Game/Editor/UI/MenusSlateLayoutBuilder.Screens.cs#L207)
  [`MenusSlateLayoutBuilder.Screens.cs:354`](../../Assets/_Game/Editor/UI/MenusSlateLayoutBuilder.Screens.cs#L354)

- Split card's own button helper: no cap, even padding, stale `Key` removed
  [`ItemContextMenuLayoutBuilder.cs:374`](../../Assets/_Game/Editor/UI/ItemContextMenuLayoutBuilder.cs#L374)

**Runtime card**

- `Show` no longer toggles a cap; the Enter rule (not on a permanent loss) is unchanged
  [`ConfirmDialogUI.cs:67`](../../Assets/_Game/Scripts/UI/Screens/ConfirmDialogUI.cs#L67)

**Tests**

- Prefab test: both buttons exist, neither has a `Key`; Enter still follows `permanent`
  [`SaveThumbnailTests.cs:75`](../../Assets/Tests/EditMode/SaveThumbnailTests.cs#L75)
