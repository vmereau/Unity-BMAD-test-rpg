---
title: 'Area 1 wilds lake shore: concept pack, then the stream inlet, fishing cove, stele row and banks built'
type: 'feature'
created: '2026-12-10'
status: 'done'
baseline_commit: 'b744cab2969c0c3358e195a5a209c1f5d979a32e'
context:
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
  - '{project-root}/Assets/_Game/Art/ART_DIRECTION.md'
  - '{project-root}/Assets/_Game/Art/Environment/ANCIENT_CIVILIZATION.md'
  - '{project-root}/Assets/_Game/Art/Environment/Wilds/STREAM_CONCEPTS.md'
  - '{project-root}/docs/World/Areas/area-001/spatial-design.md'
  - '{project-root}/.claude/commands/world/build-site.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The lake shore of the quarry road wilds (x 84..140, z −4..22) is a blockout: a flat plain at y 0.6, one even 34° ramp into the lake, a box stele at (120, 8), nine boxes for the night fishing spot at (105, 12) on that ramp, and a stream that stops on a mud sill 2 m short of the lake (bed −1.9, lake −2).

**Approach:** Two phases. First a concept pack: seven captures of the shore with temporary massing shapes, image-to-image prompts and a build brief, then a pause while the user generates and judges the artworks. Then the build: the shore's shape from a terrain rule, the stones and the fishing kit from one Blender script, pack rocks and plants, all as movable pieces built by Sites.

## Boundaries & Constraints

