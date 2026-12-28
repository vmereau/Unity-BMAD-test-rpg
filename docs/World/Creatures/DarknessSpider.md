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
| Clips | have: idle, walk, run, death, bite / missing: a warning; a hit reaction (its slot plays idle). The pack has at least one threat clip, `DarknessSpider@CrawlThreat` |

## Warning (R5)

| Field | Value |
|---|---|
| Pose | **none**: it turns to the player in its idle pose |
| Sound | **none** |
| Distances and time | 9 m / 5 m / 3 s; 2.3 s needed to leave: fits |
| Met at close range? | yes, in the cave. The spider outside the mouth announces the others; webs and egg sacs are in the alcove only |

## Attacks (R6)

| Attack | Tell | Tell → hit | Player's answer | Opening after it |
|---|---|---|---|---|
| Bite (pierce) | a lunge: the fangs come forward | **0.23 s** | block early, or stay out of its short reach | 2 s between bites |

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
| R5 Warning | **gap:** no pose, no sound |
| R6 Tell | **gap:** 0.23 s; 0.4 s wanted |
| R9 Home | met |
| R14 Fixed strength | met |
| R17 Placed and counted | met |

**Needs:** a question of its own (to choose with the user), a visible warning and its sound, the bite retimed.
**Playtest:** not played for this sheet.
