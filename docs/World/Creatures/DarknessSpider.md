# Creature sheet: Darkness spider

> Template version: 1.0
> Status: `implemented` (before the rules; sheet written 2026-12-28 from the assets and docs, not played;
> the job and question lines are a reading of what was built, for the user to correct)
> Rules: [bestiary-rules.md](bestiary-rules.md). Specs: `spec-area-1-spider-cave`, `spec-sealed-passage-goat-track`.

## Purpose

- **Job (R1):** This creature exists to make the player pay for a shortcut or a secret, off the roads, in act 1.
- **Question (R2):** **none yet**. It walks up and bites; whatever works on the others works on it.
- **Closest creature:** a wolf without the knockdown.

## Identity

| Field | Value |
|---|---|
| Name in game | Darkness Spider; people say "the spiders" |
| Tier / level (R14) | T1, level 3 |
| Variant of (R4) | none. The planned brood mother is a variant of this one: her own look, her alcove, and one behaviour |
| Assets | `EnemyType_DarknessSpider`, `Monster_DarknessSpider Variant` |

## Build

| Field | Value |
|---|---|
| Model and rig | HEROIC FANTASY pack; the brood mother can reuse the rig |
| Clips | have: idle, walk, run, death, bite, warning (`DarknessSpider@IdleThreat`, 2 s) / missing: a hit reaction (its slot plays idle). Unused, for a question of its own: a web throw (`ThrowSpiderWebThreat`, 0.5 s) and a jumping bite (`JumpBiteThreat`, 0.9 s) |

## Warning (R5)

| Field | Value |
|---|---|
| Pose | front legs raised |
| Sound | a dry hiss with clicks (`Cue_SpiderWarning`), once for spiders that notice within 0.4 s of each other |
| Distances and time | 10 m / 5 m / 3 s, and at least 1 s when noticed closer (`CloseWarningTime`); awareness fills in 0.3 s; 2.7 s needed to leave: fits |
| Met at close range? | yes, in the cave. The spider outside the mouth announces the others; webs and egg sacs are in the alcove only |

## Attacks (R6)

| Attack | Tell | Tell → hit | Player's answer | Opening after it |
|---|---|---|---|---|
| Bite (pierce) | a lunge: the fangs come forward | **0.23 s** | block early, or stay out of its short reach | 2 s between bites |

The controller blends into the attack over 0.25 s, so the bite can hit before its pose is fully showing: the tell is weaker than 0.23 s (read, not watched).
The bite clip loops, unlike the other two creatures' clips: its hitbox can open again for about 0.02 s as the attack ends. To turn off with the retiming.

## Life

- **Home (R9):** caves and bare rock out of the way. **Never found:** in the woods and fields (*proposed*).
- **When not fighting:** wanders about its place.
- **Other creatures:** none.

## Group

- Three per place, apart from each other. They defend each other.

## Placement (R17)

| Group | Place | Count | Why there | XP |
|---|---|---|---|---|
| `Enemies/CaveSpiders` | spider cave: one at the mouth, two in the chamber | 3 | guard the cave, the way to its ancient side | 90 |
| `SealedPassage/GoatTrack` | the shelf east of the ring | 3 | guard the other way into the ring | 90 |

The one at the mouth is seen first. The cave and the track are both optional.

## World

- **Who speaks of it:** Zoller and Esteban, in passing. **What it gives:** four legs and a head, trade goods; no recipe, quest or person asks for them. **A true fact about
  fighting it:** nobody gives one. **Quest:** none.

## Check

| Rule | Result |
|---|---|
| R1 Job | met |
| R2 One question | **gap** |
| R4 Variant | does not apply yet |
| R5 Warning | met: a player walking straight up is warned at 7.1 m, running up at 5.1 m. It warns for 1 s even up close (played by script 2026-12-29) |
| R6 Tell | **gap:** 0.23 s; 0.4 s wanted |
| R9 Home | met |
| R14 Fixed strength | met |
| R17 Placed and counted | met |

**Needs:** a question of its own (to choose with the user), the bite retimed.
**Playtest:** warning checked in Play by script (2026-12-29): pose, sound, standing down. The rest was not played for this sheet.
