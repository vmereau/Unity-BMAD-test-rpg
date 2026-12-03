---
title: 'Area 1 docks fishery: concept pack, then the fishery beach and the pier fused with the quay'
type: 'feature'
created: '2026-12-03'
status: 'done'
baseline_commit: '7d096e3a'
context:
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/GUARD_POST_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/GROUND_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Prefabs/World/Warehouse/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
  - '{project-root}/Assets/_Game/Art/ART_DIRECTION.md'
  - '{project-root}/.claude/rules/meshy-mcp.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The beach of the Company compound between the compound gate and the pier is the last graybox of the docks: a box cart shed, a box smokehouse, loose crates and racks (`Area1_Blockout/StagingYard`), and a kit pier that stands 0.76 m above the warehouse quay and apart from it. Nothing shows that the Company owns the river's fishing.

**Approach:** Two phases. First a concept pack: captures of the site with temporary massing shapes, image-to-image prompts and a build brief, then a pause while the user generates and judges the artworks. Then the build, from existing kit assets and Blender (MCP) models.

## Boundaries & Constraints

**Always:**
- Plan (agreed 2026-12-03, world coordinates, x east, z north; the beach falls from y 0.5–1 at the road to the water at y −2):
  - **Smokehouse** 3.5 × 3 m near (−36.5, 65), enterable (door east, 2.1 × 1 m), fish racks and a fire pit inside, ridge about y 5.
  - **Salting lean-to** 4 × 2.5 m near (−36, 69), open to the east: salt bin, brine trough, casks, a stack of new barrels.
  - **Cart shed** 6 × 5 m near (−29, 65.5), open to the road: one cart inside, one outside with a wheel off.
  - **Three drying racks** of 4 m, x −25..−14, z 63..67, 1.9 m high.
  - **Gutting station** near (−21, 70): table, offal barrels, wash trough, plank walk.
  - **Net yard** x −17..−9, z 66..69: two net racks, mending bench, creels, floats.
  - **Boat slip** x −14..−10, z 69..73: one skiff on rollers, one keel-up on trestles with a tar pot.
  - **Pier, rebuilt in the quay's wood with its deck at y 0:** a landing stage x −9..6.5, z 62..65.5 that continues the quay's west end, a finger pier 2.4 m wide from about (0, 65.5) to z 76, a T-head x −5..6, z 73.5..76, a fish stair down to a low float on the T-head's west side.
