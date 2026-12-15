---
title: 'Area 1 fort side entrance: concept pack, then the cliff, the cranes and the foot path'
type: 'feature'
created: '2026-12-15'
status: 'done'
baseline_commit: 'cd0e231c'
context:
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/FORT_WALLS_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/GUARD_POST_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Art/Environment/Camp/GROUND_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Prefabs/World/FortWalls/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
  - '{project-root}/docs/World/Areas/area-001/spatial-design.md'
  - '{project-root}/Assets/_Game/Art/ART_DIRECTION.md'
  - '{project-root}/.claude/rules/meshy-mcp.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The fort's north side above the Stoneworks is graybox: a 10 m cliff of bare, stretched terrain, two box cranes (one with a rim frame that leads nowhere) and an undressed foot path to the postern. It should read as a natural rock face the Company hauls stone up, with a foot entrance that belongs to the walls.

**Approach:** Two phases. First a concept pack: captures of the site with the real kit rocks and temporary massing shapes, image-to-image prompts and a build brief, then a pause while the user generates and judges the artworks. Then the build, from existing kit assets (`Assets/Hivemind`) and Blender (MCP) models.

## Boundaries & Constraints

**Always:**
- Plan (agreed 2026-12-15, world coordinates; plateau y 10, yard y 0.5):
  - **Cliff cladding**, x 8..42, z −22..−35: one family of Hivemind rocks over every vertical face (rim face x 28..34, the promontory x 22..28, z −23..−30 on its three sides), the gully x 34..40 as a scree chute, boulders and fallen blocks at the foot. Colliders on the big pieces. The terrain is not sculpted.
  - **Great crane** on the promontory near (25, −26): a treadwheel crane on a timber **landing stage** (plank deck, roller logs, stone sled, two stacks of dressed blocks, pole rail on the open sides), its jib over the north face. Replaces `WorkshopYard/Hoists/Crane_1` and its frame.
  - **Wall hoist** near (31, −34.5) on `Fort/Pieces/Wall_East`: a jib and windlass carried outside the parapet, lifting tubs up cliff and wall. Replaces `Crane_0` and its frame. The wall-walk keeps 1 m clear.
  - **Foot path**, route unchanged, (22, −21) → (12.6, −27) → (20, −33): log and stone risers flush in the slope (the walk stays terrain), a pole rail on the exposed side, a levelled landing at the bend with a **log bench and a cairn**.
  - **Drop zone** in the yard near (25, −21): bearers, waiting blocks, a rope-and-post line, spalls, one cracked block. The old foot-crane spot (37, −25.5) stays clear.
  - **Sentry lean-to and brazier** beside the postern gap, by `Spot_Warden_Night` (21, −34).
  - Small things: ivy and grass on ledges, one dead tree on the rim, seep streaks, a drain spout through the wall base, a lime and mortar corner on the stage, a signal bell on the crane.
  - Night lights with `ClockNightLight`: a lantern at the bend, one on the crane, the brazier; the postern lantern stays.
