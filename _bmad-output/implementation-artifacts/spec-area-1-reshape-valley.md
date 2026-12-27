---
title: 'Area 1: a valley with a natural outline, relief, and a quarry that grows out of the mountains'
type: 'feature'
created: '2026-12-26'
status: 'done'
baseline_commit: '1ce25d4a57d7bb7caec1712e865d1c9044084c90'
context:
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
  - '{project-root}/docs/World/Areas/area-001/spatial-design.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The valley reads as a flat box: the wall follows a rounded square, 56 % of the walkable ground outside the camp is under 5°, and the quarry stands on it as a separate block.

**Approach:** Give the wall spurs and side valleys, let the floor climb to it, split it with ridges, fold the ground, and join the quarry's back to the mountains. Data read by the terrain tool; built places keep their ground.

## Boundaries & Constraints

**Always:**
- Camp, farm, wood camp, ruins, quarry and Ruins 2 floors, goat track, work roads, river and lake keep their exact heights.
- Every sightline marked `exists` stays clear. No vista loses a target it sees today.
- The goat track stays open from the north, and stays the only way onto the quarry's shoulder.
- No pit a player can't walk or slide out of. Walked paths stay under 35°.
- The Halt's ground stays as its own spec plans it; it is built after this.

**Ask First:** moving any site, road or quest spot; over 8,000 trees; rock models (credits).

**Never:** invisible colliders; hand-painted ground; changing the river, the lake or the camp; the Halt itself.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| No valley data | File absent | The valley as today | One warning |
| Malformed part | A ridge with one point, a missing number | That part left out, the rest builds | One warning naming it |
| Shape over built ground | A ridge drawn across the farm | Masked: the farm doesn't move | N/A |
| Rerun | Same data | Same ground | N/A |

</frozen-after-approval>

## The shapes (`valley.json`)

| Part | What it does |
|---|---|
| Outline | The wall comes in about 75 to 105 m at the north-east, south-west and south-east corners (up to 174 m behind the quarry, its shoulder included) and goes out up to 25 m at the side valleys. The north-west corner barely moves: the watchtower and the back valley stand there |
| Floor | Climbs about 15 m from the river to the walls |
| Nine ridges | Halt ridge (hides the Halt), Black Firs, clamp and quarry spurs in the south; hunting ridge, north and ruins spurs; two narrowing the west pass |
| Quarry shoulder | From the rim (y 54) up in 11 m benches to the wall, over the whole south-east corner. The goat track becomes a ravine through it |
| Folds | Winding crests and gullies about 3 m high |
| Terraces round the quarry | Four shelves south (y 15, 25, 34, 40), four east (y 11, 21, 31, 40) and two in the goat gully (y 12, 21), with cut banks between them, 11 clearings, and four trodden trails: woods, heights, goat gully, and a spur to the south lookout. Added after the first verdict |

Measured on a copy (`python Tools/World/valley_plan.py`), today → planned:

| | Today | Planned |
|---|---|---|
| Two spots 50–250 m apart see each other, no trees | 51 % | 28 % |
| Ground under 5°, outside the camp | 56 % | 22 % |
| Walkable ground | 44.6 ha | 37.0 ha |
| Sightlines and vista targets clear | 45 of 51 | the same 45 |
| Viewpoints seeing the Halt's firelight with no tree standing | 11 | 1 (V4, over 600 m) |

## Code Map

- `Tools/World/valley_plan.py` -- the shapes, their order and masks, every check: the rule to port
- `Assets/_Game/Editor/World/Area1TerrainBuilder.cs` -- `Mountain`, `Land`, `Cliffs`, `SculptHeights`, `AddWilds`, `GradePath`, `ScatterTrees`, `Paint`
- `Assets/_Game/Editor/World/Area1TerrainMath.cs` -- line and rectangle distances
- `Assets/_Game/Editor/World/Area1SitesBuilder.cs` -- `BuildRuinsRing`, the quarry blocker: heights from the ground

## Tasks & Acceptance

**Phase 1, plan:**
- [x] `valley.json`, `valley_plan.py`, `valley-plan.png`, `valley-views.png`
- [x] **Pause:** the user's verdict

