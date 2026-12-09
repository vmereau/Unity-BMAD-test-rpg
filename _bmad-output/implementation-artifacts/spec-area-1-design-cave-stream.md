---
title: 'Area 1 design pass: the cave stream'
type: 'feature'
created: '2026-12-09'
status: 'done'
baseline_commit: '5370da7855d26b4a6c8d1c6c6fde2fbd2be0ae9b'
context:
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-area-1-design-quarry-road-wilds.md'
  - '{project-root}/.claude/commands/world/design-area.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The spider cave is a box room behind a hole in the scarp, and the wash from the last pass is a dry ditch that stops short of the mouth (the scarp's foot shelf is shaped after it and fills it). Nothing tells the player the cave and the gully belong together, and nothing on the road points to the cave.

**Approach:** Turn the wash into a walkable stream that comes out of the cave, crosses the quarry road at a ford with a plank footbridge, and reaches the lake. Remake the cave's natural lower part (tunnels, chamber) as a stream-carved shell built by a Blender script, and restyle the upper part as an ancient passage on the same walking line. Archive the ancient-civilization design doc and reopen it.

## Boundaries & Constraints

**Always:**
- Stream water is visual only (no `Water` layer, no swim): 0.15–0.5 m deep, pools ≤ 0.9 m (swimming starts at 1.3 m). The bed stays above y −2 except where it enters the lake.
- The streambed is walkable from the mouth to the lake (≤ 35° along the bed), with a dry bank path beside the falls.
- The upper cave keeps its walking line, floors (13 → 20) and exit (129, −88); the drop from the ledge into the chamber stays one-way (a vertical box face).
- Terrain changes go through `wilds.json`, `layout.json` and the terrain tool, then the run order. No hand-painted texture or hand-placed tree.
- No enemy within 25 m of the quarry road. S10–S12 and every `exists` sightline stay clear.

