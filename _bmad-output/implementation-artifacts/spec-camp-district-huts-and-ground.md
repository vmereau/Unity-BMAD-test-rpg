---
title: 'Camp ground and huts 2: district huts, woods, and the ground of the other four districts'
type: 'feature'
created: '2026-12-27'
status: 'done'
baseline_commit: '0d52fed4c6a3b4fa209f5dc3a422368d3986e19f'
context: ['{project-root}/docs/World/Areas/area-001/camp-ground-and-huts.md', '{project-root}/Assets/_Game/Editor/World/CLAUDE.md', '{project-root}/Assets/_Game/Prefabs/World/Huts/CLAUDE.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Most huts of the camp are one shape in one wood, on a flat floor, so the five worker districts look the same from the lanes.

**Approach:** Give each district its own huts, its own wood and its own ground shape, as in the approved plan (`camp-ground-and-huts.md`, recommended option for all four choices). Approved by the user on 2026-12-27 ("Start East Court", then "update the docs and proceed autonomously with the rest of the areas"), which is why one spec covers all five districts.

## Boundaries & Constraints

**Always:**
- Hut objects keep their names, owners, doorways and rooms. Beds, chests, goods and routine spots go with their hut or their ground.
- Every steep edge is a stair or slope both player and NPCs can use, or is covered by visible timber or stone. No unseen colliders.
- Existing prefabs of the district buildings get their wood in place, without a rebuild. A later rebuild gives the same wood.
- Names, marks, landmarks and the arrival walk keep working. The player's hut, Hobb's, and Pim and Gerrit's stay as they are.
- Shapes and woods from Blender and Python scripts; no credits.

**Ask First:** moving a building that is not on the plan; anything that costs credits; a commit.

**Never:** marks on more huts; quest markers; Company red on a district; a full Terrain, Camp Edge or Sites run; the field tents outside the arrival gate.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Place huts | Old hut on a plot | New hut on the same object, seated on the ground; the room's contents follow | N/A |
| Second run, dig or place | Already done | Nothing moves | N/A |
| Hut moved by hand | Hut of the plot already stands | Keeps its place, seated again | N/A |
| Graybox hut with an unknown child | A counter or door under it | Nothing changes in any district | Error names the child |
| Missing prefab, plot or measure | Any | Nothing changes in any district | Error names it |
| Furnishing a stilt hut | Floor 0.55 m over the origin | Goods stand on the floor | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Editor/World/WorkerHutKitBuilder.cs` -- the old shell, `TryGetVariant`
- `Assets/_Game/Editor/World/SiteInteriors.cs`, `InteriorDaylightBuilder.cs` -- what is placed by a hut's frame
- `Assets/_Game/Editor/World/CampMarksPlacer.cs`, `CampLandmarks.cs` -- marks and poles on huts
- `Assets/_Game/Editor/NPCs/CampCast.cs` -- beds and spots of the camp's cast

## Tasks & Acceptance

**Execution:**
- [x] `Camp/Source~/make_wood_textures.py`, `Camp/Textures/`, 12 `M_Camp_*` materials -- five woods, bark slabs, moss
- [x] `Camp/models/district huts/` -- 30 huts in 13 shapes, one FBX and a parts file
- [x] `DistrictHutBuilder.cs`, `DistrictWoods.cs` -- prefabs, plots, woods in place
- [x] `CampRelief.cs`, `camp-relief.json` -- mounds, hollows and lanes; the four districts' shapes
- [x] `build_groundworks.py`, `Groundworks.prefab` -- terrace, deck, stairs, planks
- [x] `EastCourtBuilder`, `GangCornerBuilder`, `WarrenBuilder`, `WretchesShelvesBuilder`, their scripts and prefabs -- district wood; card players' corner and three hovels raised
- [x] `CampLandmarks`, `CampMarksRules`, `CampMarksPlacer`, `camp-marks.json` -- poles on side gables, soot marks on pale wood
- [x] `SiteInteriors`, `InteriorDaylightBuilder` -- the lifted floor of a stilt hut
- [x] `HomeYardDresser`, `CampSmallSites`, `CampCast` -- porch tarp, hovel rows, one bed height
- [x] `StartingTown.unity`, `camp-ground.json` -- dig, place, bake, paint, scatter, decals, marks
- [x] Tests -- `DistrictHutTests`, `CampReliefTests`, `GroundworksPrefabTests`
- [x] Docs -- folder `CLAUDE.md` files, `STARTING_TOWN.md`, the plan and district pages

**Acceptance Criteria:**
- Given two captures of neighbouring districts in greyscale, when compared, then their huts differ in shape and lightness.
- Given the new bake, when a path is asked to every bed, spot and waypoint of the camp, then only those behind a door or up a ladder at `HEAD` have none.
- Given the camp at 2 in the morning, when the sleepers are measured, then each lies on its bed or pallet.
- Given a new game, when the arrival is played, then guards and player reach the stage and the hut.
- Given the full EditMode suite, when run, then all tests pass.

## Design Notes

**Differences from the approved plan.** Pitside's terrace stands at the south end, under the low tar hut and the card players, because a western one buried the exit of the East Court's hidden passage. The Warren's bank carries only the two tall huts; the stilt huts give the height elsewhere. The two huts of Wretches' Corner stand on the flat. The ox skull moved to the front of the tall hut, where it clears the higher roofs.

**A row hut is two prefabs,** because each room has its own owner area. **A stilt hut's floor lies over its origin,** so every tool that places by a hut's frame asks `DistrictHutBuilder.Lift`.

## Verification

**Commands:**
- `run_tests` EditMode (UnityMCP) -- expected: all pass
- NavMesh path report, night report and walk harness through `execute_code`

**Manual checks:**
- Before and after captures from the same viewpoints, in colour and grey
- Second runs of `Dig Area 1 Camp Relief` and `Place Area 1 District Huts` change nothing
