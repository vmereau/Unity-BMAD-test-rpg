# CLAUDE.md — Assets/_Game/Data/NPCs/Theo

> Loaded when Claude accesses this NPC's data. Character sheet for Theo: read it before writing any dialogue, memory or behaviour.
> Part of the opening on the mountain pass (`spec-area-1-design-mountain-pass`). **His texts are written by `Editor/NPCs/PassCast.cs`** (`Tools/NPCs/Create Pass Cast`): change them there, a run overwrites the assets.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Theo |
| **Profession** | New worker, bound for the quarry |
| **Faction / Affiliation** | None |
| **Location** | The night camp, then the broken ledge behind the rock bridge. **He dies there in every case** |
| **Age** | Late 20s to 30s |

## Personality

| Field | Value |
|-------|-------|
| **Traits** | Gentle, curious, a little afraid of going alone |
| **Fears / Flaws** | Trusts old stones because they have held so far |
| **Desires / Goals** | Bring his daughter Lise, six, a piece of the old houses for beside her bed |

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Plain |
| **Main trait** | Explains himself, asks politely |
| **Tone** | Quiet, eager |
| **Voice** | Lent for now (`_voiceIsTemporary`): no line recorded |

**Sample line:**
> "She wants a piece of one, to put next to her bed. I can't send her any money before spring, but I can send her that."

## Background

He asks the player to come along to the ruins across the rock bridge. The ledge behind it is broken: he jumps first, onto a loose rock, and falls with it. If the player refuses, he goes alone at night and misses roll call. His body lies by the stream at the bottom of the gorge and can be found later: a little gold, a carved figure, and a letter his aunt Berthe wrote for Lise (`Document_TheosLetter`).

## Dialogue Writing Rules (NPC-specific)

- He never blames the player, whatever the answer
- The cracks are visible and he names them: no hint that he will die beyond that
