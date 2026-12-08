---
title: 'Area 1 east court: concept pack, then the worker hut family and the court rebuilt in movable pieces'
type: 'feature'
created: '2026-12-08'
status: 'done'
baseline_commit: '016b1ebcb5ef5cfe60d9d79c4d09931322bab457'
context:
  - '{project-root}/Assets/_Game/Art/ART_DIRECTION.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/GUARD_POST_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/GROUND_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Prefabs/World/Huts/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
  - '{project-root}/docs/World/Areas/area-001/spatial-design.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The worker half is 40 copies of one 3 × 3 m board hut (39 shells, mean 3.3 m to the nearest neighbour, 33 of them empty rooms). The east court (`TentCamp/PlayersZone`, x 7..25, z 10..30) is 15 of them fused into walls round a graybox fire: nothing tells it from the home yard, the square is 25 m away on foot for 16 m straight, and the gang side 32 m for 13 m.

**Approach:** Two phases. First a concept pack: captures of the court with temporary massing shapes, image-to-image prompts and a build brief, then a pause while the user generates and judges the artworks. Then the build, from existing kit assets and Blender models: a hut family on the one wood (twin hut, bunkhouse, sleeping shed, a variation kit) and the court rebuilt with it as movable pieces, with its ground.

## Boundaries & Constraints

**Always:**
- **Plan (world x, z; ground y 0.47, flat).** 15 huts become 7 buildings round a yard of about 9 × 14 m:
  - Bunkhouse 4.5 × 7 m at (9.85, 13.45), long axis north-south, doors east (yard) and north (gateway), ridge about y 4.8.
  - Sleeping shed 2.5 × 5.5 m against the inner palisade at (18.9, 11.0), open to the north.
  - Twin hut 3 × 6.2 m at (21.5, 28.4), two doors south.
  - Long hut 3 × 4 m at (23.1, 24.1), door west.
  - Singles kept where they stand: `worker-hut-15`, `worker-hut-13`, `worker-hut-14 (2)`.
  - Removed: `worker-hut-08`, `09`, `10`, `10 (1)`, `10 (2)`, `11`, `12`, `14`, `14 (1)`, `14 (3)`, `worker-tarp-south`, the graybox `Fire`.
  - Gateway to the square: `Camp/WallRun/SM_Wall_A (1)` and `(2)` taken out (opening z 18.0..21.8 at x 9), `Flag_3` left standing in it; the cart, crate and log crate re-placed beside it.
  - Hidden passage 1.2 m wide at z 20.7..21.9 between `worker-hut-15` and the long hut, behind a hanging tarp, into the gang's tarp bay.
  - Yard: fire at (16.8, 19.7) with log seats, a lantern on a pole at (13.3, 21.3), a woodpile.
  - North entrance (x 15.8..18.4, z 27..30) stays open; nothing taller than a single hut north-east of (15, 28) (sightline S1).
- **Variation kit**, chosen per instance in the one script: roof (boards with weight poles / bark slabs / canvas patch), doorway (open / cloth flap / plank door, visual only), porch on two posts, one wattle repair panel. Unowned home-yard huts may take a variant **in place**; no home-yard hut moves.
- Build quality the poorest in the camp; `M_Camp_*` on kit textures, rules of `Camp/CLAUDE.md`; kit materials never edited; kit props size- and triangle-checked.
- Doorways 2.1 × 1 m, steps under 0.3 m, on the NavMesh, lanes at least 1.5 m or closed with boards. Every room keeps an inactive, ownerless `RestrictedArea` like today's shells.
- Night lights (fire, lantern) with `ClockNightLight`.
- Ownership: `TentCamp` stays hand-owned. A new generated prefab is placed by a place command as `PlayersZone/EastCourt`; one Blender script is the only source of sizes and of each piece's first pose. Built as **pieces the user can move, turn or switch off** (`EastCourt/Pieces/<name>`); a rerun of the place command keeps a piece moved by hand.
- Two pauses: after the concept pack; after the first build is captured by day and at 23:00 in Play. Then rebake (`StartBakingSurfaces`, check for a `... 1.asset`) and save.
- The ground as data in `camp-ground.json` (a zone `east-court`, worn lines from the built doorways, spots, clutter anchors by piece path, decal routes), laid by the existing tools in order (paint → scatter → decals), hand edits captured before every ground run, nothing changed outside the plot.

**Ask First:** any image or Meshy generation (cost and plan first); moving `Flag_3`, `Flag_4`, any other `Camp/WallRun` piece, a mafia hut or its tarp bay; touching `MafiaQuarters`; a triangle budget over 60,000 for the court's new pieces; a terrain height change; a new terrain layer, grass mesh, clutter mesh or decal texture, or raising a cap.

