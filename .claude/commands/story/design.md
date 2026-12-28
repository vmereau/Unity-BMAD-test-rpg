---
description: Work on the main story with the user (open decisions, fixed events, antagonist, mysteries, endings, faction voices), one subject at a time, or check it against the story rules
argument-hint: [D1..D5 | event V1..V7 | antagonist | mystery <n> | endings | faction <name>] | check
---

Your task is to move the main story forward with the user, one subject per run, and record it in `docs/World/Story/story-spine.md`. This command writes
documents only: no quest, NPC, line or asset.

## Step 0 — Load context

Read `docs/World/Story/story-rules.md` and `story-spine.md`, then what the subject needs: the matching part of `_bmad-output/narrative-design.md`,
`docs/World/Areas/area-001-company-encampment.md`, `area-001/free-worker-path.md`, `docs/IDEAS.md` (*Quests / Narrative*), the quest specs and the sheets of the
people involved (`Assets/_Game/Data/NPCs/<Name>/CLAUDE.md`). Names: `docs/World/naming-rules.md`.

- `$ARGUMENTS` empty → take the first open decision of the spine. `check` → *Check mode*.
- **What the player has already seen or heard is fixed.** Search the dialogue assets (`Assets/_Game/Data/NPCs/**/Dialogues`) before proposing anything that touches it, and quote the lines.
- Work marked **parked** stays parked: name its events, don't design its quests.

## Step 1 — Say where we stand

In a few lines: what is settled on this subject and by which document, what the game already shows, what is missing, and what waits for this subject.

## Step 2 — Decide

One question at a time. For each: two or three options that differ in more than wording, what each costs (S10), what each breaks in the settled lore or in the game,
and the one you recommend, with why. Attack your own favourite once before the user chooses it. A new idea from the user is tested the same way,
kindly and plainly.

If the subject is still vague after a few exchanges, offer `/bmad-forge-idea` on it, in a separate session, and record its result here afterwards.

By subject:
- **Event:** what is always true afterwards, what varies per path, the people it needs and who takes over, the worst case (every path leader dead).
- **Antagonist:** want, best argument, fear, what people say before they appear, three scenes, what each ending does with them.
- **Mystery:** the answer first, then each clue in order, two places each, then who tells the answer.
- **Endings:** hint, middle step, aftermath; the place, the people, the last line; what it takes to have a rough version playable.
- **Faction:** goal, best argument, flaw, the one who disagrees, each with the scene where it is heard.

## Step 3 — Check and record

1. Show the rules that apply, in a short table: met / broken on purpose (why) / gap.
2. Show the exact text you will write. Once the user agrees, update `story-spine.md`: the choice moves to *Settled* with the date, its section is filled in, the
   options not taken are deleted. The other *Proposed* parts keep that mark.
3. List the documents that now say something else (`narrative-design.md`, `world-index.md`, `gdd.md`, a sheet) and fix them if the user agrees. A line already in the
   game that contradicts the choice is listed, never edited here.

End with the next open decision, and what can now be built: `/quests:design`, `/NPC:create`, `/world:build-site`.

## Check mode

Compare the spine with the quest specs, the sheets and the dialogue assets. Works without Unity. Show the eight rules, one line each, then:
- events with nobody to take over, and the worst case;
- deadlines in dialogue and journal entries with no trigger behind them (search "tonight", "tomorrow", "soon", "too late", "before");
- clues that no longer fit the answer, or that exist in one place only;
- things marked *Proposed* that a spec or an asset already uses.

Say that nothing was played. Change nothing without the user's yes.
