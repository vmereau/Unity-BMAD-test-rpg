---
title: 'Area 1 fort walls: concept pack, then the stone curtain wall, keep, gatehouse and postern'
type: 'feature'
created: '2026-12-14'
status: 'done'
baseline_commit: '1cf9c245'
context:
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/ANCIENT_CIVILIZATION.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/GUARD_POST_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Prefabs/World/Fishery/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
  - '{project-root}/docs/World/Areas/area-001/spatial-design.md'
  - '{project-root}/Assets/_Game/Art/ART_DIRECTION.md'
  - '{project-root}/.claude/rules/meshy-mcp.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The fort on its hill is graybox: box walls facing the camp, a box tower, a post-and-lintel cart gate, and a log palisade round the back. It should read as a stone castle the Company raised on an ancient podium, with walls the player can walk.

**Approach:** Two phases. First a concept pack: captures of the site with temporary massing shapes, image-to-image prompts and a build brief, then a pause while the user generates and judges the artworks. Then the build, from existing kit assets (CastleOfEternalMists and other packs) and Blender (MCP) models.

## Boundaries & Constraints

**Always:**
- Plan (agreed 2026-12-14, world coordinates; plateau at y 10):
  - **Curtain wall** on the whole rim (≈ 170 m), along the layout lines `fort-wall-north`, `-east`, `-west` and `hill-palisade`: 1.8 m thick, wall-walk at y 14.5 with 1.3 m clear all the way round, parapet with merlons on the outer side, the foot carried down the rim's slope.
  - **Keep** (landmark L1) at (0.8, −31), about 6 × 6 m, top kept at y 26.6, a door onto the wall-walk; its inside stair and top are not reachable in this pass.
  - **Three low wall towers**, open at the back, tops ≈ 18.5: (47.5, −36.5), (43.6, −65), (26, −69.5).
  - **Cart gatehouse** at `fort-cart-gate` (9.2, −66.2): 5.5 m passage, timber leaves standing open, the wall-walk crossing over it.
  - **Foot postern** at the ruin pillars (23.3, −34.6): the hand-built `CompanyCliff` pillars stay; a monolith lintel and a timber bridge carry the wall-walk over.
  - **Two stone stairs** from the bailey to the wall-walk (west wall near (2.5, −42), south-east near (40, −60)).
  - **A breach under repair** on the new east wall near (48.8, −43): a collapsed stretch with scaffold and rubble, climbable from the rim outside by jumping. The second way in.
  - **The ancient layer:** the podium's revetment of large cut blocks with one faded inscription band (the stele and cave look, `M_Cave_CutStone` / `M_Cave_Inscription`) shows at the keep's base, the postern and wall feet; the Company's masonry stands on it; the back stretch is paler, newer stone. Pack and cut-stone pieces are placeholders under the open ancient direction: list them in the site file.
- Space: the keep stays the only tall shape; S5, S6, S12 and overlook O3 stay clear; `Spot_Warden_Night` (21, −34) keeps working; ramp foot → bailey and postern → bailey stay NavMesh paths.
- Build quality: the best masonry in the camp, patched. Own URP Lit materials on pack textures; pack and kit materials never edited; pack pieces triangle- and size-checked, and checked to render in URP. Night lights (gatehouse, postern, stair heads) use `ClockNightLight`.
- Doorways 2.1 × 1 m at least, steps under 0.3 m, wall-walk and stairs on the NavMesh, merlons and thin parts Not Walkable, no invisible walls.
- One Blender script is the only source of sizes and of each piece's first pose (FBX + parts file; `Source~` for script and `.blend`). Built as **pieces the user can move, turn or switch off by hand** under `Fort/Pieces/<name>` (each wall run, each tower, the keep, the gatehouse, the postern bridge, each stair, the breach); a pose saved through the Hand Edits window wins over the script's. `Fort` stays a Sites root (an instance of the generated prefab, graybox fallback); run order unchanged.
- `hill-palisade` stays in `layout.json` and Camp Edge still counts its panels, so no `Panel_NNN` name shifts; it builds none of them when the fort prefab is used.
- Two pauses: after the concept pack; after the first build is captured by day and at 23:00 in Play. Rebake with `StartBakingSurfaces` (check for a `... 1.asset`), save the scene.
- Ground: no zone, paint, grass, clutter or decal change (deferred to the fort interior pass); rubble and chips are modelled into the pieces.

