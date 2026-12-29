# CLAUDE.md — Assets/_Game/Data/NPCs/Emmet

> Loaded when Claude accesses this NPC's data. Character sheet for Remi — read it before writing any dialogue, memory or behaviour for this NPC.
> World sheet: `docs/World/NPCs/npc-037-emmet.md`.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Remi |
| **Profession** | Sawyer at the timber yard, bottom of the big saw |
| **Faction / Affiliation** | None. Not a rebel |
| **Location** | The shelter log in the timber yard 06–19, until 72 h after the planks are cut (`ElapsedFact_Saw_PlanksCut_72h`), then back at the saw; sleeps in the Warren bank row |
| **Age** | 30s |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | Good |
| **Traits** | Quiet, proud, frightened |
| **Fears / Flaws** | The doctor's list: men on it are moved up to the fort |
| **Desires / Goals** | Keep his place at the saw |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Plain |
| **Main trait** | Frightened, few words |
| **Tone** | Low, few words |
| **Vocabulary** | Plain |
| **Quirks** | Keeps his hand in his shirt |
| **Taboo Topics** | His hand |

**Sample line:**
> "I know. But men who see the doctor get written down, and then they're moved up to the fort."

---

## Background

Two of his fingers are broken. He hides it. He knew two men who were moved to the fort and never saw them again: the first word a player hears about the list of `BetterWorkBetterFood`.

---

## Dialogue Writing Rules (NPC-specific)

- He never asks for help himself
- He names the fort plainly, he doesn't hint
- Speaks to the player directly and names what the player did: no hints

---

## Asset Reference

| Asset | Path |
|-------|------|
| Entity | `NPC_CampWorker_Timber4.asset` |
| Scene | StartingTown `NPCs/Workers/CampWorker_Timber4`, `Camp/TimberYard/Seat_Shelter_Log` (`CampCast`) |
| Topics | `Hand` (06–19 only: the doctor's house is "right there"), `SawAfter` / `SawAfterPaid`; unvoiced |
| Head, voice | `WorkerATalking`, tone Fair; `Voice_Male2_Sawyer`, lent (`_voiceIsTemporary`) |
| Glossary | `Data/Glossary/People/Glossary_Emmet` |
