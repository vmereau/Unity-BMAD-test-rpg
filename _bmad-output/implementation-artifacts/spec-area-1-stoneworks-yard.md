---
title: 'Area 1 Stoneworks yard: concept pack, then the lodge, stone yard, masons'' row and pen as movable pieces'
type: 'feature'
created: '2026-12-19'
status: 'done'
baseline_commit: 'a5a7e27f'
context:
  - '{project-root}/.claude/commands/world/build-site.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/GROUND_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/STONEWORKS_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The Stoneworks (`Area1_Blockout/WorkshopYard`), the yard workers cross every day inside the quarry opening, is 1,620 triangles of grey boxes with wide empty ground west and south of the lodge. It should read as the Company's working stone yard and join the camp round it.

**Approach:** Two phases. First a concept pack: captures of the site with temporary massing shapes, image-to-image prompts and a build brief, then a pause while the user generates and judges the artworks. Then the build, from existing kit assets and Blender (MCP) models.

## Boundaries & Constraints

**Always:**
- Plan (agreed 2026-12-19, world x, z; ground y 0.6, no cut). Built by masons for themselves from quarry offcuts: better than the huts, plainer than the warehouse, never finished.
  - **Lodge** 12 × 8 m at (34.5, −12.5), moved 1 m west to free the sledge track; the footprint may change again if the surroundings need it. Enterable stone room in the west (doors to the bay and to the stone yard), cutting bay in the east open to the road, east wall unfinished at 1.2 m with a scaffold. Ridge about y 6.
  - **Stone yard** x 22..27.5, z −17..−3: block stacks on bearers, a stone-saw frame, rough blocks.
  - **Sharpening lean-to** against the lodge's west wall: grindstone, quench trough, chisel rack.
  - **Loading bank** against the lodge's south wall, x 32..37, 0.7 m high, and a hand derrick under 4 m at its east end.
  - **Masons' row**: five enterable huts on a stone footing at x 24, 29, 34, 39, 44, z 6.5, gable and door to the yard, a pallet each (places to sleep, no owner). Ridges under y 3.6. **Fire corner** in front, about (36.5, 3.1).
  - **Weighing beam and parked sledge** move south of the road to the sledge track's start, about (43.5, −5); **tool store** (47.9, 5.5) and **tally post** (hut (52.5, 2.5), board, wash trough) stay.
  - **Ox pen** (46.9, −18.3), yaw −59.7: rails, shelter, feed store, trough, tack rail. The animal boxes stay as they are.
- **Kept clear and on the NavMesh:** the quarry road (4 m), the sledge track to the fort's drop zone (2.5 m), the gap between lodge and pen, Gorm's spot, `Spot_RacketGuard_QuarryGate`, `TollGate_Quarry`.
- Doorways 2.1 × 1 m, steps under 0.3 m; props at a palisade under 1.2 m. Public ground: no restricted area.
- `M_Camp_*` and fort stone materials on kit or generated textures, kit materials never edited, kit props size- and triangle-checked. Night lights (fire basket, bay lantern, tally lantern, a candle in the room) use `ClockNightLight`.
- Sites keeps the root. Built as **pieces the user can move by hand** (`WorkshopYard/Pieces/<name>`); one Blender script is the only source of sizes and first poses; a pose saved through the Hand Edits window wins; beds follow the pieces as they stand.
- Stone chips and offcut heaps are modelled into the pieces, not scattered as clutter.
- The ground is data in `camp-ground.json` (a new zone, worn lines, spots, anchors, decal routes), laid after the build (paint → scatter → decals), hand edits captured first, nothing changed outside the plot. `MAX_DECALS` rises from 200 to at most 220.
- Two pauses: after the concept pack; after the first build, captured by day and at 23:00 in Play. NavMesh rebaked, scene saved.

**Ask First:** Any image or Meshy generation (plan and cost first). More than 60,000 triangles. Moving Gorm, the toll gate, a road or the fort side entrance's pieces. Terrain changes. A raised clutter sum, a new terrain layer, clutter mesh or decal texture; more than 220 decals.

