---
title: "The player's block covers a front arc only"
type: 'feature'
created: '2026-12-27'
status: 'done'
baseline_commit: '1f2fa274c83201a9e6da8420ff69b1ec3e05d84a'
context:
  - '{project-root}/_bmad-output/project-context.md'
  - '{project-root}/.claude/rules/attack-pipeline.md'
  - '{project-root}/Assets/_Game/Scripts/Combat/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A raised block stops every hit, wherever it comes from. The player can stand surrounded, hold right click and block a
sword or an arrow in the back, and even parry it. NPC guards already block only what is in front of them.

**Approach:** The player's block and perfect block work only against an attacker inside a front arc, arrows included. A hit from
outside it lands as if the player were not blocking. The arc is a value in `CombatConfig`.

## Boundaries & Constraints

**Always:**
- The arc is measured from the body's facing (`transform.forward`), flat (height ignored), toward the **attacker's position**; for an arrow, the shooter's.
- Half-angle **75°** (150° in all), in `CombatConfigSO`. Guards have 60°. The player's is wider because without lock-on nothing turns him to his attacker.
- The same arc for fists, one-hander, two-hander and shield.
- A hit from outside the arc takes nothing from the block: it stays up, no stamina is spent, an open perfect-block window stays open.
- Dodge keeps its priority: a dodged hit is dodged from any side.

**Ask First:** turning the player to the camera or to the attacker while blocking; an arc per shield.

**Never:** changes to NPC guards, stamina costs, perfect-block windows, clips or UI. No new parameter on `IDamageable.TryReceiveHit`.

## I/O & Edge-Case Matrix

Player blocking, half-angle 75°.

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Front | attacker at 0° | `Blocked`, or `PerfectBlock` in the window | N/A |
| Edge | 74° / 76°, either side | blocked / `NotBlocked` | N/A |
| Behind | 180°, melee | `NotBlocked`: full damage and stance; block up, stamina unchanged | N/A |
| Arrow behind | shooter behind, any distance | `NotBlocked` | N/A |
| Arrow in front | shooter in front, any distance | `Blocked` / `PerfectBlock` as today | N/A |
| Perfect window, hit behind | window open | `NotBlocked`; a frontal hit in the same window is still perfect | N/A |
| Same spot | attacker on the player's position, or straight above | counts as in front | N/A |
| Unknown attacker | `attacker` null | `NotBlocked`, like NPC guards | no exception |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/Combat/PlayerCombat.cs` -- `TryReceiveHit(GameObject attacker)` (~1616): dodge → not blocking → source changed → perfect window → stamina. The arc check goes after `BlockSourceChanged()`, before the window.
- `Assets/_Game/Scripts/AI/CombatBlockRules.cs` -- `IsInFrontArc(forward, toAttacker, halfAngle)`, pure, with the same-spot rule. `Game.Combat` doesn't use `Game.AI`, so it must move.
- `Assets/_Game/Scripts/AI/EntityGuard.cs` -- its one runtime caller (`InReachAndArc`).
- `Assets/_Game/ScriptableObjects/Config/CombatConfigSO.cs`, `Assets/_Game/Data/Config/CombatConfig.asset` -- block values.
- `Assets/_Game/Scripts/AI/EntityMeleeAttacker.cs`, `EntityArcher.cs` -- callers: both pass their own GameObject and apply damage and stance on `NotBlocked`. No change.
- `Assets/Tests/EditMode/CombatBlockRulesTests.cs`, `PerfectBlockTests.cs` -- arc tests to move; the formula copy to extend.

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Scripts/Combat/BlockArc.cs` -- new pure static class in `Game.Combat` holding `IsInFrontArc`, moved as it is -- one rule for the player and the guards
- [x] `Assets/_Game/Scripts/AI/CombatBlockRules.cs`, `EntityGuard.cs` -- remove the old method, call `BlockArc` -- no NPC behaviour change
- [x] `CombatConfigSO.cs`, `CombatConfig.asset` -- header *Block*, `[Range(0f, 180f)] playerBlockArcHalfAngle = 75f` with a tooltip -- tunable
- [x] `PlayerCombat.cs` -- arc check in `TryReceiveHit`, `NotBlocked` + `GameLog.Info`, and the method's summary -- the feature
- [x] `Assets/Tests/EditMode/BlockArcTests.cs` -- the moved tests plus the matrix's edges at 75°, both sides, behind, same spot, height ignored -- pure rules only
- [x] `Assets/Tests/EditMode/PerfectBlockTests.cs` -- add the arc to `SimulateHit`: outside it nothing blocks, window open or not
- [x] `Scripts/Combat/CLAUDE.md` → Blocking; `_bmad-output/gdd.md` → Manual Blocking (one line); `deferred-work.md`: strike *Player block vs arrows* -- docs

**Acceptance Criteria:**
- Given two enemies, one in front and one behind, when both strike a blocking player, then the front blow is blocked and the one behind hurts him.
- Given a player locked on an enemy, when that enemy strikes, then blocking works as before.
- Given a player blocking with his back to an archer, when the arrow lands, then he takes its damage.

## Spec Change Log

## Design Notes

An arrow is judged by where its shooter stands, not by its flight direction: that needs no change to the interface, and the two
differ only when someone moves a lot during the flight (well under a second).

## Verification

**Commands:**
- Unity `run_tests` EditMode: `BlockArcTests`, `CombatBlockRulesTests`, `PerfectBlockTests`, then the full suite -- expected: green, no `error CS` in the console

**Manual checks (if no CLI):**
- Play, `Sandbox`: call the player's `TryReceiveHit` with a real NPC placed in front, at 76° and behind; read result, stamina and block state.

**Results (2026-12-27):**
- EditMode: full suite, 4933 of 4933 passed. After it, only comments and docs changed.
- Play, in StartingTown instead of Sandbox, calling the player's `TryReceiveHit` with a real guard placed around him: every matrix row as written.
  The shooter rows used a guard 20 m away, not a flying arrow.
- Review: three passes, no wrong result. Patched: two comments and the wording on kicks. Deferred: an NPC may kick a guard it stands behind.

## Suggested Review Order

**The rule**

- Entry point: outside the arc the hit lands and the block loses nothing.
  [`PlayerCombat.cs:1640`](../../Assets/_Game/Scripts/Combat/PlayerCombat.cs#L1640)

- The shared arc test, moved as it was from the NPC rules.
  [`BlockArc.cs:14`](../../Assets/_Game/Scripts/Combat/BlockArc.cs#L14)

- Guards call the shared rule; same behaviour as before.
  [`EntityGuard.cs:118`](../../Assets/_Game/Scripts/AI/EntityGuard.cs#L118)

**Tuning**

- The half-angle, 75° by default.
  [`CombatConfigSO.cs:26`](../../Assets/_Game/ScriptableObjects/Config/CombatConfigSO.cs#L26)

**Tests**

- Both edges, behind, near and far.
  [`BlockArcTests.cs:21`](../../Assets/Tests/EditMode/BlockArcTests.cs#L21)

- Outside the arc, no perfect block either.
  [`PerfectBlockTests.cs:51`](../../Assets/Tests/EditMode/PerfectBlockTests.cs#L51)
