---
title: 'Hands and feet land on the rungs when climbing'
type: 'bugfix'
created: '2026-12-22'
status: 'ready-for-dev'
context: ['{project-root}/_bmad-output/project-context.md', '{project-root}/Assets/_Game/Scripts/World/Ladders/CLAUDE.md', '{project-root}/Assets/_Game/Art/Characters/Humanoids/Controllers/CLAUDE.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Climbers miss the rungs. Read from the clips: planted feet sit 5–6 cm under the rung, hands slide 5–7 cm while they should hold, the body jumps a little at every loop, and the step onto the deck starts from a pose the loop never reaches.

**Approach:** Bake the contacts into the two climb clips inside `Build Climb Clips`: each planted hand and foot is pinned to its rung, the moves between rungs are eased, and the step-off starts from the pose the loop ends in. Measure before and after on the player's own rig.

## Boundaries & Constraints

**Always:** One clip set for the player and every NPC (one shared avatar). Going down is the same clip backwards. The result is judged by measured distances and by looking at it, not by numbers alone.

**Ask First:** Replacing the source clips by new ones (Mixamo or paid generation).

**Never:** No runtime IK. No hand-edited values in the ladder config's Clip block. No change to climbing speed.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Foot planted | any phase of its hold | Sole on top of a rung, within 2 cm | N/A |
| Hand holding | any phase of its hold | Palm on a rung, within 2 cm, fingers closed round it | N/A |
| Loop end to start | phase 1 → 0 | No jump over 0.5 cm | N/A |
| Reaching the top | any ladder height | The loop arrives in the pose the step-off starts from | N/A |
| Foot of the ladder | odd remainder of a rung | Hidden by getting on | N/A |
| Hanging still | stopped mid-climb | Hands and feet stay on their rungs, or are mid-move without crossing one | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Editor/Characters/ClimbClipBuilder.cs` -- rewrites only the root today; sets Foot IK off on both states
- `Assets/_Game/Editor/Characters/WeaponSwitchStepBaker.cs` -- pattern: foot goals rebuilt in humanoid space
- `Assets/_Game/Scripts/World/Ladders/LadderRules.cs`, `LadderClimb.cs` -- `LoopPhase` counts from the floor, so each ladder height reaches the top at another phase
- `Assets/_Game/Scripts/**/HandPoseDriver.cs`, `HandPoseBuilder.cs` -- fingers come from the hand layers (a fist while climbing), never from the clip
- `Tools/Blender/mixamo_fit_measure.cs`, `mixamo_feet_measure.cs` -- measuring on `Player.prefab`

## Tasks & Acceptance

**Execution:**
- [ ] `Tools/Blender/climb_contacts_measure.cs` -- palm, sole and rung per phase, for the loop and the step-off
- [ ] `LadderRules.LoopPhase`, `LadderClimb` -- phase counted from the top; tests
- [ ] `ClimbClipBuilder.cs` -- drift removed, loop closed, contacts pinned (two-bone solve, written back as humanoid muscles), step-off started from the loop's top pose
- [ ] Hand pose -- a grip that closes round a 4 cm rung, if the fist does not
- [ ] `LadderClipTests.cs` -- the matrix, sampled on the rig
- [ ] `Scripts/World/Ladders/CLAUDE.md`, `Controllers/CLAUDE.md`

**Acceptance Criteria:**
- Given the player or an NPC on any of the five ladders, when it climbs up, hangs and climbs down, then no hand or foot floats, sinks or slides visibly.
- Given the step onto the deck, when it starts, then hands and feet do not jump.

## Spec Change Log

## Design Notes

- **Baked rather than runtime IK:** one avatar, one rung spacing, and the clip's time already follows the height, so every contact is known in advance.
- **Unity rather than Blender for the bake:** the clips are humanoid. Fixing them in Blender leaves the retarget error, and hands have no counterpart to Foot IK. Blender stays the fallback if the poses need real re-animation.
- Depends on `spec-generic-ladders-skins`: rungs counted down from the deck are what the top phase lines up with.

## Verification

**Commands:**
- EditMode tests -- expected: all pass
- `climb_contacts_measure.cs` -- expected: planted error under 2 cm; before / after table recorded here

**Manual checks:**
- Side and back captures over one loop and the step-off; in Play, the player and an NPC up and down.
