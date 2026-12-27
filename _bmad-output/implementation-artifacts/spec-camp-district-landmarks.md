---
title: 'Camp districts: landmarks, fires and trade signs'
type: 'feature'
created: '2026-12-27'
status: 'done'
baseline_commit: '88744411'
context:
  - '{project-root}/docs/World/Areas/area-001/camp-districts.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/ART_DIRECTION.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** From the lanes the huts are one brown wall: nothing over the roofs says which district lies ahead. Three fires carry a pot (Kettle Yard, East Court, Pitside), so "the kettle" points nowhere. The store, the forge, the tavern and the sick house look alike from the road.

**Approach:** One tall object per district that shows over the roofs, one thing at each fire that no other fire has, and a trade sign on four Company buildings. Looking at a trade sign shows its name, like the marks. Landmarks come before wall colours (the design had them the other way round).

## What was measured (298 open lane points, eye at 2 m, 6 to 45 m away)

| Spot | Seen from all lanes | Seen from the square |
|---|---|---|
| Kettle Yard, washing line at 4 m, north way in | 42 % | 77 % |
| Wretches' Corner, the shelf today | 36 % | 46 % |
| Wretches' Corner, pole of 6 m by the fire | 55 % | 75 % |
| Warren, loft roof today (7 m) | 35 % | 55 % |
| Warren, pole of 6 m at the canteen way in | 45 % | 89 % |
| East Court, gateway pole today (3.3 m) | 33 % | 88 % |
| East Court, the same pole at 5.5 m | 60 % | 92 % |
| Pitside, the boss's roof today (8 to 9 m) | 68 to 71 % | 28 to 42 % |

## What gets built

