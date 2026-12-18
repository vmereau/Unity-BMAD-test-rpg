---
title: 'Area 1 fight pit and lakeside: concept pack, then the lined pit, its gateway and the spots round it'
type: 'feature'
created: '2026-12-17'
status: 'done'
baseline_commit: 'acc6c49b3e53b6d39c1a0c5d2da12339edf88878'
context:
  - '{project-root}/.claude/commands/world/build-site.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/GROUND_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The fight pit is a bare bowl with two grey posts and 16 copies of one rock, and the open ground between it and the lake is empty. It should read as the gang's illegal ring, with the places its night crowd uses.

**Approach:** Two phases. First a concept pack: captures of the site with temporary massing shapes, image-to-image prompts and a build brief, then a pause while the user generates and judges the artworks. Then the build, from existing kit assets and Blender (MCP) models.

## Boundaries & Constraints

**Always:**
- Plan (agreed 2026-12-17, world x, z), built by the gang from skimmed planks, pier piles and rubble, rougher than the boss's house:
  - **Pit** (52.5, 24): the 11 m floor stays clear of props. Floor widened to about 12.4 m at y −0.8, a timber and rubble lining about 1.2 m high at its edge, a ledge about 0.8 m wide on top for the crowd. On the south the garden rocks are the wall: the lining runs up to them and only closes gaps.
  - **Gateway** (52.5, 33): two posts, a heavy lintel, a hurdle gate 2.4 m clear, hurdle wings to the banks, two fire baskets.
  - **Fighters' corner** (46.4, 34.2), back to the bank: canvas lean-to, bench, practice clubs, water butt, bandage table.
  - **Betting table** (54.4, 36.8): plank counter, tally board.
  - **Cheap side**: log seats on the east crest, x about 60, z 20..26.5.
  - **Washing place** (65.2, 31.2), y −1.5: plank steps down the ramp from (64.8, 24.2), a bucket, a rag line.
  - **Crowd's fire** (50, 40.5): fire, a few seats. The rest of the lakeside stays open.
  - **Lookout** (70.2, 18.2), lake side of the path: a seat, a hurdle fence.
- **Removed:** `FightPit/Rock_00..03`, `Rock_09..13`, both `GapPost_*`, the loose pieces of `Camp/Lakeside` in the way, `SM_Barricade_Var5 (2)` and `(5)`. **Kept:** `Rock_04`, `04 (1)`, `04 (2)`, `05..08`; every `EastBank` rock where the user put it; the bench and crate of `Outskirts/EastBarricade`.
- **Walks stay open and on the NavMesh:** tents and gang house to the gateway; the way round the pit (53, 36) → (59, 32.6) → (60.8, 31) → (62.3, 26) → (65, 21.4), then the east path to the quarry opening.
- The boss garden stays closed all round. Public ground: no restricted area.
- `M_Camp_*` on kit textures, kit materials never edited, kit props size- and triangle-checked. Fires use `ClockNightLight`. Steps under 0.3 m.
- Hand-owned, built as **pieces the user can move by hand** (`FightPit/Pieces/<name>`) by a generated prefab and a rerunnable place command; one Blender script is the only source of sizes and first poses.
- The user's uncommitted edits (two garden rocks, 18 shore heights) are kept; the sculpt is captured before any terrain change, and again after.
- The ground is data in `camp-ground.json`, laid after the build (paint → scatter → decals), hand edits captured first, nothing changed outside the plot. At most 16 new decals; clutter room for ash, charcoal and straw is taken from the pebble cap, the sum unchanged.
- Two pauses: after the concept pack; after the first build, captured by day and at 23:00 in Play. NavMesh rebaked, scene saved.

**Ask First:** Any image or Meshy generation (plan and cost first). More than 45,000 triangles. Terrain changes outside the pit (radius 7.5 m) and the washing ramp. Moving any other rock, neighbour or lane. A raised decal cap or clutter sum, a new terrain layer, clutter mesh or decal texture.

