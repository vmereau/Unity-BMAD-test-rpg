# Creature sheet: Mountain hare

> Template version: 1.1
> Status: `implemented` (spec-area-1-nordic-mountains)
> Rules: [bestiary-rules.md](bestiary-rules.md). Design and check with `/creatures:design MountainHare`, build with `gds-quick-dev`.

A hare of the high valley: grey-brown, long black-tipped ears, white feet and belly already turning for winter. Game, not an opponent: it runs, and that is
all it does.

## Purpose

- **Job (R1):** This creature exists to make the player feel that the mountain lives without him, and to give a bow something to hunt, on the pass and in the woods, in act 1.
- **Question (R2):** can you get close enough without being heard? Sneak to about 10 m and shoot once.
- **Closest creature:** the ox gives meat too, but stands still. Nothing else in the valley runs from the player.

## Identity

| Field | Value |
|---|---|
| Name in game | Mountain Hare |
| Tier / level (R14) | T0, level 1, 8 HP: one arrow. Damage 0, no kill XP (`_xpOnKill` 0), so hunting is never a source of levels |
| Variant of (R4) | none |
| Assets | `EnemyType_Hare`, `Skittish_Hare` (its fright and pace), `Monster_Hare Variant`, `Art/Characters/Monsters/Hare/` |

## Build

| Field | Value |
|---|---|
| Model and rig | Tripo, text to model (`Hare/Source~/hare_tripo.glb`). Skeleton, weights and clips made in Blender by `Tools/Blender/make_hare.py`, on the ox's helpers. 0.60 m long, 3,418 triangles |
| Clips | idle, hop, run, sit up (alert), head down / nibble / head up, hit, death |
| Warning clip (R5) | sitting up on its hind legs, ears raised, looking at you: it is about to go |
| Behaviour | `SkittishAnimal` in place of a brain (`Scripts/AI/CLAUDE.md`) |

## Warning (R5)

It sits up and freezes. That is the player's last moment to stop moving, or to shoot.

## Attacks (R6)

None, on purpose.

## Life

- **Home (R9):** open grass with cover near: clearings, field edges, the grass beside the pass road. **Never found:** in the camp, on a road people use all day, underground.
- **When not fighting:** nibbles, stands, hops a few metres on. Always round the same place.
- **How it takes fright (m from the player):**

  | He is | It sits up at | It bolts at |
  |---|---|---|
  | sneaking | 9 | 4 |
  | standing still | 15 | 7 |
  | walking | 20 | 12 |
  | running | 30 | 20 |

- **When it bolts:** runs zigzag at 7.5 m/s (the player runs 6) until he is 32 m away, bending back towards its place. Watched for 6 s from closer than 15 m, it moves off by itself.
- **When hit:** squeals; one arrow kills it. It lies where it fell and can be searched.
- **Other creatures:** ignored by all of them (it has no faction).

## Group

- Always alone, or two that share a meadow and don't act together.

## Placement (R17)

`MountainLife/Hares`, 14 in all, placed by `Tools/World/Place Area 1 Mountain Life` and free to move by hand.

| Group | Place | Count | Why there | XP |
|---|---|---|---|---|
| `Hare_Pass*` | the pass road's grass, and past the bend | 4 | the first animal a new player meets on the way down | 0 |
| `Hare_WestFoot`, `Hare_Felling_*` | the valley's west foot and the cut wood | 3 | new grass between the stumps | 0 |
| `Hare_Fields_*` | south edge of the farm's fields | 2 | stubble and spilled grain | 0 |
| `Hare_HuntingGrounds_*`, `Hare_BackValley_*` | the Old Beeches | 4 | what the hunting camp lives on | 0 |
| `Hare_Knoll` | above the lake's south shore | 1 | seen against the sky from the shore | 0 |

## World

- **Who speaks of it:** nobody yet.
- **What it gives, and who wants it:** 1 raw hare meat (heals 6), roasted over a fire: roasted hare meat (heals 16 over time).
- **A true fact about hunting it:** it hears a walking man at 20 paces and a crouching one at 9.
- **Quest:** none.
- **Killing one:** nobody minds.

## Check

| Rule | Result |
|---|---|
| R1 Job | met |
| R2 One question | met: getting close, not fighting |
| R5 Warning | met: it sits up |
| R9 Home | met |
| R14 Level | met: T0, 0 XP |
| R17 Placement | met: 14 hares, 0 XP |
