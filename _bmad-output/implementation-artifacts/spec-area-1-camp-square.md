---
title: 'Area 1 camp square: concept pack, then stage, flags, inner gate and east wall'
type: 'feature'
created: '2026-12-27'
status: 'done'
baseline_commit: '0dc05615d467e37dda3ac3ae8948e09d1c7ec0ab'
context:
  - '{project-root}/Assets/_Game/Art/Environment/Camp/SQUARE_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Prefabs/World/CampGates/CLAUDE.md'
  - '{project-root}/Assets/_Game/Prefabs/World/EastCourt/CLAUDE.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/GROUND_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
  - '{project-root}/docs/World/Areas/area-001/spatial-design.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The camp square still shows graybox: flat red slabs for flags, square posts and boxes on the stage, a kit gate over leftover graybox leaves, guard hut and brazier, and a kit log wall towards the East Court. It is also very heavy: about 2.2 million triangles at full detail (stage floor 687,000, log wall 955,000, one crate 292,000). Playtest note 2026-12-27 / 8.

**Approach:** Two phases. First a concept pack: captures of the site with temporary massing shapes, image-to-image prompts and a build brief, then a pause while the artworks are generated (Tripo Studio, Claude in Chrome, once the cost is given and agreed) and the user judges them. Then the build, from script-built Blender models in movable pieces and light kit props.

## Boundaries & Constraints

**Always:**
- Plan (agreed 2026-12-27, "Add the east side"; sizes in `SQUARE_CONCEPTS.md` → *Build brief*):
  - **Stage** where it stands, deck 6.1 m square at y 1.55: plank deck on log posts, plank skirt, wide steps facing the inner gate, a rail on the north and east sides, a pillory, a chain post, a banner, a torch basket on each corner post.
  - **Flags:** worn dark-red cloth on rough poles at the seven existing places.
  - **Inner gate** at (0, 9): the camp's best-made timber gate, two plank leaves standing open on the Company side, fender stones, a drop bar, a guard's shelter, a fire basket, a torch on the west post.
  - **East side:** the log wall towards the East Court on its present line, its gateway unchanged, the cart with a covered load, three plank crates, two barrels, a stack of firewood.
- Kept: the cobbled Company road, the signpost, sightlines S2 (square to arrival gate) and S6 (square to fort tower), the East Court's wheel pole.
- The arrival scene plays as before: `WardenStageSpot`, `TamStageSpot`, `WatchSpot` and both escort lanes clear. The Warden's day place (−3, 12) clear. Night patrol waypoint `WP_2_Square` on the deck reachable.
- Pieces the user can move by hand; one script is the only source of sizes and first poses. `M_Camp_*` materials, kit materials never edited. Night lights with `ClockNightLight`.
- Ground as data in `camp-ground.json`, laid by the existing tools (paint, scatter, decals), hand edits captured first.
- Two pauses: after the concept pack; after the first build is captured by day and at 23:00 in Play. Rebake the NavMesh, save the scene.

**Ask First:** Any image generation (views and cost first). Moving a spot, lane, waypoint, flag or the wall's line. Terrain changes. More than 40,000 triangles in all. A new terrain layer, clutter mesh or decal texture; raising a cap.

**Never:** Gates that open or shut, locks, new NPCs or routines, dialogue, quests. Other areas. `generate_image` / OpenRouter. An unseen collider closing a gap. Hand-placed art in a tool-owned root; editing `hand-edits.json`, `camp-ground-edits.bin` or `camp-clutter-edits.json` by hand. The URP Decal feature. Colliders on clutter.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| First run | Prefab present | Graybox and kit pieces replaced, the square stood at its poses | N/A |
| Rerun | Already placed | Same poses, no duplicates, no new assets | N/A |
| Model or parts file missing / malformed | Any | Nothing changes in the scene | Error names the file |
| Sites run after the build | `CampCentre`, `InnerGate` rebuilt | The graybox stage and gate do not come back | N/A |
| Piece moved by hand, place rerun | Moved pose | The piece stays where it was put | N/A |
| Arrival scene | New game | Warden, Tam and the player's escort reach their places | N/A |
| Ground rerun | Paint / scatter / decals twice | Identical; litter follows a moved piece | Uncaptured hand edits: run refuses |

