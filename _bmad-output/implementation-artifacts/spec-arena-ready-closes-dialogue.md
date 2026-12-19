---
title: 'Arena "Ready." closes the dialogue so the fight starts'
type: 'bugfix'
created: '2026-12-19'
status: 'done'
baseline_commit: '446b6f1e3e7c1a4ad85df727d91ae2cd93c77ced'
context: ['{project-root}/Assets/_Game/Scripts/World/DIALOGUE_SYSTEM.md', '{project-root}/Assets/_Game/Scripts/World/Arena/CLAUDE.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Answering "Ready." to an arena fighter's challenge raises the challenge signal, but the choice has no next node, so the dialogue drops back to the NPC's topic list. `ArenaMatch` only starts the fight once the dialogue is closed, so the player has to close it by hand (playtest note `docs/Playtest/2026-12-19/005-ready-should-start-fight.md`).

**Approach:** Give `ChoiceOption` a `closesDialogue` flag: when picked, the choice is applied as today (facts, signal, topic completion), then the conversation closes instead of returning to the topic list. Turn it on for the "Ready." choice of the four fighters' fight topics (Ebb, Gorm, Jean, Cassius).

## Boundaries & Constraints

**Always:** The choice is fully applied before the close (seen state, dialogueFact, extraFacts, signal, topic played state). Works the same through the Give-window path (`CompleteGiveChoice`). The flag defaults to false: every existing choice keeps its behaviour. Fix the `nextNode` tooltip, which wrongly says "Null = close dialogue" (null returns to the topic list).

**Ask First:** Changing the "Not yet." choice or any other dialogue to close.

**Never:** No arena-specific code in `DialogueSystem` / `DialogueUI` (no closing on a given signal); no close request through `OnDialogueCloseRequested`; no change to `ArenaMatch` start conditions.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Close choice | `closesDialogue` on, `nextNode` null | facts + signal applied, topic recorded, dialogue closed (`IsOpen` false, cursor locked) | N/A |
| Regular choice | `closesDialogue` off, `nextNode` null | back to the topic list, dialogue stays open | N/A |
| Both set | `closesDialogue` on, `nextNode` set | advances to `nextNode`, no close | `OnValidate` warns: the flag is ignored |
| Refused choice | gold / item / faction act refused | nothing applied, dialogue stays open | existing warnings |

</frozen-after-approval>

## Code Map

- `Assets/_Game/ScriptableObjects/Dialogue/ChoiceDialogueNode.cs` -- `ChoiceOption` fields + `OnValidate`
- `Assets/_Game/Scripts/World/DialogueSystem.cs` -- `ApplyChoice` (shared tail of `SelectChoice` / `CompleteGiveChoice`), `Close()`
- `Assets/_Game/Scripts/UI/Dialogue/DialogueUI.cs` -- choice button action calls `RestoreTopics()` after a choice with no next node
- `Assets/_Game/Data/NPCs/{Ebb,Gorm,Jean,Cassius}/Dialogues/Fight/Choice_<Man>_Fight.asset` -- the "Ready." choice (carries the challenge signal)
- `Assets/Tests/EditMode/DialogueChoiceExtraFactsTests.cs` -- pattern for driving `DialogueSystem.SelectChoice` in EditMode
- `Assets/Tests/EditMode/ArenaLadderDataTests.cs` -- per-rung data checks

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/ScriptableObjects/Dialogue/ChoiceDialogueNode.cs` -- add `public bool closesDialogue` with a tooltip; fix the `nextNode` tooltip; `OnValidate` warns when a choice has both `closesDialogue` and `nextNode` -- authoring surface
- [x] `Assets/_Game/Scripts/World/DialogueSystem.cs` -- in `ApplyChoice`, when `nextNode` is null and `closesDialogue` is on, call `Close()` after `NotifyTopicCompleted()` -- one place covers both entry points
- [x] `Assets/_Game/Scripts/UI/Dialogue/DialogueUI.cs` -- after a choice with no next node, call `RestoreTopics()` only while the dialogue is still open -- don't rebuild a closed window
- [x] `Choice_{Ebb,Gorm,Jean,Cassius}_Fight.asset` -- set `closesDialogue: 1` on the "Ready." choice only -- the fix
- [x] `Assets/Tests/EditMode/DialogueChoiceCloseTests.cs` (new) -- matrix rows 1, 2 and 4 on `SelectChoice` (signal still raised / fact recorded on close) -- behaviour
- [x] `Assets/Tests/EditMode/ArenaLadderDataTests.cs` -- each rung's fight choice: the signal choice closes the dialogue, the other doesn't -- guards future rungs

**Acceptance Criteria:**
- Given the player is signed up and bare-handed, when they answer "Ready." to the fighter, then the dialogue window closes and the fight starts once both men stand in the ring.
- Given any other dialogue choice without a next node, when picked, then the topic list comes back as before.

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode (filter `DialogueChoiceCloseTests`, `ArenaLadderDataTests`, `ArenaFightEbbDataTests`, `DialogueChoiceExtraFactsTests`) -- expected: all pass, and `read_console` shows no `error CS`

**Manual checks (if no CLI):**
- Play StartingTown in the evening, sign up with Silas, step into the ring, talk to the fighter, answer "Ready." -- the window closes and the fight starts

## Suggested Review Order

**The close itself**

- Entry point: after topic completion, a closing choice ends the conversation (both pick paths share this tail).
  [`DialogueSystem.cs:676`](../../Assets/_Game/Scripts/World/DialogueSystem.cs#L676)

- The flag and its one predicate: only with no next node.
  [`ChoiceDialogueNode.cs:54`](../../Assets/_Game/ScriptableObjects/Dialogue/ChoiceDialogueNode.cs#L54)

- Authoring field; tooltip says null next node means back to the topic list.
  [`ChoiceDialogueNode.cs:20`](../../Assets/_Game/ScriptableObjects/Dialogue/ChoiceDialogueNode.cs#L20)

- Editor warning when both the flag and a next node are set.
  [`ChoiceDialogueNode.cs:78`](../../Assets/_Game/ScriptableObjects/Dialogue/ChoiceDialogueNode.cs#L78)

- The choice button no longer rebuilds topics on a closed window.
  [`DialogueUI.cs:610`](../../Assets/_Game/Scripts/UI/Dialogue/DialogueUI.cs#L610)

**Arena data**

- "Ready." closes; same edit in Gorm, Jean and Cassius fight choices.
  [`Choice_Ebb_Fight.asset:25`](../../Assets/_Game/Data/NPCs/Ebb/Dialogues/Fight/Choice_Ebb_Fight.asset#L25)

**Tests and docs**

- Facts, signal and topic recorded, then closed.
  [`DialogueChoiceCloseTests.cs:81`](../../Assets/Tests/EditMode/DialogueChoiceCloseTests.cs#L81)

- Every rung's challenge choice closes, the other doesn't.
  [`ArenaLadderDataTests.cs:97`](../../Assets/Tests/EditMode/ArenaLadderDataTests.cs#L97)

- Authoring reference for NPC dialogue choices.
  [`DIALOGUE.md:149`](../../Assets/_Game/Data/NPCs/DIALOGUE.md#L149)

- Dialogue flow doc: the shared choice tail now closes.
  [`DIALOGUE_SYSTEM.md:76`](../../Assets/_Game/Scripts/World/DIALOGUE_SYSTEM.md#L76)
