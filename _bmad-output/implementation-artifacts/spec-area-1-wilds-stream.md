---
title: 'Area 1 wilds stream: test reach, concept pack, then the stream, ford and footbridge built'
type: 'feature'
created: '2026-12-10'
status: 'done'
baseline_commit: 'fc28bd68444c0e936a8999ae06d4d65e6f713608'
context:
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scenes/STARTING_TOWN.md'
  - '{project-root}/Assets/_Game/Art/ART_DIRECTION.md'
  - '{project-root}/Assets/_Game/Art/Environment/Cave/CAVE_CONCEPTS.md'
  - '{project-root}/docs/World/Areas/area-001/spatial-design.md'
  - '{project-root}/.claude/commands/world/build-site.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The wilds stream (`Area1_Blockout/Wilds/Stream`, cave mouth (120, −112) to the lake (100, 10)) is a blockout:
twelve opaque water boxes on a flat 5 m bed, four rocks, box ford stones, a box footbridge. It should read as a cold
spring stream: clear ankle-to-knee water running over visible stones, out of the cave and into the lake.

**Approach:** Three phases. First a 20 m test reach in engine (flow water, rocks, plants, previewed bed relief) that
the user judges in Play. Then a concept pack: five captures with massing, image-to-image prompts and a build brief;
the user generates and judges the artworks. Then the build, from pack rocks and plants already in the project, one
generated water mesh and a Blender-built footbridge.

## Boundaries & Constraints

**Always:**
- Water: one ribbon mesh along the bed, sunk into the banks, on a new flow shader (a variant of `Game/Water`: ripples
  run downstream, white water on steep stretches). It meets the cave channel's water at the mouth and fades out at the
  lake level (y −2) without overlapping `Water_Volume`.
- Bed relief (gravel bars, a deeper channel) comes from the terrain rule, never from a hand sculpt.
- The bed stays the walk to the cave: no swim, water never over the knee, a 1.5 m lane free of colliders, nothing
  over 0.3 m in it; proven with the edit-mode walk harness from the lake to the mouth and back.
- The quarry road stays open to carts and agents at the ford: low open water, no stepping stones. The footbridge is
  a trestle walk across the whole stream, bank to bank, its deck about 0.6-0.75 m over the water, trestles standing in
  the stream; the bed walk leaves the water at the ford and passes round the bridge's west end. The bed's pebbles are
  a draped mesh strip on a downloaded CC0 texture, not a terrain layer (renegotiated by the user on 2026-12-10).
- Sightlines S13 (ford → white water at the falls) and S11 (ford → Tooth) hold.
- Sites owns the root. Everything is built by `Area1Wilds` as pieces under `Wilds/Stream/Pieces` (`Water`, `Bed`,
  `MouthApron`, `Falls`, `Reach_1..6`, `Ford`, `Footbridge`, `LakeMouth`) that the user can move and keep through
  the Hand Edits window. Water and dressing: no collider, ignored by bakes.
- Run order and checklist of `Editor/World/CLAUDE.md` (capture sculpt and camp ground edits, save and restore the
  hand-painted camp alphamap, Terrain → Camp Edge → Sites → rebake, check for a `... 1.asset`).
- Captures in Play by screenshot only. Budget 50,000 triangles.
- Three pauses: after the test reach, after the concept pack, after the full build captured by day.

