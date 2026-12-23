---
title: 'Garrison gate tower: 1.2 m taller'
type: 'feature'
created: '2026-12-23'
status: 'done'
baseline_commit: 'a3893fef'
context:
  - '{project-root}/Assets/_Game/Prefabs/World/Garrison/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** From the garrison tower's deck the inn's roof hides the fort road: the watchtower should rise a little more (playtest 2026-12-23, note 3).

**Approach:** Raise the deck, its ladder and its roof by about 1.2 m (the user's choice), five ladder rungs of 0.245 m = 1.225 m.

## Boundaries & Constraints

**Always:** The ladder keeps its rung spacing and still ends on the deck, for the player and NPCs. Spots and restricted area follow the deck. The tower's place, footprint, room and door stay. The other pieces keep their exact shapes and any hand-moved place. The roof stays under the inn's north ridge (world y 9.4) and the area's landmark limit (9.5).

**Ask First:** Any height other than this, or a change of the tower's look.

**Never:** Hand edits of the generated prefab. New NPC routines (nobody uses the deck yet).

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Climb | E at the foot | Up to the new deck, stands there | N/A |
| Trespass | Not a member, on the deck or the ladder | Restricted, all the way up | N/A |
| Down | E on the deck | Walks to the ladder, climbs down | N/A |
| Fall | Off the deck | No damage (5.4 m, safe height 11 m) | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Art/Environment/Camp/models/garrison/Source~/build_garrison.py` -- `TOWER_RUNGS`, the three tower boxes of the restricted yard, `tower()`; also the library `build_short_measure.py` imports
- `Assets/_Game/Editor/World/GarrisonBuilder.cs` -- prefab, place command (spots), restricted area reset
- `Assets/Tests/EditMode/GarrisonPrefabTests.cs` -- ladder and restricted ground tests
- `Assets/_Game/Art/Environment/Camp/GARRISON_CONCEPTS.md`, `docs/World/Areas/area-001/spatial-design.md` -- the deck's height

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Art/Environment/Camp/models/garrison/Source~/build_garrison.py` -- 21 rungs, taller restricted boxes, a fixed share of random draws for the tower so later pieces keep their look -- the only source of the shape
- [x] `Assets/_Game/Art/Environment/Camp/models/garrison/Garrison.fbx`, `Garrison.json`, `Assets/_Game/Prefabs/World/Garrison/Garrison.prefab` -- rebuilt -- the generated result
- [x] `Assets/_Game/Scenes/StartingTown.unity` + its NavMesh -- watchman spot, restricted area, bake -- they don't follow by themselves
- [x] `Assets/Tests/EditMode/GarrisonPrefabTests.cs` -- the ladder is restricted up to the deck, whatever its height; the roof stays under the ridge -- the old loop stopped at 5 m
- [x] `Assets/_Game/Art/Environment/Camp/GARRISON_CONCEPTS.md`, `Assets/_Game/Prefabs/World/Garrison/CLAUDE.md`, `docs/World/Areas/area-001/spatial-design.md` -- new heights -- next agents
- [x] `docs/Playtest/2026-12-23/003-garrison-tower-slightly-taller.md` + its README -- `done`, `spec:` -- note lifecycle

**Acceptance Criteria:**
- Given the player on the deck facing the inn, when compared with the playtest screenshot, then more of the fort road shows over the roof.

## Spec Change Log

- **Review, 2026-12-23: what the note asked.** The Problem above speaks of the fort road hidden by the inn's roof. The spoken note asked for the tower to stand a little above that roof, and 1.2 m was picked for that: the tower's roof top is at y 8.63, over the inn's south ridge (8.5) and under the north one (9.4). The eye on the deck (about 7.2) is still under the south ridge, so the fort road shows past the end of the inn's roof, not over it. A test now holds the roof between the two ridges.
- **Review, 2026-12-23: balcony and deck.** The inn's balcony was documented as close enough to jump. In Play, simulated jumps: 54 from the deck to the balcony and 36 from the balcony's floor to the deck, none lands. Of 18 from the balcony's rail, 3 (its east end, standing) reach the tower's roof in three hops. Left as it is; `STARTING_TOWN.md` corrected.
- **Review, 2026-12-23: leftovers.** The old ladder mesh `Ladder_HutWood_4120` had no user left and is removed.

## Verification

**Commands:**
- Unity EditMode tests `Tests.EditMode.GarrisonPrefabTests` and the full EditMode assembly -- expected: all pass, no `error CS`
- Compare the parts file before and after -- expected: only the `Tower` piece changes

**Manual checks (if no CLI):**
- Play: climb up and down with the player; a capture from the deck towards the inn and one of the tower from the road

## Suggested Review Order

**The height**

- The one number that sets deck, ladder and roof
  [`build_garrison.py:71`](../../Assets/_Game/Art/Environment/Camp/models/garrison/Source~/build_garrison.py#L71)

- Fixed random draws, so the pieces after the tower keep their look
  [`build_garrison.py:1171`](../../Assets/_Game/Art/Environment/Camp/models/garrison/Source~/build_garrison.py#L1171)

**Checks**

- The roof stays between the inn's two ridges
  [`GarrisonPrefabTests.cs:367`](../../Assets/Tests/EditMode/GarrisonPrefabTests.cs#L367)

- The ladder is restricted ground up to the deck
  [`GarrisonPrefabTests.cs:413`](../../Assets/Tests/EditMode/GarrisonPrefabTests.cs#L413)

**Docs**

- Deck and roof heights
  [`GARRISON_CONCEPTS.md:194`](../../Assets/_Game/Art/Environment/Camp/GARRISON_CONCEPTS.md#L194)

- Balcony and deck no longer joined by a jump
  [`STARTING_TOWN.md:345`](../../Assets/_Game/Scenes/STARTING_TOWN.md#L345)
