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
| Clips | have: idle, walk, run, hit, death, bite, lie down, rest, get up, warning (`FantasyWolf@IdleAggressive`, 2 s). Unused: `Howl`, `JumpBite`, `RunBite` |

## Warning (R5)

| Field | Value |
|---|---|
| Pose | crouched, teeth bared: a snarl. A resting wolf gets up first (1.2 s) |
| Sound | a low growl (`Cue_WolfWarning`), at once, even while it gets up. Two wolves that notice within 0.4 s of each other growl once |
| Distances and time | 10 m / 5 m / 3 s, and at least 1 s when noticed closer (`CloseWarningTime`); awareness fills in 0.3 s; 2.7 s needed to leave: fits. Lying down, it stands up first (1.2 s), then warns |
| Met at close range? | on its shelf, coming over the hill. Trace: drag marks, the pack, the calf, bones |

## Attacks (R6)

| Attack | Tell | Tell → hit | Player's answer | Opening after it |
|---|---|---|---|---|
| Bite (pierce, knocks down) | the head thrown back, jaws wide open, with a snapping bark (`Cue_WolfAttack`) | 0.53 s | block or dodge on the bark, or stay out of reach | 2 s between bites |

Built from the pack's bite with the pose held (`MonsterBiteBuilder`, `spec-monster-bite-tells`): the pose is reached at 0.2 s and still held after the 0.25 s blend into the attack.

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

- **Who speaks of it:** Tellier, Esteban, Pim, Vogel, Gerrit, Old Hobb, and the hunter who mends arrows. **What it gives:** a pelt (its text says that traders pay well for one) and raw meat to roast.
  **A true fact about fighting it:** come over the hill, not across the straw. **Quest:** *One Calf Short*.

## Check

| Rule | Result |
|---|---|
| R1 Job | met |
| R2 One question | weak: close to the rat, apart from the knockdown |
| R4 Variant | does not apply |
| R5 Warning | met: a player walking straight up sees it stand up at 8.5 m and is warned at 4.6 m (it was lying down); running up, at 1.5 m. It warns for 1 s even up close (played by script 2026-12-29) |
| R6 Tell | met: 0.53 s, the longest of the three, with its own sound (2026-12-29) |
| R9 Home | met |
| R14 Fixed strength | met |
| R17 Placed and counted | met |

**Needs:** nothing required. To set it further apart from the rat: attacks in turn, one in front while the other goes round.
**Playtest:** warning checked in Play by script (2026-12-29): pose, sound, standing down. Bite too: sound on its first frame, hit at 0.54 s; a block or a roll begun 0.45 s in works. How it reads and sounds to a player: not judged yet. The rest was not played for this sheet. The two growled 0.9 s apart, so their growls overlap.