**Always:**
- **The plan** (agreed 2026-12-10). *Inlet:* the stream's last 12 m deepen to about −2.5 and flare from 5 to about 12 m (x 95..105, z 0..14), so the lake enters the mouth; gravel fans either side; the ribbon fades over the inlet, no dry sill. *Fishing cove:* a level gravel shelf at y −1.5 under a 2 m cut bank (x 104..112, z 9..14), hidden from the fort tower; cold fire pit, log seat, rods on forked sticks, creel, wicker trap, a punt under branches. *Stele point:* a rock headland to about y 3.5 with a 2.5 m face over the water (x 115..125, z 5..14); the stele sunk and tilted at its foot, then three or four lower stones in a row into the lake on the bearing of the ruins arch (127, 148), the last tops just out of the water. *Banks:* the arc broken along x 84..140 (undercut earth, two gravel beaches, boulders, ferns, driftwood).
- Shore shapes are data in `wilds.json` read by `Area1WildsRules` (after the frozen base sculpt, with the other wilds shapes), never a hand sculpt; paint by the same rule (Stony beaches, WetMud waterline, Rock point, Grass above).
- Stones: one piece each, the cave's `M_Cave_CutStone` and `M_Cave_Inscription`; a placeholder for the open ancient direction, listed as such in the site file. Timber on camp materials (`M_Camp_*`), kit materials never edited.
- No light: the fishing spot is dark at night.
- Sites owns the roots. Pieces under `Wilds/Stele/Pieces`, `Wilds/FishingSpot/Pieces`, `Wilds/Shore/Pieces` and the stream's `LakeMouth`, each movable and kept through the Hand Edits window. One script is the only source of the modelled pieces' sizes and first poses. Dressing has no collider and is ignored by bakes; stones, boulders and the headland collide.
- The stream bed stays the walk: water under the knee to the inlet, no swim before the lake, proven with the edit-mode walk harness (ford → inlet → cove → stele point and back).
- Run order and checklist of `Editor/World/CLAUDE.md` (capture sculpt and camp ground edits, save and restore the camp's hand paint, Terrain → Camp Edge → Sites → rebake, check for a `... 1.asset`), save the scene.
- Spatial data as candidates: L10 (stele row), S14 (gang balcony → stele), S15 (stele → ruins arch), O7 (stele point).
- Two pauses: after the concept pack; after the first build captured by day and at 23:00 in Play.

**Ask First:** any image or Meshy generation (cost and plan first); more than 40,000 triangles; a terrain change outside x 84..140, z −4..24; moving the stream line, the ford or the footbridge; a pack asset needing a new or converted material; a camp-ground zone, grass details, clutter or decals here; cutting trees for a sight corridor.

**Never:** NPCs, routines, loot, fishing gameplay, quests, sound (later specs); changes to `Game/Water`, `Water.mat` or the lake's bed beyond the inlet; the URP Decal feature; `generate_image` / OpenRouter; editing `hand-edits.json` or `terrain-sculpt-base.bin`; hand-placed art inside a Sites root; answering what the ancients' stones were for in an asset.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| First run | Valid `wilds.json` shore block, model, parts file, materials | Shore shaped and painted; pieces built; no box stele or box fishing spot left | N/A |
| Rerun | Same data and ground | Same heights, poses and names; no duplicates, no new assets | N/A |
| Shore block absent | `wilds.json` without it | Terrain and sites as today (box stele, box fishing spot) | N/A |
| Shore block malformed | Missing or out-of-range number | Shore left unshaped | One warning naming the field |
| Asset missing | No model, parts file, cave material or pack prefab | Graybox for that piece, that dressing skipped | One error naming what is missing |
| Parts file malformed | Wrong shape or version | Graybox, no throw | One error |
| Piece moved by hand | Saved in the Hand Edits window, Sites rerun | Piece keeps its pose | Stale rows listed |
| Walk | Harness, ford → inlet → cove → point → back | Completes without a jump or a swim | Report where it stalls |

</frozen-after-approval>

## Code Map

- `docs/World/Areas/area-001/wilds.json`, `layout.json` -- stream numbers; `wild-stele`, `wild-fishing-spot` points; the new shore block
- `Assets/_Game/Editor/World/Area1WildsRules.cs` -- `Stream` (bed, depth, end run-out), `Height`, `StreamPaint`, `TreeFree`; the shore rule goes here
- `Assets/_Game/Editor/World/Area1TerrainBuilder.cs` -- calls the wilds height, paint and tree rules
- `Assets/_Game/Editor/World/Area1Wilds.cs` -- `BuildSites` (box `Stele`, `FishingSpot`), `BuildStream`, `MeshPiece`, `Dressing`
- `Assets/_Game/Editor/World/StreamLayout.cs`, `StreamWaterMesh.cs` -- `LakeMouth` plan; ribbon and bed ends
- `Assets/_Game/Editor/World/FootbridgeParts.cs` -- model of a parts-file reader
- `Assets/_Game/Art/Environment/Cave/Materials/` -- `M_Cave_CutStone`, `M_Cave_Inscription`
- `Assets/Tests/EditMode/Area1WildsRulesTests.cs`, `StreamTests.cs` -- rule and piece tests

## Tasks & Acceptance

**Execution — phase 1, concept pack:**
- [x] scene, unsaved -- box stele and fishing boxes hidden, massing under one temporary root, terrain shaped in memory to the plan and restored; seven captures B1–B7 to `Assets/_Game/Art/Artworks/Starting area/Lake shore/refs/`
- [x] `Assets/_Game/Art/Environment/Wilds/LAKE_SHORE_CONCEPTS.md` -- place, questions, how to generate, colour table, template, views, build brief, empty verdict log; pointer in `Art/Environment/CLAUDE.md`; **pause**

**Execution — phase 2, build:**
- [x] `wilds.json`, `Area1WildsRules.cs` -- shore block and rule (inlet, shelf, headland, bank relief, paint, tree-free); `Area1WildsRulesTests.cs` -- bounds, absent and malformed block, inlet below the lake, walk depth
- [x] `Assets/_Game/Art/Environment/Wilds/models/lake shore/Source~/build_lake_shore.py` -- stones and fishing kit, FBX + parts file (pieces, colliders, first poses, triangle counts)
- [x] `Assets/_Game/Editor/World/LakeShoreParts.cs`, `Area1Wilds.cs`, `StreamLayout.cs` -- reader; pieces built under the three roots; `LakeMouth` replanned for the inlet; fallbacks of the matrix
- [x] `Assets/Tests/EditMode/LakeShoreTests.cs` -- parts file, every piece where the file says, colliders, malformed file refused
- [x] scene -- Terrain → Camp Edge → Sites → rebake, walk harness, captures by day and at 23:00 in Play to `Lake shore/built/`; **pause**; play test
- [x] docs -- *As built*, `Editor/World/CLAUDE.md`, `STARTING_TOWN.md`, `ANCIENT_CIVILIZATION.md` sites table, `spatial.json` and spatial doc (`area_views.py check`, `map`), `deferred-work.md`

**Acceptance Criteria:**
- Given the built shore in Play at noon, when seen from the footbridge looking north, then stream water runs into lake water with no dry ground between them.
- Given the gang house balcony, when looking east across the lake, then the stele and at least two stones of its row read against the water.
- Given the fishing cove, when viewed from the fort tower's eye (0.8, 26.6, −31), then the shelf and its kit are hidden by the bank.
- Given a Sites rerun, when the scene is compared, then no object under `Wilds/Stele`, `Wilds/FishingSpot`, `Wilds/Shore` or `Stream/Pieces/LakeMouth` has moved.

## Spec Change Log

- 2026-12-10, phase 1: seven captures B1-B7 (1920 x 1080) rendered in edit mode with a temporary sun, on ground
  shaped in memory to the plan (window x 76..150, z -12..35; heights and paint restored from a backup, 0 samples
  differ) with massing under a temporary root; the box stele, the fishing boxes and `LakeMouth` were hidden and the
  ends of the stream's `Bed` and `Water` redraped as temporary copies, all put back. Nothing saved: the scene was
  already marked modified before this pass and was left as it was. Doc: `Art/Environment/Wilds/LAKE_SHORE_CONCEPTS.md`;
  pointer in `Art/Environment/CLAUDE.md`. The shapes used are in the doc's build brief (inlet half width 5 m, not 6:
  at 6 the inlet ate the fishing shelf; headland top 3.7; shelf centre (109.6, 11.4)). Found: the cove shows from the
  camp's lake side (gang house, fishery) and only the fort is screened. Waiting for the artworks.
