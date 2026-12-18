---
title: 'Arena fights 6 — the full ladder'
type: 'feature'
created: '2026-12-18'
status: 'done'
baseline_commit: '2453456d'
context:
  - '{project-root}/_bmad-output/specs/spec-arena-fights/SPEC.md'
  - '{project-root}/_bmad-output/specs/spec-arena-fights/fight-rules.md'
  - '{project-root}/_bmad-output/specs/spec-arena-fights/fighters.md'
  - '{project-root}/Assets/_Game/Scripts/World/Arena/CLAUDE.md'
  - '{project-root}/Assets/_Game/Data/Quests/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The arena has one rung (Ebb). There is no ladder, no quest for a fight, and nothing happens when a fighter is dead before his turn (SPEC-arena-fights CAP-8, `fighters.md`).

**Approach:** Ladder = data: an `ArenaLadderSO` (Ebb → **Gorm**, heavy quarryman → **Jean** → champion **Cassius**) read by `ArenaMatch` and by a new pull-only `ArenaRungReachedFact` (all earlier rungs won or dead). Silas's topics per rung: sign-up (window ∧ reached), purse, and a one-shot "dead" line (reached ∧ killed) that stands in for a dead man's fight. One quest per fight, given by Silas: starts when the fee is paid, completes on the won fact (XP once), fails if the man dies first. User decisions 2026-12-18: names Gorm and Cassius; fee + bonus / quest XP: Ebb 10 + 15 / 50, Gorm 20 + 30 / 100, Jean 30 + 50 / 150, Cassius 50 + 100 / 250; Gorm and Cassius live on Stand spots, no bed.

## Boundaries & Constraints

**Always:** nothing fighter-specific in code. A dead fighter is never offered, and the next man is. Cassius dead or beaten ends the chain. Progress is stored facts only (won, killed, quest parts), so it survives save and load. Each fight has its own signed-up fact, so a fighter's fight topics show only for his own sign-up (closes the deferred Ebb item). Jean teaches after the **first win of any rung** (closes the deferred trainer item). NPCs via `NPC:create` / `NPC:dialogue`, quests via `quests:design` → `quests:implement` → `quests:audit`. Scene edits through Unity. Only men in the camp.

**Ask First:** voice recordings; beds or buildings; changing other NPCs' routines; moving FightPit pieces; Meshy generations.

**Never:** spectators and barks (story 7); the champion acknowledgement lines (story 8); the witnessed-murder fight; rematches or a title defence; Jean's companion role; changes to knockout, looting or murder rules.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Next rung | Ebb won, 19–23 | Silas offers Gorm only (fee 20); Ebb's sign-up gone | — |
| Quest start | Player pays for Gorm | `Quest_ArenaGorm` started (journal, giver Silas) | Not paid → not started |
| Win | Gorm knocked out in the fight | Won fact, quest completed, 100 XP once; purse topic 50 g; Jean's rung opens | — |
| Loss / forfeit | Player loses | Quest stays open; can sign up again | — |
| Dead before his turn | Gorm killed (anyone), Ebb won | No Gorm sign-up, no quest; Silas's one-shot Gorm-dead line; Jean offered | — |
| Dead after sign-up paid | Gorm killed while quest open | Quest failed (killed fact); dead line; Jean offered | — |
| Dead early | Gorm killed before Ebb is beaten | Dead line waits until Gorm's rung is reached | — |
| Champion dead | Cassius killed, Jean done | Dead line says the pit has no title to give; no further fight | — |
| Champion beaten | Cassius won | No sign-up topic at all | — |
| First win not Ebb | Ebb dead, Gorm won | Jean's Respect / Train open | — |
| Load | Save after any win | Same next rung, quests and Jean's gate | — |

</frozen-after-approval>

## Code Map

