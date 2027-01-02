---
title: 'Area 1 pass ruins: concept pack, then a temple swallowed by the cliff and the beeches'
type: 'feature'
created: '2027-01-01'
status: 'done'
baseline_commit: 'f76af1e3'
context:
  - '{project-root}/Assets/_Game/Art/Environment/Pass/RUINS_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Prefabs/World/MountainPass/CLAUDE.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/ART_DIRECTION.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The ruins across the gorge are plain walls in an open yard. The user wants an ancient temple grown into the cliff: gripped by the roots of huge beeches, half swallowed by rock, with rooms and corridors left inside, and a cliff face that runs naturally into the ledge and the rock arch.

**Approach:** Two phases. First a concept pack (done, 2027-01-01). Then the build: one generated prefab in pieces, from a Blender script, standing in the hollow the ruins have today under a modelled roof of rock. Sizes, pieces and budget: `RUINS_CONCEPTS.md` → *Build plan*.

## Boundaries & Constraints

**Always:**
- The accepted views U1, U2, U4, U5, U7 and their *Carry* / *Ignore* notes; mouldings only, no figures; old beeches with smooth pale bark.
- The front follows the user's red line, (−687, 69.5) → (−655, 75.5). The cliff is one surface from the ruin to the broken ledge: no seam, no straight edge.
- Plain walkable rooms: doorways at least 1.8 × 2.4 m, corridors 2.2 m wide, floor y 60. No terrain hole.
- The arch and the ledge stay the only way in and out: jump gaps, falls and the ledge's own pieces unchanged. Roots, blocks, windows and the slope above give no other way, and no invisible wall closes one: what stops the player is seen.
- The chest and both goblins keep their saved ids. They move to the terrace and the rooms, too far apart to wake each other.
- No lamp or fire. The rooms get weak daylight through the roof crack and the door, dark at night but readable with a torch.
- One script is the only source of sizes; every place command can be run again without duplicates.
- A pause for the user once the build is captured by day and at 23:00 in Play. Then rebake (`StartBakingSurfaces`, no `... 1.asset`) and save.

**Ask First:** starting while the working tree holds uncommitted work; any commit; image or 3D model generation; more than 75,000 modelled triangles or 60 trees and shrubs; ground changes other than the ruins' shelf; any change to the ledge, the arch or the gorge.

**Never:** the interior's design (the user's, later); new loot, NPCs, quests or story; kit materials edited; hand edits inside a tool-owned root; `generate_image` / OpenRouter.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Way in | Player lands from the ledge | Walks the terrace, the door, the hall, both side rooms and the window chamber, and back | N/A |
| Ways out | Player's body tried from every place reached, jumps included | Only the ledge; not the windows, the roots or the roof | The check fails and names the way |
| Old save | Goblin killed or chest looted before | Still dead, still looted | N/A |
| Commands run again | Same inputs, or a piece moved by hand | Same poses, no duplicates; a hand-moved block keeps its pose | N/A |
| Input missing | Model, parts file or material gone | Nothing changes | One error naming what is missing |

</frozen-after-approval>

## Code Map

- `Art/Environment/Pass/models/Source~/build_mountain_pass.py` -- `ruins()`, `DEN`, `pillar()`, `arch_cap()` go; its masonry and frame helpers are the library
- `.../pass_rocks.py` -- `Rock.loft` / `skin`: the cliff; `FAR`, `face()`: what the new cliff must meet; `ways()` ends inside the old ruins
- `.../check_mountain_pass.py` -- `ruins()`: the search for other ways
- `Editor/World/MountainPassBuilder.cs` -- pattern for the new builder; `PassOpeningPlacer.cs` lines 166 and 399–408 -- chest and goblins, kept once placed, so moving them needs code
- `Scripts/World/InteriorDaylight.cs` -- daylight inside rooms
- `docs/World/Areas/area-001/pass.json` -- shelf `pass-ruins`; `layout.json`; `spatial.json` L16, S27, O14
- `Editor/World/Area1PassTerrain.cs` line 179 -- paints the shelf stony

## Tasks & Acceptance

**Phase 1 (concept pack):**
- [x] `Artworks/Starting area/Pass ruins/`, `RUINS_CONCEPTS.md` -- captures, artworks, verdicts, build plan

**Phase 2 (build):**
- [x] `pass.json`, `layout.json` -- shelf `pass-ruins` to [−669, 65.5, 38, 23], `cut` 1.2; export, pass ground run -- the ground rises behind the rooms
- [x] `models/pass ruins/Source~/build_pass_ruins.py` -- every piece, FBX and parts file -- only source of sizes
- [x] `.../check_pass_ruins.py` -- walks, windows, other ways in and out, with the ledge's own colliders
- [x] `build_mountain_pass.py`, `check_mountain_pass.py` -- the old ruins out, model and prefab rebuilt, `Place Pass Opening` run again
- [x] `Editor/World/PassRuinsBuilder.cs` -- `Build Pass Ruins Prefab`, `Place Pass Ruins`, far copies (LOD), plants on the roof, daylight volume
- [x] `PassOpeningPlacer.cs` -- new places for chest and goblins, ids kept
- [x] `Assets/Tests/EditMode/PassRuinsPrefabTests.cs` -- doorways, window openings, pieces, triangle budget, malformed parts file refused
- [x] Scene run, rebake, tests, captures by day and at 23:00, **pause**, play test
- [x] Docs: `Prefabs/World/PassRuins/CLAUDE.md`, *As built*, `MountainPass/CLAUDE.md`, `Editor/World/CLAUDE.md`, `spatial-design.md`, root index

