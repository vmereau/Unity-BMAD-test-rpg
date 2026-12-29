# Creature sheet: {Name}

> Template version: 1.1
> Status: `draft` | `ready` (agreed, not built) | `implemented`
> Rules: [bestiary-rules.md](bestiary-rules.md). Design and check with `/creatures:design {Name}`, build with `gds-quick-dev`.

## Purpose

- **Job (R1):** This creature exists to make the player ___, in ___, in act ___.
- **Question (R2):** what the player must do differently against it.
- **Closest creature:** which one, and the difference.

## Identity

| Field | Value |
|---|---|
| Name in game | what people call it |
| Tier / level (R14) | from `_bmad-output/balance.md` |
| Variant of (R4) | none, or: which creature, its look, its place, its behaviour |
| Assets | `EnemyType_*`, prefab |

## Build

| Field | Value |
|---|---|
| Model and rig | source; which other creature uses or could use this rig |
| Clips | have: … / missing: … |
| Warning clip (R5) | the clip that can serve; if none: made from which clip, a new one (cost), or idle and a sound for now (R5 stays a gap) |

## Warning (R5)

| Field | Value |
|---|---|
| Pose | the clip, used for nothing else |
| Sound | |
| Distances and time | `DetectionRange` / `WarningRange` / `WarningEngageTime`; `CloseWarningTime` (1 s) and `AwarenessFillTime`; time needed to leave |
| Met at close range? | where, and which trace comes before |

## Attacks (R6)

| Attack | Tell | Tell → hit | Player's answer | Opening after it |
|---|---|---|---|---|
| | pose, sound | s | block, dodge, step back... | |

## Life

- **Home (R9):** one or two habitats. **Never found:** …
- **When not fighting:** …
- **Other creatures:** hunts / flees / ignores / shares ground with …

## Group

- Alone or how many, and how they attack together.

## Placement (R17)

| Group | Place | Count | Why there | XP |
|---|---|---|---|---|

Seen or heard from where, and the way round: …

## World

- **Who speaks of it:** … **What it gives, and who wants it:** … **A true fact about fighting it:** … **Quest:** …

## Check

| Rule | Result |
|---|---|
| R1 Job | met / broken on purpose (why) / gap |
| R2 One question | |
| R4 Variant | |
| R5 Warning | |
| R6 Tell | |
| R9 Home | |
| R14 Fixed strength | |
| R17 Placed and counted | |

**Needs:** what the game can't do yet and this creature asks for.
**Playtest:** not played yet, or the result and its date.
