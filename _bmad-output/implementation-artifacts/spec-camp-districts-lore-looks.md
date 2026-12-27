---
title: 'Camp districts told apart by who built them, not by colour'
type: 'feature'
created: '2026-12-27'
status: 'done'
baseline_commit: '0dc05615'
context: ['{project-root}/docs/World/Areas/area-001/camp-districts.md', '{project-root}/Assets/_Game/Prefabs/World/Huts/CLAUDE.md', '{project-root}/Assets/_Game/Art/Environment/Camp/CLAUDE.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Each district wears a wood of its own (green, black, white), which looks unrealistic: "not a green district because it's green". (User, 2026-12-27.)

**Approach:** One ordinary camp wood everywhere. A district differs by who built its huts, with what, and how well they are kept. Approved by the user as a table ("All districts, one at a time, with captures after each", then "continue autonomously until all districts are done").

| District | Why | Look |
|---|---|---|
| Wretches' Corner | The sick and indebted build with what the camp throws away | Missing planks, holes in roofs, sagging ridges, props, rags over gaps, odd boards nailed on. No bleached wood |
| The Warren | Out of room; each man added a floor with whatever he found | Keeps height, stilts, bridges. Mismatched boards, braces, patches. No moss roofs |
| Pitside | The gang takes the best | Soundest huts: straight boards, no gaps, stone footing, porches. No black walls; tar on post feet only |
| East Court | One cartload of boards a gang, bark where they ran out | Unchanged (the user likes it) |
| Washing Yard | The oldest corner, looked after | Ordinary huts, neat repairs, cloth patches |

Two or three log-and-bark huts are sprinkled in the Warren (the timber workers sleep there), one in the Washing Yard, none in Pitside.

## Boundaries & Constraints

**Always:**
- Hut objects keep their names, owners, doorways, rooms and plots. Beds, chests, goods and routine spots go with them.
- Landmarks, marks, signpost and ground shapes stay.
- A hole in a wall or roof is visible as a hole and stays closed to the body: its collider remains, so nobody walks or shoots through where a wall reads as standing.
- District buildings change their materials in place, without a rebuild that renumbers scene references.

**Ask First:** moving a building; a commit.

**Never:** Company red on a district; a colour that marks a district; edits to files or scene objects of the parallel playtest session; a full Terrain, Camp Edge or Sites run.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Set woods on a site that wears an old district wood | Tar, damp or bleached slots | The common wood of the same role | Names a missing material |
| Second run | Common wood already set | No slot changes, prefab not saved | N/A |
| Place huts | Plot names another hut prefab | Same scene object on the new prefab, room contents kept | N/A |
| A log hut on a Warren plot | Its district is not the plot's | Accepted: a hut names its builder, a plot its district | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Art/Environment/Camp/models/district huts/Source~/build_district_huts.py` -- every hut shape
- `Assets/_Game/Editor/World/DistrictWoods.cs` -- district to wood table, in-place swap
- `Assets/_Game/Editor/World/DistrictHutBuilder.cs` -- plots, part materials, prefabs, placing
- `Assets/_Game/Editor/World/{Warren,GangCorner,WretchesShelves}Builder.cs` -- slot materials used by a later rebuild
- `Assets/Tests/EditMode/DistrictHutTests.cs`, `GroundworksPrefabTests.cs` -- wood and plot rules

## Tasks & Acceptance

**Execution:**
- [x] `Artworks/Starting area/Camp/District looks/` -- four concept views (Tripo Studio, 80 credits)
- [x] `DistrictWoods.cs` and the three site builders -- common wood for four districts, old woods mapped back
- [x] `build_district_huts.py` -- holes, sag, rags; mismatched boards and braces; sound boards, stone footing and porches; neat repairs; log huts for the sprinkled plots
- [x] `DistrictHutBuilder.cs` -- plots, part materials (odd boards, tarred feet)
- [x] Hut prefabs, Warren, Gang corner, Shelves, Groundworks prefabs -- district by district, captures after each
- [x] `StartingTown.unity` -- place, marks, bake
- [x] Tests -- `DistrictHutTests`, `GroundworksPrefabTests`
- [x] Docs -- `camp-districts.md`, folder `CLAUDE.md` files

**Acceptance Criteria:**
- Given the camp seen from above, when two districts are compared, then no roof or wall differs by colour alone, East Court bark excepted.
- Given a lane view of each district, when shown beside the concept, then its state of repair reads without a label.
- Given the new bake, when a path is asked to every bed, spot and waypoint, then none is lost against the state before this work.
- Given the EditMode suite, when run, then no test fails that passed before.

## Spec Change Log

- 2026-12-27, review (three reviewers), patched without a loopback:
  - Pitside's own buildings had only their old wood back: tarred posts and a rubble foot added (`sound` in `build_gang_corner.py`).
  - The Warren's own buildings differed by board colour alone: short boards nailed over some walls (`nail` in `build_warren.py`). More boards lost on the Shelves.
  - A brace crossed the shutter of `Hut_Stilt_A`; `Hut_Prop` had a hole two boards wide; a sagging roof's boxes stood over its boards; pale roof boards baked as walkable.
  - `DistrictWoods` puts `Bark` parts back on the log wood; a test now reads the four site prefabs.
- `wretches-square` moved 0.26 m along its wall, off a prop pole. The timber workers sleep in the Warren, but not in its two log huts.

## Verification

- EditMode tests of the huts, groundworks, marks and beds, then the whole suite
- NavMesh path report before and after
- Captures from the same viewpoints, before and after

## Suggested Review Order

**What tells a district apart**

- One wood for all but the East Court; retired woods mapped back.
  [`DistrictWoods.cs:24`](../../Assets/_Game/Editor/World/DistrictWoods.cs#L24)

- Plots name their district, huts their builders: log huts in the Warren.
  [`DistrictHutBuilder.cs:63`](../../Assets/_Game/Editor/World/DistrictHutBuilder.cs#L63)

**How the huts show their state**

- Repair settings of a hut, all off by default: `odd`, `missing`, `sag`.
  [`build_district_huts.py:69`](../../Assets/_Game/Art/Environment/Camp/models/district%20huts/Source~/build_district_huts.py#L69)

- The Shelves lose boards, the Warren mixes them, the gang tars its posts.
  [`build_gang_corner.py:1286`](../../Assets/_Game/Art/Environment/Camp/models/gang%20corner/Source~/build_gang_corner.py#L1286)

**Checks**

- No site wears a retired wood; tar and rags stay in their districts.
  [`DistrictHutTests.cs:56`](../../Assets/Tests/EditMode/DistrictHutTests.cs#L56)
