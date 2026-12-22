---
title: 'Carried quest items: a live fact, and stolen ones go back where they came from'
type: 'feature'
created: '2026-12-22'
status: 'done'
context: ['{project-root}/_bmad-output/project-context.md', '{project-root}/Assets/_Game/Data/Facts/CLAUDE.md', '{project-root}/Assets/_Game/Scripts/World/INTERACTION.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Quests can only know that an item was once taken, not that the player still has it. When a guard takes Brann's tally back, the quest still says the player holds it and the tally sits in the guard's bag for good; Company Paper gives no sign that the player took the right slips (`docs/Playtest/2026-12-16/004`).

**Approach:** Add a computed fact, "the player carries this item", with an optional "or this has happened" part for the hand-over. Send a stolen quest item back to the container it came from. Use the fact in Tithe Barn and Company Paper. This is the design the user chose on 2026-11-25 (`deferred-work.md`, spec-tithe-barn-proof-and-leads).

## Boundaries & Constraints

**Always:** The fact is never stored or saved. Quests and the journal update when the item comes or goes. A step already announced this session is not announced or paid again.

**Ask First:** Giving a reward to a step that uses this fact (a reload would let it pay twice).

**Never:** No `StartingTown.unity` or `Core.unity` edit. No change to where gold, ordinary goods or pickpocketed items go. Not removing `WorldFact_GangStash_TallyTaken`: the gang's reveal needs "ever took it".

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Item in the bag, or worn | count reached | Fact true | N/A |
| Fewer than the count | 1 of 2 | Fact false | N/A |
| Handed over | item gone, the "or" fact true | Fact stays true | N/A |
| No player, no item assigned | any | Fact false | Validator reports the missing item |
| Quest item stolen from a container, taken back | give-back or knockout | Item in that container; step open again; the player can steal it again | N/A |
| Same, container gone | region unloaded | Item stays with the player | Warning |
| Mixed loot | tally + bread + gold | Tally to the stash, the rest to the catcher | N/A |
| Slips taken from the desk after accepting | Company Paper started | Progress toast | N/A |
| Slips already in the bag | accepting the job with "I'll get them" | Step done at once | N/A |
| Save loaded | item carried in the save | Fact true, no toast | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/ScriptableObjects/**/NpcLacksItemFact.cs`, `BareHandedFact.cs` -- patterns for a computed fact and for reaching the player's gear
- `Assets/_Game/Scripts/Core/State/WorldStateManager.cs` -- `GetFact` switch, `SetFact` refusal, and the `ElapsedFact` register-then-poll pattern in `Update`
- `Assets/_Game/Scripts/Quest/QuestEventRules.cs` -- `Report` latches only `started`
- `Assets/_Game/Scripts/World/StolenGoodsTracker.cs`, `StolenGoodsLedger.cs` -- the container is known at the take, then dropped
- `Assets/_Game/Scripts/AI/EntityBrain.cs` -- `TakeStolenGoods` / `TakeGoods`, used by both ways of taking goods back
- `Assets/_Game/Editor/QuestExplorer/QuestValidator.cs`, `QuestDetailView.cs` -- type name and source check
- `Data/Quests/TitheBarnShortfall`, `Data/Quests/CompanyPaper`, `Mem_BeatenWorker_BarnTally`, `Mem_Cook_Tally`, `Mem_FarmReeve_GateCaught` -- readers to move to the new fact

## Tasks & Acceptance

**Execution:**
- [x] `HasItemFact.cs` -- item, count, "or once true" stored facts; `Problem()`
- [x] `WorldStateManager.cs` -- read, refuse writes, poll and raise on a flip; silent while loading; forget on restore
- [x] `QuestEventRules.cs` -- a step reported complete stays reported
- [x] `StolenGoodsLedger.cs`, `StolenGoodsTracker.cs`, `EntityBrain.cs` -- remember the source container; quest items go back to it first
- [x] Quest Explorer -- type name, missing item reported
- [x] `HasItemFact_BrannsTally` (or reported to Pell) -- three memories and the Tithe Barn step
- [x] `HasItemFact_LadingSlips` (or paper given) -- a first step for Company Paper
- [x] Tests -- new `HasItemFactTests`; extend `StolenGoodsLedgerTests`, `QuestEventRulesTests`, `WorldStateManagerFactsTests`, `QuestValidatorTests`
- [x] Docs -- `Data/Facts/CLAUDE.md`, `INTERACTION.md`, both quest docs, NPC docs that name the old fact, `deferred-work.md`, the playtest note

**Acceptance Criteria:**
- Given the tally was handed to Pell, when the journal is opened, then "Something with his name on it" is still told.
- Given `ManagersBottle`, `GatePayment` and `CrewLedger`, which also have no steps, when this ships, then the spec records for each whether it needs the same.

## Spec Change Log

## Design Notes

- **Two departures from the letter of the 2026-11-25 decision, same intent.** "Handed to Pell" already exists as `DialogueFact_FarmReeve_Shortfall_ReportedGuard`, set by the only two choices that consume the tally, so no second fact is added. `TallyTaken` stays for the gang's reveal only.
- **The other three quests without steps stay as they are.** `GatePayment` starts with the coin already handed over and `CrewLedger` is an offer to answer: nothing to fetch in either. `ManagersBottle` wants an ordinary beer, which the player buys on purpose and may drink; the item toast already says he has one.
- The "or" lives in the fact because quest parts are all-required and have no alternative.
- Polling rather than raising on each inventory change: a dialogue choice consumes the item before it sets its fact, and a load refills the bag slot by slot. Either would make a step flicker.

## Verification

**Commands:**
- Compile Game, Game.Editor, Tests.EditMode -- expected: 0 errors
- EditMode tests -- expected: all pass
- `quest_report` on both quests -- expected: no new issue

**Manual checks:**
- In Play: steal the tally, get caught, check the stash and the journal; take the slips after accepting the job.

**Results (2026-12-22):**
- EditMode tests pass. Not played: stealing the tally and getting caught.