**Ask First:**
- Any Meshy call. Committing or reverting `Core.unity` or `PL_CaveofHiddenTombSettings.lighting` (not this pass's).
- Moving the cave's mouth, the chamber's centre or the quarry road's line.

**Never:**
- Final art, pack dressing inside the cave, cave lights, sound cues, `generate_image`.
- Gothic kit pieces (arches, columns) as the ancient passage's massing in this pass (flat solids only).

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected | Error handling |
|----------|---------------|----------|----------------|
| `stream` entry and `wild-stream` line present | Terrain run | Bed cut to the given heights after the scarp; banks eased; tree-free band | N/A |
| Bed heights count ≠ line points | Terrain run | Stream skipped | Warning naming the id |
| Stream crosses a carved road | Terrain run | Road dips to the ford height, ramps ≤ 10 % each side | N/A |
| Cave shell FBX missing | Sites run | Box tunnels and chamber as today | Warning, build goes on |
| Two terrain runs in a row | Same data | Identical heights and trees | N/A |

</frozen-after-approval>

## Brief (agreed 2026-12-09)

The water that carved the cave: a breadcrumb from the road to the mouth, a walkable bed of rocks, gravel and ankle-to-knee water, and the cave's story told in stone. The ancients' passage never eroded; the stream carved the rock round it and broke into it.

| Upstream from the ford | Beat | At |
|---|---|---|
| 0 m | Ford (road dips ~0.9 m, water across it) + plank footbridge downstream | (95, −24) |
| ~26 m | Pool under knoll 1, gravel bar | (97, −50) |
| ~45 m | Runaway's hollow on the east bank (rats) | (108, −68) |
| ~65 m | The falls: a notch through the foot shelf, bed 7 → 1 m over ~14 m, bank path beside | (112, −88) |
| ~80 m | Reach along the scarp foot: webs over the water | (118, −100) |
| ~93 m | The mouth, water flowing out | (120, −112) |
| −35 m | Stream meets the lake at the night fishing spot | (100, 10) |

Cave: natural passage 4–5 m wide, channel along its south side, gravel bank to walk; chamber ~14 × 12 m round (137, −106), floor 9, spring pool at its back. Ancient part: the ledge room becomes a 2.4 m wide, 5 m tall passage ending at a flat cut edge 4 m over the chamber (a vertical ancient face down to the chamber floor); the chimney ramp is the same passage, tilted, with a rope and timber steps; the exit is a slot in a flat-cut face at the Tooth's foot.

## Spatial program

| Id | Kind | Where | Notes |
|----|------|-------|-------|
| S13 | Sightline, candidate | Ford (95, −24) → the falls (112, −88) | Tested in phase 1; the stream's tree-free band is its corridor |
| Layers | — | Bed −1.6…7.6, plain 0.6, foot shelf 8, cave 8–9, ancient 13→20, scarp top 20, Tooth 32 | Must fail: chamber → ledge |

## Terrain and forest brief

| Feature | Data | Change |
|---|---|---|
| `wild-stream` (replaces `wild-wash`) | line (120,−112) (118,−100) (115,−93) (108,−82) (104,−78) (101,−66) (97,−50) (96,−36) (95,−24) (96,−11) (97,−5) (100,10); `bed` 7.6 7.3 7.0 1.0 0.0 −0.6 −1.0 −0.7 −0.3 −0.9 −1.2 −1.6 | Absolute bed, 5 m wide, banks 30°, applied after scarp and crags (min with the ground); water depth per point |
| `ford` | road `quarry-road`, ramp grade 10 % | The road eases down to the bed |
| Trees | `stream.tree_free` 5 m past the bank top | Clears the bed and banks |
| `wild-footbridge` | point (95, −18), yaw along the stream | Massing only |

## Massing

`Area1_Blockout/Wilds/Stream` (Sites): water ribbons (flat blue, no collider), falls rocks (kit low rock, off the bank path), ford gravel strip, `Footbridge` (1.0 × 9 m deck on posts, light orange-brown). `Area1_Blockout/Cave` (Sites): `Shell` (the Blender shell, grey, mesh collider) replaces `Tunnel_*` and `Chamber`; `SpringPool` and channel water (blue); ancient pieces in a second flat colour (cool grey-blue): `Ledge` (taller), `CutFace` (vertical face under the ledge), `ChimneyFoot_1`, `Chimney`, `Rope` and `TimberSteps` (light orange-brown), `ExitSlot` (cut-face blocks round the exit, replacing the rock ring). Shell source: `Assets/_Game/Art/Environment/Cave/Source~/build_cave_shell.py` → `CaveShell.fbx`, read from `wilds.json`'s `cave` block.

## Code Map

- `docs/World/Areas/area-001/layout.json`, `wilds.json`, `spatial.json` -- stream line, numbers, S13
- `Assets/_Game/Editor/World/Area1WildsRules.cs` -- `Stream` shape after the scarp; tree band; replaces `Wash`
- `Assets/_Game/Editor/World/Area1Wilds.cs` -- `BuildCave` (shell, ancient pieces), `BuildSites` (stream massing)
- `Assets/_Game/Editor/World/Area1TerrainBuilder.cs` -- order of shapes, hole strips (mouth 4 m wide)
- `Assets/Tests/EditMode/Area1WildsRulesTests.cs` -- wash tests become stream tests
- `Assets/_Game/Art/Environment/ANCIENT_CIVILIZATION.md` -- archive v1, reopen

## Tasks & Acceptance

**Phase 1 — plan (HALT):**
- [x] `_bmad-output/archive/ancient-civilization-design-v1.md` + `ANCIENT_CIVILIZATION.md`, `Art/Environment/CLAUDE.md`, root `CLAUDE.md` -- archive whole; live doc: direction open, Hivemind packs allowed as placeholders -- user request
- [x] `layout.json`, `wilds.json`, `spatial.json` -- stream, ford, footbridge, S13 -- data first
- [x] `planner.html` -- refresh from the layout, republish -- user can move things
- [x] this spec -- `area_views.py eye` for S13, the falls and the mouth; plan map

**Phase 2 — build (HALT):**
- [x] `Area1WildsRules.cs` + tests -- stream shape, ford, tree band, matrix rows
- [x] `build_cave_shell.py` → `CaveShell.fbx` -- natural shell with channel and pool
- [x] `Area1Wilds.cs`, `Area1SitesBuilder.cs` -- shell, ancient pieces, stream massing
- [x] `StartingTown.unity` -- run order, chamber spiders out of the pool, rebake
- [x] `Assets/_Game/Art/Artworks/Starting area/Cave stream/views/` -- captures day and 23:00

**Acceptance Criteria:**
- Given the built stream, when the player walks the bed from the lake to the mouth, then they never swim and never need a jump.
- Given the ford, when walking the quarry road, then the water crosses it and the road stays walkable for agents (camp → quarry `PathComplete`).
- Given the chamber, when jump-climbing at the cut face, then the ledge is not reached; dropping from the ledge lands in the chamber.
- Given the mouth seen from 30 m west, then only the mouth and the water show: no shell above ground.

## Phase 1 results (2026-12-09)

Plan map: `docs/World/Areas/area-001/cave-stream-plan.png` (today's ground under the planned stream, cave and S13). `area_views.py check`: every `exists` line unchanged.

| Line / spot | Today | With the plan |
|---|---|---|
| S13 ford → falls (64 m) | blocked by 3 trees | clear: all 3 stand inside the stream's tree-free band (10.5 m from the line) |
| Lake end (100, 10) → falls | 3 trees | clear, same band |
| Ford, eye 1.7 | sees the Tooth, fort tower, camp square, gang house, ruins | unchanged (the dip lowers the eye ~0.9 m at its bottom: to check in the captures) |
| Falls, eye 1.7 | sees only the gang house past the forest; mouth and Tooth hidden by the scarp's foot | a beat, not a view: as planned |

Data written: `wild-stream` replaces `wild-wash` (same line, extended to the mouth), `wild-footbridge` (95.5, −17.5), `wilds.json` `stream` block (bed and depth per point; water surface 7.8 → −1.8, never rising downstream), target `Cave stream falls` and S13 (`candidate`). Depends on unbuilt ground: the falls' target height (today y 4.6 on the shelf's edge) and the ford's dip. Docs: ancient-civilization doc archived (`_bmad-output/archive/ancient-civilization-design-v1.md`) and reopened; references updated in `Art/Environment/CLAUDE.md`, `RUINS_LOOK_TEST.md`, `ART_DIRECTION.md`, `narrative-design.md`, root `CLAUDE.md`. Planner republished (version 1796830480-4859; it loads `layout.json` unless a layout was saved in it since).

## Phase 2 results (2026-12-09)

Built: terrain (stream bed and banks, ford dip, tree band; terrain hash 155593942), Camp Edge, Sites, NavMesh rebaked (same asset name). Captures: `Assets/_Game/Art/Artworks/Starting area/Cave stream/views/` C1–C11b, `_day` (12:00) and `_night` (23:00); interiors lit by a capture-only point light (the cave has no light yet). Plan view of the build: `docs/World/Areas/area-001/cave-stream-built.png`.

| Check | Result |
|---|---|
| `area_views.py check` | every `exists` line clear; S13 ford → falls clear with no clearing assumed; S3 [check] still blocked (as before) |
| Walk lake → chamber (bed, CharacterController) | 24.3 s run / 48.6 s walk, no jump, lowest y −1.79 (water top −2: no swim) |
| Ford road → mouth; footbridge W → E; road across the ford | walk, no jump |
| Ledge drop | lands in the chamber at y 9.03 |
| Chimney exit ↔ slot | 6.7 s / 7.2 s, both ways |
| Jump-climb at the cut face, walls, diagonals (8 held-jump runs) | max y 10.42; ledge at 13: not reached |
| Headroom | ≥ 2.1 m in the tunnel, ≥ 2.13 m at the mouth; slot 5 m |
| NavMesh | road → chamber 114 m, exit → slot 18 m, camp → quarry 201 m, lake → mouth 124 m, road → hollow 47 m: all `PathComplete`; 3 spiders on the NavMesh. Slot → chamber goes round (103 m): the drop has no link, as before |
| EditMode `Area1WildsRulesTests` | 19/19 |

Deviations from the plan:
- Stream line: a point (117.5, −109) added in `layout.json` (the line ran into the scarp foot); 13 bed / depth values.
- Mouth: the shell's floor apron meets the stream bed at 7.6; the terrain hole's upper cells are filled by six stepped rock columns (`Mouth_Fill`) instead of a lintel; the mouth reads as a dark arch with stepped blocks over it (C5).
- `Runaway's hollow` moved 108 → 110.5 (its props floated over the new east bank); the brood-mother marker moved to (133, −107) out of the pool; the chamber spiders moved out of the pool.
- Exit cut blocks stand 0.5 m out of the ground (first build: 1.2 m+, read as walls in C11).
- The ford's long banks lower the road locally (x 80: −0.15 m; x 110: −0.04 m).
- Night exteriors are near black (no light in the region), as elsewhere in the wilds today.

## Checks

`area_views.py check` (every `exists` line unchanged, S13 clear); captures: ford ×2, falls, mouth, tunnel, chamber (looking up at the slot), ledge, exit; walks: lake → mouth, ford → mouth, mouth → chamber, ledge → chamber drop, chamber → ledge jump-climb (must fail); NavMesh: road → chamber, exit → ledge, camp → quarry.

## Sites queue

`cave` (shell fixed here; dress with pack rocks, stalactites, light), `cave-stream` (water material, rocks, sound), `ford-and-footbridge`, plus the earlier wilds queue.

## Verdict log

- 2026-12-09 — Brief agreed: follow the wash line; ford + plank footbridge; Blender shell for the natural cave; tall passage with cut edge, tilted ramp with rope, slot exit at the Tooth. Archive the ancient-civilization doc (direction not final, pack pieces OK as placeholders) in this pass. `Cave stream ref.PNG` goes in with this pass; `Core.unity` and the pack's `.lighting` file are left alone.
- 2026-12-09 — Phase 2 approved as built (captures C1–C11b day and night, checks above); go on with review and docs.

## Spec Change Log

- 2026-12-09 — Phase 1 (plan) and phase 2 (build) as logged above; deviations listed under *Phase 2 results*.
- 2026-12-09 — Review (blind hunter, edge case hunter, acceptance auditor). No intent gap; no loopback. Patched: the box
  fallback's north wall now opens for the slot (it shut the ledge without the FBX; walked exit → slot → drop in a
  temporary fallback build); the fallback mouth link uses the box tunnel's width; `FillMouth` reads only the `Shell`
  collider (the mouth rocks have mesh colliders); the stream runs out round its last point and only cuts there (a 1 m
  sill stood between the bed and the lake); stream paint skips the rock round the passage; ribbons fill the bed where
  the water is ≥ 0.4 m deep (as `wilds.json` says); falls rocks only on the higher (scarp) bank, the west bank walked
  dry past the falls; ford stones a metre clear of the road's edge (they stood in the carriageway); the reader warns
  when the shell's `mouth_floor` misses the stream's first bed or the shell has no block; the Blender script refuses a
  shell without a block, checks `heights` against the tunnel and the channel's points, and a rerun replaces its last
  objects and meshes; dead `MOUTH_LIP_HEIGHT`, `Stream.Length`, `Stream.DepthAt` removed; docs aligned (terrain tool
  paints WetMud / Stony along the stream; footbridge wording). Tests 20/20 (one renamed, one added). Tools rerun
  (terrain hash 455438229), NavMesh rebaked, paths and walks rechecked, C1, C3, C4 and the new C12 (lake end)
  retaken by day and at 23:00, `area_views.py check` unchanged.
- Declared deviations from the brief (kept, approved on sight): the bed fills ground lower than itself inside the line
  (a level walk; the brief said cut only); banks reach 44–55° in two stretches (brief: 30°; deferred); beds and depths
  tuned during the build (falls foot 0.3, (104, −78) 0.3, (101, −66) −0.1, lake end −1.9 with depth 0.1); AC4 checked
  in C6 (from 30 m west only a dark notch at the scarp foot shows, no shell).
- Deferred: `deferred-work.md` → *From spec-area-1-design-cave-stream*.

## Verification

**Commands:**
- `python Tools/World/area_views.py check` -- expected: every `exists` line unchanged, S13 clear
- EditMode `Area1WildsRulesTests` -- expected: pass, console free of `error CS`
