---
title: 'Dialogue choices record extra facts; accepting the run names Ketch'
type: 'feature'
created: '2026-11-30'
status: 'done'
baseline_commit: 'e9d562396cccccac1bcc32b05c46fe68ac42c7a0'
context:
  - '{project-root}/Assets/_Game/Scripts/World/DIALOGUE_SYSTEM.md'
  - '{project-root}/Assets/_Game/Data/NPCs/DIALOGUE.md'
  - '{project-root}/Assets/_Game/Editor/QuestExplorer/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A dialogue choice records one fact (`ChoiceOption.dialogueFact`). Brann's "I'll carry it." records
`DialogueFact_StashOwner_Run_Accepted`, so it can't also record that the player now knows Ketch
(`DialogueFact_GangDoorman_Smuggling_Named`), which SmugglersTunnel's "Who's in on it" step and Voss's report-all option
need. Since accepting the run closes Ketch's "What's behind the nets?" topic, an accepting player can't name him at all.

**Approach:** `ChoiceOption` gains an optional `extraFacts` (`DialogueFact[]`), recorded with `dialogueFact` when the
choice is applied; Quest Explorer indexes them as setters of the same choice. Brann's accept choice lists Ketch's fact.

## Boundaries & Constraints

**Always:**
- `extraFacts` defaults to empty; null / Missing entries are skipped (a warning names the choice), never an error. An
  entry equal to `dialogueFact` just sets it again. Existing choice assets are unchanged.
- Applied in `DialogueSystem.ApplyChoice` (the shared tail of `SelectChoice` and `CompleteGiveChoice`), right after
  `dialogueFact`, before the signal and the next node, so every path that records `dialogueFact` records them too.
- Quest Explorer: each extra fact is a setter link with source `ChoiceOption`, same owner, NPC, memory and label as the
  choice's `dialogueFact` link, so V3 / V23 / setter counts and `quest_report` treat them alike.
- Data: `Choice_StashOwner_Run` → "I'll carry it." → `extraFacts` = [`DialogueFact_GangDoorman_Smuggling_Named`].
- Docs: `DIALOGUE_SYSTEM.md`, `Data/NPCs/DIALOGUE.md` (choice fields), `Editor/QuestExplorer/CLAUDE.md` if it lists
  setter sources, `GangNightRun.md` / `SmugglersTunnel.md` (the new setter), Ketch's `CLAUDE.md`.

**Ask First:** a new `FactLinkSource`; applying extra facts on teaching choices.

**Never:** WorldFact / QuestFact / other fact types in `extraFacts`; changing how `dialogueFact` itself works; a
custom inspector for regular choices.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Accept the run | "I'll carry it." picked | `Run_Accepted` and `GangDoorman_Smuggling_Named` both true | N/A |
| No extra facts | Any existing choice | Behaves as before | N/A |
| Empty slot | `extraFacts` = [null, fact] | `fact` set | Warning naming the choice |
| Refused choice | Gold / item missing | Nothing recorded | Existing refusal |
| Give window | Category choice confirmed | Extra facts recorded with the give | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/ScriptableObjects/Dialogue/ChoiceDialogueNode.cs` -- `ChoiceOption` fields (Unity default inspector)
- `Assets/_Game/Scripts/World/DialogueSystem.cs` -- `ApplyChoice` (~468), the only place choice facts are recorded
- `Assets/_Game/Editor/QuestExplorer/QuestReferenceIndex.cs` -- `MapDialogueSetters` (~310): choice option setters
- `Assets/_Game/ScriptableObjects/Dialogue/TeachChoiceDialogueNode.cs` -- `TeachChoiceOption : ChoiceOption`, own drawer, applied elsewhere (out of scope)
- `Assets/Tests/EditMode/ChoiceItemRulesTests.cs`, `QuestReferenceIndexTests.cs` -- headless `SelectChoice` and index test patterns

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/ScriptableObjects/Dialogue/ChoiceDialogueNode.cs` -- add `extraFacts` with tooltip -- the data
- [x] `Assets/_Game/Scripts/World/DialogueSystem.cs` -- record extra facts in `ApplyChoice` -- runtime
- [x] `Assets/_Game/Editor/QuestExplorer/QuestReferenceIndex.cs` -- one setter link per extra fact -- indexing
- [x] `Assets/Tests/EditMode/` -- `SelectChoice` records both facts, skips a null slot (warning), records nothing on refusal; index lists the extra fact's setter
- [x] `Assets/_Game/Data/NPCs/StashOwner/Dialogues/Run/Choice_StashOwner_Run.asset` -- wire Ketch's fact
- [x] Docs listed above

**Acceptance Criteria:**
- Given the data, when `quest_report DialogueFact_GangDoorman_Smuggling_Named` runs, then it lists Brann's "I'll carry it." as a setter.
- Given `quest_report audit`, then no new issues.

## Verification

**Commands:**
- Unity `run_tests` EditMode -- expected: all pass
- `quest_report audit` -- expected: no new issues

## Suggested Review Order

**Recording the facts**

- Entry point: extra facts written once each, right after the main fact, before signal and next node.
  [`DialogueSystem.cs:498`](../../Assets/_Game/Scripts/World/DialogueSystem.cs#L498)

- Shared choice tail, so normal and give-window picks both record them.
  [`DialogueSystem.cs:479`](../../Assets/_Game/Scripts/World/DialogueSystem.cs#L479)

- The new field: empty by default, not applied on teaching choices.
  [`ChoiceDialogueNode.cs:21`](../../Assets/_Game/ScriptableObjects/Dialogue/ChoiceDialogueNode.cs#L21)

**Quest Explorer**

- One setter link per distinct extra fact, same label as the choice; teach nodes skipped.
  [`QuestReferenceIndex.cs:327`](../../Assets/_Game/Editor/QuestExplorer/QuestReferenceIndex.cs#L327)

**Data**

- Brann's "I'll carry it." also names Ketch.
  [`Choice_StashOwner_Run.asset:23`](../../Assets/_Game/Data/NPCs/StashOwner/Dialogues/Run/Choice_StashOwner_Run.asset#L23)

**Tests**

- Runtime: both facts, empty slot, repeats written once, refused choice.
  [`DialogueChoiceExtraFactsTests.cs:1`](../../Assets/Tests/EditMode/DialogueChoiceExtraFactsTests.cs#L1)

- Index: same-choice setter, duplicate slot, teach choices.
  [`QuestReferenceIndexTests.cs:236`](../../Assets/Tests/EditMode/QuestReferenceIndexTests.cs#L236)

