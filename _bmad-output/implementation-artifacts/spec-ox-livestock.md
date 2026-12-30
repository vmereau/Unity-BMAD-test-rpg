---
title: 'Farm oxen, cows and calves'
type: 'feature'
created: '2026-12-29'
status: 'done'
context:
  - '{project-root}/docs/World/Creatures/Ox.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The farm's nine animals were boxes.

**Approach:** One ox made with Tripo, with a cow and a calf made from it, their own clips and sounds, and a simple life: stand, eat, look round,
walk a few metres. They replace the boxes of `Farm/Herd`.

## Boundaries & Constraints

**Always:** passive: no fighting back, no running. Can be hurt (with its own sound) and killed; the body gives meat and a hide. No kill XP.

**Never:** no crime here (`spec-livestock-crime.md`, draft), no routines (mill, plough, cart), not the Stoneworks' two boxes.

</frozen-after-approval>

## What was built

- `Tools/Blender/make_ox.py`: skeleton, weights, cow coat, calf, eleven clips, from `Art/Characters/Monsters/Ox/Source~/ox_tripo.glb`.
- `Scripts/AI/Livestock.cs`, `LivestockRules.cs` (pure), `LivestockConfigSO`; `AIAnimationDriver.DriveSpeed`,
  `MonsterAnimationDriver._animatorOverride`.
- `Monster_Ox / OxStalled / Cow / Calf Variant`, without `EntityBrain`, agent, faction, perception or stance.
- `Item_RawBeef`, `Item_OxHide`: the wolf's meat and pelt with recoloured textures and icons.
- `Area1Farm.BuildHerd` places the prefabs, each with its `KilledFact_Farm*`.

## Design Notes

- **Tripo's rig was not used.** It took the tail for a leg, so its walk swung the tail and crushed a front hoof.
- **No NavMesh agent:** the paddock is Not Walkable, so an animal moves its own transform and stops for anything solid. The stalled ox carries a Not
  Walkable volume, so that a rebake keeps the stalls closed.
- **Lying dead:** the trunk is put on the ground, not the lowest point: a horn touching first held the body 0.2 m in the air.

## Verification

- EditMode suite: 5276 of 5276, with `LivestockRulesTests`. Run twice, the second time on the final model.
- Played in `StartingTown`, 2026-12-30: 200 s of herd life (all four activities, nobody left the paddock or the ground), punches (15 damage each,
  bellow, flinch, five blows for a cow), death, loot window with two stacks, save and load with a body, console clean.
- **Not checked:** the sounds by ear (chosen from their waveforms), a night at the farm, an arrow hit.
