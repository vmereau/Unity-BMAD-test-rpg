# CLAUDE.md — Assets/_Game/Data/NPCs/CampWorker

> Loaded when Claude accesses this NPC's data. Character sheet for the nameless camp workers who watch the arena fights
> (spec-arena-fights-7-crowd).
>
> **Status: draft.** Three nameless workers share this identity; each has his own entity asset so each keeps his own
> `KilledFact`. No dialogue topics, no memories, no Glossary entry, no met fact (user 2026-12-18: "nameless workers").

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Worker (nameless; every generic Company worker shares it, playtest 2026-12-18 note 7) |
| **Profession** | Camp workers: one at the quarry, one at the timber camp, one on the field strips (asset keys `Quarry` / `Timber` / `Field`) |
| **Faction / Affiliation** | Neutral (no faction of their own) |
| **Location** | Work site 06–19, round the fight pit's crowd fire 19–23, asleep 23–06 |
| **Age** | Twenties to forties |
| **Fighting tier** | Untrained (`CombatStyle_Untrained`), combo up to 2 — `Data/NPCs/CLAUDE.md` → Fighting tier |

## Personality and speech

Tired men who spend their evenings at the pit because it is the only show in camp. Loud, simple words; bet coppers they
don't have. They speak only through the crowd's lines (`Data/Arena/Barks/Barks_Crowd_<Event>`), never to the player.

## Asset Reference

| What | Value |
|------|-------|
| Scene | StartingTown `NPCs/Workers/CampWorker_Quarry` / `_Timber` / `_Field` (routines: `Scripts/AI/NPC/CLAUDE.md` → routine cast) |
| Crowd | Spectators 5–7 of `Data/Arena/ArenaCrowd_Area1` (`Scripts/World/Arena/CLAUDE.md` → Crowd) |
| Head | Borrowed, kept apart from the faces round the pit: Quarry `CookTalking` (Weathered), Timber `TobTalking` (Fair), Field `TamTalking` (Deep) |
| Voice | Temporary pool voices: Quarry `Voice_Male3_Philip`, Timber `Voice_Male1_Wyatt`, Field `Voice_Male2_Sawyer`; lines unrecorded |
