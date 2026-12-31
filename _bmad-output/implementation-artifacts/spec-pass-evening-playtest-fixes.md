---
title: 'The evening on the pass: playtest fixes, and the belongings quest that starts at the camp'
type: 'bugfix'
created: '2026-12-31'
status: 'done'
baseline_commit: '5ca1ace8 + uncommitted work of spec-area-1-pass-night-camp (snapshot 2ae72bfc)'
context:
  - '{project-root}/docs/Playtest/2026-12-31/README.md'
  - '{project-root}/Assets/_Game/Scripts/World/Story/CLAUDE.md'
  - '{project-root}/docs/World/Quests/StolenBelongings.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Playtest 2026-12-31, notes 1 to 7: Theo talks to the player during the fight with Viktor, Viktor gives a beer he no longer has, and the evening's
talks speak of a baggage cart that went ahead, so the belongings quest starts on the pass before anything is missing.

**Approach:** Theo waits until the player is free; Viktor reacts to his missing beer; the lines change as asked; the workers' bags travel on the convoy's wagon, and the
quest starts at the camp's gate, when the wagon goes to the docks to be unloaded.

## Boundaries & Constraints

**Always:**
- Belongings travel with the group (user). The quest starts when the player reaches the camp and the wagon goes to the docks (user).
- Hartmann: the belongings answer goes, his opening line stays word for word (user). His explanation of the route goes: an introduction cinematic will give it (user).
- Nobody crosses at night because of the storm's landslide: the road isn't fully safe again (user).
- Viktor offers a little friendly sparring to loosen hands and feet after a long day's walk (user).
- Texts change in `PassCast.cs`, then its command runs. NPCs speak plainly.
- The crate, its content, its place, the reward and the quest id don't change. A save made at the camp keeps its quest.

**Ask First:** recording any line (credits); any new model.

**Never:** the cinematic itself; Theo's fate; other quests; Lorenz's answer about the river (he and one bark on the road still explain it until the cinematic exists).

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Offer ready while the player talks to Viktor | he picks the fight | Theo doesn't come during the talk or the fight; he comes a moment after it | N/A |
| Theo already on his way | a fight starts | He goes back and comes again after it, without the player leaving the camp | N/A |
| Theo has reached the player | a menu is open | He waits; once it closes, he still lets a moment pass | Gives up after his timeout, as today |
| Viktor beaten, beer still on him | "Are you all right?" | He gives it, as today | N/A |
| Viktor beaten, beer taken | "Are you all right?" | He says it is gone; two answers; nothing handed over, no warning | N/A |
| New game, origin with belongings | on the pass | No quest | N/A |
| Same | reaches the gate, or skips the road | Quest starts | N/A |
| Wretch | reaches the gate | No quest | N/A |
| Save made at the camp before this change | load | Quest still started, or still completed | `Pass_Done` is set when the arrival is already done |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/AI/NPC/NpcApproachTalk.cs`, `NpcApproachRules.cs` -- the walk-up; a fight only stops it from starting. Also used by Nando
- `Assets/_Game/Scripts/AI/NPC/DialogueBrawl.cs` -- starts the fight one frame or more after the dialogue closed
- `Assets/_Game/Editor/NPCs/PassCast.cs` -- every text and fact of the convoy
- `Assets/_Game/Scripts/World/Story/PassOpening.cs` -- `TryStart`, `Finish`: `WorldFact_Pass_Done`
- `Assets/_Game/Data/Quests/StolenBelongings/`, `Data/NPCs/Warden/Dialogues/Belongings/` -- quest and Brossard's denial
- `Assets/_Game/Scripts/UI/Screens/OriginPickUI.cs`, `MainMenu.unity` -- "Sent ahead with the Company baggage cart"
- `Assets/_Game/Scenes/StartingTown.unity` -- `Quests/StolenBelongings`

## Tasks & Acceptance

**Execution:**
- [x] `NpcApproachRules.cs`, `NpcApproachTalk.cs`, `NpcApproachRulesTests.cs` -- a quiet moment (no menu, no fight) before setting off and before speaking; a fight on the way calls the walk-up off and re-arms it
- [x] `PassCast.cs` -- lines of notes 1b, 2, 3, 4, 7; Viktor's second thanks through an `NpcLacksItemFact`; the farewell at the gate names the wagon and the docks; assets no longer used are removed
- [x] `PassOpening.cs` -- an arrival already done sets `Pass_Done`
- [x] `Quest_StolenBelongings`, `CountFact_Belongings_Unloaded_2` -- start at the gate; new title and texts
- [x] Brossard's belongings topic -- he can no longer deny the wagon: he says what came off it is the Company's
- [x] `OriginPickUI.cs`, `MainMenu.unity` -- new heading
- [x] `StartingTown.unity` -- the unloaded wagon by the warehouse, hand-owned under `Quests/StolenBelongings`
- [x] Tests for the data; docs (quest sheet, origins, introduction, character sheets, `STARTING_TOWN.md`, `CLAUDE.md` of the folders touched)

**Acceptance Criteria:**
- Given the pass's texts, when they are searched, then none says that anything was sent ahead.
- Given a player at the docks after the arrival, when they look around, then the wagon stands there and blocks nobody's way.

## Spec Change Log

- 2026-12-31, review: setting `Pass_Done` in `PassOpening` after the load would have reported a finished belongings quest again and paid its 100 XP twice. It is now
  added while an older save is read (`SaveMigrations`). The walk-up also ends when the player spoke to the walker first or attacked him.
- 2026-12-31, review: the slide bark no longer says that the docks are closed (the wagon is unloaded there), Brossard states the rule instead of a finished event, and
  Lorenz's stew line no longer has the player riding on the wagon.

## Design Notes

Brossard's old line ("There is no baggage cart") can't stand once the player has walked beside the wagon. The theft stays clear in another way: he admits the
wagon, and says everything on it was counted as the Company's.

## Verification

**Commands:**
- EditMode tests `NpcApproachRulesTests`, `StolenBelongingsDataTests`, `PassOpeningRulesTests`, `PlayerOriginTests`, `QuestDirectionsDataTests` -- expected: all pass
- `quest_report StolenBelongings` -- expected: no Error or Warning

**Manual checks:**
- In Play: the fight with Viktor while Theo's offer is ready; both thanks; quest closed on the pass, open at the gate; Wretch without it
