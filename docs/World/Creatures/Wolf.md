# Creature sheet: Wolf

> Template version: 1.0
> Status: `implemented` (before the rules; sheet written 2026-12-28 from the assets and docs, not played;
> the job and question lines are a reading of what was built, for the user to correct)
> Rules: [bestiary-rules.md](bestiary-rules.md). Specs: `spec-wolf-pair-meadow`, `spec-wolf-den-interior`, `spec-wolf-loot`.

## Purpose

- **Job (R1):** This creature exists to make the player look for a better way in than the open one, in the woods by the farm, in act 1.
- **Question (R2):** don't take a bite unready: it knocks you down, and there is a second one.
- **Closest creature:** the giant rat. Esteban gives nearly the same advice for both ("never let one get behind you" / "don't let them get all round
  you"). The wolf's own part is the knockdown.

## Identity

| Field | Value |
|---|---|
| Name in game | Wolf |
| Tier / level (R14) | T1, level 5 |
| Variant of (R4) | none |
| Assets | `EnemyType_FantasyWolf`, `Monster_FantasyWolf Variant` |

## Build

| Field | Value |
|---|---|
| Model and rig | HEROIC FANTASY pack, `SK_FantasyWolf`; nobody else uses it |
| Clips | have: idle, walk, run, hit, death, bite, lie down, rest, get up / missing: a warning |

## Warning (R5)

| Field | Value |
|---|---|
| Pose | **none**: it turns to the player in its idle pose. A resting wolf gets up first (1.2 s), which does show |
| Sound | **none** |
| Distances and time | 10 m / 5 m / 3 s; 2.7 s needed to leave: fits |
| Met at close range? | on its shelf, coming over the hill. Trace: drag marks, the pack, the calf, bones |

## Attacks (R6)

| Attack | Tell | Tell → hit | Player's answer | Opening after it |
|---|---|---|---|---|
| Bite (pierce, knocks down) | the head snaps forward | **0.2 s** | block early, or stay out of reach | 2 s between bites |

## Life

- **Home (R9):** a den under a rock, with open straw in front of it. **Never found:** on roads, in the camp (*proposed*).
- **When not fighting:** lies on its shelf by the calf, and goes back to it after a fight.
- **Other creatures:** none.

## Group

- Two. They defend each other and can bite at the same time.

## Placement (R17)

| Group | Place | Count | Why there | XP |
|---|---|---|---|---|
| `Enemies/MeadowWolves` | the shelf above the wolf meadow | 2 | guard the den and the farmhand's body | 100 |

Seen from the meadow's edge, under the bare beech. Way round: over the hill, from the cave side.

## World

- **Who speaks of it:** Tellier, Esteban, Pim, Vogel, Gerrit. **What it gives:** a pelt (its text says that traders pay well for one) and raw meat to roast.
  **A true fact about fighting it:** come over the hill, not across the straw. **Quest:** *One Calf Short*.

## Check

| Rule | Result |
|---|---|
| R1 Job | met |
| R2 One question | weak: close to the rat, apart from the knockdown |
| R4 Variant | does not apply |
| R5 Warning | **gap:** no pose, no sound |
| R6 Tell | **gap:** 0.2 s, the shortest of the three and on the strongest; 0.4 s wanted |
| R9 Home | met |
| R14 Fixed strength | met |
| R17 Placed and counted | met |

**Needs:** a visible warning and its sound; the bite retimed. To set it further apart from the rat: attacks in turn, one in front while the other goes round.
**Playtest:** not played for this sheet.