- 2026-12-10, artworks: generated by the user with their own tool (no Meshy credits); B7 not generated (their limit).
  Verdicts in the concepts doc. Decided by the user: straight slabs (B1), B3 and B7 not regenerated, pipeline as for
  the stream (one Blender script, pieces assembled by Sites), gravel as terrain paint with loose stones.
- 2026-12-10, phase 2: built as planned with these deviations (detail: concepts doc → *As built*). Inlet from
  (98.4, 2) with one point added to the stream on its own line and its last bed values deepened, banks 2.8 m; shelf
  ease 3.2 m; headland top 3.4; west rise moved to (91.5, 4) and raised to a 2.9 m knoll; west beach at z 11.3;
  boulders, driftwood and the fishing kit moved from the brief's places; fire ring of pack stones; stones without
  moss or algae. `StreamLayout.cs` was not changed: `LakeMouth` is left empty by `Area1Wilds.BuildStream` when the
  shore's pieces are built (the shore's own boulders stand at the inlet). The rule's tests are in `LakeShoreTests`,
  not `Area1WildsRulesTests`. Pack rocks lean with the ground (added after the first look: they floated on banks).
  No Ask First item was hit: 31,412 triangles (cap 40,000), terrain changed inside the zone only, stream line, ford
  and footbridge not moved, no new material. Files not named in a task: `Area1TerrainBuilder.cs`, `layout.json`,
  `LakeShore.fbx` / `.json` / `.blend`, `built/` captures, `Palisade.asset`, `StartingTownTerrain.asset`,
  `NavMesh-Terrain_StartingArea.asset`, `terrain-sculpt.bin`, `spatial.json`, `spatial-map.png`.
- 2026-12-10, checks: EditMode `LakeShoreTests`, `Area1WildsRulesTests`, `StreamTests` 33/33; NavMesh rebaked, one
  asset; walk harness road ↔ shelf, shelf ↔ headland top, west beach ↔ knoll, headland → east beach → road all pass;
  `area_views.py check`: S14 and S15 clear. Camp hand paint restored after each terrain run (1 cell outside the
  windows each time). No Play walk as the player by Claude.
- 2026-12-10, second pause: the user accepted the build as it is. **Acceptance criterion 3 (cove hidden from the fort
  tower) is not met and was dropped by the user**: the fire pit and the punt are hidden, the shelf's middle is not;
  fishing at this spot being illegal is not a confirmed design decision, so the "hidden from the fort" line of the
  plan and the word "illegal" no longer bind (layout note, concepts doc and site file reworded). L10, S14, S15, O7
  entered as `exists`, not `candidate`: they are built.
- 2026-12-10, review: done inline by Claude over the diff since the baseline (no subagents: the session does not
  spawn them unasked), so not the three blind reviewers of the workflow. No intent gap or spec loopback. Patched:
  the layout note's "illegal … hidden from the fort". Deferred (`deferred-work.md`): the rock lean's zero-bounds
  case, the test data's own rise height, the footbridge deck snag, the inlet without NavMesh, the plain stones.

## Verification

**Commands:**
- Unity EditMode tests `Area1WildsRulesTests`, `StreamTests`, `LakeShoreTests`, `CaveTests` -- expected: pass, console free of `error CS`
- `python Tools/World/area_views.py check` -- expected: S11, S13 clear; S14, S15 reported

**Manual checks:**
- Captures B1–B7 built beside the artworks, a top-down capture, the harness log, the triangle total.
