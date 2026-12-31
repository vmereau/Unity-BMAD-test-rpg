---
title: 'Area 1 pass night camp: concept pack, then a rounded, layered hollow with a stream'
type: 'feature'
created: '2026-12-31'
status: 'done'
baseline_commit: 'ed61bf38'
context:
  - '{project-root}/_bmad-output/implementation-artifacts/spec-area-1-design-mountain-pass.md'
  - '{project-root}/Assets/_Game/Art/Environment/Pass/NIGHT_CAMP_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/World/Story/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The game starts in the convoy's night camp, a flat 46 × 28 m rectangle cut square into the mountain, with one unbroken wall 35 m high behind it. It reads as made by a tool.

**Approach:** Two phases. First a concept pack: captures of the new ground (set in memory only) with temporary massing shapes, prompts and a build brief, then a pause with
the six artworks and the build plan. Then the build: the ground as data in `pass.json`, the camp's pieces moved into it, a stream, new dressing.

## Boundaries & Constraints

**Always:**
- Shape from the user's sketch (2026-12-31), plan `docs/World/Areas/area-001/night-camp-plan.png`: a **fire hollow** at y 60, about 58 × 36 m and rounded, also along the
  gorge; a **sleeping shelf** at 61.6 along its back, its front a soft slope over about 4 m (user); a **lookout** at 65 on the west nose; two broken **rock steps** at about 70 and 85 following the hollow.
- **Climbing** (user): shelf and lookout on foot; the first step only by a **hidden scramble** behind the stream's pool, with room for a small find; nothing above it.
- **Stream** (user): down both steps on the east side, a pool, past wagon and ox, over the road as an ankle-deep ford, into the gorge about 20 m east of the old bridge. Never swimmable.
- The road's line and heights stay as they are. The old bridge's end, its hidden stair and `FallenBlock` belong to `spec-area-1-rock-bridge`, which removes them; this spec changes no ground west of x −700.
- Built only after the rock arch is finished (user).
- The opening plays as today: spots, beds, seats, roll call, Theo's way, the wagon, Lorenz's box. What moves, moves in `PassOpeningPlacer`'s constants.
- Nobody leaves the pass: proved with the player's real body. No invisible walls.
- Pieces the user can move by hand; reruns keep them. Everything solid is visible.
- Night light: the fire and the camp's lanterns only. Muted palette, `M_Camp_*` and kit rocks, kit materials never edited.
- A pause with the artworks and the build plan, and one after the first build, captured by day and at 23:00 in Play.

**Ask First:** more than about 120 Tripo credits; any 3D model that costs credits; terrain changes outside x −700 to −612, z 144 to 236; a new terrain layer; more than 160,000
triangles for the camp, bedrolls included; loot or a chest on the first step; moving the road or a bridge.

**Never:** the ruins (the user designs them); new people, lines or quests; `generate_image` / OpenRouter; decals through the URP renderer feature; grass or paint changes elsewhere on the pass.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Export twice | `pass_plan.py --export`, same data | Same bytes | N/A |
| Shape data missing or broken | no `hollow` block in `pass.json` | The planner stops and names the field; the old ground file stays | Unity's run refuses as today |
| Ground, water, camp, dressing rerun | nothing changed | Same poses, no duplicates | N/A |
| A piece moved by hand, dressing rerun | `PassDressing/NightCamp/<piece>` moved | It stays where it was put | N/A |
| Player on the first step | walks, jumps, slides everywhere | Falls back into the camp or the gorge, never out of the pass | N/A |
| Convoy marches in the morning | lane over the ford | Walks through it, no detour, no swimming | N/A |
| Player asks Theo or ignores him | evening as today | Same outcomes as before the rework | N/A |

</frozen-after-approval>

## Code Map

- `docs/World/Areas/area-001/pass.json`, `Tools/World/pass_plan.py` -- the pass's shapes (`shelves` are rectangles only) and their export to `pass-ground.bin`
- `Assets/_Game/Editor/World/Area1PassGround.cs`, `Area1PassTerrain.cs` -- read that ground; paint, firs, grass by distance to ways and shelves. The pass has no `camp-ground.json` zone
- `Assets/_Game/Editor/World/Area1PassWater.cs`, `StreamWaterMesh.cs` -- the gorge's stream, with a narrow fall already
- `Assets/_Game/Editor/World/PassOpeningPlacer.cs` -- `PassCamp`, spots, road points; heights settle on the ground
- `Assets/_Game/Editor/World/PassDresser.cs`, `docs/World/Areas/area-001/pass-dressing.json` -- site `NightCamp`, 28 pieces fitted to the rectangle

