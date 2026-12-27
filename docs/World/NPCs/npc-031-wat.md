# NPC 031 — Walter

> id: npc-031
> type: npc
> name: Walter
> status: implemented
> location: area-001 — the Wretches' Corner, by the shared fire
> faction: none
> role: an injured quarryman the Company has no more use for
> personality: polite, patient, exact, ashamed of needing help
> unity-asset: Assets/_Game/Data/NPCs/Wat/
> quests-given: (none)
> quests-involved: `PairOfCrutches`, `WhatHarlTook`, `BetterWorkBetterFood`
> events: (none)
> knows-of: the quarry, the Wretches' Corner, who comes to the fire at night

---

## Identity

A quarryman in his 40s with a ruined back. A block came off the sledge while he was holding the rope. The Company gave his bed to the next man and moved him to the Wretches' Corner.

**Looks:** mid-40s, balding, ginger-brown stubble, weathered (a worker's face for now: `WorkerD`).

---

## Role in Area

He is the reason the player has to stand up to Zoller, then the reason to look into the fort. He is not a rebel and knows nothing about Hobb.

**Daily rhythm:** 06–22 on the log by the fire, 22–06 asleep in the lean-to beside it.

---

## Personality

**Tone:** soft, polite, a little formal
**Vocabulary:** plain working words
**Quirks:** apologises for not getting up
**Taboo topics:** his purse, until asked
**Sample line:** "I'll fall over a few times first. That's all right."

---

## Relationships

| NPC | Relationship |
|-----|-------------|
| Marten | Made his crutches for nothing |
| Zoller | Takes his purse (`WhatHarlTook`) |
| Hobb | Knows him as a kind neighbour, nothing more |

---

## Dialogue Topics

| Topic ID | Trigger | Summary |
|----------|---------|---------|
| Welcome | first talk | Who he is, what happened to his back |
| Back | after the first talk | How he is |
| Crutches | `PairOfCrutches` started | Give him the crutches, or charge five coins |

---

## Open Threads

- A face and a voice of his own
- What becomes of him after the fort (`BetterWorkBetterFood`, `ShutTheDoor`)
