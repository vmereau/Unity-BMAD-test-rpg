---
title: 'Generic ladders with interchangeable skins'
type: 'feature'
created: '2026-12-22'
status: 'done'
context: ['{project-root}/_bmad-output/project-context.md', '{project-root}/Assets/_Game/Scripts/World/Ladders/CLAUDE.md', '{project-root}/Assets/_Game/Prefabs/World/CampGates/CLAUDE.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The climbing code is generic, but the ladders are not: each climbable one is a mesh baked by its own Blender script, with the rung positions copied in three scripts and a document. A new ladder needs a new model, no look can be swapped, and the forge's two ladders meet the deck on a different rung from the others.

**Approach:** One rung rule in code, a skin asset that says what a ladder looks like, and one tool that makes the ladder's mesh from its height and its skin. The five climbable ladders move to it; a ready-to-place prefab covers new ones.

## Boundaries & Constraints

**Always:** Climbable ladders stay vertical with rungs 0.245 m apart, counted down from the deck, whatever the skin: hands and feet depend on it. Rungs sit on the ladder's plane. Changing a skin changes nothing about climbing.

**Ask First:** Making the leaning ladders (warehouse cellar, quay, fort towers, scaffolds) climbable; changing a ladder's height or place.

**Never:** No `StartingTown.unity` edit. No run of the garrison or tavern builders while the tavern session works. No new Blender model.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Tower ladder | height 7.795 | 31 rungs, highest 0.245 under the deck, lowest at 0.2: unchanged | N/A |
| Forge ladder | height 2.94 | 11 rungs, highest 0.245 under the deck, lowest at 0.245 | N/A |
| Any height | 4.0 | No rung lower than 0.1 | N/A |
| Swap the skin | another skin picked in the Inspector | New look, same rungs, collider and prompt | N/A |
| Same skin and height twice | two ladders | One shared mesh asset | N/A |
| No skin | field empty | The model's own mesh is kept, as today | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/World/Ladders/Ladder.cs`, `LadderRules.cs` -- the component (height only today) and the pure rules
- `Assets/_Game/Editor/World/CampGatesBuilder.cs` -- `BuildLadder`, shared by the gates, forge and garrison builders: the one place that needs to know skins
- `Tools/Blender/build_camp_gates.py`, `build_forge_store.py`, `build_garrison.py` -- today's shapes: half width 0.3, rung radius 0.02, stringers 1.05 m above the deck
- `Assets/Tests/EditMode/CampGatesPrefabTests.cs`, `ForgeStorePrefabTests.cs`, garrison prefab tests -- each checks heights with its own copy of the rule

## Tasks & Acceptance

**Execution:**
- [x] `LadderRules.cs` -- rung spacing, count and heights from the deck down; tests
- [x] `LadderSkinSO.cs` -- half width, stringer and rung shape (round or flat) and size, height above the deck, irregularity, materials
- [x] `Ladder.cs` -- the skin it wears (look only)
- [x] `Editor/World/LadderVisualBuilder.cs` -- mesh from height + skin, saved once per pair; swap from the Inspector and by menu
- [x] `CampGatesBuilder.BuildLadder` -- with a skin, hide the model's own ladder and wear the skin; highlight follows
- [x] `Data/World/Ladders/` -- three skins: palisade log, dark hut wood, iron
- [x] `Prefabs/World/Ladders/Ladder.prefab` -- a ladder to drop in a scene
- [x] Rebuild the arrival gate and the forge (the other gates have no ladder). Garrison and tavern: not rebuilt, see the change log
- [x] `Scripts/World/Ladders/CLAUDE.md`, the gate and forge prefab docs

**Acceptance Criteria:**
- Given the five climbable ladders, when their prefabs are rebuilt, then all use the same rung rule and look like the camp's other woodwork.
- Given a new site, when a ladder is needed, then it takes the prefab, a height and a skin: no Blender, no code.

## Spec Change Log

- 2026-12-22: the garrison tower and the tavern cellar ladders keep their model's mesh: another session has that site open and uncommitted. Their
  next rebuild passes a skin to `BuildLadder`; the garrison tower's height may then change which rungs show.

## Design Notes

- The three Blender scripts keep making their ladder mesh; the builder hides it when a skin is set. Taking it out of the models would mean rebuilding three FBX for no visible gain; it goes at each model's next rebuild.
- The leaning ladders stay scenery: the climb is vertical only, and `spec-climbable-ladders-arrival-towers` already marks that as a decision for the user.

## Verification

**Commands:**
- Compile Game, Game.Editor, Tests.EditMode -- expected: 0 errors
- EditMode tests -- expected: all pass

**Manual checks:**
- Captures of each skin; in Play, climb a tower ladder and a forge ladder up and down.

**Results (2026-12-22):**
- EditMode tests pass. Captures of the three skins and of both rebuilt ladders looked right.
- In Play: the player up and down a forge ladder, a guard up and down the north tower and a forge ladder.