</frozen-after-approval>

## Code Map

- `Editor/World/Area1TentCamp.cs` `BuildCampCentre` -- graybox stage and flags (Sites)
- `Editor/World/Area1CampInterior.cs` `BuildInnerGate` -- graybox leaves, guard hut, brazier (Sites)
- `Editor/World/CampSmallSites.cs` `FlagPoles`, `Pillory` -- the finish models hung on the graybox
- `Editor/World/FireEffectBuilder.cs` `STAGE_TORCHES` -- fires on the hand-placed deck `Camp/CampCentre/StageKit`
- `Editor/World/EastCourtBuilder.cs` `WALL_RUN` -- its place command refuses to run without `/Camp/WallRun`
- `models/camp gates/Source~/build_camp_gates.py`, `CampGatesBuilder.cs` -- gateway, leaves, torches to reuse
- `docs/World/Areas/area-001/camp-marks.json` -- the East Court's painted wheel is on `SM_Wall_A (3)`; the signpost

## Tasks & Acceptance

**Phase 1:**
- [x] `StartingTown.unity` (nothing saved) -- massing shapes, seven captures 1920 × 1080, scene reloaded
- [x] `Art/Artworks/Starting area/Camp/Square/refs/` -- Q1–Q7
- [x] `Art/Environment/Camp/SQUARE_CONCEPTS.md` -- story, questions, prompts, build brief, verdict log; pointer in `Camp/CLAUDE.md`
- [x] Artworks Q1–Q7 generated (Tripo Studio, 220 credits)
- [x] **Pause:** artworks judged by the user, build plan agreed

**Phase 2:**
- [x] Blender script, parts file, materials; prefab builder, `Build Camp Square Prefab` (37 pieces, 34,591 triangles)
- [x] Place command; Sites leaves the replaced graybox out; fires, painted wheel and flags repointed
- [x] EditMode tests (steps and openings clear, pieces and lights as in the parts file, triangle budget, malformed parts refused)
- [x] Scene run, rebake
- [x] Ground data and its three runs, captures by day and at 23:00 (`Camp/Square/built/`); **pause**: accepted by the user
- [x] Play test of the arrival scene; docs (prefab `CLAUDE.md`, *As built*, `STARTING_TOWN.md`, root index); note 8 closed

**Acceptance Criteria:**
- Given a new game, when the arrival scene plays, then the Warden and Tam stand on the deck and the player is led past it as before.
- Given the built square, when an agent paths from Washing Yard to the Company yard, up the stage's steps, and into the East Court, then each path is complete.
- Given night in Play, when standing in the square, then the stage's four baskets, the gate's torch and the guard's fire basket burn.
- Given the square, when looking at the fort, then the tower's top stands clear above the gate.

## Spec Change Log

- **Done (2026-12-27):** the arrival scene plays through to the hut briefing. `HutLane_R_1` lay under
  the deck, so the right guard climbed the stage on the hut leg: moved to (−6.2, 27.2) with the user's yes, saved and replayed, he walks past it.
- **Ground (2026-12-27):** `keepCobble` added to the ground zones, so the Company road stays as painted. Left out of the brief: boot prints on the steps' line
  (325 of 325 decals used) and straw at the cart (reads as a flat sheet on bare earth).
- **Placed (2026-12-27):** `Area1_Blockout/CampSquare`, hand-owned. The signpost moved 0.6 m north, off the stage's north-east fire basket, and a kit barrel in
  the guard's corner was removed (both announced to the user before). The signpost's pole now has its own Not Walkable box: it no longer stands in the stage's strip.
- **Model (2026-12-27):** the user accepted the look: upright skirt (Q2), split-log wall (Q5) in the darker tone of Q1. The flag pieces hold pole, crossbar and
  cloth together, at the old places and heights. The north rail runs inside its posts, clear of the signpost. The cart got crates under its sheet.
- **Phase 1 (2026-12-27):** the survey found that the Warden stands at the gate by day, and that the whole deck is walkable today.
