---
title: 'Silas arena dialogue: introduction first, purse before the next fight, plain purse lines'
type: 'bugfix'
created: '2026-12-19'
status: 'done'
baseline_commit: 'ac1986254976a22db6cdacf5552430fb311921ef'
context: ['{project-root}/Assets/_Game/Scripts/World/Arena/CLAUDE.md', '{project-root}/Assets/_Game/Data/NPCs/DIALOGUE.md', '{project-root}/Assets/_Game/Data/NPCs/Silas/CLAUDE.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Playtest 2026-12-19 (notes 1, 6, 7 in `docs/Playtest/2026-12-19/`): Silas offers "I want to fight." before the player has asked him "Who are you?"; after a win he offers the next fight before the player has collected the purse ("I beat Ebb. Pay me."); and his purse lines comment on his book instead of paying and offering the next fight.

**Approach:** (1) Silas's introduction ends on one short player reply that records `DialogueFact_Silas_Introduced`; every sign-up topic unlocks on it, and "Who are you?" stays repeatable. (2) A rung counts as done for the next rung only once its won purse is claimed (or its man died unbeaten), through a purse fact on each `ArenaFightSO` read by `ArenaRungReachedFact`. (3) The four purse lines are rewritten: the amount, then an offer of the next fight in words (Cassius: no man left).

## Boundaries & Constraints

**Always:** Data-driven per rung (no fighter names in code). A rung with no purse fact behaves as today. Silas's voice per his character sheet ("friend", counting words, no open threat), without the book. Lines stay unvoiced (`_voiced: 0`).

**Ask First:** Any change to fees, purses, quests, the fighters' own topics or `ArenaMatch`.

**Never:** Hiding "Who are you?" after it's asked; chaining the purse into the next sign-up in the same conversation; recording voice lines.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Not introduced | fight hours, Ebb's rung reached, intro reply never picked | Silas lists "Who are you?" and Farewell, no "I want to fight." | N/A |
| Introduced | reply picked once | "I want to fight." appears in fight hours; "Who are you?" still listed | N/A |
| Won, unpaid | `Won_Ebb` true, purse fact unplayed | "I beat Ebb. Pay me." shown, Gorm's sign-up hidden (and Gorm's dead-man line) | N/A |
| Won, paid | purse fact played | Gorm's sign-up appears (fight hours) | N/A |
| Dead unbeaten | Ebb killed, never won | Gorm's rung reached as today (no purse to claim) | N/A |
| Won, then dead, unpaid | won + killed, unpaid | next rung waits for the purse (it can still be claimed) | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/World/Arena/ArenaRules.cs` -- `IsReached(index, won, dead)` / `IsDone`
- `Assets/_Game/ScriptableObjects/World/ArenaLadderSO.cs` -- `ReadState(wsm, out won, out dead)`
- `Assets/_Game/ScriptableObjects/World/ArenaFightSO.cs` -- one rung's data
- `Assets/_Game/ScriptableObjects/Facts/ArenaRungReachedFact.cs` -- computed fact gating Silas's sign-up / dead-man topics
- `Assets/_Game/Data/Arena/ArenaFight_{Ebb,Gorm,Jean,Cassius}.asset` -- rungs; purse facts are `Data/Facts/DialogueFact_Silas_Purse_<Man>`
- `Assets/_Game/Data/NPCs/Silas/Dialogues/Greeting/` -- `Start_Silas_Greeting` → `Text_Silas_Greeting` (end)
- `Assets/_Game/Data/NPCs/Silas/Memories/Mem_Silas_SignUp_<Man>.asset` -- sign-up unlocks (hour window + rung reached)
- `Assets/_Game/Data/NPCs/Silas/Dialogues/Purse_<Man>/Text_Silas_Purse_<Man>.asset` -- purse lines
- `Assets/Tests/EditMode/ArenaRulesTests.cs`, `ArenaLadderDataTests.cs` -- rules and per-rung data checks

## Tasks & Acceptance

**Execution:**
- [x] `ArenaRules.cs` -- `IsReached(index, won, dead, paid)`: a rung is done when won and paid (null / short `paid` = paid), or dead and not won; keep the 3-arg overload -- note 6
- [x] `ArenaFightSO.cs` + `ArenaLadderSO.cs` -- `purseFact` (`DialogueFact`, tooltip); `ReadState` also outputs `paid` (`IsDialoguePlayed`, null fact = paid) -- data per rung
- [x] `ArenaRungReachedFact.cs` -- pass `paid`; update its summary -- note 6
- [x] `ArenaFight_<Man>.asset` ×4 -- `purseFact` = `DialogueFact_Silas_Purse_<Man>` -- wire
- [x] Silas greeting -- replace `Text_Silas_Greeting` with `Choice_Silas_Greeting` (same line, one reply "Understood." with `dialogueFact` = new `Data/Facts/DialogueFact_Silas_Introduced`); create assets in Unity, delete the old text node -- note 1
- [x] `Mem_Silas_SignUp_<Man>.asset` ×4 -- add `DialogueFact_Silas_Introduced` to `unlockConditions` -- note 1
- [x] `Text_Silas_Purse_<Man>.asset` ×4 -- rewrite per Design Notes -- note 7
- [x] `ArenaRulesTests.cs` -- matrix rows 3–6 on `IsReached` with `paid` -- rules
- [x] `ArenaLadderDataTests.cs` -- sign-up unlocks include the introduced fact; each rung's `purseFact` is its purse topic's `dialogueFact`; the greeting reply records the introduced fact -- data
- [x] `Scripts/World/Arena/CLAUDE.md`, `Data/NPCs/Silas/CLAUDE.md` -- record the new gates -- docs

**Acceptance Criteria:**
- Given a new game in fight hours, when the player talks to Silas, then "I want to fight." is only offered after the "Who are you?" reply.
- Given the player just beat a fighter, when they talk to Silas, then only the purse topic is offered until it is claimed, and the purse line names the amount and offers the next fight without mentioning the book.

## Spec Change Log

- Review 1 (adversarial): the first purse lines named a next man ("Only one man is left after this one", "another man
  waiting"), which is false when the later fighters are dead (their rungs are skipped), and Jean's read as if Jean were
  still to come. Amended the Ebb / Gorm / Jean lines below to offer "another fight" without counting men, each with the
  fee + winnings breakdown. KEEP: the amounts, "friend", no book talk, Cassius's line.

## Design Notes

Purse lines (fee back + winnings; Silas's voice, no book):
- Ebb: "So you did. Twenty-five, counted out: your ten back and fifteen on top. Say the word when you want another fight, friend."
- Gorm: "Fifty, counted out: your twenty back and thirty on top. The pit is open whenever you want another go, friend."
- Jean: "Eighty, counted out: your thirty back and fifty on top. Say the word when you're ready for another, friend."
- Cassius: "A hundred and fifty, counted out, friend. There's no one left to put in front of you. The pit is yours."

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode (`ArenaRulesTests`, `ArenaLadderDataTests`, `ArenaFightEbbDataTests`) -- expected: all pass, no `error CS` in the console
- MCP `quest_report` / Quest Explorer validator on Silas -- expected: no new issue

**Manual checks (if no CLI):**
- In game: Silas hides "I want to fight." until the intro reply; after beating Ebb only "I beat Ebb. Pay me." shows until paid

## Suggested Review Order

**Next fight waits for the purse**

- Entry point: a won rung is closed out only once its purse is claimed; dead unbeaten still counts.
  [`ArenaRules.cs:56`](../../Assets/_Game/Scripts/World/Arena/ArenaRules.cs#L56)

- New overload; the 3-arg one (and `NextFight`) behave as before.
  [`ArenaRules.cs:47`](../../Assets/_Game/Scripts/World/Arena/ArenaRules.cs#L47)

- Paid state read from each rung's purse fact; no fact = paid.
  [`ArenaLadderSO.cs:63`](../../Assets/_Game/ScriptableObjects/World/ArenaLadderSO.cs#L63)

- The computed fact Silas's topics read now passes it.
  [`ArenaRungReachedFact.cs:41`](../../Assets/_Game/ScriptableObjects/Facts/ArenaRungReachedFact.cs#L41)

- Per-rung data field, wired to `DialogueFact_Silas_Purse_<Man>`.
  [`ArenaFightSO.cs:35`](../../Assets/_Game/ScriptableObjects/World/ArenaFightSO.cs#L35)
  [`ArenaFight_Ebb.asset:20`](../../Assets/_Game/Data/Arena/ArenaFight_Ebb.asset#L20)

**Introduction first**

- The greeting now ends on "Understood.", recording `DialogueFact_Silas_Introduced`.
  [`Choice_Silas_Greeting.asset:21`](../../Assets/_Game/Data/NPCs/Silas/Dialogues/Greeting/Choice_Silas_Greeting.asset#L21)

- Every sign-up unlocks on it (same line in the other three).
  [`Mem_Silas_SignUp_Gorm.asset:18`](../../Assets/_Game/Data/NPCs/Silas/Memories/Mem_Silas_SignUp_Gorm.asset#L18)

**Purse lines**

- Amount, then an offer of another fight; no book.
  [`Text_Silas_Purse_Ebb.asset:15`](../../Assets/_Game/Data/NPCs/Silas/Dialogues/Purse_Ebb/Text_Silas_Purse_Ebb.asset#L15)

**Tests**

- Matrix rows on the purse gate.
  [`ArenaRulesTests.cs:53`](../../Assets/Tests/EditMode/ArenaRulesTests.cs#L53)

- Greeting reply, sign-up unlocks and purse facts per rung.
  [`ArenaLadderDataTests.cs:112`](../../Assets/Tests/EditMode/ArenaLadderDataTests.cs#L112)
