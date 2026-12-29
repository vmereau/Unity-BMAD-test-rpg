# CLAUDE.md — Assets/_Game/Data/NPCs/Carpenter

> Loaded when Claude accesses this NPC's data. Character sheet for Marten — read it before writing any dialogue, memory or behaviour for this NPC.
> World sheet: `docs/World/NPCs/npc-032-marten.md`.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Marten |
| **Nickname / Known As** | "The carpenter" |
| **Profession** | Carpenter of the timber yard |
| **Faction / Affiliation** | None |
| **Location** | The carpenters' shop by day, 12–13 on the sick house porch with the doctor, evenings and nights in the Warren |
| **Age** | Mid-50s |
| **Fighting tier** | Untrained (`CombatStyle_Untrained`), combo up to 2 — `Data/NPCs/CLAUDE.md` → Fighting tier |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | Good, plain |
| **Traits** | Straightforward, careful, tired of coffins |
| **Fears / Flaws** | Says what he thinks once, then closes the subject |
| **Desires / Goals** | To make things people use |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Trade |
| **Main trait** | Counts what he has made |
| **Tone** | Plain and direct, a craftsman talking while he works |
| **Vocabulary** | Wood, tools, measures |
| **Quirks** | Counts what he has made (eleven coffins, one pair of crutches) |
| **Taboo Topics** | None yet |

**Sample line:**
> "I've made eleven coffins this season, and one pair of crutches. I liked making the crutches."

---

## Background

He set the camp's bones until Lambert Sorel came, and still makes the crutches and the coffins. He made Walter's crutches for nothing (`PairOfCrutches`). In `BetterWorkBetterFood` he is one of the three witnesses.

---

## Dialogue Writing Rules (NPC-specific)

- Direct: if the player made Walter pay, he says so to his face
- He is not a rebel

---

## Asset Reference

| Asset | Path |
|-------|------|
| Entity | `NPC_CampWorker_Timber7`: he was a nameless worker, so his asset, scene object and KilledFact (`Data/Enemies/StartingTown/Generic/KilledFact_CampWorker_Timber7`) keep that name. Dialogue assets say `Carpenter` |
| Scene | StartingTown `NPCs/Workers/CampWorker_Timber7` (`CampCast`) |
| Topics | `Dialogues/Crutches` (the offer), `WhereIsWat`, `CrutchesGiven` / `CrutchesCharged` (his last word, once; `CrutchesCharged` twelve hours later, when Walter has told him); the offer only 06–19; unvoiced |
| Free worker path | `Dialogues/Fort/` (he makes a coffin for every dead man, and never made one for the fort), `CrutchesJory/` ("Pascal has the crutches.") |
| Head, voice | `WorkerGTalking`, tone Weathered; `Voice_Male1_Wyatt`, lent (`_voiceIsTemporary`) |
| Glossary | `Data/Glossary/People/Glossary_Carpenter` |
