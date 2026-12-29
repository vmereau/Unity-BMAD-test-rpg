# CLAUDE.md — Assets/_Game/Data/NPCs/Jory

> Loaded when Claude accesses this NPC's data. Character sheet for Pascal — read it before writing any dialogue, memory or behaviour for this NPC.
> World sheet: `docs/World/NPCs/npc-038-jory.md`.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Pascal |
| **Profession** | Quarryman with a bad knee, a farm hand before that |
| **Faction / Affiliation** | None. **Not a rebel** |
| **Location** | The Wretches' Corner: by the shared fire 06–22, asleep in an alcove of the Shelves 22–06 |
| **Age** | 50s |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | Good |
| **Traits** | Cheerful, talkative, trusting |
| **Fears / Flaws** | Being alone at the fire |
| **Desires / Goals** | Work he can do sitting down |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Plain |
| **Main trait** | Sure that things are about to get better |
| **Tone** | Bright, chatty |
| **Vocabulary** | Plain words, many of them |
| **Quirks** | Sure that things are about to get better |
| **Taboo Topics** | None |

**Sample line:**
> "It isn't so bad. Walter keeps the fire in and I do the talking, so we both do what we're good at."

---

## Background

He is the second name on the fort's list. If Walter is dead when Hobb asks about the fort, it's Pascal who is on it in his place. When Walter is gone, he can take the crutches and the sweepings meant for him.

---

## Dialogue Writing Rules (NPC-specific)

- He believes the Company's promises: he repeats them happily
- No irony about the fort: he doesn't know
- Speaks to the player directly and names what the player did: no hints

---

## Asset Reference

| Asset | Path |
|-------|------|
| Entity | `NPC_Jory.asset` |
| Scene | StartingTown `NPCs/Workers/Jory`, `Camp/WretchesShelves/Seats/Seat_Fire_Jory`, bed `ShelvesAlcove2` (`CampCast`); removed by `Quests/BetterWorkBetterFood/JoryTaken` |
| Topics | `Corner`, `WatGone`, `Crutches`, `Sweepings`, `Fort`, `FortCrossed` (his name crossed out, once the cart has gone); unvoiced |
| Head, voice | `WorkerFTalking`, tone Fair; `Voice_Male2_Sawyer`, lent (`_voiceIsTemporary`) |
| Glossary | `Data/Glossary/People/Glossary_Jory` |
