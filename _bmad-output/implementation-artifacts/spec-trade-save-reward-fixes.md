---
title: 'Trade, save and reward fixes'
type: 'bugfix'
created: '2026-12-22'
status: 'done'
context: ['{project-root}/_bmad-output/project-context.md', '{project-root}/Assets/_Game/Scripts/Core/Save/CLAUDE.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Several backlog bugs can confuse or corrupt state: selling all trade goods moves the selection to another item, a game can be saved or loaded under an open trade window, a failed load leaves the quest tracker on the old state, and a dialogue reward pays again when its fact is set twice.

**Approach:** Fix each at its source with the smallest change, and close the backlog entries that turn out to be fixed already.

## Boundaries & Constraints

**Always:** A dialogue fact set a second time still raises `OnFactChanged`; only the reward channel becomes once-only. Refused saves and loads tell the player why.

**Ask First:** Making facts and player state restore together after a failed load (the wider gap behind `FailLoad`).

**Never:** No `Core.unity` or `StartingTown.unity` edit. No change to what a reward contains.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Sell all, picked item kept | Onion picked after two trade goods | Onion still picked at its new index | N/A |
| Sell all, picked item sold | a trade good picked, all sold | Selection cleared | N/A |
| Save / load while trading | F5 / F9 with the trade window open | Refused: "Can't save / load while trading" | Toast |
| Autosave while trading | quest completes, then trade | Waits, saves once the window is closed | N/A |
| Dialogue fact first set | false → true | Reward paid once | N/A |
| Dialogue fact set again | true → true | No reward, fact event still raised | N/A |
| Dialogue fact cleared | true → false | No reward | N/A |
| Region load fails | in game, or from the start menu | Next fact change raises no stale quest event | Existing notice |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/UI/**/NPCTradeUI.cs` -- `SellAllTradeGoods` reads the selection after the sale loop; `OnGoldChanged` repaints during the loop and overwrites `_selectedItem`
- `Assets/_Game/Scripts/Core/Save/SaveSystem.cs` -- `CanSave`, `CanLoad`, `FailLoad`, `FinishLoad`
- `Assets/_Game/Scripts/Core/DialogueStage` -- `IsStaged` stays true through the trade opened from a dialogue
- `Assets/_Game/Scripts/Core/State/WorldStateManager.cs` -- `SetFact` / `RaiseFactEvent`
- `Assets/_Game/Scripts/Player/Progression/PlayerRewards.cs` -- the only listener of `OnDialoguePlayed`
- `Assets/_Game/Scripts/World/DialogueSystem.cs` -- death already closes a staged trade; a gone or fighting trader too

## Tasks & Acceptance

**Execution:**
- [x] `NPCTradeUI.cs` -- capture the selection before the sale loop
- [x] `SaveSystem.cs` -- refuse while a trade is staged; reseed quests in both `FailLoad` branches, after the facts are restored
- [x] `WorldStateManager.cs` -- raise `OnDialoguePlayed` only on false → true
- [x] `SellAllTradeGoodsTests.cs` -- wire the gold channel, cover both selection rows
- [x] `WorldStateManager` tests -- the three dialogue-fact rows
- [x] `Core/Save/CLAUDE.md`, `Core/CLAUDE.md`, `deferred-work.md` -- rules, resolved entries struck out

**Acceptance Criteria:**
- Given every dialogue-triggered reward in the project (29 found, each a one-time story beat), when its fact is first set, then it still pays.
- Given an open trade window, when the player dies, then the window closes (existing behaviour, confirmed rather than changed).

## Spec Change Log

- 2026-12-22, implementation: validator rule V23 (a dialogue reward on a fact with two setters pays twice) and the two inspector warnings on dialogue rewards describe the behaviour this spec removes, so they went with it.

## Design Notes

- **Player death during a trade needs no fix.** The backlog entry predates the dialogue staging work: `DialogueSystem.HandlePlayerDied` closes the trade it opened, and nothing else opens that window.
- Saving checks `DialogueStage.IsStaged` instead of a new reference to the trade window: the reference would need a `Core.unity` edit, and the stage is already the project's answer to "is a conversation or its trade still going on".

## Verification

**Commands:**
- Compile Game, Game.Editor, Tests.EditMode -- expected: 0 errors
- EditMode tests -- expected: all pass

**Manual checks:**
- In Play: sell all with an onion picked; F5 and F9 with a trade open.

**Results (2026-12-22):**
- EditMode tests pass, including both sell-all selections and the three dialogue-fact rows.
- Not played: selling all with the mouse, F5 / F9 with a trade open (it would have overwritten the quicksave).
