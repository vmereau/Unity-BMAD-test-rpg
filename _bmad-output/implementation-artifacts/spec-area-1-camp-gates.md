---
title: 'Area 1 camp gates: concept pack, then six generated gateways'
type: 'feature'
created: '2026-12-21'
status: 'done'
baseline_commit: 'c38e821c'
context:
  - '{project-root}/Assets/_Game/Prefabs/World/DockGate/CLAUDE.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/GUARD_POST_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/GROUND_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
  - '{project-root}/docs/World/Areas/area-001/spatial-design.md'
  - '{project-root}/Assets/_Game/Art/ART_DIRECTION.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Six of the camp's eight ways through the palisade are graybox (posts, a lintel, flat boards) or bare gaps: the arrival gate, the compound gate, the fort gate, the fields gate, the quarry gap and the wood gap. Only the dock and wilderness gates are built. Each should read as the same Company wall, worn by the people who use it.

**Approach:** Two phases. First a concept pack: captures of the six sites with temporary massing shapes, image-to-image prompts and a build brief, then a pause while the artworks are generated (Claude in Chrome on Tripo Studio, after the views and cost are given) and judged. Then the build: the dock gate's script made a library parameterised by width and height, six generated prefabs in movable pieces, placed by their owning tools.

## Boundaries & Constraints

**Always:**
- Plan (agreed 2026-12-21, world x, z):
  - **Arrival** between the towers (−41.3, 33.6) / (−35.5, 39), under the Camp Edge root `CampEdge/ArrivalGate`: two log watch towers with plank platforms, breastwork and a shingle cap (platforms not reachable), a plank gangway between them with the Company flag, iron-strapped leaves standing open, a notice post, a torch basket on each tower.
  - **Compound** (−41, 57), 5 m: cart leaves with a drop bar on hooks, fender stones at the post feet, a lantern on a gallows arm, empty crates inside.
  - **Fort** `ramp-gate` (−6.9, −51, yaw 82.4), 5.5 m on the 15° ramp: squared posts, studded leaves cut to the slope, a pointed top, a torch bracket on each post.
  - **Fields** `fields-gate` (−14.37, −48.57, yaw 105.3), 5.17 m: low, no leaves; a wattle hurdle leaning open, a sheaf on the lintel, a tool rack, a water trough clear of `Spot_BarnGuard_Gate`.
  - **Quarry**, new layout `quarry-gate` in the gap (57.23, −2.9)–(56.1, −8.6): rough-split posts propped with quarry stone, a toll bar lifted aside on forked posts (no leaves), chalk tallies, a bucket. `TollGate_Quarry` and `Spot_RacketGuard_QuarryGate` stay where they are and clear.
  - **Wood**, new layout `wood-gate` in the gap (−50.3, 2.6)–(−51.3, 8.6): unbarked logs, a forked-trunk lintel, one sapling leaf opening uphill (outside), a chopping block with an axe, a horn on a peg, trimmed poles.