**Acceptance Criteria:**
- Given the night camp, when the player looks across the gorge, then the pale roots over the dark door are what they see first, and the cliff reads as one mountain from the ruin to the arch.
- Given the ledge's end, when the player looks at the ruin, then it matches U4: no box, straight seam or cut root in view.
- Given the EditMode tests and both checks, when run, then all pass and the console has no new errors.

## Spec Change Log

- 2027-01-01, phase 1: ten pictures, 200 credits. The user moved the front forward (red line), had the left part buried, accepted the look and asked for more trees and details on the upper slope. U3 and U6 failed and were not redone: the user chose to plan from the five good views.
- 2027-01-01: the user approved the spec and the build plan (rooms, pieces, 75,000 triangles). The build waits for the user's own commit of the north-arm work.
- 2027-01-02, first pause of the build: the user found a hole at the cliff's west end and the face west of the ledge beech too repetitive and standing out of the mountain. The rock there now has gullies, ribs and uneven benches, is rougher only in patches, and sinks under the real slope in the west (x -712 to -737). Cliff 16,000 -> 21,000 triangles, 69,841 in all. `check_pass_ruins.py` now looks at it from the west and checks that its edge is under the ground.
- 2027-01-02, the user accepted the look ("Look is good") and asked for the play test, the review and the docs, no commit.
- 2027-01-02, play test: a player who jumped got out three ways the model's check had called closed (the cliff's west end, the terrace's corner, the hall's crack). Closed by what is seen: the cliff behind the ledge is
  sheer to y 68.3, its west end a slanting buttress, a mat of roots lies over the crack. Searched again with the player's own movement: nothing over y 65.5 from the terrace or the arch's foot, no way out by crack or windows.
  71,446 triangles. Found and **not** changed: the ledge's own rib can be hopped along past the gaps, with or without the ruins (changing the ledge is Ask First; `deferred-work.md`).
- 2027-01-02, review: malformed parts files, reversed rooms and a missing `rock` refused; the pass ground's run checks the ruins' data before writing anything; hand-moved plants kept; no grass indoors, no tree in the rock.
  Deferred: saves made in the old den, a goblin killed there.
- Differs from the plan, not logged before: the chamber over the gorge is x -654..-650.2, z 69.6..74.9; no leaves or puddle in the hall; triangles split otherwise (`RUINS_CONCEPTS.md`, As built). The shelf's new shape
  moved about 30,500 m2 of ground by more than 0.5 m: the mountain to the south 4 to 10 m up (18 at most), the gorge's wall at x -656..-620, z 48..80 up to 20 m down; two crags there were lowered onto it.
- Files no task names: `FightPitBuilder.cs` (its hand-edit helpers take another holder), `Area1PassTerrain.cs`, `Area1PassGround.cs`, `MountainCapture.cs` (views U1 to U15), `pass_rocks.py`, `view_mountain_pass.py`,
  `mountains.json` (the crags' clear box), `pass-crags.json` (two rocks), `pass_plan.py`, `spatial.json`, `M_Ruins_*`, `T_Ruins_Bark*`.

## Design Notes

- **No terrain hole:** today's hollow (y 60, x −688..−652) is the floor. A modelled roof of rock covers it from the front to z 46, where it runs into the risen ground.
- **Ground tried on a scratch copy (2027-01-01):** road, walks and views give the same results as today; behind the rooms the ground rises at about 50°, too steep to walk.

## Verification

**Commands:**
- `python Tools/World/pass_plan.py --only walk` (then `road`, `views`) -- expected: as before
- `blender -b --factory-startup -P .../check_pass_ruins.py` and `check_mountain_pass.py` -- expected: PASS

## Suggested Review Order

**The ruin and its cliff**

- Start here: rooms, doorways and sizes, all from one script
  [`build_pass_ruins.py:36`](../../Assets/_Game/Art/Environment/Pass/models/pass%20ruins/Source~/build_pass_ruins.py#L36)

- How high the cliff is sheer, and why
  [`build_pass_ruins.py:35`](../../Assets/_Game/Art/Environment/Pass/models/pass%20ruins/Source~/build_pass_ruins.py#L35)

- The rock's face now takes a height that changes along it
  [`pass_rocks.py:72`](../../Assets/_Game/Art/Environment/Pass/models/Source~/pass_rocks.py#L72)

**Into Unity**

- Refuses a bad parts file before anything changes
  [`PassRuinsBuilder.cs:48`](../../Assets/_Game/Editor/World/PassRuinsBuilder.cs#L48)

- Floors and rock, for the grass and the trees
  [`PassRuinsBuilder.cs:108`](../../Assets/_Game/Editor/World/PassRuinsBuilder.cs#L108)

- Goblins take their places from the ruins' spots
  [`PassOpeningPlacer.cs:412`](../../Assets/_Game/Editor/World/PassOpeningPlacer.cs#L412)

**The ground round it**

- The shelf's new shape: it moves the mountain behind it
  [`pass.json:30`](../../docs/World/Areas/area-001/pass.json#L30)

- Stops before writing when the ruins' data is unreadable
  [`Area1PassTerrain.cs:47`](../../Assets/_Game/Editor/World/Area1PassTerrain.cs#L47)

**Checks**

- Walks, holes, falls with the ruins' rock
  [`check_pass_ruins.py:60`](../../Assets/_Game/Art/Environment/Pass/models/pass%20ruins/Source~/check_pass_ruins.py#L60)

- Doorways, windows and ways on the built prefab
  [`PassRuinsPrefabTests.cs:131`](../../Assets/Tests/EditMode/PassRuinsPrefabTests.cs#L131)

- What keeps the player from climbing out, and known limits
  [`CLAUDE.md:32`](../../Assets/_Game/Prefabs/World/PassRuins/CLAUDE.md#L32)