**Ask First:** any image or Meshy generation; moving the stream line or the ford road (the footbridge point was moved with the user's yes on 2026-12-10); a
terrain change outside the stream band; more than 50,000 triangles; a pack asset that needs a new or converted
material; grass or clutter by the camp ground tools (no zone covers the stream).

**Never:** sound, wading splashes, loot, enemies, harvestables (later specs); changes to `Game/Water`, `Water.mat` or
the lake; the URP Decal feature; `Camera.Render` in edit mode; editing `hand-edits.json` or `camp-ground.json`;
hand-placed art inside the Sites root; `generate_image` / OpenRouter.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| First Sites run | Valid `wilds.json`, shader, material, model | `Stream/Pieces` built, no `Water_NN` boxes left | N/A |
| Rerun | Same data and ground | Same poses, no duplicates, no new assets | N/A |
| Asset missing | No stream material, footbridge model or a pack prefab | Graybox water / bridge, that dressing skipped | One error naming what is missing |
| Relief block absent | `wilds.json` stream without `relief` | Terrain and water as today | N/A |
| Relief malformed | Negative or oversized values | Stream built without relief | One warning |
| Piece moved by hand | Saved in the Hand Edits window, Sites rerun | Piece keeps its pose | Stale rows listed |
| Walk | Harness, lake → mouth → lake | Completes, no jump | Report where it stalls |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Editor/World/Area1WildsRules.cs` -- `Stream` (line, `Bed`, `Depth`, `BedAt`, `SurfaceAt`, `Distance`), stream height and paint rules; relief goes here
- `Assets/_Game/Editor/World/Area1Wilds.cs` -- `BuildStream` (water boxes, falls rocks, ford stones, footbridge), `Dressing`
- `Assets/_Game/Editor/World/Area1TerrainBuilder.cs` -- calls the wilds height and `StreamPaint` rules
- `docs/World/Areas/area-001/wilds.json`, `layout.json` -- stream numbers, line, `wild-footbridge`
- `Assets/_Game/Shaders/Water.shader`, `Art/Materials/Water.mat` -- the lake's water; source of the variant
- `Assets/Tests/EditMode/Area1WildsRulesTests.cs` -- rule tests

## Tasks & Acceptance

**Execution — phase 0, test reach:**
- [x] `Assets/_Game/Shaders/StreamWater.shader` + `Art/Environment/Wilds/Materials/M_Stream_Water.mat` -- copy of `Game/Water` with flow along UV, vertex-colour white water, clarity about 0.5 m
- [x] `Assets/_Game/Editor/World/StreamWaterMesh.cs` -- pure ribbon mesh builder (cross-sections about 1 m apart, UV along the flow, slope into vertex colour)
- [x] scene, unsaved -- temporary root `StreamLookTest` over the reach round (97, −50): ribbon, rocks, stones, plants; relief previewed by a temporary height edit (old heights kept in the scratchpad, restored after); Play screenshots; **pause**

**Execution — phase 1, concept pack:**
- [x] `Assets/_Game/Art/Artworks/Starting area/Stream/refs/` -- five captures S1–S5 with massing shapes
- [x] `Assets/_Game/Art/Environment/Wilds/STREAM_CONCEPTS.md` -- place, questions, template, views, build brief, verdict log; **pause**

**Execution — phase 2, build:**
- [x] `Area1WildsRules.cs`, `wilds.json` -- `relief` block and rule; `Area1WildsRulesTests.cs` -- relief bounds, knee depth, absent / malformed block
- [x] `Art/Environment/Wilds/models/footbridge/Source~/build_footbridge.py` -- FBX + parts file
- [x] `Area1Wilds.cs` -- `BuildStream` builds the pieces; fallbacks of the matrix
- [x] `Assets/Tests/EditMode/StreamTests.cs` -- pieces, lane clear of colliders, deck height, ribbon ends
- [x] scene -- Terrain → Camp Edge → Sites → rebake, walk harness, captures to `Stream/built/`; **pause**
- [x] docs -- `Editor/World/CLAUDE.md`, `STARTING_TOWN.md`, spatial doc queue, *As built*, `deferred-work.md`

**Acceptance Criteria:**
- Given the built stream in Play at noon, when seen from the ford, then the water reads as moving downstream and the cascade is white from 64 m.
- Given any point of the bed, when the player stands in it, then stones show through the water and no swim starts.
- Given a Sites rerun, when the scene is compared, then no object under `Wilds/Stream` has moved.

## Verification

**Commands:**
- Unity EditMode tests `Area1WildsRulesTests`, `StreamTests`, `CaveTests` -- expected: pass, console free of `error CS`
- `python Tools/World/area_views.py check` -- expected: S11 and S13 clear

**Manual checks:**
- Play screenshots by day from S1–S5; top-down over the ford; walk harness log.

## Spec Change Log

- 2026-12-10, phase 0: test reach built between stream points 6 and 8 (x 97..101, z -66..-36) under the unsaved scene
  root `StreamLookTest`; `Water_07` / `Water_08` switched off meanwhile. The relief preview is a temporary edit of the
  live terrain (109 samples, +0.26 / -0.12 m); the old heights are in the session scratchpad
  (`stream-test-heights.bin`) and in git (`StartingTownTerrain.asset`): restore them before any terrain capture or run.
  Captures: `Art/Artworks/Starting area/Stream/test/`. Found: 43,000 triangles for 30 m with the pack rocks at full
  detail (mossy rocks 900-2,000 each), so the full build needs fewer or lighter rocks. `SM_Fern_01` reads orange and
  was left out. The material ended at clarity 1.5 m (not the 0.5 m first planned: at 0.5 the pool was black) with a
  minimum tint of 0.22. Waiting for the user's verdict.
- 2026-12-10, user verdict on the test reach: "the look is right". Reach removed, terrain heights restored
  (`StartingTownTerrain.asset` identical to git), `Water_07` / `Water_08` back on, scene unchanged.
- 2026-12-10, phase 1: five captures S1-S5 taken in Play by screenshot (3840 x 2160) with massing built in Play only
  (nothing saved in the scene); the water massing is the new ribbon over the whole stream. Doc:
  `Art/Environment/Wilds/STREAM_CONCEPTS.md`; pointer in `Art/Environment/CLAUDE.md`. The user generates the artworks.
  Capture notes: the screenshot tool draws the main camera, so the Cinemachine brain and `CameraController` were
  switched off and the main camera posed directly; a new unlit material shows cyan until its variant compiles
  (`ShaderUtil.allowAsyncCompilation = false`, then retake). Waiting for the artworks.
- 2026-12-10, artworks and verdict: the user generated the five artworks with their own tool (no credits spent here).
  Verdicts in `STREAM_CONCEPTS.md` (S1 yes, S2 no, S3 yes, S4 and S5 partly). The user renegotiated three points, and
  the frozen block was changed for them: (1) the bed's rocky look comes from a texture, so a draped mesh strip `Bed`
  on Poly Haven's *Ganges River Pebbles* (CC0, 2K) and a new shader `Game/StreamBed` (`GroundMark` has no vertex
  colour); no ninth terrain layer; (2) the ford's stepping stones are gone, the ford is 0.2 m of open water; (3) the
  footbridge spans the whole stream on trestles.
- 2026-12-10, phase 2: built. New files not named in a task line: `Editor/World/StreamLayout.cs` (pure dressing
  plan), `Editor/World/FootbridgeParts.cs`, `Shaders/StreamBed.shader`, `Art/Environment/Wilds/Textures/T_StreamBed_*`,
  `Materials/M_Stream_Bed.mat`, `models/footbridge/Footbridge.fbx` / `.json` / `Source~/Footbridge.blend`.
  Terrain run: 409 height samples changed, at most 0.275 m, none further than 3.5 m from the stream line; the camp's
  hand paint kept (one cell differed, restored). Sites rerun identical (306 objects). 49,057 triangles at full detail
  (water 1,548, bed 3,048, bridge 1,076). Walk harness lake -> mouth -> lake completed both ways, deepest water over
  the feet 0.55 m; agents path across the ford, over the bridge and to the cave mouth. Tests: 39 passed.
  Deviations: the deck stands 0.75 m over the water (the trestle caps need the room); the layout point is unchanged,
  so the deck is off centre (-7.1 .. +5.7 m) with a 2.6 m ramp on the low west bank, whose south foot corner reaches
  0.55 m into the cart road's 4 m band (first built 4.2 m long, 1.1 m into the road; shortened); the ground under
  the deck is closed to agents; the mountain pack's plants (`SM_Plant_0x`, `SM_Fern_01`) are straw and rust coloured
  here, so both greens are eagle ferns; `StreamWater` gained `_MaxTint` (a pool seen at a low angle went black) and
  a light floor on white water (the cascade was grey under the scarp's shade). Waiting for the user at the pause.
- 2026-12-10, second pause: the user accepted the build and asked for the footbridge to move north off the road.
  `wild-footbridge` in `layout.json` moved from (95.5, -17.5) to (94.5, -16.3): 1.2 m north, and 1 m west so the
  deck's east end meets the bank top (at the first try it was dug 0.2 m into the bank). The ramp's nearest corner is
  now 2.14 m from the road's centre line (half width 2 m), pitch 6.6 degrees. Sites rerun identical (304 objects),
  48,958 triangles, NavMesh rebaked (no `... 1.asset`), harness walks of the bed (both ways) and of the bridge (both
  ways) completed, agent paths across the ford, over the bridge and to the cave mouth complete, 39 tests pass,
  `area_views.py check`: S11 and S13 clear. S4 and S5 recaptured. Docs written (`Editor/World/CLAUDE.md` -> Stream
  pieces, `STARTING_TOWN.md`, spatial doc queue, *As built*, `Textures/README.md`, `deferred-work.md`).
  Not done: the three-reviewer review step (no subagents were started in this session) and a walk as the player in
  Play; both are listed for the user.