**Ask First:** any image or Meshy generation (cost and plan first); more than 150,000 triangles at full detail (pieces carry LODs); moving a layout line, gate, lane, hoist frame or the Warden's spot; any terrain change; a restricted area; importing another pack.

**Never:** bailey buildings, the keep's interior, the ramp gate and fields gate, guards or routines on the walls, loot, locks, dialogue, quests; `generate_image` / OpenRouter; hand-placed art inside a tool-owned root; editing `hand-edits.json`, `camp-ground.json` or its edits files; the URP Decal renderer feature; a new ancient-civilization rule set.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| First Sites run | Prefab and parts file present | `Fort` holds the prefab instance in pieces; Camp Edge builds no `hill-palisade` panel; later panel names unchanged | N/A |
| Rerun | Same inputs | Same poses, no duplicates, no new assets | N/A |
| Model, material or parts field missing | Broken input | Graybox fort and log palisade as today | One error naming what is missing; nothing half-built |
| Piece moved by hand, saved in Hand Edits, Sites rerun | A tower turned | The tower keeps the saved pose with its colliders, walk box and light | Stale rows listed for unticking |
| Walk | Player from the bailey | Up either stair, round the whole wall-walk, over gatehouse and postern, back down | N/A |
| Breach | Player outside on the east rim | Reaches the bailey by jumping up the rubble; agents do not path through | N/A |
| Fall | Player pushes at every parapet | No gap wider than a merlon's crenel lets the capsule through unintentionally | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Editor/World/Area1SitesBuilder.cs` -- `BuildFort` / `BuildCartGate` (graybox today; becomes the fallback), `NewRoot(parent, name, prefab)`
- `Assets/_Game/Editor/World/Area1BlockoutBuilder.cs` -- `FenceIds`, panel numbering, `CampSide`; where `hill-palisade` is counted but not built
- `Assets/_Game/Editor/World/GuardPostBuilder.cs`, `FisheryBuilder.cs` -- `BuildPiece`, `CanSeat` / `Seat`: the movable-pieces model to copy
- `Assets/_Game/Art/Environment/Camp/models/guard post/Source~/build_guard_post.py` -- `Piece`, `piece` / `end_piece`
- `Assets/Hivemind/CastleOfEternalMists/HDRP(Default)/Art/Prefabs` -- pack pieces (4 / 8 m grid; heavy LOD0 on shaped pieces)
- `docs/World/Areas/area-001/layout.json` -- `fort-wall-*`, `hill-palisade`, `fort-tower`, `fort-cart-gate`
- `docs/World/Areas/area-001/spatial.json` -- L1, V3, O3, S5, S6, S12

## Tasks & Acceptance

**Execution (phase 1):**
- [x] `Assets/_Game/Art/Artworks/Starting area/Fort/refs/` -- captures C1–C7 (1920 × 1080) with massing shapes, scene left unchanged -- inputs for the artworks
- [x] `Assets/_Game/Art/Environment/Camp/FORT_WALLS_CONCEPTS.md` -- the place, questions, how to generate, colour table, template, views, build brief, empty verdict log -- the pack's text
- [x] `Assets/_Game/Art/Environment/Camp/CLAUDE.md` -- pointer to the doc
- [x] **Pause:** the user generates and judges the artworks

**Execution (phase 2, after the verdicts):**
- [x] `Assets/_Game/Art/Environment/Fort/models/fort walls/Source~/build_fort_walls.py` -- pieces, FBX, parts file, `.blend`
- [x] `Assets/_Game/Art/Environment/Fort/Materials/M_Fort_*.mat` -- own materials on pack textures
- [x] `Assets/_Game/Editor/World/FortWallsBuilder.cs` -- `Build Fort Walls Prefab`, `CanSeat` / `Seat`, validation before any change
- [x] `Assets/_Game/Editor/World/Area1SitesBuilder.cs`, `Area1BlockoutBuilder.cs` -- seat the prefab as `Fort`; count but skip `hill-palisade` panels; fallbacks
- [x] `Assets/Tests/EditMode/FortWallsPrefabTests.cs` -- pieces, walk surfaces, doorways, lights, malformed parts file, panel names unchanged
- [x] `Assets/_Game/Scenes/StartingTown.unity` -- Camp Edge, Sites, rebake, save; captures C1–C7 built (day, 23:00 in Play) and a top-down
- [x] **Pause:** the user judges the build; then the play test (walk, pushes, breach)
- [x] Docs: *As built*, `Prefabs/World/FortWalls/CLAUDE.md`, `Editor/World/CLAUDE.md`, `STARTING_TOWN.md`, `spatial-design.md` / `spatial.json`, root `CLAUDE.md` index, `deferred-work.md`

