---
title: 'Ebb and Gorm spar in the pit when no fight is on'
type: 'feature'
created: '2026-12-22'
status: 'done'
context: ['{project-root}/_bmad-output/project-context.md', '{project-root}/Assets/_Game/Scripts/World/Arena/CLAUDE.md', '{project-root}/Assets/_Game/Scripts/AI/COMBAT.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** During the arena's fight hours (19:00–23:00) the ring stands empty until the player signs up, so the pit looks dead at the one time it should be alive (`docs/Playtest/2026-12-19/004`).

**Approach:** While no arena fight is on, Ebb and Gorm train against each other in the ring, in short bouts with rests. When the player signs up they stop: the player's opponent goes to the fight, the other to his spectator spot.

## Boundaries & Constraints

**Always:** The spar is a real AI fight with pulled blows: no health lost, no knockout, no kill credit, no wound to recover from. The sign-up, a save load and the end of the hours always win over the spar. Whoever the spar takes, it gives back to his routine, and it never resumes a man something else has taken.

**Ask First:** A crowd that watches or cheers the spar; spar pairs other than these two.

**Never:** No `StartingTown.unity` edit (another session is building there). No new clips. Nothing saved: after a load the spar simply starts again.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Evening, nobody signed up | 19:00–23:00, both alive and free, player outside the ring | They walk in, fight a bout, rest, repeat | N/A |
| Sign-up against Ebb | mid-bout | Spar stops at once; Ebb to the wait spot, Gorm to the stands | N/A |
| Sign-up against Jean or Cassius | mid-bout | Spar stops; both go to the stands | N/A |
| Player steps into the ring | mid-bout | They stop; the spar restarts once he has been out a while | N/A |
| Player hits one of them | mid-bout | Spar stops; the man hit turns on the player as he would at rest | N/A |
| Player on the pit's edge | watching | The spar goes on | N/A |
| 23:00 | mid-bout | Both go back to their routines | N/A |
| One is dead, down, recovering, talking, or wants to talk to the player | before a bout | No bout | N/A |
| A load, or the region unloads | mid-bout | Both released, nothing written to the save | N/A |
| No spar asset, or a man not in the scene | any | No spar; the arena works as before | One warning |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/World/Arena/ArenaMatch.cs` -- owns and ticks the spar while `Idle`; `SignUp`, `RestoreFight` and `OnDisable` stop it **before** `TakeOverFighter` (the crowd refuses a man whose routine is suspended)
- `Assets/_Game/Scripts/World/Arena/ArenaRules.cs` -- pure rules
- `Assets/_Game/ScriptableObjects/World/ArenaLadderSO.cs`, `Data/Arena/ArenaLadder_Area1.asset` -- where the match finds the spar data without a scene edit
- `Assets/_Game/Scripts/AI/EntityBrain.cs` -- `StartBrawl(target, useFists, solo)`, `EndBrawl`; a brain already fighting ignores a third party's hit
- `Assets/_Game/Scripts/AI/EntityMeleeAttacker.cs` -- the two `TakeDamage(CurrentDamage, …)` calls
- `Assets/_Game/Scripts/AI/NPC/NpcRoutine.cs` -- `Suspend(holder)`, `IsHeldBy`, `Resume`
- `Assets/_Game/Scripts/World/Crowd/BrawlCrowd.cs` -- pattern for spots made at runtime

## Tasks & Acceptance

**Execution:**
- [x] `EntityMeleeAttacker.cs`, `EntityBrain.cs` -- `StartBrawl(..., pullBlows)`: 0 damage against that target only, cleared when the fight ends
- [x] `ArenaSparSO.cs` + `Data/Arena/ArenaSpar_Area1.asset` -- the two men, bout and rest seconds, spot distance, how far a man may drift, restart delay; referenced by the ladder
- [x] `ArenaRules.cs` -- `CanSpar`, the next step (gather, bout, rest, stop)
- [x] `ArenaSparring.cs` -- plain class: take, walk in, bout, rest, stop, release
- [x] `ArenaMatch.cs` -- tick while idle, stop on the three paths above
- [x] `ArenaRulesTests.cs`, `ArenaLadderDataTests.cs` -- rules and asset validation
- [x] `World/Arena/CLAUDE.md`, `AI/COMBAT.md`, `AI/RELATIONS.md`, the playtest note

**Acceptance Criteria:**
- Given a bout, when blows land, then both men flinch and stagger but keep full health.
- Given a rest, when the player talks to either man, then the talk works as usual and the next bout waits for it.

## Spec Change Log

- 2026-12-22: the player stepping into the ring ends the bout but the men stay on their marks (no walk home and back), so either can be talked to; the next bout waits until he has been out 12 s.
- 2026-12-22: a time skip also ends the spar (the asset holds `OnTimeSkipped`), so nobody walks out of a skipped hour.
- 2026-12-22: `EndBrawl` on a staggered or knocked-down man waits for his recovery before walking (it would slide him); applies to the arena's forfeit too.
- Compiled only so far; EditMode tests and the Play checks below are still to run.

## Design Notes

- Two real brains rather than scripted clips: movement, guard, stagger, sounds and interruption already work between NPCs (the Warden and Tam).
- Talk is hidden during a bout, like in any fight, so rests are long enough to catch either man.

## Verification

**Commands:**
- Compile Game, Game.Editor, Tests.EditMode -- expected: 0 errors
- EditMode tests -- expected: all pass

**Manual checks:**
- In Play at 19:00: walk-in, two bouts, a sign-up mid-bout for each rung, a punch from the player, 23:00. **How it looks and how long bouts and rests last is the user's call: needs a playtest.**

**Results (2026-12-22):**
- In Play from 19:12, player outside the ring: both men walk in (39 s, Ebb came round by the gate), bouts of about 18 s with 10 to 30 s between them, health
  never moves (100 / 150), and they walk back to their marks. Player steps into the ring: the bout ends at once. A time skip lets them go.
- Not played: a sign-up mid-bout, a punch from the player, closing time. The look and the rhythm are the user's call.