**Never:** The animals. Locks, loot, owners, routines, dialogue, quests, a restricted lodge. The rubble tip outside the wall, the fort side entrance, other areas. `generate_image` / OpenRouter. Editing `hand-edits.json`, `camp-ground-edits.bin` or `camp-clutter-edits.json` by hand. URP decals; colliders on clutter; invisible walls.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Sites run, first | Prefab and materials present | Graybox yard replaced by the pieces, animal boxes kept | N/A |
| Rerun | Built | Same poses, no duplicates, no new assets | N/A |
| Piece moved by hand and saved, then rerun | Built | The piece stays; its bed follows it | N/A |
| Model, parts file or material missing | Any | Graybox yard as today | Error names what is missing |
| Uncaptured ground or clutter edits | Live differs from capture | The ground run refuses before changing anything | Names the capture command |
| Piece moved, ground rerun | Any | Grass and anchored litter follow; worn lines and routes do not | N/A |
| Clutter anchor path gone | Piece renamed | The rest is placed | Warning |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Editor/World/Area1Stoneworks.cs`, `Area1SitesBuilder.cs` -- today's graybox yard and its owner; the features `stone-lodge`, `masons-row`, `tally-post`, `ox-pen`, `rubble-tip` of `layout.json`
- `Assets/_Game/Editor/World/GuardPostBuilder.cs`, `FisheryBuilder.cs`; `Art/Environment/Camp/models/guard post/Source~/build_guard_post.py` -- a Sites root seated as movable pieces: the model to copy
- `Assets/_Game/Art/Environment/Camp/models/east court/Source~/` -- hut family on the shell's wood, loaded as a library
- `Assets/_Game/Art/Environment/Fort/` -- generated stone textures and `M_Fort_*` for the lodge's masonry
- `docs/World/Areas/area-001/camp-ground.json` -- no zone covers the plot; `fort-foot` starts at z −19
- `Assets/_Game/Editor/World/CampDecalRules.cs` (`MAX_DECALS`) -- 200, all used

## Tasks & Acceptance

**Execution (phase 1, concept pack):**
- [x] `Assets/_Game/Scenes/StartingTown.unity` -- temporary massing; render Q1–Q7 at 1920 × 1080 to `Assets/_Game/Art/Artworks/Starting area/Camp/Stoneworks/refs/`; reload unsaved -- the inputs of the artworks
- [x] `Assets/_Game/Art/Environment/Camp/STONEWORKS_CONCEPTS.md` -- place, open questions, how to generate, colour table, template, seven views, build and ground brief, empty verdict log
- [x] `Assets/_Game/Art/Environment/Camp/CLAUDE.md` -- pointer to the doc
- [x] **Pause 1** -- artworks judged; pipeline, pieces and ground plan agreed

**Execution (phase 2, build):**
- [x] `Assets/_Game/Art/Environment/Camp/models/stoneworks/Source~/build_stoneworks.py` -- FBX, parts file, `.blend`; every element inside a piece
- [x] `Assets/_Game/Editor/World/StoneworksBuilder.cs`, `Area1SitesBuilder.cs` -- prefab from the parts file, seated by Sites as `WorkshopYard/Pieces`; graybox fallback; beds placed from the huts as they stand
- [x] `Assets/Tests/EditMode/StoneworksPrefabTests.cs` -- doorways, walk surfaces, clear lanes, lights, every piece's pose and children, malformed parts file
- [x] `Assets/_Game/Scenes/StartingTown.unity` -- Sites run, rebake, save
- [x] `docs/World/Areas/area-001/camp-ground.json`, `CampDecalRules.cs` -- the yard's ground data and the cap; capture, paint, scatter, decals; their tests
- [x] `Assets/_Game/Art/Artworks/Starting area/Camp/Stoneworks/built/` -- every view by day, Q7 at 23:00 in Play, a top-down
- [x] **Pause 2** -- built captures beside the artworks, then the play test
- [x] Docs -- *As built*, `Prefabs/World/Stoneworks/CLAUDE.md`, `Editor/World/CLAUDE.md`, `STARTING_TOWN.md`, `GROUND_CONCEPTS.md`, root index, `deferred-work.md`

**Acceptance Criteria:**
- Given the built yard, when an agent paths from the inner gate to the quarry opening, from the opening to the fort's drop zone, and into each hut and the lodge room, then every path is complete.
- Given the built yard at 23:00 in Play, when seen from the road, then only its four lights burn, and all are off by day.
- Given any hut roof or prop, when the player jumps from it, then no palisade can be cleared.

## Spec Change Log

- **2026-12-19, phase 1.** Seven captures Q1–Q7 from temporary massing shapes; the scene was reloaded unsaved (`git status`: no scene, terrain or data change). The planned top-down view was dropped: Q6 from the fort wall is the overview, and a stone yard view (Q4) took its number. The night capture Q7 is lit by day; its prompt turns it to night.
- **2026-12-19, artworks.** Generated by the user with their own tool (no credits spent here), one pass. Verdict: the look is accepted as a first pass; shapes left in placeholder orange are ignored. Verdict log and answers in `STONEWORKS_CONCEPTS.md`.
- **2026-12-19, phase 2 (build, up to pause 2).** User: "Build it". One script on the fishery's helpers, 26 pieces, 49,050 triangles (budget 60,000). Deviations: the prefab's origin is the layout's `stone-lodge` (35.5, −12.5) and the lodge piece stands a metre west of it at (34.5, −12.5), so `layout.json` is unchanged; huts are spaced 5 m from x 23 to 43 (not 24–44) and stand on a 0.25 m footing with a 0.13 m doorstep; beds are the game's `Bed_FloorPallet` as children of each hut in the prefab (no place command: nothing hand-owned needs readying); dressed stone is `M_Fort_DressedNew` (the fort's new stone) through a slot remap, straw `M_Camp_Straw`; rough blocks moved to (22.6, −3.9) to clear the road's lane; the tally hut stands at (51.8, 2.2). The two ox boxes (`Oxen`) and `RubbleTip` stay graybox under the same root. The tests caught a hut doorway under a gable collider (1.7 m clear) and a seat in the road lane; both fixed in the script. Ground: zones `stoneworks` (packed) and `stoneworks-pen` (trodden), seven worn lines, five stony, one mud and four wet spots, three decal routes; `MAX_DECALS` 200 → 220, 218 placed. **Not done: clutter.** Every clutter cap that matters (stone, pebble, chips, ash, charcoal) is full, so a scatter would take pieces from other sites for the new zone; no anchor or area was added and the scatter was not run, pending the user's word on the caps (Ask First). Files not named in a task: `Area1Stoneworks.cs` (`BuildOxen`), `Prefabs/World/Stoneworks/Stoneworks.prefab`, `StartingTown/NavMesh-Terrain_StartingArea.asset`, `camp-ground-edits.bin`, `camp-clutter-edits.json` (float noise from the capture).
- **2026-12-19, pause 2, first answer.** User: "Raise the caps". `clutter.caps` 899 → 1,040 (stone 312 → 360, pebble 444 → 511, rubble 19 → 22, chips 19 → 26, straw 17 → 21, charcoal and ash 31 → 37) and `CampClutterRules.MAX_TOTAL` 900 → 1,050; `CampClutterRulesTests` asserted the old limit through a 950 total and now uses 1,100. Three anchors (`stoneworks-basket` under cover, `stoneworks-pen-shelter`, `stoneworks-feed-store`) and four areas (bay, saw, stacks, bank). Scatter: 894 → 1,026 pieces, none lost anywhere (compared piece by piece), about 120 new on the plot; decals 219 (the basket's ash ring). The fire corner's three log seats became their own pieces (`FireSeat_0..2`, 29 pieces in all): inside the fire piece they widened its bounds and the scatter threw every ash piece onto a seat's collider. NavMesh rebaked.
- **2026-12-20, pause 2, second answer.** User: "Finish it". Play test as a scripted walk (edit-mode `CharacterController` along NavMesh paths from the road): all five huts, the lodge room, the tally hut, the fire, the saw, the stacks' aisle, the bank, the derrick, the weighing beam, the feed store, the sledge and the quarry opening reached without a stall; the pen is Not Walkable by design, the lean-to and the tool store are furniture. Held-jump sweeps (1,104 runs from a 3 m grid, 72 from the roofs): every roof can be climbed, as anywhere in the camp, and none leads over a palisade (the cliff stops the row's roofs at z 8.3). Clutter on the plot lies on the ground (one piece hidden under the bank's ramp); no decal overlaps a floor. Q7 retaken at 23:00 in Play with the litter: four lights on, no new console error. Not walked by hand. Docs written: *As built*, `Prefabs/World/Stoneworks/CLAUDE.md`, `Editor/World/CLAUDE.md` (tool row, ownership, caps, anchor bounds), `STARTING_TOWN.md`, `GROUND_CONCEPTS.md`, `Camp/CLAUDE.md`, `Prefabs/CLAUDE.md`, root `CLAUDE.md`. `spatial.json` unchanged: the yard adds no landmark and blocks no line (`area_views.py check` as before).
- **2026-12-20, review** (one independent reviewer: blind hunt, edge cases, acceptance). Patched: the pen's west rail had a collider of no thickness (a sign slip in the script; both rails are 0.32 m now); the weighing beam's one box over both pans left solid air between them (one box per pan); the pen shelter's four `Post` colliders shared a name (`Post_0..3`); `StoneworksBuilder.CanSeat` now refuses when the model or a slot material is gone, so Sites builds the graybox yard instead of a prefab with nothing drawn; a new test (`EveryBox_HasAThickness_AndItsOwnNameInItsPiece`). Script, prefab, Sites, rebake, scatter (1,026, unchanged) and decals (219) rerun; 72 tests pass. Not taken, logged in `deferred-work.md`: the pen's pose is written in the script and in the layout's `ox-pen` (the ox boxes come from the layout, the rails from the script); the road-lane test uses a straight strip, not the road's line, and no test covers the sledge track; hut doorways measure 0.94 × 2.08 m with the leaf standing open (the walker passes); `Build` remaps the importer before validating (the guard post's pattern); `FisheryBuilder.CanSeat` has the gap fixed here. Deviations the reviewer found unlogged: the sledge is parked by the bay at (31.6, −6.4), not at the track's start; the worn line `stoneworks-sledge-gap` runs 1.5–2.5 m west of the layout's `path-sledge`, its ruts passing the weighing beam's foot. The pen's shelter and feed store stand over 1.2 m at the palisade (roofs at y 2.6–3.1): the held-jump sweep from both found no way over it.

## Verification

**Commands:**
- EditMode `StoneworksPrefabTests`, `CampGroundRulesTests`, `CampClutterRulesTests`, `CampDecalRulesTests` -- expected: all pass, console free of `error CS`
- `python Tools/World/area_views.py check` -- expected: sightlines as before

**Manual checks:**
- `git status` after phase 1 shows no scene, terrain or data change.
- Walk every route in Play; push at walls, rails and the scaffold.
