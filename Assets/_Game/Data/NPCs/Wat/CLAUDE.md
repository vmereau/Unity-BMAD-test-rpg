# CLAUDE.md — Assets/_Game/Data/NPCs/Wat

> Loaded when Claude accesses this NPC's data. Character sheet for Walter — read it before writing any dialogue, memory or behaviour for this NPC.
> World sheet: `docs/World/NPCs/npc-031-wat.md`.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Walter |
| **Nickname / Known As** | Walter |
| **Profession** | Quarryman, out of work since his back gave out |
| **Faction / Affiliation** | None. **Not a rebel, and he knows nothing about Hobb** |
| **Location** | The Wretches' Corner: on the log by the shared fire 06–22, asleep in the lean-to beside it 22–06 |
| **Age** | Mid-40s |
| **Fighting tier** | Untrained (`CombatStyle_Untrained`), combo up to 2 — `Data/NPCs/CLAUDE.md` → Fighting tier |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | Good |
| **Traits** | Polite, patient, exact, ashamed of needing help |
| **Fears / Flaws** | Being a burden; losing the little money he has left |
| **Desires / Goals** | Get back on his feet and send his money home |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Plain |
| **Main trait** | Polite, and exact about money |
| **Tone** | Soft, polite, a little formal |
| **Vocabulary** | Plain working words; says please and thank you |
| **Quirks** | Apologises for not getting up; counts his coins aloud |
| **Taboo Topics** | His purse: he only speaks of it once asked (`WhatHarlTook`) |

**Sample line:**
> "I'll fall over a few times first. That's all right."

---

## Background

He cut stone at the quarry until a block came off the sledge while he was holding the rope. The Company gave his bed to the man who took his place and moved him to the Wretches' Corner. He crawled to the water barrel until Marten's crutches came (`PairOfCrutches`). Zoller takes his purse in `WhatHarlTook`, and he is on the fort's list in `BetterWorkBetterFood`.

---

## Dialogue Writing Rules (NPC-specific)

- He never asks for anything and thanks people properly
- Exact about money: he names sums (five coins, twenty coins)
- He can't stand or work: no line may have him walk far before the crutches

---

## Asset Reference

| Asset | Path |
|-------|------|
| Scene | StartingTown `NPCs/Workers/Wat`, seat `Camp/WretchesShelves/Seats/Seat_Fire_Wat`, bed `ShelvesLeanTo` (`CampCast`). `Seats/WatCrutches` shows the crutches against his log once `DialogueFact_Wat_Crutches_Delivered` is true |
| Topics | `Dialogues/Welcome` (one-shot, `DialogueFact_Wat_Welcomed`), `Back` (after it), `Crutches` (the quest); unvoiced |
| Head, voice | `WorkerDTalking`, tone Weathered, borrowed from the workers; `Voice_Male3_Philip`, lent (`_voiceIsTemporary`) |
| Glossary | `Data/Glossary/People/Glossary_Wat` |
| Free worker path | His purse (`WhatHarlTook`), then `Fort` and `FortCrossed` (`BetterWorkBetterFood`). Left on the list, he and his crutches leave the camp 12 h later (`Quests/BetterWorkBetterFood/WatTaken`, `WatsCrutchesGone`) |