- The pier is made of pieces of the fishery that abut the quay; the warehouse's script, prefab and quay are not changed.
- Gameplay: nothing new. `RA_Docks` keeps its owner and hours; its `RA pier` box is reshaped to the new deck. `NpcPatrolRoutes/DockGuard/WP_0_Shore`, `WP_1_WestTip`, `WP_2_EastTip` keep their x, z and drop to the new deck; the Dock Guard's patrol still works. The `Boat` stays moored at the T-head.
- Kept clear: the delivery road (z 56..60), the walk from the warehouse river ramp's foot (4, 58) to the pier, the quay's south 2 m; nothing taller than 2 m east of x −12 (the hunter's fire seen from the broken stretch).
- Build quality of a workplace, between the huts and the guard post, in the same wood (`M_Camp_*` on kit textures, rules of `Camp/CLAUDE.md`). Kit materials are never edited; kit props are size- and triangle-checked. Night lights (smokehouse embers, cart shed lantern) use `ClockNightLight`.
- Doorways at least 2.1 m high and 1 m wide; steps under 0.3 m. The beach, the smokehouse and the pier are on the NavMesh.
- Ownership: Sites still owns `StagingYard` and `Docks` and the run order is unchanged. One Blender script is the only source of sizes and of each piece's first pose.
- Built as pieces the user can move, turn or switch off by hand (`<Root>/Pieces/<name>`): a pose saved through the Hand Edits window wins over the script's; gameplay objects follow the pieces as they stand in the scene; restricted boxes are hand-owned once built.
- Two pauses: after the concept pack, and after the first build is captured by day and at 23:00 in Play.
- Rebake the NavMesh (`StartBakingSurfaces`, check for a `... 1.asset`), then save the scene.
- The ground as data in `camp-ground.json`: a new zone `fishery-beach` (about x −41..1, z 59..77), worn lines, wet and stony spots, clutter anchors by piece path, areas, decal routes; laid by the existing tools after the build (paint → scatter → decals), hand edits captured before every ground run, no change to paint, grass, clutter or decals outside the plot.

**Ask First:** Any image or Meshy generation (cost and plan first). Moving a neighbour, the delivery road, another waypoint or the quay. Terrain changes (none are planned). More than 50,000 triangles for the fishery and the pier. Restricting anything more. For the ground: a new terrain layer, grass mesh or detail resolution, a new clutter mesh or more than about 900 clutter pieces in all, a new decal texture, raising a cap.

**Never:** Fishery NPCs or routines, loot, a lock on the smokehouse, a usable skiff, dialogue, quests (later specs). Other areas, the guard post, the compound gate, the warehouse and its quay. `generate_image` / OpenRouter. Hand-placed art inside a tool-owned root. Editing `hand-edits.json`, `camp-ground-edits.bin` or `camp-clutter-edits.json` by hand. The URP Decal renderer feature. Colliders on clutter; hand-placed pieces under `CampGroundClutter` or `CampGroundDecals`.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Build and place, first run | Prefab and materials present | Graybox yard, kit pier, `DeckFloor_*`, mooring post and rope gone; fishery and pier placed; waypoints and `RA pier` on the new deck | N/A |
| Rerun | Already built | Same poses, no duplicates, no new assets | N/A |
| Model, parts file or material missing | Any | Nothing changes, or Sites builds the graybox yard and the old deck floors | Error names what is missing |
| Player walks quay → landing stage → T-head | By day | One level deck, no step, no snag at the join | N/A |
| Player on the pier or the beach | 21–06, the Dock Guard sees it | Trespass warning, as today | N/A |
| Dock Guard's patrol | Night | Reaches every waypoint on the new deck | N/A |
| A piece moved by hand, place command rerun | e.g. the T-head | Waypoints follow the piece; an edited restricted box is left as it is | N/A |
| Ground rerun | Paint, scatter, decals twice | Identical | N/A |
| A piece moved, ground rerun | Any | Grass and anchored litter follow; worn lines and routes do not | N/A |
| Uncaptured ground hand edits | Paint or scatter | The run refuses | Message names the capture |
| Clutter anchor path gone | Scatter | A warning, the rest placed | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Editor/World/Area1CampInterior.cs`, `Area1SitesBuilder.cs` -- build the graybox `StagingYard` (layout `staging-yard`, −24, 65.5, 30 × 12) and the `Docks` parts (`DeckFloor_*`, `Boat`, `MooringPost`, `MooringRope`)
- `Assets/_Game/Editor/World/GuardPostBuilder.cs`, `Art/Environment/Camp/models/guard post/Source~/build_guard_post.py`, `Tests/EditMode/GuardPostPrefabTests.cs` -- the model for a build in pieces
- `Assets/_Game/Art/Environment/Camp/models/warehouse/Source~/build_warehouse.py` -- helper library; quay deck x 6.5..24.2, z 61..65.5, top y 0; its net rack collider x 6.95..9.15, z 64.8..65.3
- `docs/World/Areas/area-001/camp-ground.json` -- zones stop at x 1; the plot is plain Mud with Grass in its south-west corner; 27 of 386 clutter pieces and none of the 104 decals lie on it
- Scene: `Area1_Blockout/StagingYard` (576 triangles), `Docks` (two hand-built `SM_WoodPlatformFloorKit_01a`, deck at y 0.76), `RestrictedAreas/RA_Docks` (`RA pier` −6.2..5.6, 63.5..76.5; `RA docks beach` −40.9..−8.2, 59.3..79.1), `NpcPatrolRoutes/DockGuard/WP_0..3`
- Ground: shelf at y −0.2..0 for x −8..6, z 60..64; waterline z ≈ 79 at x −42, 74 at x −22, 70 at x −10, 67 at x 2; riverbed y −6 at the T-head

## Tasks & Acceptance

**Execution (phase 1, concept pack):**
- [x] `StartingTown.unity` (nothing saved) -- hide the graybox yard, the kit pier and the plot's clutter, add temporary massing shapes for the plan, take seven 1920 × 1080 captures under a temporary sun, reload unsaved -- inputs for the artworks
- [x] `Assets/_Game/Art/Artworks/Starting area/Camp/Docks/Fishery/Refs/` -- `F1 from the delivery road`, `F2 beach from the pier head`, `F3 quay and landing stage`, `F4 gutting station and racks`, `F5 smokehouse interior`, `F6 overview`, `F7 night from the road`, each checked by eye
- [x] `Assets/_Game/Art/Environment/Camp/FISHERY_CONCEPTS.md` -- story, what the artworks should settle, template and one view paragraph per capture, build brief with the ground brief, verdict log; pointer from `Camp/CLAUDE.md` -- **pause for the user's artworks and verdict**

**Execution (phase 2, build; pipeline and list of pieces confirmed with the user after the verdicts):**
- [x] `Assets/_Game/Art/Environment/Camp/models/fishery/Source~/build_fishery.py` -- every element inside a piece; writes `Fishery.fbx`, `Fishery.json`, `Fishery.blend`
- [x] `Assets/_Game/Editor/World/FisheryBuilder.cs` -- `Tools/World/Build Fishery Prefab` and `Tools/World/Place Area 1 Fishery` (old pier removed, waypoints, `RA pier`)
- [x] `Assets/_Game/Editor/World/Area1SitesBuilder.cs`, `Area1CampInterior.cs`, `layout.json` -- Sites places the prefab as the `StagingYard` root (graybox fallback kept) and stops building the old deck floors
- [x] `Assets/Tests/EditMode/FisheryPrefabTests.cs` -- doorway, deck level with the quay, clear walks, heights under the sight line, pieces, lights, malformed parts refused
- [x] `StartingTown.unity` -- run the commands, rebake; `camp-ground.json` + paint + scatter + decals and their tests; captures of every view by day and F7 at 23:00 in Play; **pause**; play test
- [x] `Assets/_Game/Prefabs/World/Fishery/CLAUDE.md`, `FISHERY_CONCEPTS.md` (*As built*), `GROUND_CONCEPTS.md`, `Editor/World/CLAUDE.md`, `STARTING_TOWN.md`, `Scenes/CLAUDE.md`, root index, `deferred-work.md` -- pipeline, contract, pieces, what was left

**Acceptance Criteria:**
- Given the concept pack, when the user opens `FISHERY_CONCEPTS.md`, then each of the seven views has a capture, a ready-to-paste prompt and a save name, and the scene is unchanged on disk.
- Given the built docks in Play, when the player walks from the dock gate along the quay to the T-head, then the deck is one level surface.
- Given the built beach by day, when the player walks the delivery road from the compound gate to the warehouse ramp, then nothing blocks him.
- Given the broken stretch, when the player looks north from it at night, then the hunter's fire still shows.
- Given the day captures beside the accepted artworks, then the smokehouse, racks, boats and pier read as in them.

## Spec Change Log

- 2026-12-03, plan. Agreed by the user in the conversation ("agreed, proceed with the spec and the concept pack"),
  after choosing: Company fishery, smokehouse enterable, the pier rebuilt and fused with the warehouse quay, a new
  ground zone. The working tree held unrelated changes at the start (a TextMesh Pro fallback font asset,
  `Assets/_Recovery/`, the user's `Docks/Refs/` capture): left untouched.
- 2026-12-03, phase 1. Seven captures (`F1`-`F7`) under `Docks/Fishery/Refs/`, taken with temporary massing shapes
  (`HideFlags.DontSave`), `CampGroundCapture`'s temporary sun, the graybox yard, the kit pier and the plot's clutter
  hidden for the render and shown again; nothing was saved and `git status` shows no scene change. The terrain was
  not touched.
- **Found on site, differs from the frozen plan:**
  - **The landing stage stops at x -2.8, not x -9.** The broken stretch's new logs lie on trestles on the shore at
    x -10..-3, z 62..66 (a place the user chose by hand); the first captures showed them on the deck. The stage
    still continues the quay (x -2.8..6.5); the plank ramp onto the beach is at its west end.
  - **The smokehouse is 3 x 3.5 m with its door in the south gable** (toward the road), not 3.5 x 3 m with the door
    east: an east door faced the cart shed's wall 3 m away and neither the door nor its night glow showed from the
    road.
  - The net yard lies at z 63.5..67 (not 66..69) and the boat slip at z 66.5..70.7, so the skiffs stand on dry
    ground; the gutting table's barrels and trough were arranged for the view.
  Brief: `FISHERY_CONCEPTS.md` -> *Build brief*.
- 2026-12-03, artworks. The user asked for Meshy: seven views, `nano-banana-pro`, 63 credits, F1 accepted by the
  user as the look reference before the six others. Verdict notes and proposed answers to the nine questions:
  `FISHERY_CONCEPTS.md` -> *Verdict log*. The build plan waits for the user's verdict.
- **For phase 2:** to be confirmed with the user after the verdicts: the pipeline (generated prefab as the Sites
  `StagingYard` root, as the guard post) and the list of pieces. `hand-edits.json` may pin `StagingYard/*` or
  `Docks/*` rows that will match nothing (to be checked in the Hand Edits window, not edited by hand).

- 2026-12-03, second pause and close. The user accepted the look, asked for the pebble cap to be raised (160 -> 200;
  pebbles added to the three waterline areas; the three dock-gate pebbles are back) and for the punt to be moved west
  (now north of the head's west half; pinned by the user's hand-edit row). The user's own hand edits (`BrokenCart`,
  `SkiffOnRollers/Hull`) were checked: the hull edit corrects a pitch sign in the script and matches its collider.
  `fishery-shed` ruts became the route `fishery-shed-ruts` (a 4.4 m line made one decal; `CampDecalRulesTests` asks for
  two). Rebaked, saved. Tests: 86 / 86 (fishery, guard post, ground, clutter, decals). Play test (After Arrival): the
  player walks through the smokehouse door, and beach -> ramp -> stage -> finger -> head -> stair -> float and stage ->
  quay without a block; the guard reaches all three waypoints; the pier box holds the pier and float only.
  Not done: `GROUND_CONCEPTS.md` and `Scenes/CLAUDE.md` needed no change; the script's hull pitch is left as it is
  (`Prefabs/World/Fishery/CLAUDE.md` -> Known limits).

## Verification

**Commands:**
- Unity EditMode tests (`run_tests`, `FisheryPrefabTests`, `CampGroundRulesTests`, `CampClutterRulesTests`, `CampDecalRulesTests`) -- expected: all pass
- `read_console` after each command -- expected: no errors, no missing-script warnings from kit lights

**Manual checks:**
- NavMesh covers the beach, the smokehouse and the pier; no `NavMesh 1.asset`
- `git status` after phase 1 shows no scene change
- Triangle count of the fishery, and the ground's counts apart, reported at the second pause
- 2026-12-03, phase 2 first build (waiting for the user's verdict at the second pause): `build_fishery.py` (20 pieces,
  27,248 triangles), `FisheryBuilder` (ground capture, prefab, place command, pier restricted box), Sites seats the
  prefab as `StagingYard` and builds only the punt under `Docks`; `GuardPostBuilder.TryReadPieces` / `BuildPiece` shared.
  `FisheryPrefabTests` 6/6, `GuardPostPrefabTests` 8/8. NavMesh rebaked; walks from the road to the smokehouse, the
  lean-to, the gutting table, the stage, the quay, both ends of the pier head and the float are complete.
  Ground: zones `fishery-bank` (grass) and `fishery-beach` (trodden), two worn lines, two wet spots, three clutter
  anchors, three clutter areas, three decal routes; 417 clutter pieces, 117 decals.
  Deviations: stair going 0.4 m (32 degrees), so the float stands at x -9.9..-7.6; `WP_1_WestTip` / `WP_2_EastTip` at
  z 74.6 on the head; deck planks are baked (a scene bake collects render meshes, not walk boxes); no stony spots and
  no pebbles in the new clutter areas, because the pebble cap (160) is full: three cell pebbles of the new zones still
  displaced three by the dock gate (raising the cap is an Ask First).