**Phase 2, build:**
- [x] `docs/World/Areas/area-001/valley.json` -- the draft's numbers; the draft is deleted
- [x] `Assets/_Game/Editor/World/Area1ValleyRules.cs` -- read and apply them -- pure, testable
- [x] `Area1TerrainBuilder.cs` -- apply after the base sculpt and before the wilds; a dry run that writes the heights to a file and changes nothing
- [x] `valley_plan.py` -- run its checks on that file; fix the data until they pass, only then build
- [x] Scene scan -- list every object, enemy, spawn and routine spot in `StartingTown.unity` whose ground moves over 0.2 m, and who puts it back down (Sites, or by hand); the map data doesn't hold them all
- [x] `Assets/Tests/EditMode/Area1ValleyRulesTests.cs` -- the matrix, masks, no movement on built ground
- [x] `StartingTownTerrain.asset`, `StartingTown.unity` -- both unchanged since the last commit before the run, so git can restore them; Terrain → rebake; trees replanted. Camp Edge and Sites were not run (change log)
- [x] Play: captures by day and night, walks, quarry and goat-track climbs
- [x] **Pause:** the user's verdict on the built valley: terraces round the quarry (verdict log)
- [x] Terraces: `plateaus` in `valley.json`, `Area1ValleyRules.Plateaus` / `TreeFree` / `Trails`, four trails in `layout.json`, trail paint; rebuilt, rebaked, walked, tests
- [x] **Pause:** the user's verdict on the terraces
- [x] Docs -- spatial doc and map, `Editor/World/CLAUDE.md`, `STARTING_TOWN.md`, planner outline, `terrain-map.png`

**Acceptance Criteria:**
- Given the dry run's heights, when `valley_plan.py` checks them, then built ground moves 0 m, no clear line is lost, every place is reached and no pit is left.
- Given the built valley, when a player walks, sprints and jumps at the quarry's outer face, then they never get onto the shoulder except by the goat track.
- Given *Sealed Passage* in Play, when the player takes the goat track, then the drop, the pit and the latch work as before.
- Given the rebaked NavMesh, when NPCs and enemies follow their routes, then each reaches its spots.
- Given the fir path and the high loop, when walked end to end, then no jump is needed and no stretch passes 35°.

## Spec Change Log

- **2026-12-26, phase 1.** Problems the tests found and the plan fixed: the shoulder closed the goat track's foot; a spur let players climb onto it and drop into Ruins 2 past the locked door; the goat track and Ruins 2's floor moved.
- **2026-12-26, phase 2 (built).**
  - Noise is now an own hashed gradient noise, the same in both languages (Unity against Python: 0.00001 m).
  - Data: outline pull 0 at the old watchtower (it left pits); `keep` rectangle for the goat-track spiders' shelf (the rock buried it by up to 7 m).
  - After the first captures the quarry's benches read as a contour map: they now come and go, with a second, wider noise on the rock.
  - Camp Edge and Sites were not run: Sites would drop the 8 bed anchors of the Stoneworks huts and bring back a hurdle the user removed. The 27 objects left off the ground were put back from the tool's own baseline; a new scan finds none.
  - Measured on Unity's heights: open views at 50-250 m 50 % -> 29 % (no trees), ground under 5 degrees 56 % -> 20 %, walkable 44.6 -> 37.7 ha; built ground moved 0 m; 51 sightlines and vistas: none lost.
  - Trees 7,582 -> 6,148 (none grow over 32 degrees).
  - Real player body in Play: fir path, high loop and arrival road (from the pass blocker) both ways, no slide; goat track up. Jump search over 7,328 spots with the goat track shut: never on the quarry's rock, never in Ruins 2. From the top of the goat track a player can go on up the rock to y 78.
  - NavMesh rebaked: 218 of 229 NPC places reached, the other 11 the same as before. EditMode: 4,863 passed.
  - Known: V7, the Halt's planned lookout, no longer sees the Tooth (a new ridge); fort tower, ruins arch and watchtower are behind replanted trees there. For the Halt's phase 2.
  - Pictures: `docs/World/Areas/area-001/valley-built.jpg`, `valley-plan.png`, `valley-views.png`.