- Every gate is pieces under `<Root>/Pieces/<name>` (`Gateway`, each leaf / bar / hurdle, each detail), each modelled round its own origin, its meshes, colliders, Not Walkable volumes and lights its children; a pose saved through the Hand Edits window wins over the script's.
- One script `models/camp gates/Source~/build_camp_gates.py` is the only source of sizes and first poses; it loads the dock gate's script as a library (the dock and wilderness gates come out unchanged). Round logs on `M_Camp_PalisadeLog`, the rest on `M_Camp_*`; kit materials never edited.
- Night lights (`ClockNightLight`): arrival torch baskets, compound lantern, fort torches. Quarry, wood and fields stay dark.
- Openings at least the graybox width and 3.2 m under any lintel; carts and the arrival lanes pass; the walk to the farm, the quarry road, the wood road and the Dock Guard's patrol still path. No platform or top gives a way over the palisade. Nothing new taller than the towers west of the arrival gate; S2 and S5 stay clear.
- Ground as data in `camp-ground.json`: one small zone per gate (≈ 8 × 8 m; stony at the Company gates, trodden at the workers'), a worn line through each opening, grass at post feet, clutter anchors on piece paths (stone dust at the quarry, bark at the wood gate, straw at the fields), ruts at compound and fort, prints elsewhere; laid paint → scatter → decals after the build, hand edits captured first.
- Two pauses: after the concept pack; after the first build is captured by day and at 23:00 in Play. Rebake the NavMesh (`StartBakingSurfaces`, check for a `... 1.asset`), save the scene.

**Ask First:** Any image generation (views and Tripo cost first). Moving a palisade line, tower, toll zone, spot or waypoint. Terrain changes beyond seating the posts. More than 35,000 triangles for the six gates. A new terrain layer, grass mesh, clutter mesh or decal texture; raising a cap.

**Never:** Gates that open or shut, locks, toll gameplay, new NPCs or routines, dialogue (later specs). Changing the dock or wilderness gate's look. `generate_image` / OpenRouter. Hand-placed art in a tool-owned root; editing `hand-edits.json`, `camp-ground-edits.bin` or `camp-clutter-edits.json` by hand. The URP Decal feature. Colliders on clutter.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| First run | Prefabs present | Graybox posts / leaves / towers replaced by the six prefabs at their layout poses | N/A |
| Rerun | Already built | Same poses, no duplicates, no new assets | N/A |
| Prefab or parts file missing / malformed | Any gate | That gate falls back to its graybox (or gap); others build | Error names the file |
| Piece moved by hand and saved | Hand Edits window | Next Sites / Camp Edge run keeps the moved pose | N/A |
| Stale graybox rows in `hand-edits.json` | `CompoundGate/Post_*` etc. | Generated root seated anyway; rows listed for the user to untick | Warning |
| Ground rerun | Paint / scatter / decals twice | Identical; litter follows a moved piece, worn lines do not | Uncaptured hand edits: run refuses |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Art/Environment/Camp/models/dock gate/Source~/build_dock_gate.py` -- gateway + leaf modelling; module constants to lift into parameters
- `Assets/_Game/Editor/World/DockGateBuilder.cs` -- `Kit` per prefab, parts validation, colliders / Not Walkable / fire light
- `Assets/_Game/Editor/World/GuardPostBuilder.cs`, `models/guard post/Source~/build_guard_post.py` -- pieces model (`piece` / `end_piece`, `BuildPiece`, `Seat`)
- `Assets/_Game/Editor/World/Area1SitesBuilder.cs` -- places dock / wilderness prefabs; graybox `BuildGate` for compound and ramp / fields
- `Assets/_Game/Editor/World/Area1CampInterior.cs:331` -- graybox `BuildGate` (fallback)
- `Assets/_Game/Editor/World/Area1BlockoutBuilder.cs:384` -- Camp Edge `BuildArrivalGate` (towers)
- `docs/World/Areas/area-001/layout.json` -- gate features; `camp-ground.json` -- ground data

## Tasks & Acceptance

**Execution:**
- [x] `StartingTown.unity` (nothing saved) -- hide the graybox gates, add massing shapes, 8 captures 1920 × 1080 under a temporary sun, reload unsaved
- [x] `Assets/_Game/Art/Artworks/Starting area/Camp/Gates/refs/` -- `A1 arrival from the road` (look-setting), `A2 compound from the delivery road`, `A3 fort gate up the ramp`, `A4 fields gate from the farm path`, `A5 quarry gate from the road`, `A6 wood gate from the wood road`, `A7 ramp gates overview`, `A8 arrival at night`
- [x] `Assets/_Game/Art/Environment/Camp/GATES_CONCEPTS.md` -- story, questions, template, views, build brief, verdict log; pointer in `Camp/CLAUDE.md` -- **pause for artworks (Tripo via Chrome) and verdict**
- [x] `models/camp gates/Source~/build_camp_gates.py` (+ library change in `build_dock_gate.py`, dock and wilderness outputs byte-identical in sizes) -- six FBX + parts files with pieces
- [x] `Assets/_Game/Editor/World/CampGatesBuilder.cs` -- `Tools/World/Build Camp Gate Prefabs` → `Prefabs/World/CampGates/*.prefab`
- [x] `Area1SitesBuilder.cs`, `Area1BlockoutBuilder.cs`, `layout.json` -- Sites seats compound, ramp, fields, quarry, wood; Camp Edge seats arrival; graybox fallback kept
- [x] `Assets/Tests/EditMode/CampGatesPrefabTests.cs` -- openings clear, pieces where the parts file says with their own meshes / colliders / bake modifiers, lights carry `ClockNightLight`, toll zone and barn guard spot clear, malformed parts refused
- [x] `StartingTown.unity` -- Camp Edge + Sites runs, rebake; `camp-ground.json` + paint / scatter / decals; captures by day and A8 at 23:00 in Play; **pause**; play test
- [x] `Prefabs/World/CampGates/CLAUDE.md`, `GATES_CONCEPTS.md` (*As built*), `GROUND_CONCEPTS.md`, `Editor/World/CLAUDE.md`, `DockGate/CLAUDE.md`, `STARTING_TOWN.md`, root index, `deferred-work.md`

**Acceptance Criteria:**
- Given the built camp, when an agent paths from the square to the farm, the quarry floor, the wood camp and out the arrival road, then each path passes through its gate.
- Given night in Play, when looking from the square toward the arrival gate, then its torch baskets burn and the workers' gates are dark.
- Given the arrival sequence, when it plays, then the guards stand at their spots and the escort lanes pass the leaves.

## Spec Change Log

- **Phase 1 (2026-12-21):** concept pack `GATES_CONCEPTS.md`, captures A1–A8; eight artworks generated by Claude on
  Tripo Studio (Chrome, Nano Banana Pro), 0 credits; all kept by the user. Decisions: quarry gate without a lintel,
  one torch basket per arrival tower, build plan agreed.
- **Phase 2 deviations:** `build_dock_gate.py` unchanged (borrowed through `runpy`, no `GateSpec`); one model and
  parts file for the six gates (`CampGates.fbx` / `.json`) instead of six; fort leaves open inward; stony spots
  instead of stony zones; the fields-gate straw anchor places nothing.
- **Ask First, granted:** clutter `MAX_TOTAL` 1,130 → 1,200 and caps raised (stone 410, pebble 575, rubble 23, chips
  32, bark 32); `MAX_DECALS` 248 → 262 ("Raise both"). `Spot_ArrivalGuard_Right` moved 0.35 m off the north tower
  ("Move it, go on").
- **Checks:** EditMode `CampGatesPrefabTests` 7/7 and the ground / guard post / dock gate / Stoneworks / fort walls
  suites pass; walker through every opening; night lights checked in Play at 23:00. NavMesh paths to the quarry
  floor and wood camp take other openings (AC partly met; logged in `deferred-work.md`).
- **Files not named in a task:** `Area1CampInterior.cs` (`BuildCompoundGateLeanTo`), `CampClutterRules.cs`,
  `CampDecalRules.cs`, `camp-clutter-edits.json`, `camp-ground-edits.bin`, `StartingTownTerrain.asset`,
  `NavMesh-Terrain_StartingArea.asset`, `Palisade.asset`, `Prefabs/CLAUDE.md`, `Camp/CLAUDE.md`, `GROUND_CONCEPTS.md`.

## Design Notes

The dock gate's constants become a `GateSpec` (width, clear height, post tops, leaf size and swing, seed) passed to `DockGate`; its own defaults reproduce today's values so `DockGate.json` / `WildernessGate.json` do not change. Arrival stays under Camp Edge because the towers close the ring there; the other five are Sites roots.

## Verification

**Commands:**
- EditMode tests `CampGatesPrefabTests`, `DockGateTests`, `GangHousePrefabTests`, `CampGroundRulesTests`, `CampClutterRulesTests`, `CampDecalRulesTests` -- all pass, no `error CS` in the console

**Manual checks:**
- Top-down and per-gate captures beside the artworks; `read_console` clean after each tool run
