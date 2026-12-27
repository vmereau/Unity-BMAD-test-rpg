---
title: 'Camp relief 1: the East Court''s sunk square'
type: 'feature'
created: '2026-12-27'
status: 'done'
baseline_commit: '0d52fed4c6a3b4fa209f5dc3a422368d3986e19f'
context: ['{project-root}/docs/World/Areas/area-001/camp-ground-and-huts.md', '{project-root}/Assets/_Game/Editor/World/CLAUDE.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The five worker districts stand on one flat floor. East Court varies by 7 cm, so nothing in its ground tells the player where they are.

**Approach:** Sink the court's yard 0.85 m into a square lined with logs in two tiers, with one stair from the gateway, one to the north lane and one to the sleeping shed. The heights come from a data file through a small relief tool the other districts will reuse. Approved by the user on 2026-12-27 ("Start East Court"), with the recommended option for all four choices.

## Boundaries & Constraints

**Always:**
- Every steep edge is covered by visible timber. NPCs are kept off the lining by Not Walkable volumes on that timber, never by an unseen collider.
- Player and NPCs use the same three stairs. Every room, seat, bed and work spot reachable before is reachable after.
- `EastCourt.prefab` is edited in place, never rebuilt: its object ids stay as in `HEAD`. Its script, parts file and prefab agree afterwards.
- The terrain sculpt is captured after the change. Refuse to dig over uncaptured heights.
- Existing camp materials only; no credits.

**Ask First:** moving any building, bed or chest; changing another district's ground; anything that costs credits.

**Never:** hut or wood changes (next step); a full Terrain, Camp Edge or Sites run; quest markers or new marks; Company red; a commit.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Dig | Shape file valid, terrain captured | Samples inside each rectangle take its `y`; all others keep their bits | N/A |
| Second run | Already dug | Nothing changes; says so | N/A |
| Uncaptured terrain | Live hash differs from the sculpt's | Nothing changes | Error names the capture command |
| Bad file | Missing field, unknown kind, two equal ids, min over max | Nothing changes | Error names the shape and the field |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Editor/World/FightPitBuilder.cs` -- `Dig()`: pattern for live terrain edits and the capture check
- `Assets/_Game/Editor/World/Area1TerrainBuilder.cs` -- `HeightHash`, `CaptureSculpt`
- `Assets/_Game/Editor/World/GuardPostBuilder.cs` -- `TryReadPieces`, `BuildPiece`, `Remap`: the piece-built prefab code
- `Assets/_Game/Editor/World/EastCourtBuilder.cs` -- pattern for part materials
- `Assets/_Game/Art/Environment/Camp/models/east court/` -- script, FBX and parts file of the court
- `Assets/_Game/Editor/NPCs/CampCast.cs:113` -- Ansel's chopping spot
- `docs/World/Areas/area-001/camp-ground.json` -- painted paths, print lines, clutter anchors

## Tasks & Acceptance

**Execution:**
- [x] `docs/World/Areas/area-001/camp-relief.json` -- the square and its three stair cuts, as rectangles in world x, z
- [x] `Assets/_Game/Editor/World/CampRelief.cs` -- read, check and apply the shapes (`Tools/World/Dig Area 1 Camp Relief`)
- [x] `Assets/_Game/Art/Environment/Camp/models/groundworks/Source~/build_groundworks.py` -- lining runs, corner cribs, three stairs with cheeks; FBX and parts file
- [x] `Assets/_Game/Editor/World/GroundworksBuilder.cs` -- `Prefabs/World/Groundworks/Groundworks.prefab`, and its instance `TentCamp/Groundworks`
- [x] `build_east_court.py`, `EastCourt.json`, `EastCourt.prefab` -- fire, seats, stool and firewood down by 0.85 m; `Seat_A`, `Stool` and `ChoppingBlock` moved clear of the stairs and lining
- [x] `StartingTown.unity`, `CampCast.cs` -- Ansel, his spot and his seat, the two pickups, the discovery trigger and the night patrol's waypoint follow
- [x] `camp-ground.json` -- paths and prints go by the stairs
- [x] Scene -- dig, capture, place, bake, paint, scatter, decals, save
- [x] `Assets/Tests/EditMode/CampReliefTests.cs`, `GroundworksPrefabTests.cs` -- the matrix above; stair pitch and width, lining over the terrain
- [x] `CLAUDE.md` files (`Editor/World`, `EastCourt`, new `Groundworks`, root index), `STARTING_TOWN.md`, the plan document -- as built

**Acceptance Criteria:**
- Given the court's ground, when measured on the walkable floor, then the square's floor lies 0.85 m under the yard and no terrain shows above the lining, the cribs or the treads.
- Given the new bake, when a path is asked from the gateway to the fire, every room, bed, seat and work spot of the court, the shed and the hidden passage, then each is complete.
- Given a player in the square, when they walk up any of the three stairs, then they reach the yard without jumping.
- Given all beds, seats and routine spots in the scene, when compared with `HEAD`, then only Ansel's seat and chopping spot have moved.
- Given the full EditMode suite, when run, then every test that passed at `HEAD` passes.

## Design Notes

The terrain has one height every 0.977 m, so a drop always takes one cell. The rectangles are snapped to samples: the floor's outer samples are x 14.65..19.53, z 15.63..21.48, and the next ones out stay at yard height. The lining fills that one cell: a kerb ledge 0.49 m deep at yard height, then a seat tier 0.49 m deep, 0.42 m over the floor. Each stair takes two cells: its middle samples are cut to floor height, so the treads always lie over the ground, and log cheeks cover the sides. Corners are solid cribs.

## Suggested Review Order

**The ground**

- Entry point: the four rectangles that make the square and its stair cuts
  [`camp-relief.json:4`](../../docs/World/Areas/area-001/camp-relief.json#L4)
- The dig: everything is checked on a copy before the terrain is touched
  [`CampRelief.cs:166`](../../Assets/_Game/Editor/World/CampRelief.cs#L166)

**The timber**

- The court's linings, corners and stairs, fitted to the same rectangles
  [`build_groundworks.py:230`](../../Assets/_Game/Art/Environment/Camp/models/groundworks/Source~/build_groundworks.py#L230)
- The stair and the slope people walk on
  [`build_groundworks.py:200`](../../Assets/_Game/Art/Environment/Camp/models/groundworks/Source~/build_groundworks.py#L200)
- Prefab build and placing; refuses on undug ground
  [`GroundworksBuilder.cs:156`](../../Assets/_Game/Editor/World/GroundworksBuilder.cs#L156)

**What moved with it**

- Fire, seats and stool down by the drop; the chopping block in the open yard
  [`build_east_court.py:42`](../../Assets/_Game/Art/Environment/Camp/models/east%20court/Source~/build_east_court.py#L42)
- Ansel's spot
  [`CampCast.cs:113`](../../Assets/_Game/Editor/NPCs/CampCast.cs#L113)
- Paths by the stairs, and no grass through the timber
  [`camp-ground.json:73`](../../docs/World/Areas/area-001/camp-ground.json#L73)

**Tests**

- Timber against ground, walk surface against treads, file against file
  [`GroundworksPrefabTests.cs:197`](../../Assets/Tests/EditMode/GroundworksPrefabTests.cs#L197)
- The data file and the dig's rules
  [`CampReliefTests.cs:39`](../../Assets/Tests/EditMode/CampReliefTests.cs#L39)

## Verification

**Commands:**
- `run_tests` EditMode (UnityMCP) -- expected: no failure that is not in `HEAD`
- NavMesh path report through `execute_code` -- expected: all complete

**Manual checks:**
- Captures EC1, EC2 and one from above, before and after, in colour and grey
- A walk up the three stairs in Play mode
