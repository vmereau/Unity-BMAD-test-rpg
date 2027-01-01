---
title: 'Area 1 pass ruins: concept pack, then a temple swallowed by the cliff and the beeches'
type: 'feature'
created: '2027-01-01'
status: 'ready-for-dev'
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
- [ ] `pass.json`, `layout.json` -- shelf `pass-ruins` to [−669, 65.5, 38, 23], `cut` 1.2; export, pass ground run -- the ground rises behind the rooms
- [ ] `models/pass ruins/Source~/build_pass_ruins.py` -- every piece, FBX and parts file -- only source of sizes
- [ ] `.../check_pass_ruins.py` -- walks, windows, other ways in and out, with the ledge's own colliders
- [ ] `build_mountain_pass.py`, `check_mountain_pass.py` -- the old ruins out, model and prefab rebuilt, `Place Pass Opening` run again
- [ ] `Editor/World/PassRuinsBuilder.cs` -- `Build Pass Ruins Prefab`, `Place Pass Ruins`, far copies (LOD), plants on the roof, daylight volume
- [ ] `PassOpeningPlacer.cs` -- new places for chest and goblins, ids kept
- [ ] `Assets/Tests/EditMode/PassRuinsPrefabTests.cs` -- doorways, window openings, pieces, triangle budget, malformed parts file refused
- [ ] Scene run, rebake, tests, captures by day and at 23:00, **pause**, play test
- [ ] Docs: `Prefabs/World/PassRuins/CLAUDE.md`, *As built*, `MountainPass/CLAUDE.md`, `Editor/World/CLAUDE.md`, `spatial-design.md`, root index

**Acceptance Criteria:**
- Given the night camp, when the player looks across the gorge, then the pale roots over the dark door are what they see first, and the cliff reads as one mountain from the ruin to the arch.
- Given the ledge's end, when the player looks at the ruin, then it matches U4: no box, straight seam or cut root in view.
- Given the EditMode tests and both checks, when run, then all pass and the console has no new errors.

## Spec Change Log

- 2027-01-01, phase 1: ten pictures, 200 credits. The user moved the front forward (red line), had the left part buried, accepted the look and asked for more trees and details on the upper slope. U3 and U6 failed and were not redone: the user chose to plan from the five good views.
- 2027-01-01: the user approved the spec and the build plan (rooms, pieces, 75,000 triangles). The build waits for the user's own commit of the north-arm work.

## Design Notes

- **No terrain hole:** today's hollow (y 60, x −688..−652) is the floor. A modelled roof of rock covers it from the front to z 46, where it runs into the risen ground.
- **Ground tried on a scratch copy (2027-01-01):** road, walks and views give the same results as today; behind the rooms the ground rises at about 50°, too steep to walk.

## Verification

**Commands:**
- `python Tools/World/pass_plan.py --only walk` (then `road`, `views`) -- expected: as before
- `blender -b --factory-startup -P .../check_pass_ruins.py` and `check_mountain_pass.py` -- expected: PASS