| District | Over the roofs | At the fire |
|---|---|---|
| **Kettle Yard** | Two washing lines at 4 m with shirts and sackcloth, one over the way in from the square, one by the water corner | Unchanged: the kettle, now the only one in the camp |
| **Wretches' Corner** | A crooked bare pole, 6 m, with strips of pale rag, tied to a hut corner by the fire. The shelf stays the landmark from the arrival lane | A water barrel beside the two logs |
| **The Warren** | An **ox skull** on a 6 m pole, tied to the hut at the canteen way in (the court's fire is seen from nowhere outside) | Unchanged: the straw heap |
| **East Court** | The gateway's lantern pole raised to 5.5 m, a **cartwheel** on top, the lantern left at its height | Tripod and pot go; the woodpile and the chopping block move up to the fire if there is room, else a second stack |
| **Pitside** | Nothing new: the boss's slate roof is enough | The pot goes; a joint of meat on the spit |

| Building | Sign (object, no writing) | Where |
|---|---|---|
| Company store | A pair of scales | Porch gable, facing the fort road |
| Forge | A horseshoe over a hammer | Mouth of the cart passage, facing the wood road |
| The Short Measure | A tin measuring cup | Beside the porch, facing the fort road |
| Sick house | A white cloth | Porch post |

## Boundaries & Constraints

**Always:**
- Poles are tied to walls or posts that already block the way: no walkable ground is lost, no NavMesh rebake.
- Nothing hangs lower than 2.6 m over a path. New poles are solid, with a visible shape.
- Signs about 0.8 m wide, dark iron or pale tin, readable in greyscale at 15 m.
- New shapes (ox skull, scales, horseshoe and hammer, cup, joint of meat) are built by a Blender script: no AI generation, no credits.
- Existing materials only. No Company red, no writing, no glow.
- New objects come from `camp-marks.json` and the marks tool, under the root `CampMarks`. The three fire and pole changes go through the East Court and gang corner scripts.

**Ask First:** a NavMesh rebake; moving an NPC's seat or spot; any player text.

**Never:** wall colours, bark, moss or tar (next step); the camp map; quest texts; moving a hut; AI image or model generation.

</frozen-after-approval>

## Code Map

- `docs/World/Areas/area-001/camp-marks.json`, `CampMarksRules.cs`, `CampMarksPlacer.cs` -- new blocks: poles, lines, trade signs, with checks
- `Tools/World/` or `Art/Environment/Camp/models/district signs/Source~/` -- new Blender script and its FBX
- `CampClothMesh.cs`, `models/drying shirt/` -- ropes and cloth for the washing lines
- `Assets/_Game/Scripts/World/SignNames.cs` -- unchanged: it takes the trade signs as they come
- `models/east court/Source~/`, `EastCourtBuilder.cs` -- fire without tripod and pot, taller pole with the wheel (`SM_CartWheel_01`)
- `models/gang corner/Source~/`, `GangCornerBuilder.cs` -- the spit's joint in place of the pot

## Tasks & Acceptance

**Execution:**
- [x] Blender script and models -- the five new shapes
- [x] Marks tool, rules, data, tests -- poles, washing lines, trade signs and their names
- [x] East Court and gang corner -- rebuild both prefabs, scene instances updated, hand-moved pieces kept
- [x] `StartingTown.unity` -- run the tool, save, check the scene diff holds only these changes
- [x] Docs -- `camp-districts.md` (order, landmarks as built), `STARTING_TOWN.md`, tool and prefab files

**Acceptance Criteria:**
- Given the player on the square by day, when they look round, then the washing line, the rag pole, the skull and the wheel each show over the roofs from most of it.
- Given any of the five fires, when the player stands at it, then it has one thing no other fire has, and only Kettle Yard has a kettle.
- Given the player on the fort road or the wood road, when they look at a trade sign within 14 m, then the building's name shows above it.
- Given the camp's people on their routines, when they walk past, then nobody's way, seat or spot has changed.
- Given a second run of the tool, when it ends, then the scene holds the same objects.

## Verification

- EditMode tests all pass; the visibility count above run again on what was built
- Captures of the 22 survey views, before and after, in colour and greyscale; one Play session past all four signs

## As built (2026-12-27)

Seen again from the same 298 points (all lanes / the square): washing line 37 / 78 %, rag pole 56 / 68 %, ox skull 48 / 94 %, wheel 60 / 88 %.

Differences from the plan:

- **Poles** are lashed to the middle of a hut's gable, not to a corner at the ground: the NavMesh runs 5 to 25 cm from the corners. Their feet are over 2.6 m.
- **The rag pole** is 7 m, not 6: at 6 m it showed from only half of the square.
- **The lines** are tied at 4.4 m; the washing's middle hangs near 4 m.
- **East Court's fire:** the woodpile stayed (no room), so a second stack stands there, with a cartwheel on it.
- **Cloth and bone** use a paler existing material: the camp's own came out dark grey against the sky.
- **Trade sign boards** are 0.9 to 1.0 m wide. The names shown: Company Store, The Forge, The Short Measure, Sick House.
- **The sick house's cloth** shows its name inside the timber yard only: the carpenters' shop stands between it and the wood road.
- **The guard post's yard fire**, outside the log wall, keeps its pot (`deferred-work.md`).

## Suggested Review Order

**What stands where**

- One file holds every pole, line, sign and prop
  [`camp-marks.json:34`](../../docs/World/Areas/area-001/camp-marks.json#L34)

- Builds them under the root, refusing anything that would block a way
  [`CampLandmarks.cs:84`](../../Assets/_Game/Editor/World/CampLandmarks.cs#L84)

- Checks models, materials and heights before the scene is touched
  [`CampLandmarks.cs:48`](../../Assets/_Game/Editor/World/CampLandmarks.cs#L48)

- The file's own rules: headroom, ids, districts
  [`CampMarksRules.cs:203`](../../Assets/_Game/Editor/World/CampMarksRules.cs#L203)

**Shapes**

- Poles with their feet over 2.6 m; tops, washing and signs follow
  [`build_district_signs.py:123`](<../../Assets/_Game/Art/Environment/Camp/models/district signs/Source~/build_district_signs.py#L123>)

- The wheel and the second wood stack; the random stream is unchanged
  [`build_east_court.py:561`](<../../Assets/_Game/Art/Environment/Camp/models/east court/Source~/build_east_court.py#L561>)

- The joint of meat in place of the pot
  [`build_gang_corner.py:942`](<../../Assets/_Game/Art/Environment/Camp/models/gang corner/Source~/build_gang_corner.py#L942>)

**Tests**

- The landmark block: materials, heights, refusals, no pots
  [`CampMarksTests.cs:94`](../../Assets/Tests/EditMode/CampMarksTests.cs#L94)
