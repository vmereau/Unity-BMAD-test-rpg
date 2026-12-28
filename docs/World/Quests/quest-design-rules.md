# Quest design rules

> **Status: adopted 2026-12-28.** Seven rules for every new quest. `/quests:design` fills them in, in the *Design* part of
> `QUEST_SPEC_TEMPLATE.md`; `/quests:audit <QuestId>` checks them. Quests built before that date are not rewritten for them.
> Source: the research on quests in acclaimed RPGs
> (`_bmad-output/planning-artifacts/research/competitive-quest-design-in-acclaimed-rpgs-2026-12-28/research.md`), whose rule
> numbers (R1...) are kept here. Numbers marked *ours* are starting values, not evidence.

A rule that a quest breaks on purpose is fine: the spec says which one and why, in one line.

| Rule | In one sentence |
|---|---|
| **R1 Turn** | Something happens that the offer did not announce, or the player makes a real choice |
| **R3 Goal, not method** | The quest asks for a result, and at least two routes reach it |
| **R4 Broken states** | Each way the quest can break has a written answer |
| **R6 Visible mark** | Each outcome changes something the player sees later and can trace to what they did |
| **R7 Shared core** | Outcomes differ in lines and scenes; what only one path sees stays short |
| **R9 Directions** | Directions are true, fit one place only, and can be read again after the talk |
| **R12 Failure is an outcome** | Every failure has its own journal line and its own mark |

---

## R1. Turn

The spec's **Turn** line says, in one sentence, one of these:

- what the player learns or what changes on the way, that the offer did not say;
- the choice they make, where each option has a reason to be picked **and** a cost.

A link to another quest is not a turn.

**Light quests.** A short errand or hunt between two heavier quests may have no turn. The spec then says `weight: light` and why. Limits
(*ours*): one step at most, one area, and never two light quests in a row from the same giver.

*Good:* What Zoller Took. The money can be kept, and the giver was testing the player all along.

## R3. Goal, not method

- The fact that completes the main step is about the **result** (`HasItemFact`, "has the purse"), never the route.
- The spec lists the routes, each with the system it uses: talk, trade, theft, pickpocket, stealth, fight, craft.
- At least two routes, one of them through a system that already exists. A quest of one or two steps may have only one (*ours*): the spec says why.

*Good:* What Zoller Took: face him, frighten him, pay, steal, or kill.

## R4. Broken states

The spec has this table, with no empty cell. Each answer is **continues** (say how), **changes to** (say what) or **fails** (give the journal line).

| Case | What to answer |
|---|---|
| Giver dead | Always fails (validator V24). Also say what happens if they die **before** the offer |
| Each other person the quest needs | One line each: the target, who takes the hand-in, **and who sells, teaches or holds what the quest needs** |
| Goal already met before the offer | The early answer at the offer (`/quests:audit`, Design review 7) |
| Goal item lost | Eaten, sold, put in a chest, taken back by a guard. "It can't be" is an answer, with the reason (`isQuestItem`) |
| Steps out of order | What a player sees who goes to the last place first |

## R6. Visible mark

One line per outcome, failures included: **what** the player sees, **where**, **when**, and **which earlier line** lets them link it to what they did.

- The giver's reply at the hand-in does not count: the mark is met **after** that talk ends.
- Cheapest first: a later line, a topic that opens or closes, a trader who is gone, a person who has moved, goods that are back on a shelf.
- Each mark also appears where it is built (*NPC Involvement*, *Quest Dependencies* or the scene), or it is a promise with nothing behind it.

*Good:* Something for the Shakes. Later in the chain, Basile's book is "square, for once. Forty-one sacks in, forty-one in the book."

## R7. Shared core

Count two things, and justify anything above the ceiling of **two** each (*ours*):

- **exclusive steps:** steps that only one path sees;
- **facts read later:** facts made for this quest (its `QuestFact`s included) that another quest reads.

Lines that differ by outcome are free here: they are the cheap way to make outcomes differ.

## R9. Directions

The template's *Directions* rules apply. The three that the research added, and one from our own test:

- the landmark fits **one** place only;
- the text uses the item's **exact in-game name**;
- a long route says what the player sees if they have **gone too far**;
- **the hand-in has a direction too**, even when it is the giver: who, where, and hours if they move.

## R12. Failure is an outcome

- Each failed part has a journal line in the hero's voice that says what is lost.
- Each failure has a mark (R6). For a death, the empty place and one person who speaks of it are enough.
- A lost fight or a missed step does not fail the quest if it can lead to another try or another scene. The spec says which.

---

## Tried on three quests

Read from the specs and the assets, not played (2026-12-28). It is why some rules above differ from the report.

| Rule | Rats on the Shore | Something for the Shakes | What Zoller Took |
|---|---|---|---|
| R1 | No turn: `light` | No turn: `light` | Met |
| R3 | One route, short quest | Met: buy, buy at half price, steal | Met: five routes |
| R4 | Met | **Gap:** nothing says what happens if Aldo, who sells the beer, is dead | **Gap:** the spec leaves open whether the purse can be lost |
| R6 | Met: Esteban later finds whole hares in his snares | Met: the book is square | Met: Hobb's later topics |
| R7 | Met | Met | Met, at the ceiling: two facts |
| R9 | **Gap:** after the fifth rat, nothing in the journal says to go back to Esteban, or where | Met | **Gap:** the last step does not say where Hobb is, nor the first where Zoller stands by day |
| R12 | Met | Met | Met |

What changed after the test: R1 gained light quests, R4 gained the people who sell or hold something, R6 says that the hand-in reply does not
count, and R9 gained the hand-in.

---

## Not adopted yet

The report has twelve more candidates. These are covered elsewhere: R5 (a reason for each option) in R1 above, R8 (someone acknowledges the result) partly in R6,
R16 (reward fits the solution) in `/quests:audit` Design review 1, R18 (links) in the template's *Quest Dependencies*.
To look at again once a few quests have used the seven: R2 (the world agrees with the need), R10 (someone can be asked), R11 (no hidden precondition), R13 (time limits),
R14 (kill quests), R15 (no repeated pattern), R17 (a faction quest says which doors it closes), R19 (no recap scenes).