- **2026-12-26, terraces round the quarry (built, user's request).**
  - The pit is dug into high ground: its rim can be walked, with a lookout over the floor on the south (220, -129) and on the east (268, -80).
  - The first version left ledges on the rock's west face: jumping, a player got to y 52, 4 m under the flat top behind the quarry. `quarry_shoulder.face` now makes the rock climb more steeply from 14 m in; the highest ledge reached is y 44.7, the top is at y 56.
  - A bend of the heights trail caught the player (they slid to the shelf below): widened.
  - Unity against the planner 0.00001 m; saved terrain against the dry run 0.009 m; built ground moved 0 m; 51 sightlines and vistas: none lost; open views 29 %, under 5 degrees 21 %, walkable 37.7 ha.
  - Trees 6,148 -> 6,041: clearings and trails stay open.
  - Real player body in Play: the four trails both ways, no slide; steepest 27 degrees. Jump search over 2,804 spots with the goat track shut: never on the top behind the quarry, on the rim over Ruins 2, or in Ruins 2.
  - NavMesh: 218 of 229 NPC places as before; the 11 clearings and the four trails are on it.
  - EditMode: 4,867 of 4,868 passed; the one failure was a new test with its point on a trail, moved, and its class rerun: 17 of 17.
  - Not done: *Sealed Passage* was not played through; the quarry has no light at night, so the lookouts show nothing after dark.

- **2026-12-26, review (three reviewers: blind, edge cases, acceptance).** Fixed, then rebuilt with the Halt:
  - Broken data now follows the matrix: the reader refused everything for one bad part. A missing file, a repeated point and a side path graded in the wrong order are covered too.
  - The old watchtower had lost its view of the west pass over the ground (−55 m): the outline and the ridge "pass, north" were lowered (clears by 3.4 m; 3.8 m before the reshape). Trees at the pass hide it from there, now as before the reshape.
  - Three trails ran over 35 degrees at their joints: rerouted or graded in another order. Now 34 at most.
  - The planner needs `--before`, reports its distance from Unity's ground, and checks the kept ground as one.
  - Measured again: Unity against the planner 0.00001 m; built ground 0 m; open views 29 %, under 5 degrees 21 %, walkable 38.0 ha; no target seen before the reshape is lost, from any viewpoint, trees included. Trees 6,018.
  - Play: the four trails, the high loop and the goat track walked both ways. The fir path's straight test line runs into the charcoal clamp, which stands on it by design; its slope was checked instead. Jump search over 2,849 spots with the goat track shut: highest y 44.7.
  - NavMesh: 218 of 229 NPC places. The other 11 were not reached before the reshape either: CompanyGuard_Watchman and its garrison spot, LeadHunter, the three goat-track spiders, WarehouseManager and its desk, the dock guard's meeting spot, the two arrival guards' watch spots.
  - EditMode: 4,891 of 4,891.
  - **For the user:** the frozen line "the goat track stays the only way onto the quarry's shoulder" no longer fits the terraces the user kept: they climb to y 44.7 by trail and jumps. What still holds: the top behind the quarry (y 56), the rim over Ruins 2 and Ruins 2 are reached by the goat track only.
  - *Sealed Passage* was not played through.

## Verdict Log

- **2026-12-26:** the user asked for all three kinds of change together, and the quarry joined to the mountains.
- **2026-12-26:** plan approved ("Build it").
- **2026-12-26:** built valley shown. The user, on a picture with both sides of the quarry circled: "I feel like this whole area around the quarry should be elevating plateaus, with paths, small clearings, and the quary is dug in".
- **2026-12-26:** terraces shown. The user: "Keep them". Next: review, docs, then the Halt.

## Suggested Review Order

**What shapes the ground**

- Entry point: every shape in its order, then the kept ground put back
  [`Area1ValleyRules.cs:327`](../../Assets/_Game/Editor/World/Area1ValleyRules.cs#L327)

- Where the terrain run calls it: after the wilds, before the hollows
  [`Area1TerrainBuilder.cs:521`](../../Assets/_Game/Editor/World/Area1TerrainBuilder.cs#L521)

**Broken data**

- One part left out with one warning; nothing shaped without the kept ground
  [`Area1ValleyRules.cs:114`](../../Assets/_Game/Editor/World/Area1ValleyRules.cs#L114)

- A capture refuses then, or it would store the missing shape as a hand edit
  [`Area1TerrainBuilder.cs:410`](../../Assets/_Game/Editor/World/Area1TerrainBuilder.cs#L410)

**Data and checks**

- The terraces, clearings and trails
  [`valley.json:200`](../../docs/World/Areas/area-001/valley.json#L200)

- The planner: same formulas, every check on Unity's own heights
  [`valley_plan.py:342`](../../Tools/World/valley_plan.py#L342)

- A ridge drawn through the farm must not move it
  [`Area1ValleyRulesTests.cs:98`](../../Assets/Tests/EditMode/Area1ValleyRulesTests.cs#L98)


## Design Notes

- **Noise:** the draft uses numpy's noise, the build Unity's. Small shapes will differ, so the checks run again on the real heights.
- **Left for the build:** the fir path is 38° at (−222, −62), and a 34 m² pit stands at (41, −359), behind the Halt ridge.
- **Trees:** 1,291 of today's 7,582 would stand on ground over 45°. The view checks with trees use today's positions; repeat them after the replanting.
- **Quarry:** the south side joins the mountain. The rim's west end stays a rounded nose, and the north-east side stays open, for the goat track. Rock models at the site pass can break both up.
- **Lost man:** his spot (6, −258) rises 6.3 m (y 6.3 → 12.6); he is placed on the ground when the Halt is built. No other mapped feature moves over 1 m.
- **South-west and south-east corners** become mountain. Nothing is placed there today.

## Verification

- `python Tools/World/valley_plan.py --before Temp/valley-before.raw --after Temp/valley-after.raw` after the dry run (parts side by side: `--only open|views|walk|draw`)
- `python Tools/World/area_views.py check` after the build
- EditMode tests: `Area1ValleyRulesTests`, then the whole suite
