# CLAUDE.md — Assets/_Game/Data/NPCs/Jean

> Loaded when Claude accesses this NPC's data. Character sheet for Jean — read it before writing any dialogue, memory or behaviour for this NPC.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Jean |
| **Nickname / Known As** | Jean; "the Arena Fighter" to the camp |
| **Profession** | Veteran pit fighter, still active; rung 3 of the arena ladder and the trainer for the kick and fistfighting (spec-arena-fights) |
| **Faction / Affiliation** | Unaffiliated (`Faction_Neutral`); the Kingpin holds his winnings |
| **Location** | The fight pit's fighters' bench (StartingTown), all day; beside the pit at night |
| **Age** | Early 40s |
| **Fighting tier** | Trained (`CombatStyle_Trained`, combo max 3): patient, guards well; blocks, drinks, kicks a long-held guard (`fighters.md`). HP 180, `_attackDamage` 10, stance 140: **placeholders** until his fight is tuned (story 6) |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | Hard but honest; looks brutish and is not |
| **Traits** | Cold, blunt, patient, proud, fair |
| **Fears / Flaws** | Dying in the pit before he sees home; resigned to his cage; slow to trust |
| **Desires / Goals** | Win back his purse from the Kingpin and go home to his wife in the Kingdom |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Plain |
| **Main trait** | Blunt, gives orders |
| **Tone** | Rude, direct and cold to strangers; still direct, but respectful, to a man who has proved himself |
| **Vocabulary** | Plain, physical words; fighting terms |
| **Quirks** | No wasted words; answers a question with an order; never says "please" |
| **Taboo Topics** | His wife and his debt to the Kingpin (with strangers); never tells his story unasked |

**Sample line:**
> You want my time? Win a fight first. Then we'll talk.

---

## Background

Jean came north to fight for money and was good enough to keep winning. The Kingpin holds his winnings "for safe
keeping", and the purse never grows big enough to leave with. He still fights, teaches the few who earn it, and waits
for a way back to his wife in the Kingdom.

## Dialogue Writing Rules (NPC-specific)

- Short, flat sentences. No jokes, no warmth before the player has won a fight in the pit.
- After the first win: still curt, but he speaks to the player as a fighter, not as a nobody.
- His wife is in the Kingdom, never in the camp. Only men live in the camp.
- He teaches by telling, not explaining: one hard piece of advice per line.

---

## Asset Reference

| Asset | Path |
|-------|------|
| Scene | StartingTown `NPCs/Workers/Jean`; routine 06–23 Stand `Spot_Jean_Bench` (fighters' bench), 23–06 Stand `Spot_Jean_Night` (beside the pit, no bed — user, 2026-12-18) |
| Teaching | `Teachings/Train/` — Kick 50 g, Fistfighting Beginner 50 g, Expert 120 g, +1 / +5 Strength (default curve, cap 40); opens on `Data/Arena/WorldFact_Arena_FirstWin` (any arena win, spec-arena-fights-6-full-ladder) once the one-shot Respect topic is heard (`DialogueFact_Jean_Respect`, spec-arena-fights-5-trainer) |
| Arena | Rung 3: `Data/Arena/ArenaFight_Jean`, fee 30, purse 80, quest `ArenaJean` (150 XP); his fight / not-ready topics read `WorldFact_Arena_SignedUp_Jean` |
| Champion | `Dialogues/Champion/` (`Mem_Jean_Champion`): one-shot line about the new champion, unlocked by `Data/Arena/WorldFact_Arena_Won_Cassius` + `DialogueFact_Jean_Respect` (so his first-win line never comes after it), gone once heard (`DialogueFact_Jean_Champion`; spec-arena-fights-8-champion-lines) |
| Head | `HeadAppearance_JeanTalking`, his own (a thick-set veteran: flattened nose, scarred brow, boxed beard grey at the chin; portraits in `Tools/Blender/configs/heads/refs/`) |
| Voice | Pool voice `Voice_Male1_Wyatt`, temporary |
