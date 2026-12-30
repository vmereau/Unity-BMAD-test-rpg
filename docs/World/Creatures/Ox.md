# Creature sheet: Ox

> Template version: 1.1
> Status: `implemented` (spec-ox-livestock)
> Rules: [bestiary-rules.md](bestiary-rules.md). Design and check with `/creatures:design Ox`, build with `gds-quick-dev`.

The Company's farm animals: oxen, and the cows and calves made from the same body. They are not opponents: they never fight and never run.

## Purpose

- **Job (R1):** This creature exists to make the player see that the Company's animals are better kept than its workers, at the farm, in act 1.
- **Question (R2):** none in a fight. The only choice is whether to raise a weapon on an animal that does nothing back, for meat and a hide.
- **Closest creature:** none. Every other creature is an opponent.

## Identity

| Field | Value |
|---|---|
| Name in game | Ox, Cow, Calf |
| Tier / level (R14) | Ox: T1, level 3, 90 HP. Cow: T1, level 3, 70 HP. Calf: T0, level 1, 25 HP. Damage 0, no kill XP (`_xpOnKill` 0), so a herd is never a source of levels |
| Variant of (R4) | Cow and calf are variants of the ox: the cow is redder and smaller, the calf smaller still, with no horns and a bigger head |
| Assets | `EnemyType_Ox`, `EnemyType_Cow`, `EnemyType_Calf`; `Monster_Ox Variant`, `Monster_OxStalled Variant` (eats from the manger), `Monster_Cow Variant`, `Monster_Calf Variant` |

## Build

| Field | Value |
|---|---|
| Model and rig | Tripo Studio, from one concept image (`Art/Characters/Monsters/Ox/Source~/ox_concept.png`) and its four views. Skeleton (33 bones), weights, cow coat and calf made in Blender by `Tools/Blender/make_ox.py`: Tripo's own rig took the tail for a leg |
| Clips | all from the same script: idle, walk, look round, head down / eat / head up (from the ground, and for the ox from a manger), hit, death |
| Warning clip (R5) | none: it never warns, because it never attacks. The controller's warning slot holds the look-round clip |

## Warning (R5)

None, on purpose. It has no attack to warn of.

## Attacks (R6)

None, on purpose.

## Life

- **Home (R9):** a byre, a paddock, a yard with a yoke or a cart. **Never found:** loose in the forest or on the hills. A loose one belongs to somebody.
- **When not fighting:**
  - In the byre: stands at the manger, eats, lifts its head, looks round, each animal in its own time.
  - In the paddock: the same, and between two meals it walks a few metres. It stops when the player, a rail or another animal is in its way.
  - It lows now and then, snorts, and is heard chewing from close by.
- **When hit:** bellows, flinches, and stays where it is. It doesn't run, doesn't fight, and calls nobody. A dead animal lies where it fell and can be
  searched.
- **Other creatures:** ignored by all of them (it has no faction).

## Group

- Four in the byre, five in the paddock. They don't act together.

## Placement (R17)

| Group | Place | Count | Why there | XP |
|---|---|---|---|---|
| `Farm/Herd`, byre | one per stall, head to the manger | 4 oxen | the plough and cart teams, at rest | 0 |
| `Farm/Herd`, paddock | by the mill | 1 ox | the mill's ox, unyoked: nobody grinds at harvest | 0 |
| `Farm/Herd`, paddock | spread out, each calf near a cow | 2 cows, 2 calves | milk and next year's teams | 0 |

Seen from the farm track over the paddock rails, and heard before that. Nothing to go round.

The two boxes in the Stoneworks' ox pen are the same animal and are not replaced yet.

## World

- **Who speaks of it:** Tellier, the farm's reeve ("A worker I can replace. A calf I have to account for."), and *One Calf Short*.
- **What it gives, and who wants it:** ox: 4 raw beef and an ox hide; cow: 3 and a hide; calf: 1 raw beef. The hide is a trade good; no recipe uses the beef yet.
- **A true fact about fighting it:** it doesn't fight.
- **Quest:** none of its own.
- **Killing one:** nobody reacts yet. `_bmad-output/implementation-artifacts/spec-livestock-crime.md` (draft) makes it a crime against the Company.

## Check

| Rule | Result |
|---|---|
| R1 Job | met |
| R2 One question | broken on purpose: it is not an opponent |
| R4 Variant | met: cow and calf differ by look, size and place; behaviour is the same, which is right for one herd |
| R5 Warning | broken on purpose: no attack |
| R6 Tell | broken on purpose: no attack |
| R9 Home | met |
| R14 Fixed strength | met |
| R17 Placed and counted | met: nine animals, 0 XP |

**Needs:** a reaction from the farm's people when the player hurts or kills one (the draft spec above).
**Playtest:** 2026-12-30, by script: herd life, punches, death, loot, save and load. Not played by hand, sounds not judged by ear.
