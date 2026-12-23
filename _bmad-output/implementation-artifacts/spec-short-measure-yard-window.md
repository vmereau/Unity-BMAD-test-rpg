---
title: 'The Short Measure: a real window on the yard'
type: 'feature'
created: '2026-12-23'
status: 'done'
baseline_commit: 'a3893fef'
context:
  - '{project-root}/Assets/_Game/Prefabs/World/ShortMeasure/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Guest room 2's opening on the yard goes down to the floor with a door-sized shutter: it looks like a door onto the lean-to's roof (playtest 2026-12-23, note 2).

**Approach:** Make it a window like the inn's others: a sill at chest height, a frame, two shutters. The way out onto the lean-to closes with it (the user's choice: "Window, close route").

## Boundaries & Constraints

**Always:** Nobody gets through the opening, standing, crouched or jumping, from either side: the wall under it and its size do that, visible. The rest of the tavern keeps its exact shapes and places. The lean-to stays.

**Ask First:** Closing or changing any other opening, or the lean-to.

**Never:** An invisible collider. Hand edits of the generated prefab. Reseating other pieces.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Seen from the yard | Day | A shuttered window over the lean-to | N/A |
| From room 2 | Walk, crouch or jump into it | Stays in the room | N/A |
| From the lean-to's roof | Same | Stays out | N/A |
| NPC paths | NavMesh | No path through it, room 2 still reached by its door | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Art/Environment/Camp/models/short measure/Source~/build_short_measure.py` -- `YARD_WINDOW`, the `trim` list, `Leaf_YardWindow`, `self.window(...)`
- `Assets/_Game/Editor/World/ShortMeasureBuilder.cs` -- builds the prefab from the parts file, anchor `yardWindow`
- `Assets/Tests/EditMode/ShortMeasurePrefabTests.cs` -- layout tests
- `Assets/_Game/Art/Environment/Camp/SHORT_MEASURE_CONCEPTS.md` -- lines on the yard window

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Art/Environment/Camp/models/short measure/Source~/build_short_measure.py` -- the opening becomes a window with a sill and shutters -- the only source of the shape
- [x] `Assets/_Game/Art/Environment/Camp/models/short measure/ShortMeasure.fbx`, `ShortMeasure.json`, `Assets/_Game/Prefabs/World/ShortMeasure/ShortMeasure.prefab` -- rebuilt -- the generated result
- [x] `Assets/Tests/EditMode/ShortMeasurePrefabTests.cs` -- a body fits neither standing, crouched nor jumping in the opening -- the closed route
- [x] `Assets/_Game/Scenes/StartingTown/` NavMesh -- rebake -- the floor strip at the old opening changed
- [x] `Assets/_Game/Art/Environment/Camp/SHORT_MEASURE_CONCEPTS.md`, `Assets/_Game/Prefabs/World/ShortMeasure/CLAUDE.md` -- describe it -- next agents
- [x] `docs/Playtest/2026-12-23/002-inn-room-opening-should-be-window.md` + its README -- `done`, `spec:` -- note lifecycle

**Acceptance Criteria:**
- Given the yard side of the inn, when seen from the garrison's yard, then the upper floor shows windows only.

## Spec Change Log

- 2026-12-23, review: the first rebuild re-rolled unrelated stones and boards (shared random sequence). The wall, the frame and
  the removed shutter now use up as many draws as before: only the south wall, the props and the iron differ.
- 2026-12-23, Play: 672 pushes at the window (both sides, standing / crouched, walking / running, with and without jumps), none through.

## Verification

**Commands:**
- Unity EditMode tests `Tests.EditMode.ShortMeasurePrefabTests` and the full EditMode assembly -- expected: all pass, no `error CS`
- Compare the parts file before and after -- expected: only the `House` piece and the `yardWindow` anchor change

**Manual checks (if no CLI):**
- Play: push and jump the player at the window from room 2 and from the lean-to's roof; a capture from the yard

## Suggested Review Order

**The window**

- Entry point: the opening, chest-high and lower than a crouched player
  [`build_short_measure.py:89`](../../Assets/_Game/Art/Environment/Camp/models/short%20measure/Source~/build_short_measure.py#L89)

- Framed and shuttered like the others
  [`build_short_measure.py:435`](../../Assets/_Game/Art/Environment/Camp/models/short%20measure/Source~/build_short_measure.py#L435)

- Keeps every other board and stone as it was
  [`build_short_measure.py:333`](../../Assets/_Game/Art/Environment/Camp/models/short%20measure/Source~/build_short_measure.py#L333)

**Checks and docs**

- Sill, size, solid wall, open window
  [`ShortMeasurePrefabTests.cs:231`](../../Assets/Tests/EditMode/ShortMeasurePrefabTests.cs#L231)

- The rule for the next builder
  [`CLAUDE.md:46`](../../Assets/_Game/Prefabs/World/ShortMeasure/CLAUDE.md#L46)