**Never:** The boss compound. A second way into the garden; the thief's log. NPCs, routines, dialogue, quests, betting or fight gameplay, loot. `generate_image` / OpenRouter. Editing `hand-edits.json`, `camp-ground-edits.bin` or `camp-clutter-edits.json` by hand. URP decals; colliders on clutter.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Place, first run | Prefab and materials present | Listed pieces removed, pit widened, pieces placed | N/A |
| Rerun, one piece moved by hand | Placed | Same poses, no duplicates, the moved piece stays | N/A |
| Model, parts file or material missing | Any | Nothing changes | Error names what is missing |
| Uncaptured sculpt or ground edits | Live differs from capture | The run refuses before changing anything | Names the capture command |
| Piece moved, ground rerun | Any | Grass and anchored litter follow; worn lines do not | N/A |
| Clutter anchor path gone | Piece renamed | The rest is placed | Warning |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Editor/World/GuardPostBuilder.cs`, `BossCompoundBuilder.cs`; `Art/Environment/Camp/models/guard post/Source~/build_guard_post.py` -- pieces model to copy
- `Assets/_Game/Editor/World/EastShoreBuilder.cs`, `CookhouseBuilder.cs` (`LevelGround`) -- live terrain edits by a place command
- `Assets/_Game/Editor/World/Area1TerrainMath.cs` (`FightPit.Offset`) -- the bowl; left as it is, the widening is a captured sculpt
- `docs/World/Areas/area-001/camp-ground.json`, `spatial.json` -- ground data; the lookout as a candidate overlook
- `docs/World/Areas/area-001/hand-edits.json` -- `Barricades/NotWalkable_N` rows follow the barricades' order: list stale rows for the user before the next Sites run

## Tasks & Acceptance

**Execution (phase 1, concept pack):**
- [x] `Assets/_Game/Scenes/StartingTown.unity` -- temporary massing; render F1–F8 at 1920 × 1080 to `Assets/_Game/Art/Artworks/Starting area/Camp/Fight pit/refs/`; reload unsaved
- [x] `Assets/_Game/Art/Environment/Camp/FIGHT_PIT_CONCEPTS.md` -- place, open questions, how to generate, colour table, template, eight views, build and ground brief, empty verdict log
- [x] `Assets/_Game/Art/Environment/Camp/CLAUDE.md`, `docs/World/Areas/area-001/spatial.json` -- pointer; candidate overlook
- [x] **Pause 1** -- artworks judged; pipeline, pieces and ground plan agreed

**Execution (phase 2, build):**
- [x] `Assets/_Game/Art/Environment/Camp/models/fight pit/Source~/build_fight_pit.py` -- pieces, FBX, parts file
- [x] `Assets/_Game/Editor/World/FightPitBuilder.cs`, `Assets/_Game/Prefabs/World/FightPit/` -- build and place commands, prefab, `CLAUDE.md`
- [x] `Assets/Tests/EditMode/FightPitPrefabTests.cs` -- pieces, lights, steps, clear floor and walks, matrix rows
- [x] `Assets/_Game/Scenes/StartingTown.unity`, `docs/World/Areas/area-001/camp-ground.json` -- place, capture, rebake, ground runs, save
- [x] `Assets/_Game/Art/Artworks/Starting area/Camp/Fight pit/built/` -- every view, night view in Play, top-down
- [x] **Pause 2** -- built captures beside the artworks, deviations, how to adjust by hand; then the play test
- [x] Docs -- `STARTING_TOWN.md`, `Editor/World/CLAUDE.md`, `GROUND_CONCEPTS.md`, spatial doc, root index, `deferred-work.md`

**Acceptance Criteria:**
- Given the gateway, when the player walks in, round the floor and out, then no jump is needed and no prop stands on the 11 m floor.
- Given the rebaked NavMesh, when pathing from the tents to the pit, the shelf and the quarry opening, then each path is complete and the last does not cross the pit.
- Given a `CharacterController` holding jump, when it pushes at the garden wall from the lining, the ledge and the east bank, then it never gets in.
- Given 23:00 in Play, when looking from the lakeside, then the gateway baskets and the crowd's fire are lit, and off by day.

## Spec Change Log

- 2026-12-17, phase 1: captures, concepts doc and prompts; the user generated the eight artworks and kept them all. Decided: lining of
  timber and rubble 1.2 m high with a ledge behind it, the garden closed, the east path open with a lookout, the spec kept whole.
- 2026-12-17, phase 2 build: 31 pieces, 39,596 triangles. 64 terrain samples dug. One new material, `M_Camp_RustCloth` (the kit rag read
  maroon). A stone stands under the north post of the boss's stand, which the dig had left over the bank.
- Ground: zones `fight-pit` (47, 20)..(58, 30.5) and `lakeside` (43, 34)..(55, 44), smaller than planned, so that rock-foot litter stays
  within the limits; mud in the middle instead of packed earth. No stony spot at the gateway. Line `pit-wash` added. Clutter caps
  898 -> 899, 894 pieces. Decals 184 -> 200 of 200. Paint and grass changed in no cell outside the plot; one stone was added at (40.8, 62.5).
- Checks: 324 held-jump tries from standable spots near the garden, none in; tents to pit, shelf and quarry complete, the last not
  through the pit; lights 0 of 4 at 8:00, 4 of 4 at 23:00. The walks used the edit-mode harness, not the player in Play.
- 2026-12-17, pause 2: the user accepted the build and deleted `EastBank/GardenWalls`: **no invisible walls in the game**. This replaces the
  acceptance criterion that a held jump never gets into the garden. The walls are gone from `east-shore.json`, `EastShoreBuilder`,
  `EastShoreRules` and their tests too, so a rerun does not bring them back.
- 2026-12-17, the user's own edits after the build, all kept: the east bank sculpted, five log seats and the stump lowered, four rocks added
  and others moved in `Garden_North`, `CampEdge/ShoreRail` deleted. Sculpt captured, NavMesh rebaked, ground laid again (894 pieces, 200 decals).
- Review (blind, edge cases, acceptance), patched: colliders that stood over what is visible (hurdles on a slope, the tally board, a log seat
  moved through its child); Sites and the Hand Edits scan refused once no loose barricade was left; a rebuild of the prefab lost hand poses;
  a rerun of Place could delete the user's props by name; capture before the dig; no warning on moved ground; the boss compound's ground
  capture took the pit for ground. Not taken: the dig's angle masks (the floor measures -0.83 across). Pieces live under `FightPit/Ring/Pieces`.
  The matrix's scene rows (place, rerun, moved piece, rebuild) were run by hand in the editor, not as tests.

## Design Notes

The bank rises slowly from radius 5.5 m, so a 1.2 m wall there would stand free: hence the wider floor and the ledge. The lining (1.2 m) is just under the player's jump (1.27 m): the player can climb out, NPCs use the gateway.

## Verification

**Commands:**
- EditMode `FightPitPrefabTests`, `EastShoreRulesTests`, `CampGroundRulesTests`, `CampClutterRulesTests`, `CampDecalRulesTests` -- expected: all pass
- `python Tools/World/area_views.py check` -- expected: no protected sightline newly blocked
- `read_console` after each run -- expected: no errors

**Manual checks (if no CLI):**
- Phase 1: `git status` shows no scene or terrain change made by the captures. Phase 2: `Scenes/StartingTown/NavMesh*` holds no `... 1.asset`.
