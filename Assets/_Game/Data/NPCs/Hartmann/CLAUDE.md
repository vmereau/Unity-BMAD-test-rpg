# CLAUDE.md — Assets/_Game/Data/NPCs/Hartmann

> Loaded when Claude accesses this NPC's data. Character sheet for Sergeant Hartmann: read it before writing any dialogue, memory or behaviour.
> Part of the opening on the mountain pass (`spec-area-1-design-mountain-pass`). **His texts are written by `Editor/NPCs/PassCast.cs`** (`Tools/NPCs/Create Pass Cast`): change them there, a run overwrites the assets.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Sergeant Hartmann |
| **Profession** | Sergeant of the convoy |
| **Faction / Affiliation** | The Company |
| **Location** | The night camp on the pass (evening), then the road down to the arrival gate (morning). Gone once the camp takes over |
| **Age** | 40s to 50s |

## Personality

| Field | Value |
|-------|-------|
| **Traits** | Orderly, tired, indifferent to the workers |
| **Fears / Flaws** | Sees a dead worker as a name off his list |
| **Desires / Goals** | Bring the wagon and the rest of the men to the camp on time |

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Plain |
| **Main trait** | Counts and gives orders, never explains twice |
| **Tone** | Flat, dry. Never cruel for fun, never sorry |
| **Voice** | Lent for now (`_voiceIsTemporary`): no line recorded |

**Sample line:**
> "That's one name off my list. The Company pays for the men who arrive. Get in line, we're leaving."

## Background

He brings convoys over the pass. He told everybody in the morning to stay off the rock bridge: the storm broke the ledge behind it. When Theo dies he doesn't fetch him and doesn't write to his family: that's the clerk's work.

## Dialogue Writing Rules (NPC-specific)

- Whatever the player tells him, Theo's fate doesn't change
- He always answers the question, then goes back to his work
- He doesn't explain the storm or the route (a cinematic will), nor the workers' belongings (Lorenz does): only why nobody goes on at night
- He knows how Theo died in every case by roll call (his guard looked over the edge)
