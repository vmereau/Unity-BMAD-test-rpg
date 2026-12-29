# CLAUDE.md — Assets/_Game/Data/NPCs/Gorm

> Loaded when Claude accesses this NPC's data. Character sheet for Gregor — read it before writing any dialogue, memory or behaviour for this NPC.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Gregor |
| **Nickname / Known As** | Gregor; "the quarryman" at the pit |
| **Profession** | Company quarryman; rung 2 of the arena ladder (spec-arena-fights) |
| **Faction / Affiliation** | Company worker (`Faction_Neutral`, like Nando) |
| **Location** | StartingTown: work spot by day, the fighters' corner 19–23, a night spot by the workers (no bed) |
| **Age** | Late 30s |
| **Fighting tier** | Untrained (`CombatStyle_Untrained`, combo max 2): slow, and his hits break a guard (`fighters.md`: dodge, don't block). HP 150, `_attackDamage` 13, stance damage 35, cooldown 3 s, engage speed 3.2, stance 150: **placeholders** until playtested |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | Plain and honest; does what he says |
| **Traits** | Slow-spoken, proud of his strength, stubborn, patient |
| **Fears / Flaws** | Thinks everything gives way if you hit it hard enough; can't read a quick man |
| **Desires / Goals** | Pay his younger brother's passage north |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Plain |
| **Main trait** | Slow, and compares men to stone |
| **Tone** | Slow, flat, a little proud |
| **Vocabulary** | Stone and tool words: chisel, seam, wedge, rubble |
| **Quirks** | Short sentences; compares men to stone |
| **Taboo Topics** | His brother's debts (he only says he sends money home) |

**Sample line:**
> I break stone all day. You're softer than stone.

---

## Background

Gregor came north on a Company contract to cut stone and has done it for years. The pit pays better than the quarry, and
every purse goes into the passage money for his younger brother. He fights the way he works: one heavy blow after another.

## Dialogue Writing Rules (NPC-specific)

- Few words, never clever. A proud man, not a cruel one.
- Pit fighting is something camp workers do in the evening for a bit of coin, not a job for Florian (playtest 2026-12-19). He likes the fight; the money goes home.
- His brother is back in the Kingdom; only men live in the camp.

---

## Asset Reference

| Asset | Path |
|-------|------|
| Scene | StartingTown `NPCs/Workers/Gorm`; Stand spots under `NpcRoutineSpots` (`Scripts/AI/NPC/CLAUDE.md` → routine cast) |
| Training | `Dialogues/Training/`: his only answer while he spars (`ArenaSpar_Area1`, opened by `NPCPresence.BusyTopic`; no memory exposes it) |
| Arena | Rung 2: `Data/Arena/ArenaFight_Gorm`, quest `ArenaGorm` (spec-arena-fights-6-full-ladder) |
| After his loss | `Dialogues/Beaten/` ("How's the jaw?") replaces his greeting on `WorldFact_Arena_Won_Gorm` |
| Champion | `Dialogues/Champion/` (`Mem_Gorm_Champion`): one-shot line about the new champion (grudging respect), unlocked by `Data/Arena/WorldFact_Arena_Won_Cassius`, gone once heard (`DialogueFact_Gorm_Champion`; spec-arena-fights-8-champion-lines, user 2026-12-19) |
| Head | `HeadAppearance_GormTalking`, his own (long heavy jaw, cropped sandy hair, clipped sandy beard, light blue eyes; portraits in `Tools/Blender/configs/heads/refs/`); skin Weathered |
| Voice | Pool voice `Voice_Male3_Philip`, temporary |
