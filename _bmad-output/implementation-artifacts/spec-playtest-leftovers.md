---
title: 'Playtest leftovers: five small fixes'
type: 'bugfix'
created: '2026-12-22'
status: 'done'
context: ['{project-root}/_bmad-output/project-context.md', '{project-root}/Assets/_Game/Scripts/UI/Screens/CLAUDE.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Five small remarks from the December playtests are still open: a quest line that says "buy", a Defense value nobody can read, an old test topic, a training line that lists skill effects, and a sleep picker that always opens on 06:00.

**Approach:** Fix the five in one pass, then mark their notes done. Notes: `docs/Playtest/2026-12-16/001`, `2026-12-16/006`, `2026-12-17/001`, `2026-12-18/003`, `2026-12-18/006`.

## Boundaries & Constraints

**Always:** Rules stay in the pure classes (`StatsScreenModel`, `SleepRules`) with EditMode tests. Player text follows the NPC's `CLAUDE.md`.

**Ask First:** Removing any Blacksmith asset used outside the "What can you make?" topic.

**Never:** No `StartingTown.unity` edit (another session is building there). No new prefab for the sub-rows.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Stats tab, Defense | slash 8, blunt 6, pierce 4 | "Defense" row without a value, then indented Slash 8, Blunt 6, Pierce 4 | N/A |
| Pick Defense | click the Defense row | Same card as before | N/A |
| Sub-row | click Slash / Blunt / Pierce | Nothing: plain value lines | N/A |
| Sleep at 09:52 | open the picker | 10:00, "under an hour" | N/A |
| Sleep at 23:10 | open the picker | 00:00 | N/A |
| Picker left open over the hour | opened 09:59, hour untouched, now 10:00 | Moves to 11:00 | N/A |
| Picker left open after a step | player chose 12:00, the clock passes 10:00 | Stays 12:00 | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Data/Quests/WorkersSandwich/Quest_WorkersSandwich.asset`, `docs/World/Quests/WorkersSandwich.md` -- the "Cook it" step text
- `Assets/_Game/Scripts/UI/Screens/StatsScreenModel.cs`, `CharacterStatsUI.cs`, `HubListRowUI.cs` -- row rules, painting, one list row (pooled, so an indent must be reset on every bind)
- `Assets/_Game/Data/NPCs/BlackSmith/Dialogues/Make/`, `Memories/Blacksmith_make.asset`, `NPC_Blacksmith.asset` -- the test topic and its only reference
- `Assets/_Game/Data/NPCs/Jean/Teachings/Train/Text_Jean_Train.asset` -- unvoiced line, no recording to redo
- `Assets/_Game/Scripts/World/SleepSystem.cs`, `SleepRules.cs`, `Scripts/UI/Screens/SleepUI.cs`, `ScriptableObjects/Config/TimeConfigSO.cs` -- the picker; `morningHour` is read only here

## Tasks & Acceptance

**Execution:**
- [x] `Quest_WorkersSandwich.asset`, `WorkersSandwich.md` -- "Get onion and salt pork (Tob sells them), then cook them at a fire."
- [x] `StatsScreenModel.cs` -- `RowValue` (null for Defense) and `DefenseLines`; `Total` no longer answers for Defense
- [x] `HubListRowUI.cs`, `CharacterStatsUI.cs` -- indented sub-rows under Defense
- [x] Blacksmith -- delete the topic's six nodes and its memory, drop it from the NPC's list
- [x] `Text_Jean_Train.asset` -- "I can teach you to fight better with your bare hands. Or put some weight behind them. Pick."
- [x] `SleepRules.DefaultHour`, `SleepUI`, `SleepSystem` -- next full hour, followed while untouched; remove `morningHour`
- [x] `StatsScreenModelTests.cs`, `SleepRulesTests.cs` -- the matrix above
- [x] `Scripts/UI/Screens/CLAUDE.md`, `Scripts/World/INTERACTION.md`, the five notes and their session READMEs

**Acceptance Criteria:**
- Given the Blacksmith's topic list, when the player talks to him, then "What can you make?" is gone and his other topics are unchanged.
- Given the Stats tab at 1080p, when it opens, then every row including the three new ones is readable.

## Spec Change Log

## Design Notes

- The sub-rows are always shown. The remark suggests folding them until a click, but its complaint is that the value takes a click to understand; three short rows cost less than a new fold control. Easy to change if the tab feels crowded.
- Defense loses its number rather than keeping the lowest one: "3" was the unreadable part.

## Verification

**Commands:**
- Compile Game, Game.Editor, Tests.EditMode -- expected: 0 errors
- EditMode tests -- expected: all pass

**Manual checks:**
- In Play: Stats tab, Blacksmith topics, sleep picker.

**Results (2026-12-22):**
- EditMode tests pass. In Play: Stats tab (Slash, Blunt and Pierce always listed under Defense) and sleep picker (opens on the next full hour) seen.
- Not looked at in Play: the Blacksmith's topics.