- Gameplay kept: the NavMesh path yard → postern → bailey and its 1 m lane; the postern gap (6.4 × 4.2 m) open; `Spot_Warden_Night` reachable; steps under 0.3 m; no invisible walls.
- Space: the crane's top stays under the wall-walk parapet (y 16.3); the keep remains the only tall shape; sightlines S5, S6, S12 stay clear.
- Build quality: Company carpentry (warehouse grade) on `M_Camp_*`; rocks keep their kit materials; kit materials never edited; kit pieces size- and triangle-checked.
- One Blender script is the only source of sizes and of each piece's first pose (FBX + parts file, which also lists every kit rock's pose). Built as **pieces the user can move, turn or switch off by hand** under a hand-owned root `Area1_Blockout/FortSideEntrance/Pieces/<name>` (crane, stage, wall hoist, each rail run, each riser flight, bench, cairn, lean-to, brazier, drop zone, each cliff face's rock group), placed by one `Tools/World` place command that keeps a pose changed by hand. Sites builds no graybox `Hoists` while the prefab exists (graybox fallback otherwise); run order unchanged.
- Two pauses: after the concept pack; after the first build is captured by day and at 23:00 in Play. Rebake with `StartBakingSurfaces` (check for a `... 1.asset`), save the scene.
- **The ground as data** in `camp-ground.json`: a new zone `fort-foot` about (8, −35)–(42, −19), a trodden line on the path, stony drop zone and gully, clutter anchors by piece path, boot prints on the path and sledge ruts to the drop zone; laid by the existing tools after the build (paint → scatter → decals), hand edits captured before every ground run, nothing changed outside the plot.

**Ask First:** any image or Meshy generation (cost and plan first); more than 60,000 triangles at full detail; any terrain sculpt; moving a wall piece, the postern bridge, the Warden's spot or a layout line; a restricted area; for the ground: a new terrain layer, grass mesh, clutter mesh or decal texture, raising a cap.

**Never:** the Stoneworks yard's buildings; the hoist as a usable route or lift; NPC routines, loot, locks, dialogue, quests; `generate_image` / OpenRouter; hand-placed art inside a tool-owned root; editing `hand-edits.json`, `camp-ground-edits.bin` or `camp-clutter-edits.json` by hand; the URP Decal renderer feature; colliders on clutter.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| First place run | Prefab and parts file present | `FortSideEntrance` holds the pieces; the graybox `Hoists` are gone | N/A |
| Rerun | Same inputs | Same poses, no duplicates, no new assets | N/A |
| Model, kit rock or parts field missing | Broken input | Nothing changes | One error naming what is missing |
| Piece moved by hand, place command rerun | A rock group or the bench moved | It keeps the hand pose; its light and colliders follow | N/A |
| Sites rerun | Prefab present | No graybox `Hoists`; `FortSideEntrance` untouched | Graybox cranes when the prefab is missing |
| Walk | Player and an agent, yard → bailey | Up the path, through the postern, 1 m lane clear | N/A |
| Ground rerun | Paint, scatter, decals twice | Identical result | Uncaptured hand edits: the run refuses |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Editor/World/Area1Stoneworks.cs` -- `BuildHoists` (graybox cranes from the layout's `fort-hoist`; becomes the fallback)
- `Assets/_Game/Editor/World/GuardPostBuilder.cs`, `CookhouseBuilder.cs` -- `BuildPiece`, place command of a hand-owned build: the models to copy
- `Assets/_Game/Art/Environment/Camp/models/guard post/Source~/build_guard_post.py` -- `Piece`, `piece` / `end_piece`
- `Assets/_Game/Art/Environment/Fort/models/fort walls/Source~/build_fort_walls.py`, `fort_ground.json` -- wall lines, walk height, the hill's ground capture (x −8..56, z −77..−26: the yard side needs a wider capture)
- `Assets/Hivemind/HDRP(Default)/Medieval_Docks/Art/Prefabs/SM_RockCliff_01..04` (1,200–2,000 triangles, 4 LODs), `HDRP/TheMessengerMountain/.../SM_Rock_06..09` -- rock candidates; `CastleOfEternalMists/.../SM_Ivy_*` (5,000–12,000 at LOD0)
- `Area1_Blockout/CompanyCliff`, `Decor` -- hand-placed rocks on the path (kept, the user's)
- `docs/World/Areas/area-001/camp-ground.json`, `spatial.json`, `layout.json` (`fort-hoist`)

## Tasks & Acceptance

**Execution (phase 1):**
- [x] `Assets/_Game/Art/Artworks/Starting area/Fort side entrance/refs/` -- captures P1–P7 (1920 × 1080): real kit rocks on the cliff, massing shapes for the carpentry, scene left unchanged -- inputs for the artworks
- [x] `Assets/_Game/Art/Environment/Camp/FORT_SIDE_ENTRANCE_CONCEPTS.md` -- the place, questions, how to generate, colour table, template, views, build brief, empty verdict log
- [x] `Assets/_Game/Art/Environment/Camp/CLAUDE.md` -- pointer to the doc
- [x] **Pause:** the user generates and judges the artworks

**Execution (phase 2, after the verdicts):**
- [x] `Assets/_Game/Art/Environment/Fort/models/fort side entrance/Source~/build_fort_side_entrance.py` -- pieces, FBX, parts file (with rock poses), `.blend`
- [x] `Assets/_Game/Editor/World/FortSideEntranceBuilder.cs` -- prefab builder and `Place Fort Side Entrance`, validation before any change
- [x] `Assets/_Game/Editor/World/Area1Stoneworks.cs` -- skip the graybox hoists when the prefab exists
- [x] `Assets/Tests/EditMode/FortSideEntrancePrefabTests.cs` -- pieces, colliders, lights, lane and postern clear, crane height, malformed parts file
- [x] `docs/World/Areas/area-001/camp-ground.json` -- zone, line, spots, anchors, routes; then paint, scatter, decals and their tests
- [x] `Assets/_Game/Scenes/StartingTown.unity` -- place, Sites, rebake, ground, save; captures P1–P7 built (day, 23:00 in Play) and a top-down
- [x] **Pause:** the user judges the build; then the play test
- [x] Docs: *As built*, `Prefabs/World/FortSideEntrance/CLAUDE.md`, `Editor/World/CLAUDE.md`, `STARTING_TOWN.md` (the ruin pillars it names are gone), `GROUND_CONCEPTS.md`, `spatial-design.md` / `spatial.json`, root `CLAUDE.md` index, `deferred-work.md`

**Acceptance Criteria:**
- Given phase 1 is done, when `git status` is read, then the scene file shows no change from this work.
- Given the built site, when seen from the Stoneworks yard, then no bare terrain face taller than 1 m shows between x 20 and x 36.
- Given the built site, when the NavMesh is baked, then yard → postern → bailey is one complete path.

## Spec Change Log

- 2026-12-15, phase 1: captures P1–P7 taken through `CampGroundCapture.Capture` with twenty kit rocks placed on the cliff (BanditVillage `SM_Rock_01` / `_02`, TheMessengerMountain `SM_Rock_07`–`09`: the brown-grey stone already on the site; the Medieval_Docks cliff pieces are a different grey, and `SM_Rock_06` / BanditVillage `SM_Rock_04` render black in URP) and massing shapes for the carpentry; the scene was reloaded without saving (not dirty, `Hoists` back). `FORT_SIDE_ENTRANCE_CONCEPTS.md` written. Differences from the frozen plan, for the build plan to settle: the wall hoist stands at x 35.2, not 31 (at x 31 the rim is 5 m out from the wall); the capture rocks alone are 74,120 triangles, over the 60,000 Ask First line, and still leave bare faces. The site file's ruin pillars at the postern are no longer in the scene. Waiting at the first pause.

- **2026-12-15, artworks and build plan.** The user generated P1–P7 with their own tool (no credits spent here). Verdicts in the concepts doc: P2 sets the look, P4 the path, P7 the night; P1's cliff rejected (the capture's rock layout), P3 a failure. The user agreed the eight answers, the pieces list and a budget of 100,000 triangles.
- **2026-12-15, phase 2 first build (before the second pause).** Built: `cliff_cladding.py` (the rock plan, pure Python, from the ground capture `fort_side_ground.json`), `build_fort_side_entrance.py` (20 pieces: 16 carpentry / stone pieces, 8,182 triangles, and four rock groups of 61 kit rocks, 70,748 triangles), `FortSideEntranceBuilder` (capture, prefab, `Tools/World/Place Area 1 Fort Side Entrance`), the tests (68 EditMode tests pass with the fort walls' and the three ground suites). Deviations from the frozen text and the brief:
  - The cliff is clad in the mountain pack's slab rocks (`SM_Rock_07/08/09`, about 1,200 triangles each) laid flat on the steep faces, not big boulders: no LOD copies were needed for the budget.
  - Stage and crane stand on x 24.7 (the promontory's top is x 22.7–26.3, not 22–28); the stage is 4.5 × 5.5 m so its west lane takes the NavMesh.
  - The wall hoist is a post on the ancient base's ledge against the east wall's outer face at (35.1, −35.9), jib over the gully: the wall-walk is 1.2 m wide and could not carry it, and no crenel stands there.
  - The lean-to (1.8 × 1.3 m) and the lime corner stand against the east wall end's north-west face by the postern, not at the brief's (26.9, −32.3), which is inside the wall.
  - Not built: ivy, the dead tree (dropped at the build plan), seep streaks, the drain spout (its wet spot is kept as a seep at (31, −27.6)).
  - The hoist skip is in `Area1SitesBuilder` (one line), not in `Area1Stoneworks`. No Sites run was made: the place command removes `WorkshopYard/Hoists`, and the user's `hand-edits.json` has uncommitted changes.
  - Ground: the clutter caps for stones (260) and pebbles (400) are now reached camp-wide (21 stones and 36 pebbles lie in the new zone); decals 184 of 200. Raising a cap is an Ask First item, left for the pause.

- **2026-12-15, second pause and close.** The user moved the bench, cairn, brazier and lime corner, added a rock, raised the ground a little by the postern, and accepted the build ("fine for now"). After that: rebake (one asset), terrain sculpt captured (3 × 5 samples), ground captured and relaid (782 clutter pieces, 184 decals), edit-mode walk yard → bend → postern → stage lane → bailey without a snag, 23:00 lights checked in Play. The model and the rock plan still sit on the ground capture taken before the user's sculpt. Not done, for the user: a Sites run to exercise the hoist skip; a Play walk by hand; the stone / pebble caps (reached); ivy and seeps. Review: an inline pass by the implementer only (no reviewer subagents were run); `spatial-design.md` / `spatial.json` and `deferred-work.md` not updated. Files not named in a task: `Source~/cliff_cladding.py`, `Source~/fort_side_ground.json`, `Area1SitesBuilder.cs`, `terrain-sculpt.bin`, `camp-ground-edits.bin`, `camp-clutter-edits.json`, `StartingTownTerrain.asset`, the NavMesh asset, `built/` captures, the CLAUDE.md files.

## Verification

**Commands:**
- EditMode tests `FortSideEntrancePrefabTests`, `FortWallsPrefabTests`, `CampGroundRulesTests`, `CampClutterRulesTests`, `CampDecalRulesTests` -- expected: pass, no `error CS` in the console
- `python Tools/World/area_views.py check` (`python`, not `python3`) -- expected: S5, S6, S12 clear

**Manual checks (if no CLI):**
- Captures P1–P7 beside the artworks; play test rows of the matrix