## Tasks & Acceptance

**Phase 1, concept pack (nothing saved in the scene or the terrain):**
- [x] `docs/World/Areas/area-001/night-camp-plan.png` -- shape tested on a copy of the heights
- [x] `Assets/_Game/Art/Artworks/Starting area/Mountain pass/Night camp/refs/` -- six captures with massing
- [x] `Assets/_Game/Art/Environment/Pass/NIGHT_CAMP_CONCEPTS.md` -- place, questions, template, views, build brief, verdict log; pointer in `PASS_CONCEPTS.md`
- [x] Four artworks (N1, N4, N5, N6; N2 and N3 stay captures), Claude's verdicts, build plan
- [x] **Pause:** the user's verdict on artworks and build plan (2026-12-31)

**Phase 2, build:**
- [x] `pass.json`, `pass_plan.py` -- `hollow` block (outline, shelf, lookout, steps, scramble, stream) and its checks
- [x] `Area1PassGround.cs`, `Area1PassTerrain.cs` -- read the outline; paint and grass for the hollow, the stream's banks and the steps
- [x] `Area1PassWater.cs` -- the camp's stream: falls, pool, ford, fall into the gorge
- [x] `PassOpeningPlacer.cs` -- beds on the shelf, wagon and ox by the stream
- [x] `pass-dressing.json`, `PassDresser.cs` -- `NightCamp` laid anew in movable pieces
- [x] `Assets/Tests/EditMode/PassHollowTests.cs` -- outline, levels, shelf front walkable, road heights unchanged, lane clear, water never deep enough to swim
- [x] Ground → water → camp → dressing → bake → opening → save; captures; **pause**
- [x] Climb search, opening played through, docs, `spatial.json`

**Acceptance Criteria:**
- Given the built camp, when it is seen from above and from the ruins, then no straight edge or right angle of the old rectangle is left.
- Given a player in the hollow, when they look for ways up, then shelf and lookout are plain to see and the scramble is not.
- Given the lookout, when the player stands on it, then the fire, the ruins, the rock arch and the stone bridge are in view, and the start of the hidden way to the arch is not.
- Given a new game, when the opening is played to the gate, then it goes as before the rework.

## Spec Change Log

- 2026-12-31: the user agreed the plan by its four open choices (first step reachable, stream on the east side, commit first, six paintings without a stop), so quick-dev's
  checkpoint 1 was not held apart. This block can still be changed at the first pause.
- 2026-12-31: `/world:build-site` expects the ground in `camp-ground.json` and no new ground code. The pass is outside those tools: its paint comes from `Area1PassTerrain`.
- 2026-12-31, artworks: 120 credits, the agreed cap. N1 took three tries: smooth terrain stays smooth in the artwork, so the captures were retaken with kit rocks on the cliffs. No
  credits were left for N2 and N3.
