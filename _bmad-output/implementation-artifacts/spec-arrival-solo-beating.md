---
title: 'Guards stay out of the Warden''s scripted beating of Tam'
type: 'bugfix'
created: '2026-12-14'
status: 'done'
baseline_commit: 'ba198fdffd2976588b355809f9c01193fa45c990'
context: ['{project-root}/Assets/_Game/Scripts/AI/RELATIONS.md', '{project-root}/Assets/_Game/Scripts/World/Story/CLAUDE.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** In the arrival sequence (event-001) the Company guards join Warden Voss's scripted beating of Tam
(playtest `docs/Playtest/2026-12-14/004-guards-join-voss-scripted-attack-on-tam.md`). Mutual defense
(`TryDefendMember`) sees a Company colleague in a fight and joins it, so the scripted beat turns into a group attack.

**Approach:** Let a caller start a **solo** brawl: `EntityBrain.StartBrawl(target, useFists, solo: true)` marks the
fight as closed to defenders. `FindMemberOpponent` skips a brain whose current fight is its solo fight. The arrival
sequence starts the Warden's beating as solo.

## Boundaries & Constraints

**Always:**
- The solo mark is tied to the target: it holds only while the brain's `_currentTarget` is the solo target, and it is
  cleared when the brain disengages or starts another brawl. A Warden who later fights someone else (e.g. the player
  hits him) is defended normally.
- Default `solo: false` everywhere else: toll gate, trespass, theft and the straying-player chaser brawls keep mutual
  defense.
- Runtime only, not saved.

**Ask First:** Making other scripted fights solo.

**Never:** Changing faction flags, `FactionSO.Defends`, or the friendly-assist scan; suspending the guards' brains.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Scripted beating | Warden solo-brawls Tam, guards 5 m away | guards don't join, no defend bark | N/A |
| Ordinary brawl | toll collector brawls player | Company colleagues still defend | N/A |
| Target changes | Warden solo-brawling Tam is hit by the player and retargets | guards defend the Warden against the player | N/A |
| Fight ended | `EndBrawl(Tam)` then a new non-solo brawl | defenders join the new fight | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/AI/EntityBrain.cs` -- `StartBrawl` (~L2436), `EndBrawl`, `TryDefendMember` / `FindMemberOpponent` (~L2253–2330), `DisengageFromCombat` (~L3232)
- `Assets/_Game/Scripts/World/Story/ArrivalSequence.cs` -- `StartBeating` (~L442) calls `_warden.StartBrawl(_victimMember, useFists: true)`
- `Assets/Tests/EditMode/` -- EditMode tests (FactionTests covers `Defends`)

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Scripts/AI/EntityBrain.cs` -- add `bool solo = false` to `StartBrawl`; store a `_soloFightTarget` (target when solo, else null); clear it in `DisengageFromCombat`; add a pure `internal static bool IsSoloFight(object soloTarget, object currentTarget)` (non-null and same reference); in `FindMemberOpponent` skip a brain where `IsSoloFight(brain._soloFightTarget, brain._currentTarget)` -- closes the scripted fight to defenders
- [x] `Assets/_Game/Scripts/World/Story/ArrivalSequence.cs` -- `StartBeating` passes `solo: true` -- the beat is scripted
- [x] `Assets/Tests/EditMode/` -- test `IsSoloFight`: same target → true; different target → false; null solo target → false
- [x] `Assets/_Game/Scripts/AI/RELATIONS.md` + `Scripts/World/Story/CLAUDE.md` -- one line each on solo brawls

**Acceptance Criteria:**
- Given a fresh arrival, when the Warden beats Tam on the stage, then no guard logs "defends Warden…" and only the
  Warden hits Tam.
- Given the project compiles, when EditMode tests run, then the new tests pass and no existing test fails.

## Verification

**Commands:**
- Unity `run_tests` EditMode -- expected: all pass, console free of `error CS`

**Manual checks (if no CLI):**
- Play the arrival (play scenario with the arrival on): guards stand by during the beating.

## Implementation Notes

- The solo mark is cleared in `SetCombatState(false)` (which `DisengageFromCombat` calls), so it also ends on death,
  looting and every other way out of combat, not only a disengage.
- EditMode: 3365 run, 3362 passed; the 3 failures (`GoldLootTests.SuccessfulContainerTake…`, `LakeShoreTests` Inlet /
  Shore) are pre-existing and already in `deferred-work.md`.

## Suggested Review Order

**Closing the fight to defenders**

- Entry point: mutual defense skips a brain whose current fight is its solo fight.
  [`EntityBrain.cs:2308`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L2308)

- Pure rule: solo only while the solo target is still the current target.
  [`EntityBrain.cs:3242`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L3242)

- New optional `solo` flag; default keeps every other brawl open to defenders.
  [`EntityBrain.cs:2441`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L2441)

- Mark set (or cleared) on every brawl start.
  [`EntityBrain.cs:2453`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L2453)

- Mark dropped whenever the brain leaves combat.
  [`EntityBrain.cs:130`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L130)

**Arrival sequence**

- The Warden's beating of Tam is the only solo brawl.
  [`ArrivalSequence.cs:447`](../../Assets/_Game/Scripts/World/Story/ArrivalSequence.cs#L447)

**Peripherals**

- `IsSoloFight` tests: same, different, null and cleared targets.
  [`EntityBrainSoloFightTests.cs:13`](../../Assets/Tests/EditMode/EntityBrainSoloFightTests.cs#L13)

- Docs: mutual-defense skip and the arrival note.
  [`RELATIONS.md:77`](../../Assets/_Game/Scripts/AI/RELATIONS.md#L77)
