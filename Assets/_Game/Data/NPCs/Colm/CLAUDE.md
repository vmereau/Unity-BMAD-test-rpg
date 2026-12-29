# CLAUDE.md — Assets/_Game/Data/NPCs/Colm

> Loaded when Claude accesses this NPC's data. Character sheet for Jordi — read it before writing any dialogue, memory or behaviour for this NPC.
> World sheet: `docs/World/NPCs/npc-033-colm.md`.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Jordi |
| **Profession** | Porter of the quay and the fishery yard |
| **Faction / Affiliation** | None. Not a rebel |
| **Location** | The quay and the fishery yard 05–19, the canteen at noon, The Short Measure 19–22, asleep in the Shelves 22–05 |
| **Age** | 40s |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | Good |
| **Traits** | Cheerful, clumsy, honest, trusting |
| **Fears / Flaws** | Water: he works on a quay and can't swim, and he's embarrassed about it |
| **Desires / Goals** | Pay nothing more to the Company, and keep his beer money |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Plain |
| **Main trait** | Laughs at himself |
| **Tone** | Warm and quick |
| **Vocabulary** | Plain working words; names sums |
| **Quirks** | Laughs at himself; tells you what went wrong before you ask |
| **Taboo Topics** | None; he says too much |

**Sample line:**
> "I can't swim. Two years I've worked on this quay, and I can't swim."

---

## Background

He dropped a crate of six beers for the garrison off the quay, and it stuck on the rocks by the far bank. He pays sixty coins if it is lost. He gives `OneThatFloatedOff`.

---

## Dialogue Writing Rules (NPC-specific)

- He always tells the truth, also when it makes him look silly
- He thanks people at once and offers what he has (his own beer)
- Speaks to the player directly and names what the player did: no hints

---

## Asset Reference

| Asset | Path |
|-------|------|
| Entity | `NPC_CampWorker_Dock1.asset` |
| Scene | StartingTown `NPCs/Workers/CampWorker_Dock1` (`CampCast`) |
| Topics | `Crate` (offer), `CrateReturn`, `CrateAfter` / `CrateAfterKept` (a day later); gate `Mem_Colm_GateHasCrate`; unvoiced |
| Head, voice | `WorkerETalking`, tone Deep; `Voice_Male2_Sawyer`, lent (`_voiceIsTemporary`) |
| Glossary | `Data/Glossary/People/Glossary_Colm` |
