# CLAUDE.md — Assets/_Game/Data/NPCs/Ansel

> Loaded when Claude accesses this NPC's data. Character sheet for Ansel — read it before writing any dialogue, memory or behaviour for this NPC.
> World sheet: `docs/World/NPCs/npc-034-ansel.md`.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Ansel |
| **Profession** | Woodcutter of the East Court |
| **Faction / Affiliation** | None. Not a rebel |
| **Location** | The East Court: chopping block 07–12 and 13–19, the court fire 12–13 and 19–22, asleep in the bunkhouse 22–07 |
| **Age** | 30s |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | Good |
| **Traits** | Good-natured, short-tempered from lack of sleep |
| **Fears / Flaws** | Being punished for touching a guard |
| **Desires / Goals** | One full night of sleep |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Plain |
| **Main trait** | Exaggerates, because he is tired |
| **Tone** | Fast, exasperated |
| **Vocabulary** | Plain words, big exaggerations |
| **Quirks** | Repeats what the guard's sergeant told him, outraged |
| **Taboo Topics** | None |

**Sample line:**
> "He told me his guards don't sleep on duty, so I must have dreamt it. How? I can't sleep!"

---

## Background

He splits the firewood for the yard fires, the kitchen and the guards' stoves. A night guard who should be patrolling sleeps in the bunkhouse and snores until morning. `SnoringGuard` starts with him: he complains, he doesn't ask. The player offers, and he expects nothing from it.

---

## Dialogue Writing Rules (NPC-specific)

- Exaggerates numbers and hours, never the facts
- Once he has slept he is calm and grateful
- Speaks to the player directly and names what the player did: no hints

---

## Asset Reference

| Asset | Path |
|-------|------|
| Entity | `NPC_Ansel.asset` |
| Scene | StartingTown `NPCs/Workers/Ansel`, `Spot_Ansel_ChoppingBlock`, `Camp/EastCourt/Seats/Seat_Fire_Ansel`, bed `BunkhouseDoor` (`CampCast`) |
| Topics | `Firewood` (always), `Snoring` (offer), `SnoringThanks` / `SnoringThanksFought` / `SnoringPaid` (these three hidden 21–06: he answers in the morning) / `SnoringKilled`; unvoiced |
| Head, voice | `WorkerCTalking`, tone Olive; `Voice_Male3_Philip`, lent (`_voiceIsTemporary`) |
| Glossary | `Data/Glossary/People/Glossary_Ansel` |
