---
title: 'Area 1 pass outpost: concept pack, then a Company post in an old road station'
type: 'feature'
created: '2027-01-02'
status: 'ready-for-dev'
baseline_commit: '5241802a'
context:
  - '{project-root}/Assets/_Game/Art/Environment/Pass/OUTPOST_CONCEPTS.md'
  - '{project-root}/Assets/_Game/Editor/World/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/World/Story/CLAUDE.md'
  - '{project-root}/Assets/_Game/Prefabs/World/PassRuins/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Nothing closes the road behind the player during the introduction, though Hartmann says a gate does, and nothing shows that the war has closed the pass.

**Approach:** Two phases. First a concept pack: captures with massing shapes, prompts, build brief, then a pause for the artworks and the user's verdict. Then the build: a Company control post in the remains of an ancient road station, with two gates, barracks, an office, a training ground and five guards.

## Boundaries & Constraints

**Always:**
- The plan of `OUTPOST_CONCEPTS.md` → *Build brief* (agreed 2027-01-02). Ancient work matches the ruins across the gorge (big fitted grey blocks, mouldings only); Company work is rough camp wood patched onto it.
- **The gates bound the evening:** west gate shut for good behind the player, bridge gate on the bridge's near side, shut until the roll call, then open. The player starts inside. Everything between them stays open, the way to the rock arch included.
- No way round a gate, over it or along the brink, proven in Play with the player's own movement. No invisible walls.
- The convoy's camp keeps its ground, fire, wagon, awnings and stream. Theo's way, the jumps and the falls don't change.
- Office off limits, with a broken wall as a second way in. Barracks open, its chests owned.
- Five guards (one is today's `ConvoyGuard_2`): at night two stand at the gates with torches, three sleep. `ConvoyGuard_1` sleeps in the barracks and marches down as today. All five stay after the introduction. Hartmann's lines fit them.
- Doorways at least 1.8 × 2.4 m; night lights with `ClockNightLight`, none on the arch.
- One script is the only source of sizes. Built in pieces the user can move by hand; beds, spots and chests follow on a rerun. Saved ids kept.
- Ground as data in `pass.json` (the camp's ground tools don't reach the pass).
- Pauses: after the concept pack, and after the build is captured by day and at 23:00 in Play. Then rebake (no `... 1.asset`) and save.

**Ask First:** any image or 3D model generation (cost first); starting the build on uncommitted work; any commit; more than 75,000 new triangles; ground changes outside the plots; moving the road, the camp, the arch or the bridge.

**Never:** quests, new topics or loot beyond one small find; an explanation of the ancients; changes across the gorge; kit materials edited; `generate_image` / OpenRouter.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| New game | Player wakes inside the west gate | Gate shut behind them; fire, barracks, yard and arch reachable; bridge shut | N/A |
| Morning | Roll call done | Bridge gate opens, convoy marches through | Gate piece missing: warning, march goes on |
| Later visit | Player comes up from the camp | Bridge gate open, west gate shut, guards at their day | N/A |
| Trespass | Player seen in the office | Scolded as elsewhere; unseen: nothing | N/A |
| Old save | Evening, night or march saved before this build | Resumes inside the gates | Spot outside: moved to the start |
| Commands rerun | Same inputs, or a piece moved by hand | Same poses, no duplicates; moved piece kept, its bed or spot follows | N/A |
| Input missing | Model, parts file or material gone | Nothing changes | One error naming it |

</frozen-after-approval>

## Code Map

- `Editor/World/PassOpeningPlacer.cs` -- start, spots, beds, lanterns, `Gate()` (looks under `MountainPass/Pieces`)
- `Scripts/World/Story/PassOpening.cs`, `SwingGate.cs` -- `_bridgeGate`, resume from facts; no field for a west gate
- `Editor/NPCs/PassCast.cs` -- people and lines ("two guards, one for each gate")
- `Art/Environment/Pass/models/Source~/build_mountain_pass.py` -- `bridge_gate()` goes; `BridgeApproach`'s wall ends at it
- `.../pass ruins/Source~/build_pass_ruins.py`, `PassRuinsBuilder.cs` -- masonry helpers and builder to copy
- `WretchesShelvesBuilder.cs` -- rooms in a bank through terrain holes
- `Area1PassTerrain.cs`, `docs/World/Areas/area-001/pass.json`, `pass-camp-rocks.json`, `Tools/World/pass_crags.py` -- ground, paint, rock slabs on the barracks' and office's plots

## Tasks & Acceptance

**Phase 1 (concept pack):**
- [x] `Artworks/Starting area/Mountain pass/Outpost/refs/` -- eight captures (T1–T8) with massing, taken in Play, nothing saved
- [x] `Art/Environment/Pass/OUTPOST_CONCEPTS.md` -- place, questions, prompts, build brief, verdict log; pointer in `PASS_CONCEPTS.md`
- [x] **Pause:** artworks, verdicts, build plan (accepted by the user 2027-01-02)

**Phase 2 (build):**
- [ ] `models/pass outpost/Source~/build_pass_outpost.py` and its check -- every piece, FBX, parts file
- [ ] `build_mountain_pass.py` -- old gate out, model and prefab rebuilt
- [ ] `pass.json`, `Area1PassTerrain.cs` -- plots, holes, worn lines, paint
- [ ] `Editor/World/PassOutpostBuilder.cs` -- build and place commands, restricted area
- [ ] `PassOpeningPlacer.cs`, `PassOpening.cs`, `PassCast.cs` -- start, gates, guards, old saves, Hartmann's lines
- [ ] `Tests/EditMode/PassOutpostPrefabTests.cs`, `PassOpeningRulesTests.cs` -- the matrix, doorways, pieces, lights
- [ ] Scene run, rebake, captures, **pause**, play test
- [ ] Docs: `Prefabs/World/PassOutpost/CLAUDE.md`, *As built*, folder files, `spatial.json`, `introduction.md` (with the user)

**Acceptance Criteria:**
- Given the evening, when the player's body is driven at both gates from every place it can reach, then it never gets past them.
- Given a fresh game, when the evening, the night and the march are played, then the fight, the meal, the theft and Theo's offer work with the guards present.
- Given the player at the fire, when they look round, then barracks, office and both gates read as later wood on older stone.

## Spec Change Log

- 2027-01-02, phase 1: eight views generated in Tripo Studio at the user's request (9 images, 180 credits). Verdicts, answers and build plan are in `OUTPOST_CONCEPTS.md`; the user accepted them and the spec the same day.

## Verification

**Commands:**
- EditMode tests `PassOutpostPrefabTests`, `PassOpeningRulesTests`, `PassRuinsPrefabTests`, `PassHollowTests` -- expected: pass
- `python Tools/World/pass_plan.py --only walk` -- expected: as before
- both model checks in Blender -- expected: PASS