**Never:** loot, locks, owners, new NPCs, routines, dialogue or quests for the court; the west rows and Wretches' Corner; moving or re-dressing home-yard huts (`HomeYardDresser`, `HutLanes`); `generate_image` / OpenRouter; editing `hand-edits.json`, `camp-ground-edits.bin` or `camp-clutter-edits.json` by hand; the URP Decal feature; colliders on clutter; hand-placed pieces under `CampGroundClutter` / `CampGroundDecals`.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| First place run | Court as today | Listed huts and wall pieces removed, `EastCourt` placed, kept singles untouched | One undo step, no save, no bake |
| Rerun | Court placed | Same poses, no duplicates, no new assets | N/A |
| Piece moved by hand, then rerun | A piece under `Pieces` moved | Piece stays where the user put it | N/A |
| Model, parts file or material missing | Bad input | Nothing in the scene changes | Error naming what is missing |
| Hut builder rerun | Existing shells | Existing prefabs and their scene overrides (`RestrictedArea` owners) unchanged | Stops before saving on a bad model |
| Hidden passage | Player walks behind the tarp | Player crosses; agents do not path through | Not Walkable volume |
| Ground rerun | Same data and scene | Identical paint, grass, clutter, decals | Refuses on uncaptured hand edits |
| Clutter anchor path gone | A piece renamed or removed | Rest placed | Warning |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Art/Environment/Camp/models/worker hut/Source~/build_worker_hut.py` -- the shell script (`VARIANTS`); source of the one-wood board mapping to reuse
- `Assets/_Game/Editor/World/WorkerHutKitBuilder.cs` -- builds `Prefabs/World/Huts/*` (colliders, weight poles, `RestrictedArea`)
- `Assets/_Game/Art/Environment/Camp/models/guard post/Source~/build_guard_post.py`, `Assets/_Game/Editor/World/GuardPostBuilder.cs`, `Assets/Tests/EditMode/GuardPostPrefabTests.cs` -- the movable-pieces model to copy
- `Assets/_Game/Editor/World/HomeYardDresser.cs`, `WorkerHutRollout.cs` -- depend on hut names and variants; must keep working
- `docs/World/Areas/area-001/camp-ground.json` -- ground data (`starting-corner` stops at z 26)
- `Camp/WallRun` (scene) -- hand-placed kit log wall between the square and the court

## Tasks & Acceptance

**Execution (phase 1):**
- [x] `Assets/_Game/Art/Artworks/Starting area/Camp/East court/refs/` -- seven captures T1–T7 with massing shapes, nothing saved in the scene -- inputs for the artworks
- [x] `Assets/_Game/Art/Environment/Camp/EAST_COURT_CONCEPTS.md` -- place, questions, how to generate, template, views, build brief, empty verdict log; pointer in `Camp/CLAUDE.md` -- the concept pack
- [x] **Pause:** the user generates and judges the artworks; verdicts, pipeline and piece list agreed

**Execution (phase 2):**
- [x] `Assets/_Game/Art/Environment/Camp/models/east court/Source~/build_east_court.py` -- models, parts file, pieces -- only source of sizes
- [x] `Assets/_Game/Editor/World/EastCourtBuilder.cs` -- prefab builder and `Tools/World/Place Area 1 East Court` -- placement
- [x] `Assets/Tests/EditMode/EastCourtPrefabTests.cs` -- doorways, pieces, lights, lanes, malformed parts file -- the matrix
- [x] `docs/World/Areas/area-001/camp-ground.json` -- zone, lines, spots, anchors, routes; then paint, scatter, decals -- the ground
- [x] Scene run, rebake, captures by day and at 23:00, **pause**, play test, docs (`Prefabs/World/EastCourt/CLAUDE.md`, `Editor/World/CLAUDE.md`, `STARTING_TOWN.md`, `Huts/CLAUDE.md`, root index)

**Acceptance Criteria:**
- Given the built court, when the player walks from the square's `Flag_3` to the court fire, then the path is under 12 m and passes the gateway.
- Given the built court, when standing at the north entrance, then the ruins ridge shows over the roofs to the north-east.
- Given 23:00 in Play, when looking from the square through the gateway, then the court's fire and lantern are lit and nothing else is.

## Verification

**Commands:**
- Unity EditMode tests `EastCourtPrefabTests`, `WorkerHutRolloutRulesTests`, `CampGroundRulesTests`, `CampClutterRulesTests`, `CampDecalRulesTests` -- expected: pass
- `python Tools/World/area_views.py check` -- expected: S1, S2, S6, S9 clear

**Manual checks:**
- Top-down capture: no worn line or decal through a wall; every lane 1.5 m or closed.

## Spec Change Log

- 2026-12-08, phase 1: seven captures T1–T7 with massing shapes (nothing saved in the scene; T1 and T6 retaken once)
  and `EAST_COURT_CONCEPTS.md`. The bunkhouse holds five pallets, not six: two doors leave room for two on the east
  wall. The twin hut's roof and the long hut's stand 0.8 m apart: the gap is closed in the brief. Paused for the
  user's artworks.
- 2026-12-08, phase 2: artworks generated through Meshy at the user's request (63 credits), all seven kept. Built as
  22 movable pieces (about 21,000 triangles) with its ground. Deviations: seven buildings, not nine (the agreed
  build plan); the twin hut's east door on the north wall (a south door was shut in by the long hut, found by a
  NavMesh path, not by the prefab test); gateway clear way about 2.2 m (`Flag_3` not moved); fire light over the pot.
  At the second pause the user asked for real floor beds in the shed and a real door on `worker-hut-13` (the
  frozen block's "Never: owners/loot/NPCs" stands: beds and door have no owner), and moved the bunkhouse 0.47 m
  west; the script and the ground lines took that pose.
- Not done: the hut-family variants for the home yard (follow-up); `area_views.py check` could not run on this
  machine's Python (numpy / UnityPy missing): the terrain is unchanged and S1 was checked by eye in T2 built. The
  review was done inline, not through the three review subagents. `CampDecalRulesTests` now lists the court's
  closed route.
