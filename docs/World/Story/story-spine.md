# Story spine

> **Status: draft, 2026-12-28. Five decisions are open.** The frame of the main story, for [story-rules.md](story-rules.md). Work on it with
> `/story:design`. World and lore: `_bmad-output/narrative-design.md`. Once a decision is taken here, it wins over that document.
>
> **Settled** comes from Valentin's earlier decisions, with the source. **Proposed** is Claude's: nothing proposed is canon, and no quest, line or
> asset may use it, until Valentin says yes.

## Settled

- The valley (Area 1) is the game's prologue and first demo. It ends with an event the player brings about, which opens the next region
  (`Areas/area-001-company-encampment.md` → Overview).
- Three paths: Company, Free Workers, Independent. The first two have a point of no return: the Free Workers' at the Halt, the Company's in the fort, not
  designed (`free-worker-path.md`). The gang is outside of this.
- Stages 4 and 5 of the free worker path (the camp's strengths, the attack) are **parked**. This page names events; it doesn't design those quests.
- Workers are taken in under the keep and don't come back. Secret experiments take place there.
- The fort's elite guards answer to a mage, a high-ranking Company member who watches over the camp. Whether the mage is the camp's real leader is open.
- Brossard is "not a final boss: a mid-tier bully who feels enormous when the player has nothing" (his sheet). `world-index.md` still calls him the main antagonist.
- The ancients mastered magic and were destroyed by it. The mountains held that power in; the Company's road lets it leak out. Nobody in power knows, or cares.

---

## Decisions to take

In this order: each one feeds the next.

### D1. What do all paths of the valley share?

Today nothing. The valley can end with a free camp, an empty camp, a broken revolt, a crackdown, or the player walking away.

- **A (proposed): the paths meet under the keep.** Every path already has a reason to go in: the Free Workers to find their men, the runner for the
  Company's final choice in the fort, a loner by slipping past the archway guard (`docs/IDEAS.md`). Everyone sees the same thing there, and what
  they do about it is the ending.
- **B: the paths only meet at the west pass**, on the way out. Cheaper, but each path then needs its own climax.
- **C: no shared event.** Three separate endings: the most work (S10), and the next region has to fit all of them.

### D2. Who is the main antagonist?

- **A (proposed): the mage in the fort.** Settled lore already puts the elite guards and the experiments near them, and each path reaches them. Brossard stays
  the face of the first hours, and fears them.
- **B: a Company director**, far away, met later. Keeps the mystery, but the valley's end has nobody to face.
- **C: Brossard grows** into it. No new character, but it goes against his sheet.

### D3. What happens to the men under the keep?

It must fit what the player has already seen: worn-out men **and** the six best cutters were taken; no coffin is ever ordered; the bedding stays outside;
the doctor writes down the men who won't work again, once a month; Hobb asks "Why would they pick him?".

- **A (proposed): the land is in them.** Whoever lives and eats here for years soaks up its power (as beasts do in `_bmad-output/story-2026-05-03.md`). The
  old hands have the most, and the cutters worked right against the ancient stone. The mage draws it out to make weapons for the King's war. It answers Hobb's
  question: among the men the doctor writes down, the fort takes the ones who have been here longest. The mage's argument: these men were dying anyway, and each weapon shortens a war that kills
  thousands. And the player has started eating here too. *Weak point:* nothing in the game says yet how long Walter or the cutters
  have been here, and the list has no column for it, so clue 6 below has to be added.
- **B: weapons are tested on them**, as `narrative-design.md` says today. Simple and grim, but it doesn't explain the choice of men.
- **C: they are sent into the ruins** to open what the Company can't. Ties in with the Sealed Passage, but the men should then be seen around the quarry.

### D4. What does an ending look like?

- **A (proposed): a scene in the game at the west pass, then a few texts on pictures** about the people and places the player touched. The same scene serves
  all endings, with different people in it.
- **B: a pre-rendered film for each ending**, as planned today (five). The dearest form, and the hardest to change late.

### D5. How much do the ruins explain?

`SealedPassage` says that the ruins never explain themselves. `narrative-design.md` makes the ancients' end the game's central secret. Both can hold:

- **A (proposed): the ruins never explain; people do**, each knows a part, and nobody is sure. The valley only shows that the power is real, and leaking.
- **B: the ruins never explain, and nobody does.** The mystery stays open for good: then it can't carry the last part of the story.

---

## The valley: fixed events

*Proposed, following D1-A, D2-A and D3-A. "In game" is what exists today.*

| # | Event | True afterwards | What varies | Needs, and who takes over (S4) | State |
|---|---|---|---|---|---|
| V1 | **Arrival:** the beating on the stage | Robbed, in debt, nobody | The origin | Scripted | In game |
| V2 | **Somebody vouches for the player** | One group trusts them | Brossard, Hobb, Rocco, or the hunter | Any one of the four | Three of four in game |
| V3 | **The list:** men go up to the fort and don't come back | The player knows the question | Told by Hobb, sent by Brossard, or found alone | Hobb or Brossard; both dead: the handcart of bedding by the archway (check that it shows without the quest) | In game; the lone way isn't |
| V4 | **First sight of the mage** | The player has a face for the fort | Comes down to the square, receives the runner, or passes the player at night | Nobody else | Missing |
| V5 | **Under the keep:** the player sees what happens to the men | The answer (D3) | Fought in, let in, or crept in | An unwatched way in | Missing |
| V6 | **The night at the fort:** the player decides what becomes of it | The camp's fate | Free, emptied, or held harder than before; the mage stopped, helped, or left alone | The mage | Missing (event-002, event-003) |
| V7 | **The west pass:** leaving the valley | The ending, then the next region | Who comes along, who stays, what they say | Nobody: the road is there | Missing |

**What the next region remembers** (three facts at most): the camp's fate, the mage's fate, the side chosen.

## Mystery 1: where do the men go?

| # | Clue | Where (in game unless said) | What the player believes |
|---|---|---|---|
| 1 | The best cutters "moved up to the fort" | Stefan | A better job |
| 2 | Nobody at the fort has ever seen them | Stefan | A lie |
| 3 | No coffin for the fort; the doctor writes down the men who won't work again | Marten, Lambert, Remi | They get rid of the weak |
| 4 | Twenty-three names, no return | The list; Brossard's errand | It is organised |
| 5 | The bedding outside the archway; the two guards who each think the men leave on the other's watch | The handcart, the guards | They never came out |
| 6 | The men on the list are the ones who have been here longest | *Proposed (D3-A)*: Hobb, who saw each of them arrive, and a second place to find | It isn't about being weak |
| 7 | **Answer** | *Proposed:* under the keep (V5), then in the mage's own words | Next question: what is this power, and what happens now that the road lets it out? |

## Mystery 2: what happened to the ancients?

In game: the breathing behind the quarry's south face, and Luc, dead before the stone without a mark. The answer waits for D5.

## The main antagonist

*To fill in after D2:* name, want, best argument, what they fear, how people speak of them before V4, their three scenes (V4, one talk without a fight, V5 or
V6), and what they become in each ending.

## Endings

| Ending of the valley | Hint | Middle step | Aftermath |
|---|---|---|---|
| Free camp / empty camp / broken revolt | Hobb's hut | The word at the Halt; stage 4 (parked) | Missing |
| Crackdown | Brossard's thirty coins for Hobb's name | The final choice in the fort (to design) | Missing |
| Walking away | The fire across the river at night | Missing: the hunter | Missing |

**Of the whole game** (`narrative-design.md`): *Liberator* and *Company Asset* have a path. *The Ghost* and *Doombringer* have no middle step: decide after the
valley whether to give them one or cut them. *The Escapee* is an early way out, on purpose.

## Factions (S7)

| Faction | Goal | Best argument | Flaw the player sees | The one who disagrees |
|---|---|---|---|---|
| Company | Profit from the land | **Missing** in the game: only the debt | The beating, the list | Lambert, the doctor: "I thought it was the one decent thing they did here." Esteban grumbles too |
| Free Workers | Take the camp, live free | "They're our people" (Hobb) | Only told: Hobb let nine men go | **Missing** |
| Independents | To design | To design | To design | To design |
| The gang | To check | To check | To check | To check |

## Loose ends to settle with the story

- **The war:** only the origin texts mention it. No dialogue names the war, the King or a mage.
- **The pass:** Bonnet says it is closed ("With the pass closed there aren't many of those"); the lore says that it is open and sold to whoever can pay. If the war
  closed it, somebody should say so.
- **The GDD** ends the game on "the final boss", whom nothing names: D2 answers for the valley only.
