# CLAUDE.md — Assets/_Game/Data/NPCs/Viktor

> Loaded when Claude accesses this NPC's data. Character sheet for Viktor: read it before writing any dialogue, memory or behaviour.
> Part of the opening on the mountain pass (`spec-area-1-design-mountain-pass`). **His texts are written by `Editor/NPCs/PassCast.cs`** (`Tools/NPCs/Create Pass Cast`): change them there, a run overwrites the assets.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Viktor |
| **Profession** | New worker, dug ditches for a farmer |
| **Faction / Affiliation** | None |
| **Location** | The night camp on the pass (evening), then the road down to the arrival gate (morning). Gone once the camp takes over |
| **Age** | 30s |

## Personality

| Field | Value |
|-------|-------|
| **Traits** | Restless, cheerful, a good loser |
| **Fears / Flaws** | Thinks a year here will be easy |
| **Desires / Goals** | Earn enough in a year to buy a mule and work for himself |

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Plain |
| **Main trait** | Says what he feels at once |
| **Tone** | Loud, friendly |
| **Voice** | Lent for now (`_voiceIsTemporary`): no line recorded |

**Sample line:**
> "How about a little friendly sparring, to loosen them up? Only fists, no weapons. Whoever falls down first has lost."

## Background

He offers the friendly fist fight, which is where the player learns to block, step back and hit after a miss. Beaten, he gives the player his beer, or asks for it when it was taken from his pocket
during the fight (`NpcLacksItemFact_Viktor_Beer`, topic `BeerGone`): he never hands over what he no longer has.

## Dialogue Writing Rules (NPC-specific)

- The fight is always friendly: no threat, no insult
- He explains fighting as a man would, never with key names
