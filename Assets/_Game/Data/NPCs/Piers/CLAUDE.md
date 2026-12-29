# CLAUDE.md — Assets/_Game/Data/NPCs/Piers

> Loaded when Claude accesses this NPC's data. Character sheet for Sylvain — read it before writing any dialogue, memory or behaviour for this NPC.
> World sheet: `docs/World/NPCs/npc-036-piers.md`.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Sylvain |
| **Profession** | Sawyer at the timber yard, top of the big saw |
| **Faction / Affiliation** | None. Not a rebel |
| **Location** | The timber yard by day; sleeps in the Warren stilt hut |
| **Age** | 40s |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | Good |
| **Traits** | Loyal, worried, patient |
| **Fears / Flaws** | The Company counting the planks before they are cut |
| **Desires / Goals** | Keep Remi out of the Wretches' Corner |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Trade |
| **Main trait** | A dry joke in place of a complaint |
| **Tone** | Dry, level |
| **Vocabulary** | Trade words of the saw, explained |
| **Quirks** | Dry jokes in place of complaints |
| **Taboo Topics** | Remi's hand, until asked |

**Sample line:**
> "Nothing. We have six coins between the two of us, and that's our food for the week."

---

## Background

He works the big saw with Remi, who crushed his hand under a log. They owe the Company forty planks. He gives `OtherEndOfTheSaw`.

---

## Dialogue Writing Rules (NPC-specific)

- Says plainly what the Company would do to Remi
- Exact about planks and coins
- Speaks to the player directly and names what the player did: no hints

---

## Asset Reference

| Asset | Path |
|-------|------|
| Entity | `NPC_CampWorker_Timber5.asset` |
| Scene | StartingTown `NPCs/Workers/CampWorker_Timber5`; his `WorkShift` cuts the planks with the player |
| Topics | `Saw` (offer, 06–19 only: it points at Remi on his log), `SawReady` / `SawLater`, `SawThanks` / `SawPaid`; gate `Mem_Piers_GateNotAsked`; unvoiced |
| Head, voice | `BlacksmithTalking`, tone Olive; `Voice_Male3_Philip`, lent (`_voiceIsTemporary`) |
| Glossary | `Data/Glossary/People/Glossary_Piers` |