- `Scripts/World/Arena/ArenaMatch.cs` -- `_fights` → ladder; `NextFight` reads won + dead; sets per-fight signed-up and any-win facts
- `Scripts/World/Arena/ArenaRules.cs` -- pure `NextFight`, `IsReached`
- `ScriptableObjects/World/ArenaFightSO.cs` -- add `signedUpFact`; dead = `fighter.KilledFact`
- `ScriptableObjects/Facts/HourWindowFact.cs`, `BareHandedFact.cs` -- pull-only computed fact pattern
- `Scripts/Core/State/WorldStateManager.cs:139,165` -- dispatch, `SetFact` refusal
- `Editor/QuestExplorer/QuestDetailView.cs:869`, `QuestValidator.cs:247,269` -- type name, V19 / V27
- `Data/NPCs/Silas/`, `Ebb/Memories/Mem_Ebb_Fight|NotReady`, `Jean/Memories/` -- topics to add / re-gate
- `Data/Arena/` -- facts, fights; `Data/Quests/` -- one folder per quest
- `Scenes/StartingTown.unity` -- `FightPit/Arena`, `NpcRoutineSpots`, `NPCs/{Workers,Gang}`

## Tasks & Acceptance

**Execution:**
- [x] `ScriptableObjects/World/ArenaLadderSO.cs` (new) + `ArenaFightSO.signedUpFact` -- ordered fights; `Problem()` checks the signed-up fact and the fighter's killed fact
- [x] `ScriptableObjects/Facts/ArenaRungReachedFact.cs` (new) + WSM dispatch / refusal + Quest Explorer name, V19 (no ladder / fight not in it), V27 -- pull-only, key `Arena.Reached.{fight}`
- [x] `ArenaRules.cs` -- `NextFight(won, dead)`, `IsReached(index, won, dead)`
- [x] `ArenaMatch.cs` -- `_ladder`, `_anyWinFact`; per-fight signed-up fact set on sign-up, cleared in `Release`
- [x] `/NPC:create` Gorm (Neutral worker, Untrained, heavier and slower: more HP, damage and stance damage, longer cooldown) and Cassius (`Faction_Gang`, Expert, combo 4, kick, 2 healing potions, potion drinker on); temporary pool voices, existing heads
- [x] `/NPC:dialogue` -- Silas: sign-up, purse and dead line for Gorm, Jean, Cassius + dead line for Ebb; fighters' greeting, fight and not-ready topics (Gorm, Jean, Cassius: arrogant); Ebb's fight topics re-gated on `WorldFact_Arena_SignedUp_Ebb`; Jean's three memories gated on `WorldFact_Arena_FirstWin`
- [x] `/quests:design` → `/quests:implement` → `/quests:audit` -- `ArenaEbb`, `ArenaGorm`, `ArenaJean`, `ArenaCassius`: start = Silas's paid choice `DialogueFact`, completed = won fact, failed = killed fact, completion reward XP
- [x] `Data/Arena/` -- `ArenaLadder_Area1`, 4 `ArenaFight_*`, 4 `WorldFact_Arena_SignedUp_*`, `WorldFact_Arena_FirstWin`, `ArenaRungReachedFact_*`, won facts
- [x] `StartingTown.unity` -- Gorm, Cassius, their spots and routines; `ArenaMatch` wired to the ladder
- [x] `Tests/EditMode/` -- `ArenaRulesTests` (dead skip, reached, chain end); `ArenaLadderDataTests` (order, fees, purses, XP, memory gates, quest parts, Jean gate)
- [x] Docs -- `Arena/CLAUDE.md`, `Data/Facts/CLAUDE.md`, NPC cast, `FightPit/CLAUDE.md`, SPEC Decisions + Open Questions, `fighters.md`, `deferred-work.md` (two items closed)

**Acceptance Criteria:**
- Given a new game, when the player beats Ebb, Gorm, Jean and Cassius on four evenings, then each quest completes once, each purse pays once, and Silas offers nothing afterwards.
- Given Gorm killed before Ebb is beaten, when the player beats Ebb and talks to Silas at 19:30, then he hears the Gorm-dead line once and can sign up for Jean.
- Given the EditMode suite and `quest_report audit`, then all tests pass, the console has no `error CS`, and the four quests show no issue.

## Design Notes