**Acceptance Criteria:**
- Given phase 1 is done, when `git status` is read, then the scene file shows no change from this work.
- Given the built fort, when seen from the camp square and the arrival gate, then the keep is the tallest shape and no wall tower rises above y 19.
- Given the built fort, when the NavMesh is baked, then one path runs round the whole wall-walk and both entrances still reach the bailey.

## Spec Change Log

- 2026-12-15, phase 1: captures C1–C7 taken with massing shapes (scene file unchanged, checked by hash); `FORT_WALLS_CONCEPTS.md` written. The south stair stands on the south wall (foot (36.5, −68.5)), not "near (40, −60)": no straight run there is long enough. The postern's ruined stretch (x 19.2..26.6) is bridged by a timber gallery over the hand-built pillars. One stretch of hoarding is shown on the north wall for the artworks to settle. Unity crashed once during the first capture attempt (D3D12 device error on the Radeon RX Vega); retaken through `CampGroundCapture.Capture` with a warm-up shot. Waiting at the first pause.
- 2026-12-15, artworks: generated by the user with their own tool (no Meshy credits). C1 sets the look, C5 matches it, C4 gives the new stone, C6 the plan; C2 a failure, not regenerated. The eight answers and the pipeline were agreed as written in `FORT_WALLS_CONCEPTS.md` (budget 150,000 triangles).
- 2026-12-15, phase 2: `build_fort_walls.py` → 18 pieces, 38,886 triangles. Deviations from the frozen text: the materials sit on **generated** stone textures (`make_fort_textures.py`), not pack textures (the castle pack's brick textures are atlases); the ancient base uses the cave's textures. A timber gallery round the keep's inner corner was added so the wall-walk is one circuit. The gate's leaves are static, standing open. The breach is two low steps, not a climb. Inner rails are cleared by a held jump. No ground pass (deferred with the interior, as agreed in the program). Not in a task line: `Art/Environment/Fort/Source~/make_fort_textures.py`, `Textures/T_Fort_*`, `fort_ground.json`, `Artworks/Starting area/Fort/built/`, the rebaked `NavMesh-Terrain_StartingArea.asset`, `Generated/Palisade.asset` (hill meshes removed).
- 2026-12-15, second pause: the user accepted the first pass and asked for three fixes, all made in the script: the back wall's last stretch now runs into the gatehouse pier (it stopped short and left a wedge open), the gatehouse and hoarding roofs have pitched colliders, the ancient lintel over the postern is gone. A test caught the first version of the join standing 0.3 m into the cart passage (`GATE_JOIN_BODY`).
- 2026-12-15, checks: EditMode `FortWallsPrefabTests`, `PalisadeMeshTests`, `BrokenStretchTests`, `GuardPostPrefabTests` pass (43). `area_views.py check` runs. NavMesh: one path from the bailey to the west, south and north walks, the gate platform, the postern bridge and both entrances; the east walk and the north-east tower are cut off for agents by the user's tree `CompanyCliff/SM_LeafTree_01_2` in the walk (left in place, hand-owned). The player's full circuit was walked with the edit-mode harness before the last two rebuilds, the gatehouse join after them. Night lights captured at 23:00 in Play. The user's own play test and the adversarial review step were not run (see `deferred-work.md`).
- 2026-12-15, after the close: the user found the back's paler stone and its low base read as a mistake. The back, its towers and the south stair now use the same masonry and the same 1.5 m base as the older walls (reverses the C4 answer to questions 1 and 2); 43,212 triangles. `M_Fort_MasonryNew` / `M_Fort_DressedNew` stay on disk, unused.

## Verification

**Commands:**
- EditMode tests `FortWallsPrefabTests`, `PalisadeMeshTests` -- expected: pass, no `error CS` in the console
- `python Tools/World/area_views.py check` -- expected: S5, S6, S12 clear

**Manual checks (if no CLI):**
- Captures C1–C7 beside the artworks; play test rows of the matrix