- 2026-12-31, first pause, the user: "the ledge in front of the tents need to be smoother. rest is good. Build the camp once the arch is done." The frozen block was changed to match:
  shelf front a soft slope (the user's own point), and what was put to the user before that answer: old bridge, hidden stair and `FallenBlock` left to `spec-area-1-rock-bridge`; no ground work west of x -700;
  160,000 triangles with rock on both steps and a lighter bedroll, instead of 60,000 for the dressing.
- **Phase 2 waits** for `spec-area-1-rock-bridge` to be `done`. Then measure the ground again first: the arch changes `pass.json` and the pass's terrain.
- 2026-12-31, phase 2 built; waiting for the user's verdict at the second pause. Differs from the plan:
  - Rock poses are in their own generated file, `pass-camp-rocks.json` (`Tools/World/pass_camp_rocks.py`), not in `pass-dressing.json`; 107 slabs in nine groups, the ninth round the lookout.
  - A second Blender model: thin copies of the three kit rocks (`models/slabs`, about 480 triangles each) with their own material `M_Pass_Slab`. With the kit's own rocks only 62 slabs fitted the limit.
  - 156,216 triangles (dressing 142,552, seven beds 13,664) of the agreed 160,000.
  - The camp fire's night light is stronger (16 / 20 m instead of 9 / 14 m), so that it lights the bigger floor.
  - The stream's cut fades out from 1.8 to 3.5 m; its hard end had torn a 5 m slot into the wall beside the pool.
  - The awnings keep the camp's brown canvas (the artworks show off-white). No sound of running water.
  - The highest place a jumping player reaches is 74.1 m, the top of a rock on the first step; nothing leads to the second step or off the pass.
  - Theo's line "We'll go around behind the bedrolls" does not fit his way (west along the road), before this rework or after it. Dialogue is outside this spec: left alone.
- 2026-12-31, second pause, the user: "Finish it / I accept the look: do the review and docs, then offer a commit".
- 2026-12-31, review (blind hunter, edge-case hunter, acceptance auditor), then a second climb search. Three real defects, fixed without changing the accepted look:
  - **Straight cliff up to 18 m high at x -608:** the hollow's shape stopped dead at the east end of its window. It now fades out from x -624 to -612 (`east`, `eastEase`), ground and paint alike.
  - **The stream hung up to 4 m in the air on the ravine's wall:** its line crossed a rib of rock. The new line (`stream.gorge`) runs downhill all the way.
  - **A way out over the mountain**, in the accepted build already, so the line above on 74.1 m was wrong: from `Rock_Step1_East/Slab_15` the player reached the ledge above, the second step and y 112. The first
    search sampled the ground every 0.5 m and missed it. With that slab left out (106 now), a search with the player's own movement code ends at 74.1 m: 728 spots, none left to try, all inside the pass.
  - Patched as well: paint and needles stay off the ground west of x -700 and east of -612; the dresser, the water and the opening placer check their inputs before they remove anything; pool and lip are read from
    the data; the tests look at the whole road, the joins to the mountain, the water's depth and the ground over each slab.
  - Not taken: outlines rounded in C# and not in the Python drawing (cosmetic), bed heights and levels given as literals, three slabs touching the upper fall (part of the accepted look).
- The road "stays" but for the ford: its centre dips by up to 0.28 m where the stream crosses, its gorge edge by up to 0.9 m.
- The opening was played to the gate on the accepted build (Theo's fall, roll call, the convoy through the ford, no errors). The fixes after it touch no point of its route; paths were checked again, the scene was not played again.

## Verification

**Commands:**
- `python Tools/World/pass_plan.py --only road` and `--only walk` -- expected: road as before, nothing reached above 74 m by the camp
- `python Tools/World/area_views.py check` -- expected: every `exists` line clear

**Manual checks:**
- Each view of the concept pack against its artwork, by day and at 23:00; the walk and climb tests in Play

## Suggested Review Order

**The shape**

- Start here: the hollow's whole ground, and how it joins the old mountain at both ends.
  [`pass_plan.py:173`](../../Tools/World/pass_plan.py#L173)

- Its data: outline, shelf, lookout, stream, scramble.
  [`pass.json:33`](../../docs/World/Areas/area-001/pass.json#L33)

- The share that rules paint and needles as it rules the ground.
  [`Area1PassGround.cs:42`](../../Assets/_Game/Editor/World/Area1PassGround.cs#L42)

**What stands on it**

- The stream's surface, from the falls to the ravine.
  [`Area1PassWater.cs:134`](../../Assets/_Game/Editor/World/Area1PassWater.cs#L134)

- The rock slabs, and the one left out because it was a way over the mountain.
  [`pass_camp_rocks.py:25`](../../Tools/World/pass_camp_rocks.py#L25)

- Slabs laid as movable pieces; a missing kit leaves the group out.
  [`PassDresser.cs:185`](../../Assets/_Game/Editor/World/PassDresser.cs#L185)

- Beds, wagon and lanterns; inputs checked before the old camp goes.
  [`PassOpeningPlacer.cs:77`](../../Assets/_Game/Editor/World/PassOpeningPlacer.cs#L77)

**Checks**

- Joins, road, water, slabs: the defects the review found are each held by a test.
  [`PassHollowTests.cs:80`](../../Assets/Tests/EditMode/PassHollowTests.cs#L80)