`ArenaRungReachedFact` stays true for rungs already won, so each topic closes on its own won / killed facts. It is pull-only, like `HourWindowFact`: memories only, never quest parts. The any-win fact is stored and set by `ArenaMatch` on every win. A save made before this story, with Ebb already won, does not have it, so `ArenaMatch.Start` sets it when any won fact is true.

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode -- all pass; `read_console` free of `error CS`
- MCP `quest_report` audit -- no issue on the four quests, Gorm, Cassius, Silas

**Manual checks:**
- Play: sign up and beat Gorm (dev time skip), check the quest, purse and next offer; dev-kill Jean, check the dead line and the Cassius offer; save, load, and check that the next rung is the same.

## Suggested Review Order

**Which fight is next**

- Entry point: the match asks the ladder for won / dead state, then the pure rule picks the rung.
  [`ArenaMatch.cs:249`](../../Assets/_Game/Scripts/World/Arena/ArenaMatch.cs#L249)

- First rung neither won nor its man dead; none left ends the chain.
  [`ArenaRules.cs:28`](../../Assets/_Game/Scripts/World/Arena/ArenaRules.cs#L28)

- Reads every rung's won fact and its fighter's killed fact in one pass.
  [`ArenaLadderSO.cs:44`](../../Assets/_Game/ScriptableObjects/World/ArenaLadderSO.cs#L44)

**Gating Silas's topics**

- "Rung reached" is computed: every earlier rung won or dead, so no OR in memory conditions.
  [`ArenaRules.cs:40`](../../Assets/_Game/Scripts/World/Arena/ArenaRules.cs#L40)

- The computed fact reads its ladder live; pull-only, no change event.
  [`ArenaRungReachedFact.cs:35`](../../Assets/_Game/ScriptableObjects/Facts/ArenaRungReachedFact.cs#L35)

- Dispatched in GetFact and refused by SetFact like the other computed facts.
  [`WorldStateManager.cs:148`](../../Assets/_Game/Scripts/Core/State/WorldStateManager.cs#L148)

**Sign-up, win and release**

- Sets the shared and the per-fight signed-up facts; the per-fight one opens only that man's topics.
  [`ArenaMatch.cs:198`](../../Assets/_Game/Scripts/World/Arena/ArenaMatch.cs#L198)

- A dropped sign-up (not the next rung, or a fight already on) now warns: the fee is kept.
  [`ArenaMatch.cs:179`](../../Assets/_Game/Scripts/World/Arena/ArenaMatch.cs#L179)

- A win sets the any-win fact Jean's teaching reads.
  [`ArenaMatch.cs:160`](../../Assets/_Game/Scripts/World/Arena/ArenaMatch.cs#L160)

- Old saves get the any-win fact once, after the load finishes (review fix: no stale quest banners).
  [`ArenaMatch.cs:75`](../../Assets/_Game/Scripts/World/Arena/ArenaMatch.cs#L75)

- Release clears both signed-up facts.
  [`ArenaMatch.cs:228`](../../Assets/_Game/Scripts/World/Arena/ArenaMatch.cs#L228)

- Ladder validation, including rungs that share a man, signal or fact (review fix).
  [`ArenaLadderSO.cs:22`](../../Assets/_Game/ScriptableObjects/World/ArenaLadderSO.cs#L22)

**Quest Explorer**

- Fight assets are listed as setters of their won and signed-up facts.
  [`QuestIndexCollector.cs:132`](../../Assets/_Game/Editor/QuestExplorer/QuestIndexCollector.cs#L132)

- The scene match is the setter of the any-win fact (review fix).
  [`QuestIndexCollector.cs:72`](../../Assets/_Game/Editor/QuestExplorer/QuestIndexCollector.cs#L72)

- V27 flags the reached fact in quest parts.
  [`QuestValidator.cs:247`](../../Assets/_Game/Editor/QuestExplorer/QuestValidator.cs#L247)

**Tests**

- Every rung's fee, purse, gates, dead line and quest, read from the shipped assets.
  [`ArenaLadderDataTests.cs:128`](../../Assets/Tests/EditMode/ArenaLadderDataTests.cs#L128)

- Dead skip, chain end and rung reached.
  [`ArenaRulesTests.cs:25`](../../Assets/Tests/EditMode/ArenaRulesTests.cs#L25)
