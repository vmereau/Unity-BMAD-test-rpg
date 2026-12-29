# Creature sheet: Giant rat

> Template version: 1.0
> Status: `implemented` (before the rules; sheet written 2026-12-28 from the assets and docs, not played;
> the job and question lines are a reading of what was built, for the user to correct)
> Rules: [bestiary-rules.md](bestiary-rules.md). Specs: `spec-giant-rat-monster`, `spec-giant-rat-size`.

## Purpose

- **Job (R1):** This creature exists to make the player win a first fight against several enemies, outside the camp, early in act 1.
- **Question (R2):** keep your back covered: they are weak, but there are five.
- **Closest creature:** the wolf: also a bite, but fewer, stronger, and it knocks down.

## Identity

| Field | Value |
|---|---|
| Name in game | Giant Rat |
| Tier / level (R14) | T0, level 1 |
| Variant of (R4) | none |
| Assets | `EnemyType_GiantRat`, `Monster_GiantRat Variant` |

## Build

| Field | Value |
|---|---|
| Model and rig | HEROIC FANTASY pack, giant rat; nobody else uses it |
| Clips | have: idle, walk, run, hit, death, bite, warning (`GiantRat@Taunt`, 2 s) / missing: rest slots point at idle |

## Warning (R5)

| Field | Value |
|---|---|
| Pose | head up, jaws open |
| Sound | a raspy screech (`Cue_RatWarning`), once for rats that notice within 0.4 s of each other |
| Distances and time | 10 m / 5 m / 3 s, and at least 1 s when noticed closer (`CloseWarningTime`); awareness fills in 0.3 s; 2.7 s needed to leave: fits |
| Met at close range? | not likely: an open shore. Trace: three chewed snares |

## Attacks (R6)

| Attack | Tell | Tell → hit | Player's answer | Opening after it |
|---|---|---|---|---|
| Bite (pierce) | it rears up on its hind legs with a sharp squeak (`Cue_RatAttack`), then lunges | 0.37 s | block, or kill it first: about 3 HP a bite | 1.5 s between bites |

Built from the pack's bite with the pose held (`MonsterBiteBuilder`, `spec-monster-bite-tells`): the pose is reached at 0.17 s and is only just still held after the 0.25 s blend into the attack (0.37 s leaves no more room).

## Life

- **Home (R9):** the water's edge, near ruins or a hollow. **Never found:** in the camp: "Not the kitchen kind" (*proposed*).
- **When not fighting:** wanders about its place.
- **Other creatures:** eats what the snares catch.

## Group

- Five, spread along the shore. They defend each other, and all those in reach bite at once.

## Placement (R17)

| Group | Place | Count | Why there | XP |
|---|---|---|---|---|
| `Enemies/ShoreRats` | north lake shore, below the ruins | 5 | eat what Esteban's snares catch | 50 |

Seen from the bank above. Nothing forces the player down there.

## World

- **Who speaks of it:** Esteban. **What it gives:** raw meat to roast. **A true fact about fighting it:** keep the slope or a rock at your back.
  **Quest:** *Rats on the Shore*.

## Check

| Rule | Result |
|---|---|
| R1 Job | met |
| R2 One question | met, by number |
| R4 Variant | does not apply |
| R5 Warning | met: a player walking straight up is warned at 5.1 to 5.5 m, running up at 2.8 m. It warns for 1 s even up close (played by script 2026-12-29) |
| R6 Tell | met: 0.37 s for T0, with its own sound (2026-12-29) |
| R9 Home | met |
| R14 Fixed strength | met |
| R17 Placed and counted | met |

**Needs:** nothing required. To watch in a playtest: whether its short rear-up is seen.
**Playtest:** warning checked in Play by script (2026-12-29): pose, sound, standing down. Bite too: sound on its first frame, hit at 0.38 s; a block or a roll begun 0.29 s in works. How it reads and sounds to a player: not judged yet. The rest was not played for this sheet. To watch: how many of the five really bite at the same time.
