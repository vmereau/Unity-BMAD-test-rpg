# NPC 038 — Pascal

> id: npc-038
> type: npc
> name: Pascal
> status: implemented
> location: area-001 — Wretches' Corner
> faction: none
> role: quarryman with a bad knee, a farm hand before that
> personality: cheerful, talkative, trusting
> unity-asset: Assets/_Game/Data/NPCs/Jory/
> quests-given: (none)
> quests-involved: `BetterWorkBetterFood`, `PairOfCrutches`, `TheSweepings`
> events: (none)
> knows-of: who sits at the fire in the Wretches' Corner

---

## Identity

He is the second name on the fort's list. If Walter is dead when Hobb asks about the fort, it's Pascal who is on it in his place. When Walter is gone, he can take the crutches and the sweepings meant for him.

**Looks:** 50s, a worker's face for now: `WorkerF`.

---

## Role in Area

Walter's neighbour at the fire. He keeps the favours for Walter possible once Walter is gone.

**Daily rhythm:** The Wretches' Corner: by the shared fire 06–22, asleep in an alcove of the Shelves 22–06.

---

## Personality

**Tone:** bright, chatty
**Vocabulary:** plain words, many of them
**Quirks:** sure that things are about to get better
**Taboo topics:** None
**Sample line:** "It isn't so bad. Walter keeps the fire in and I do the talking, so we both do what we're good at."

---

## Relationships

| NPC | Relationship |
|-----|-------------|
| Walter | His company at the fire |
| Hobb | Knows him as a kind neighbour, nothing more |

---

## Dialogue Topics

| Topic ID | Trigger | Summary |
|----------|---------|---------|
| Corner | from the start | How he came here |
| WatGone | 12 h after Walter was left on the list | He has Walter's blanket, and hopes to be next |
| Crutches, Sweepings | the favour accepted, Walter gone to the fort | Give them to him |
| Fort | he is on the list, until the cart (12 h after his name was crossed out) | He is happy to be leaving |
| FortCrossed | 12 h after his name was crossed out, once | They didn't call him. Told why, he thanks the player |

---

## Open Threads

- A face and a voice of his own
- With Walter dead he has only `Fort`, then `FortCrossed` once: before and after that he has no topic
