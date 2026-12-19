---
title: 'Murder fight: pending murder, witnesses fight or flee, NPC execute of the player'
type: 'feature'
created: '2026-12-19'
status: 'done'
baseline_commit: '621b5757'
context:
  - '{project-root}/_bmad-output/forge/witnessed-murder-fight/forged-idea.md'
  - '{project-root}/Assets/_Game/Scripts/AI/KNOCKOUT.md'
  - '{project-root}/Assets/_Game/Scripts/AI/PERCEPTION.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Today the player's execute of an unconscious NPC is settled on the spot (Shunned + fine if a witness of the victim's faction saw it) and nobody reacts. Story 3 of the witnessed-murder forge: a murder seen by anyone starts a fight to the death, and only decides the crime when that fight ends.

**Approach:** A scene component `MurderFight` (StartingTown `AreaRules`) holds the **pending murder**: victims and witnesses. Witnesses fight lethally (Trained / Expert) or flee (Untrained); the player losing is knocked down and executed by a witness; the murder is final when every witness has lost the player and one non-friend witness lives. The pending murder is saved through the fight record.

## Boundaries & Constraints

**Always:**
- Witness = a brain that `WouldWitnessMurder` at the execute, or a crowd spectator (`IsSpectating`) alive, conscious, awake. Roles (pure `MurderFightRules`): personal friend (`IsFriendlyByOverride`) → **out** (silent, may assist as today); already hostile to the player, or its faction hostile to the victim's (combat lists or catalog `AreHostile`) → **out**; can't fight (passive / no attacker) or style `fleesLethalFight` (new `CombatStyleSO` flag, on `CombatStyle_Untrained`) → **flee**; else **fight**. Only fight / flee witnesses ("reporting") count anywhere below.
- While pending, a reporting witness and the player are a **lethal pair**: `FactionMember.IsKnockoutPair` is false for them both ways (their 0-HP blows kill). Its perception sees the player in hostile mode (walking, hearing); a re-detection re-engages (fighter) or re-flees (fleer), never a Warning.
- Fighter = `StartBrawl(player)` armed, `Barks_Murder_Alert`. Fleer = new **Fleeing** state (non-combat, `EngageSpeed`, legs of `murderFleeDistance` away from the player, NavMesh-sampled), `Barks_Murder_Flee` once; it has lost the player at `DisengageRange` or `LoseSightTime` unseen → routine. A fleer hit by the player becomes a fighter (a passive one keeps fleeing). No friendly grace for a witness.
- **Joins the murder:** each later execute (its own witnesses added) and every NPC the player kills while pending (killer = player, not hostile to him).
- **Losing:** the 0-HP blow of a reporting witness downs the player for execution (unconscious, no recovery). The nearest free fighter walks up (new **ExecutingPlayer** state), aligns like the player's stomp, plays the shared `Execute` state, says `Barks_Murder_Execute` ("Die, you scum." and variants); its `ExecuteImpact` (watchdog: clip length) kills the player (`PlayerHealth` becomes `IExecutable`). Other fighters stand down.
- **Settling:** checked each frame, never while the player awaits execution. No reporting witness engaging / attacking / searching / fleeing / executing → **final** if one is alive (unconscious counts), else **no crime**. Then the pending murder clears (no attack on sight).
- **Interim consequence** (until story 4): at final, `RecordWitnessedMurder(victim's catalog factions)` **once per death**, no witness-faction filter (the victim's factions own the crime, as the forge decided; law is story 4).
- Saved as `FightSaveData.murder`: victims (key + catalog `factionId`s), witnesses (key, role, fleeing spot / rotation / health). Restored on load; an empty record clears it. Fighters re-engage through their own fighter entries.
- A region without `MurderFight`: today's immediate rule, unchanged.

**Ask First:** voicing the new lines; changing NPC tiers or the style flag on other assets; non-witnesses joining the fight.

**Never:** story 4 (fine records, owners, area law as owner, per-owner payment); a report-to-authority step; shun from witnesses' factions; a brain snapshot.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Seen by guard + worker + Tam | Player stomps a knocked-out worker | Guard fights to the death, worker flees, Tam silent | — |
| Escape | Every witness lost the player, guard alive | Final: victim's catalog factions shun + fine once per death; routines | — |
| Kill all | Player kills the guard, fleer escapes far | Final (fleer alive): 2 deaths recorded | — |
| No crime | Only witness killed | Nothing recorded | — |
| Player loses | Guard's blow at 0 HP | Player down; nearest fighter walks up, line, stomp → death screen | — |
| Executioner stopped | Killed / knocked out / hit on the way, or unreachable | Next nearest fighter; none able → the knockout becomes a normal one (gets up) | none reaches in `murderExecutionTimeout` → death |
| Water | Downed while swimming | Plain death | — |
| Save / load | F5 mid-fight (not while down) | Fighters re-engage, fleers flee from their spots, victims kept | missing witness skipped; none left → settles |
| Region left | Unload while pending, not loading | Settles at once | — |

</frozen-after-approval>

## Code Map

- `Scripts/AI/EntityHealth.cs` -- `Execute` / `CollectWitnessedMurder` / `RecordMurder` / `Die`: hand off to `MurderFight`
- `Scripts/AI/EntityBrain.cs` -- `RespondToDetectedTarget`, `HandleSearching`, `HandleHealthChanged`, `HasValidTarget`, `TryJoinNearbyFight`, state enum, `IsAlertedOnStealthTarget`
- `Scripts/AI/EntityBrain.FightRecord.cs` -- `PlaceForFightRestore`, key (reuse for fleers)
- `Scripts/AI/EntityPerception.cs` -- `ScanForTarget` modes
- `Scripts/AI/FactionMember.cs` -- `IsKnockoutPair`
- `Scripts/Player/PlayerHealth.cs` -- knockout / death; becomes `IExecutable`
- `Scripts/Combat/ExecuteMath.cs` -- `AlignStance` (reused)
- `Scripts/Core/Animations/AIAnimationDriver.cs`, `HumanoidAIAnimationDriver.cs`, `HumanoidAnimationBridge.cs` -- `SetExecuting`
- `Scripts/AI/EntityAnimationEventReceiver.cs` -- clip events by name
- `Scripts/World/Crowd/CrowdGathering.cs` -- lets a witness go
- `Scripts/Core/Save/SaveData.cs` -- `FightSaveData` extension point

## Tasks & Acceptance

**Execution:**
- [x] `Scripts/AI/MurderFightRules.cs` -- pure: `Classify`, `OnHitByPlayer`, `Settle`, `ShouldDownForExecution` -- testable rules
- [x] `Scripts/AI/MurderFight.cs` -- scene component: `Current`, begin / join / add victim, witness roles, `IsLethalPair` / `IsHunting`, executioner pick + timeout, settle + interim record, fight-record participant, unload rule
- [x] `Scripts/AI/EntityBrain.MurderFight.cs` (partial) + `EntityBrain.cs` -- join as fighter / fleer, **Fleeing** and **ExecutingPlayer** states, re-detect, hit promotion, `IsMurderWitness`, no assist while a witness, stand down when the player awaits execution, flee restore
- [x] `Scripts/AI/EntityHealth.cs` -- execute and player kills go to `MurderFight` when present; fallback keeps today's rule
- [x] `Scripts/AI/FactionMember.cs`, `EntityPerception.cs` -- lethal pair; hostile-mode perception of the player for hunters
- [x] `Scripts/Player/PlayerHealth.cs` -- down for execution (no recovery; swimming → death), `IExecutable`, `RecoverFromExecution`
- [x] Animation: `AIAnimationDriver.SetExecuting` (humanoid → bridge), `EntityAnimationEventReceiver.ExecuteImpact` / `ExecuteEnd`
- [x] `CombatConfigSO` "Murder fight" (`murderFleeDistance`, `murderExecutionTimeout`, three bark sets); `CombatStyleSO.fleesLethalFight`; `BarkKind` append `MurderAlert`, `MurderFlee`, `MurderExecute`
- [x] `CrowdGathering` -- release a man who becomes a witness, never take one
- [x] `SaveData.cs` -- `MurderSaveData`, `MurderVictimSaveData`, `MurderWitnessSaveData`; `FightSaveData.murder`
- [x] Data: `Barks_Murder_Alert / _Flee / _Execute`, `CombatConfig` wiring, `CombatStyle_Untrained.fleesLethalFight`, `MurderFight` on StartingTown `AreaRules`
- [x] Tests: `MurderFightRulesTests`, `SaveDataSerializationTests` (murder round trip), `KnockoutRulesTests` / data test for the StartingTown wiring
- [x] Docs: `KNOCKOUT.md`, `PERCEPTION.md`, `RELATIONS.md`, `AI/CLAUDE.md` states, `Factions/CLAUDE.md` murder, `Combat/EXECUTE.md`, `PLAYER_STATES.md`, `Crowd/CLAUDE.md`, `Core/Save/CLAUDE.md`, `fight-rules.md` → Killing and death

**Acceptance Criteria:**
- Given the EditMode suite, when run, then all pass and the console has no `error CS`.
- Given StartingTown in play, when the player executes a knocked-out worker in front of a guard and a worker, then the guard fights lethally, the worker flees, and escaping settles the murder with the victim's factions shunning.
- Given the same fight, when the guard brings the player to 0 HP, then the guard walks up, says its line, stomps, and the death screen shows.

## Design Notes

Why a scene component: it needs `Update` (settle, executioner), is a fight-record participant and belongs to a region like `AreaLaw`; brains, health and perception read it through static `MurderFight.IsLethalPair / IsHunting / IsWitness`.

"Lost the player" is not latched: a witness back on its routine may re-detect him while others still hunt; the murder settles the first frame none is hunting. Other fighters stand down when the player is downed (their target is invalid); a failed executioner hands over to the next nearest fighter, wherever it stands.

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode -- expected: all pass, then `read_console` for `error CS`

**Manual checks (if no CLI):**
- Play StartingTown via MCP: knock out a worker, execute it near a guard (dev tools / `execute_code`), check roles, flee, settle and the faction state; drop the player's health near a fighter and watch the NPC stomp; save mid-fight and load.

## Review Notes (2026-12-19)

Three reviewers (blind, edge case, acceptance). No intent gap or spec defect; patched in the diff:
- a crowd spectator witnesses only within its own sight range (max DetectionRange / DisengageRange) of the body;
- a witness's blow never finishes an unconscious player (downed or knocked out by anyone); nothing settles while he lies;
- a failed executioner no longer counts as able (the knockout turns normal), disabled brains neither hunt nor count;
  `SetDestination` refused → can't reach; the stomp needs `executeRange` in height too;
- a region unload releases a downed player; leaving play / quitting records nothing; no `CombatConfigSO` → no downing;
- the save keeps `hunting` per witness: a searching fighter brawls again on load (the murder no longer settles at once);
- hunting = searching with the player as aggro target (not any search); a refused `StartBrawl` falls back to the
  ordinary response; a known witness back on its routine reacts to a second execute;
- only fighters get the hostile-mode scan (no flee / re-detect bounce at the edge); a cornered fleer waits
  `LoseSightTime` instead of re-planning every frame;
- `RoleName(Out)` saves "Out"; `?.` on the animation driver removed; dead `InitForTest` removed.
Rejected: killing a fighting witness is a murder (forge decision "every NPC the player kills during the fight");
repeated alert bark on re-detection; the flee sample radius / angle table as config.
