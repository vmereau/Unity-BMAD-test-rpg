# Story rules

> **Status: adopted 2026-12-28.** Eight rules for the main story: its fixed events, its antagonist, its mysteries, its endings, its factions.
> `/story:design` uses them, and `/quests:design` checks a quest that carries a story event against them. The story itself is in
> [story-spine.md](story-spine.md).
> Source: the research on story in acclaimed RPGs
> (`_bmad-output/planning-artifacts/research/competitive-story-and-narrative-design-in-rpgs-accla-2026-12-28/research.md`). The numbers are the report's,
> with an **S** so they don't mix with the quest rules (R1...). Numbers marked *ours* are starting values, not evidence.

A rule broken on purpose is fine: the spine says which one and why, in one line. A side quest follows the quest rules only, plus S5.

| Rule | In one sentence |
|---|---|
| **S3 Spine** | A short list of events happens on every path; only who, how and at what cost varies |
| **S4 Any death** | Killing anybody can close a path, never the story |
| **S5 Honest urgency** | Nobody states a deadline that the game doesn't enforce |
| **S7 Faction voice** | Each faction has a goal, its best argument, a flaw that shows, and a likeable member who disagrees |
| **S8 Antagonist on stage** | The player meets the main antagonist early, more than once, and hears why |
| **S10 Count first** | A branch has a size in lines before it is approved |
| **S12 Ending first** | An ending has a hint, a middle step and an aftermath, and a rough version is playable early |
| **S15 Mystery chain** | Each mystery has clues, an answer, and a moment when it is told |

---

## S3. Spine

- Each part of the story lists its fixed events. For each: what is always true afterwards, and what varies (who is there, what they say, what it costs).
- Paths may be very different **between** two fixed events. They meet again at the next one.
- What a later part must remember from an earlier one: **three facts at most** (*ours*).

## S4. Any death

- Each fixed event lists the people it needs and who or what takes over if they are dead: another person, a letter, a door the player can open alone.
- A path may close for good when its leader dies, as Hobb's does. Test the worst case: with **every** path leader dead, can the player still
  reach the end of this part?

## S5. Honest urgency

- A line with "tonight", "tomorrow", "soon" or "before it's too late" names the trigger that enforces it, in the spec. No trigger: reword it.
- "Tonight" is fine when the offer waits for the next night too, and somebody says so.
- After each fixed event, somebody gives the player a reason to take their time.

## S7. Faction voice

Four lines per faction, each with the scene or line where the player hears it:

1. **Goal**, in one sentence.
2. **Best argument:** something a decent person could agree with.
3. **Flaw:** something it does that hurts people, seen by the player.
4. **The one who disagrees:** a member the player can like, who isn't a traitor by trade.

## S8. Antagonist on stage

- At least three scenes before the last one (*ours*): one without a fight, one with an argument the player could accept.
- Before the first scene, people already talk about them. The player can link each thing they suffered to them.
- One main antagonist per part. The others work for them or against them.

## S10. Count first

- Each proposed branch carries an estimate: quests, texts, words, new people, new places. No estimate, no approval.
- **What a story quest costs here** (counted 2026-12-28, about): *Lighter Work* 85 texts and 1,500 words, *Shut the Door* 40 texts and 740 words. All
  the NPC text of the game is about 1,470 texts and 22,000 words, choices and barks included.
- So five quests on each of three separate paths is about 17,000 words: most of what has been written so far. That is what S3 avoids.

## S12. Ending first

- Each ending names an early hint, a middle step the player takes towards it, and what it leaves behind for people and places. One that
  lacks any of the three is cut or merged.
- Before a part's quests are written in detail, its ending has a place, the people there and a last line. A rough version, with placeholder text in a place
  that exists, runs before the rest of the part is built.
- Cheapest form first: a scene in the game, then text on a picture. A pre-rendered film comes last, if ever: it can't be changed late.
- The last part keeps people to talk to.

## S15. Mystery chain

- A table per mystery: the question, the clues in order, what the player believes after each, the answer, who tells it and when.
- Write the **answer** before the next clue. A clue that doesn't fit the answer is a promise nobody can keep.
- Each clue the player needs exists in two places, and at least one is a person or an action, never only a document or the scenery.
- The answer opens the next question.

---

## Tried on the valley's three paths

Read from the docs and assets, not played (2026-12-28, before the decisions of 2026-12-29: the spine now answers several of these gaps on paper, none is
in the game yet).

| Rule | Free Workers | Company | Independent |
|---|---|---|---|
| S3 | **Gap for all three:** no list of shared events. All three have a reason to go into the fort, but no document says that they meet there | same | same |
| S4 | Closes if Hobb, Nye or Sandro dies: allowed | Closes if Brossard dies, or if one of four quests fails: allowed | Its contact, the hunter across the river, isn't designed |
| | **Gap:** with Hobb and Brossard dead, nothing leads to the end of the valley | | |
| S5 | Met: Walter is taken twelve hours after the decision, and Hobb waits "every night after nine" | **Small gap:** Brossard's "The offer stands until I change my mind, and I will not warn you when I do." He never does | Nothing yet |
| S7 | Goal, argument: met. Flaw: only told. Nobody disagrees | Goal met. Disagrees: Lambert, the doctor. **Gap:** its only argument is the debt | Nothing yet |
| S8 | **Gap for all three:** the fort's master has no name, no scene, and nobody mentions them | same | same |
| S10 | Stages 4 and 5 not counted | Not counted | Not counted |
| S12 | Three possible endings, as labels | One line (event-003) | One line, no event |
| S15 | Very good up to the archway: six sources, people and documents. **Gap:** no answer written | Brossard's own errand leads to the same list: good. Same gap | Only an idea (`docs/IDEAS.md` → *Under the keep*) |

What changed after the test: S3 limits what a later part remembers, because the valley alone can already end in four ways; S4 allows a path to close and tests
the worst case instead; S15 asks for the answer before the next clue.

---

## Advice, not checked

- **S1** the first goal is small and personal, and can wait: already true here. **S2** a nobody earns named people's respect: already true (Hobb's favours).
- **S6** each part changes places the player knows. **S11** spend path differences early, and keep one scene per path for the end.
- **S9** choices come back aloud: quest rule R6. **S13** people to talk to near the end: in S12.
- **S16** nothing essential only in a document: in S15. `narrative-design.md` allows required documents: S15 wins.
- **S17** nobody explains what both speakers already know. **S19** new lines are compared with approved ones: `/NPC:review-voice`.
- **S18** two or three themes, each played as a choice. The valley already plays *Freedom vs. Exploitation* and *Complicity and Survival*.
