---
title: 'Factions tab: show a standing once'
type: 'bugfix'
created: '2026-12-23'
status: 'done'
baseline_commit: 'a85fceb8'
context:
  - '{project-root}/Assets/_Game/Scripts/UI/Factions/CLAUDE.md'
  - '{project-root}/Assets/_Game/Prefabs/UI/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The selected faction's standing is written up to three times: in its list row, under the page title, and as the heading of the cause / fix block (playtest 2026-12-20, note 1).

**Approach:** Keep it in the list, where all factions compare at a glance. The page keeps what the list can't show: cause and fix, rank, lore.

## Boundaries & Constraints

**Always:** Every standing (not only Shunned) shows once, in the row, in danger colour for Hostile / Shunned. Cause and fix stay readable as the first thing under the title of a shunned faction. All text still comes from `FactionScreenModel`.

**Ask First:** Any other layout change of the tab.

**Never:** Touching faction rules, facts, saves, the stats-screen rank lines, or what the page may never show.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Shunned | Murder witnessed | Row "Shunned"; page: title, cause + fix, lore | N/A |
| Two causes | Earned + derived | Two paragraphs, earned first, no heading | N/A |
| Member with a rank | Rank "Labourer" | Row "Member"; page "Rank: Labourer", "Ranks held: …" | N/A |
| Member, no valid rank | Broken chain or untitled | Row "Member"; page has no rank paragraph | N/A |
| Neutral / Hostile / Former | — | Row word only | N/A |
| Undiscovered | — | As today: "? ? ?", no word | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/UI/Factions/FactionScreenModel.cs` -- `BuildCard` rank lines, `PageBlocks`, `SHUNNED_HEADING`
- `Assets/_Game/Scripts/UI/Factions/FactionPageUI.cs` -- `_standingText`
- `Assets/_Game/Editor/UI/HubTabsSlateLayoutBuilder.cs` -- builds and wires the page's standing text
- `Assets/_Game/Prefabs/UI/UICanvas.prefab` -- the page itself
- `Assets/_Game/Editor/UI/UILayoutCapture.cs` -- edit-mode preview of the tab
- `Assets/Tests/EditMode/FactionScreenTests.cs` -- asserts the current page text

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Scripts/UI/Factions/FactionScreenModel.cs` -- shunned blocks without heading, rank line "Rank: {title}", none for an untitled rank -- no standing word in the page text
- [x] `Assets/_Game/Scripts/UI/Factions/FactionPageUI.cs` -- drop the standing text and the unused danger heading colour -- second place
- [x] `Assets/_Game/Editor/UI/HubTabsSlateLayoutBuilder.cs`, `Assets/_Game/Prefabs/UI/UICanvas.prefab` -- remove that text object, only it -- a builder rerun must not bring it back
- [x] `Assets/Tests/EditMode/FactionScreenTests.cs` -- new texts, and one test that no page contains its card's standing word -- regression guard
- [x] `Assets/_Game/Scripts/UI/Factions/CLAUDE.md`, `_bmad-output/specs/spec-player-faction-system/faction-rules.md` -- update the rule -- it says "Member — {title}" today
- [x] `docs/Playtest/2026-12-20/001-faction-standing-shown-three-times.md` + its README -- `done`, `spec:` -- note lifecycle

**Acceptance Criteria:**
- Given a shunned Company, when the Factions tab opens, then "Shunned" is on screen once and no gap is left under the title.

## Spec Change Log

## Verification

**Commands:**
- Unity EditMode tests `Tests.EditMode.FactionScreenTests` and the full EditMode assembly -- expected: all pass, no `error CS`

**Manual checks (if no CLI):**
- `UILayoutCapture` image of the tab with a shunned, a member and an undiscovered faction

## Suggested Review Order

**What the page says**

- Entry point: causes, ranks, lore, never the standing
  [`FactionScreenModel.cs:209`](../../Assets/_Game/Scripts/UI/Factions/FactionScreenModel.cs#L209)

- Rank line without the word "Member"
  [`FactionScreenModel.cs:129`](../../Assets/_Game/Scripts/UI/Factions/FactionScreenModel.cs#L129)

**How it is drawn**

- Paragraphs without a heading keep air between them
  [`FactionPageUI.cs:82`](../../Assets/_Game/Scripts/UI/Factions/FactionPageUI.cs#L82)

- A builder rerun keeps the gap, not the text
  [`HubTabsSlateLayoutBuilder.cs:307`](../../Assets/_Game/Editor/UI/HubTabsSlateLayoutBuilder.cs#L307)

- Prefab: the standing text is gone
  [`UICanvas.prefab:17889`](../../Assets/_Game/Prefabs/UI/UICanvas.prefab#L17889)

**Tests**

- No page repeats its row's word
  [`FactionScreenTests.cs:436`](../../Assets/Tests/EditMode/FactionScreenTests.cs#L436)
