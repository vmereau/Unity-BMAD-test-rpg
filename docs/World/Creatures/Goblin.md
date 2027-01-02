# Creature sheet: Goblin

> Template version: 1.1
> Status: `first pass` (built 2026-12-30: data, clips, prefab; not placed, not played; the job, question and home lines are for the user to correct)
> Rules: [bestiary-rules.md](bestiary-rules.md). Design and check with `/creatures:design Goblin`, build with `gds-quick-dev`.

## Purpose

- **Job (R1):** This creature exists to make the player choose between sneaking, leaving and fighting for the first time, in the ruins across the gorge, during the opening.
- **Question (R2):** leave when it tells you to, or draw one away from the other: one is hard, two at once probably kill you.
- **Closest creature:** the giant rat: also weak and also in a group, but rats rush in together; a goblin threatens for a long time, comes in, cuts, and steps back out.

## Identity

| Field | Value |
|---|---|
| Name in game | Goblin |
| Tier / level (R14) | T1, level 3: 40 HP, 12 damage a cut, armor 5, 30 XP |
| Variant of (R4) | none |
| Assets | `EnemyType_Goblin`, `CombatStyle_Goblin`, `Monster_Goblin Variant` |

## Build

| Field | Value |
|---|---|
| Model and rig | HEROIC FANTASY pack, goblin with two daggers (sword, shield and slingshot removed), scale 0.86: 1.29 m in its crouched stance. Nobody else uses the rig |
| Clips | have: idle with a look left and right, walk, run, back step, warning, two attacks, hit, death, sit down / asleep / get up / missing: side steps (it circles with the back step clip) |
| Warning clip (R5) | made from the pack's guard and hit poses, used for nothing else |

## Warning (R5)

| Field | Value |
|---|---|
| Pose | bent forward, scrapes its blades across each other twice, then throws its arms wide |
| Sound | a rasping cry (`Cue_GoblinWarning`: the rat's clips at 0.7 to 0.78 pitch, *placeholder*) |
| Distances and time | 8 m / 3 m / 5 s, and at least 2 s when noticed closer (`CloseWarningTime`); awareness fills in 0.3 s; 2.7 s needed to leave: fits |
| Met at close range? | likely, in a small room: hence 2 s and not 1. Trace: to place with the room (things fallen from the road, bones) |

## Attacks (R6)

| Attack | Tell | Tell → hit | Player's answer | Opening after it |
|---|---|---|---|---|
| Double cut (slash, two hits), when the player is already at arm's length | right arm drawn back level with the shoulder, sharp cry (`Cue_GoblinAttack`) | 0.47 s, second cut at 0.80 s | block both, or step back after the first | 0.6 s of recovery, then it backs off |
| Plunge (slash, one hit), when it arrives running | both blades held up over its head, same cry | 0.54 s | step aside or hit it while its arms are up | 0.4 s bent double, then it backs off |

One swing every 2.4 s at most. A hit taken before the blades start to move stops the attack.
On a new player (40 HP, armor 3) a cut or a plunge takes 9 HP: five hits kill. Fists kill a goblin in 4 blows, a starter weapon in 3 or 4.

## Life

- **Home (R9):** abandoned ruins and holes nobody wants, close to a road. **Never found:** in the open, near the camp.
- **When not fighting:** sits asleep with its head on its knees, or stands and looks around, a step or two from its place.
- **Other creatures:** same side as the other monsters for now (`Faction_Monsters`): it does not fight them.
- **Why it is here:** one of the tribes the Company pushed out of the valley. It picks up what falls from the road.

## Group

- Two. When one fights, the other joins, **even asleep or behind a wall**, if the player is within 8.1 m of it (90 % of `DisengageRange`): this is the
  rule for all monsters. Fought further away than that, they come one after the other.

## Placement (R17)

| Group | Place | Count | Why there | XP |
|---|---|---|---|---|
| `PassGoblins` | the ruins across the gorge: one on the terrace, one asleep in the window room | 2 | live there, keep what they picked up | 60 |

The one on the terrace stands awake and is met first; a fight with it does not wake the sleeper, two rooms further in beside the chest (tried in Play, 2027-01-02). The way round: to decide with the interior.

## World

- **Who speaks of it:** nobody yet. **What it gives, and who wants it:** 5 gold and a clay pipe (picked up on the road); nobody asks for it.
  **A true fact about fighting it:** it steps back after each attack: follow it then. **Quest:** none.

## Check

| Rule | Result |
|---|---|
| R1 Job | met on paper |
| R2 One question | met on paper |
| R4 Variant | does not apply |
| R5 Warning | met in the data; the sound is the rat's, lowered: gap until it has its own |
| R6 Tell | met in the clips: 0.47 s and 0.54 s, two silhouettes; both share one sound |
| R9 Home | met |
| R14 Fixed strength | met |
| R17 Placed and counted | gap: not placed |

**Needs:** its own voice; a leash to its home (today it only gives up at 9 m from the player, or 1.5 s after losing sight; in the scene, a `Burrow` NavMesh volume
across the way out stops it); side steps in `MonsterAnimationDriver`; a warning or attack test of its own (`MonsterWarningTests` takes it as is, `MonsterBiteTests` does not).
**Playtest:** not played yet.
