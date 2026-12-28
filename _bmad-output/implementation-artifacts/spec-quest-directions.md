---
title: 'Quest directions: every quest says where to go'
type: 'feature'
created: '2026-12-27'
status: 'done'
baseline_commit: '01d227d29f1f54bd737c6d3496974d49a82e3821'
context:
  - '{project-root}/docs/World/Areas/area-001/quest-directions.md'
  - '{project-root}/Assets/_Game/Data/Quests/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** In 26 of the 34 quests the Journal tells the player who to see but not where they are ("by the fire", "the tally room", "the archway in the bank"). Nothing
stops new quests from being written the same way.

**Approach:** Write the texts of `quest-directions.md` → *The texts* into the quest assets. Each was checked in StartingTown (route, hours, what is seen). Add the six
rules to the quest template and to the design and audit commands.

## Boundaries & Constraints

**Always:** The table's texts go in word for word, in the field it names, and nowhere else. The design doc of a quest (`docs/World/Quests/<id>.md`) quotes the same text
as its asset. District, building and people's names are those of `camp-districts.md` and `naming-rules.md`.

**Ask First:** Any wording that differs from the approved table, including when a check finds a text is wrong. Any change to a fact, a step, a scene object or a routine.

**Never:** Dialogue lines, voice assets and glossary entries (deferred to their own specs). The journal entry and Aldo's line that say "the gang's tent" (they change
together, with the dialogue). Quest ids, titles, facts, rewards, step order. No paid generation.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Quest with steps | started, a step open | NEXT shows that step's new description | N/A |
| Quest without steps | started | the start entry gives the place (and the hours, if the person moves) | N/A |
| Walter taken to the fort | The Sweepings in progress | the text also names Pascal, at the same fire | N/A |
| Old save | quest already in progress | new texts, no false NEW ENTRY mark (paragraph count unchanged) | N/A |
| New quest says "by the fire" with no district | EditMode tests | the direction test fails and names the quest and step | N/A |

</frozen-after-approval>

## Code Map

- `docs/World/Areas/area-001/quest-directions.md` -- rules, the 35 texts, what the scene check changed
- `Assets/_Game/Data/Quests/<id>/Quest_<id>.asset` -- 26 `QuestSO`s: `startPart.entry`, `steps[].description`, one `steps[].parts[].entry`
- `Assets/_Game/Editor/QuestExplorer/QuestEditActions.cs` -- `SetStepDescription`, `SetPartEntry` (Undo-aware writers)
- `Assets/_Game/Scripts/UI/Quest/JournalPageModel.cs` -- what the page shows; read only
- `docs/World/Quests/*.md` -- design docs quoting the texts; some quote none
- `docs/World/Quests/QUEST_SPEC_TEMPLATE.md`, `.claude/commands/quests/design.md`, `audit.md` -- get the rules
- `Assets/Tests/EditMode/` -- no test pins a quest text today

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Data/Quests/*/Quest_*.asset` -- write the 35 texts through `QuestEditActions`, then save the assets -- keeps the YAML Unity's own
- [x] `docs/World/Quests/*.md` -- replace each old text the doc quotes by the new one -- `/quests:audit` compares doc and asset
- [x] `Assets/Tests/EditMode/QuestDirectionsDataTests.cs` -- every step of every quest has a description; a step description or a stepless quest's start entry that says "by the
  fire" or "at the fire" names a district or a building -- guards rule 3
- [x] `docs/World/Quests/QUEST_SPEC_TEMPLATE.md` -- a *Directions* part with the six rules and which field carries them -- new quests start right
- [x] `.claude/commands/quests/design.md` -- Step 3 asks where each step happens, the landmark and the hours, and checks them in the scene -- same
- [x] `.claude/commands/quests/audit.md` -- a *Directions* check in the design review -- finds old and new vague texts
- [x] `Assets/_Game/Data/Quests/CLAUDE.md` -- one line pointing to the rules -- they are found when a quest is edited
- [x] `docs/World/Areas/area-001/quest-directions.md` -- status: in the game -- the doc stops being a proposal

**Acceptance Criteria:**
- Given the 35 rows, when the assets are compared with the table by script, then every field matches word for word and no other field of any quest changed.
- Given `quest_report audit`, when run after the change, then errors and warnings are as before (0 / 10).
- Given the Journal preview with the longest text (*The Warden's Errand*, step 1), when captured, then the text is not cut.
- Given `/quests:design`, when a step is described, then it asks for place, landmark, route from a known point, and hours.

## Spec Change Log

- **2026-12-28, after the review, wording approved by the user:** *The Sweepings* step 1 names Walter only, because Pascal refuses the grain until
  Walter is gone (this replaces the matrix row "Walter taken to the fort"); the note of that quest and of *A Pair of Crutches* gives Pascal's place.
  *The Sealed Passage* says "south face". *Something for the Shakes* and *Lighter Work* step 1 give hours. *The Warden's Errand* gives Brossard's place
  in its start entry, and step 1 waits for the notices. The table now has 38 rows.

## Verification

**Commands:**
- EditMode tests `QuestDirectionsDataTests`, `QuestValidatorTests`, `JournalPageModelTests`, `GlossaryModelTests` -- expected: all pass
- `git diff --stat Assets/_Game` -- expected: 26 quest assets, one CLAUDE.md, no scene

**Manual checks:**
- `UILayoutCapture` of the Journal page with the longest text

## Suggested Review Order

**The texts**

- All 35 approved texts in one table; the assets match it word for word.
  [`quest-directions.md:29`](../../docs/World/Areas/area-001/quest-directions.md#L29)

- The longest text: four routes in one step.
  [`Quest_WardensErrand.asset:32`](../../Assets/_Game/Data/Quests/WardensErrand/Quest_WardensErrand.asset#L32)

**Rules for new quests**

- The six rules, and which field carries the direction.
  [`QUEST_SPEC_TEMPLATE.md:85`](../../docs/World/Quests/QUEST_SPEC_TEMPLATE.md#L85)

- Design asks for place, landmark, route and hours.
  [`design.md:73`](../../.claude/commands/quests/design.md#L73)

- Audit rereads directions as a player new to the camp.
  [`audit.md:87`](../../.claude/commands/quests/audit.md#L87)

**Guard and leftovers**

- A sentence naming a fire must name its place.
  [`QuestDirectionsDataTests.cs:32`](../../Assets/Tests/EditMode/QuestDirectionsDataTests.cs#L32)

- What the review found and this spec leaves open.
  [`deferred-work.md:3179`](deferred-work.md#L3179)
