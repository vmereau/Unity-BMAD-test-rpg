---
title: 'Tithe barn: a hoist outside and one inside, and a loading door to the loft'
type: 'feature'
created: '2026-12-31'
status: 'done'
baseline_commit: '5ca1ace8 + uncommitted work of spec-area-1-pass-night-camp (snapshot 2ae72bfc)'
context:
  - '{project-root}/docs/Playtest/2026-12-27/020-barn-hoist-for-hay-bales.md'
  - '{project-root}/Assets/_Game/Prefabs/World/Farm/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Nothing shows how the straw gets up to the tithe barn's loft (playtest 2026-12-27, note 20): the east gable is closed but for an owl hole.

**Approach:** A pulley on a beam over a new loading door in the east gable, and a second one inside over the loft's edge, each with a load on its rope.

## Boundaries & Constraints

**Always:** built by the barn's script, never by hand on the prefab; sheaves in a rope sling (the brief has no pressed bales); the ridge stays under y 9; the loft
stays walkable; the loading door keeps the barn's hours (06:00 to 20:00), so at night the hatch stays the way out; nobody can climb in by it from the ground.

**Ask First:** a hoist that works (moving rope and load).

**Never:** a generated or bought model.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| By day | the player walks out of the loading door | He drops 2.7 m, unhurt | N/A |
| At night | the player is on the loft | Both leaves are shut | They wait while he stands in the doorway |
| From the yard | the player jumps from the straw under the hoist | He can't reach the sill | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Art/Environment/Camp/models/farm/Source~/build_tithe_barn.py`, `farm_lib.py` -- the model and its parts file
- `Assets/_Game/Editor/World/FarmBuilder.cs` -- `BuildDoors`: any number of clock doors per piece
- `Assets/Tests/EditMode/FarmPrefabTests.cs` -- one clock door expected today

## Tasks & Acceptance

**Execution:**
- [x] `build_tithe_barn.py`, `farm_lib.py` -- opening, leaves, two arms with pulley, rope and load, a gap in the loft's rail, straw on the ground
- [x] Blender, `Build Farm Prefabs`, the scene saved
- [x] `FarmPrefabTests.cs` -- the second pair of leaves; the loading door is clear, over the loft's deck and out of reach
- [x] `FARM_CONCEPTS.md`, `Prefabs/World/Farm/CLAUDE.md`, the note

**Acceptance Criteria:**
- Given the yard by day, when the player looks at the east gable, then he sees the beam, the pulley, the rope, the load and the open door.
- Given the barn's floor, when he looks at the loft, then a second pulley hangs over its edge.

## Spec Change Log

- 2026-12-31: a NavMesh bake was first ruled out ("nothing walked on changes"). Wrong: the straw under the hoist is solid, so the terrain's surface was baked again.

## Verification

**Commands:**
- EditMode tests `FarmPrefabTests`, `ClockDoorsTests` -- expected: all pass

**Manual checks:**
- Captures of the gable by day and by night, and of the loft from the floor
