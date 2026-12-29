# CLAUDE.md — Assets/_Game/Data/NPCs/Cassius

> Loaded when Claude accesses this NPC's data. Character sheet for Cesare — read it before writing any dialogue, memory or behaviour for this NPC.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Cesare |
| **Nickname / Known As** | Cesare; "the champion" at the pit |
| **Profession** | The pit's champion, the Kingpin's man (spec-arena-fights, last rung) |
| **Faction / Affiliation** | The gang (`Faction_Gang`), close to the Kingpin |
| **Location** | StartingTown: by the gang house by day, by the pit 19–23, a night spot by the gang's quarters (no bed) |
| **Age** | Early 30s |
| **Fighting tier** | Expert (`CombatStyle_Expert`, combo 2–4 with fists): kicks a long guard, uses the fourth hit, drinks, presses a retreating or healing player. HP 220, `_attackDamage` 12, armor 20, stance 160, two `Item_Health_Potion` in the scene inventory: **placeholders** until playtested |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | Loyal to the Kingpin and to himself |
| **Traits** | Arrogant, mocking, vain, quick, cruel |
| **Fears / Flaws** | Has never lost in the pit and can't imagine it; looks down on every worker |
| **Desires / Goals** | Stay the champion and rise in the Kingpin's favour |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Trade |
| **Main trait** | Mocks everybody beneath him |
| **Tone** | Mocking, lazy, sure of himself |
| **Vocabulary** | Smooth, a little showy; the gang's words for workers ("labourer", "Company dog") |
| **Quirks** | Calls the player "labourer"; never says the player's name |
| **Taboo Topics** | The Kingpin's business; any fight he nearly lost |

**Sample line:**
> Another labourer who thinks he can fight. Pay Florian, and I'll make it quick.

---

## Background

Cesare came up through the gang by winning every fight the Kingpin put him in. He is the pit's champion, the man every
other fighter is measured against, and he wants the whole camp to know it. He is meant to be disliked (`fighters.md`).

## Dialogue Writing Rules (NPC-specific)

- Arrogant and contemptuous, never afraid. Insults the player, never Florian or the Kingpin.
- Only men live in the camp: no wife, daughter or mother there.

---

## Asset Reference

| Asset | Path |
|-------|------|
| Scene | StartingTown `NPCs/Gang/Cassius`; Stand spots under `NpcRoutineSpots` (`Scripts/AI/NPC/CLAUDE.md` → routine cast) |
| Arena | Last rung: `Data/Arena/ArenaFight_Cassius`, quest `ArenaCassius`; his death ends the chain (spec-arena-fights-6-full-ladder) |
| After his loss | his greeting closes on `WorldFact_Arena_Won_Cassius`; `Dialogues/Beaten/` shows once his Champion line is heard |
| Champion | `Dialogues/Champion/` (`Mem_Cassius_Champion`): one-shot line after his loss (sore, still mocking, never afraid), unlocked by `Data/Arena/WorldFact_Arena_Won_Cassius`, gone once heard (`DialogueFact_Cassius_Champion`; spec-arena-fights-8-champion-lines, user 2026-12-19) |
| Head | `HeadAppearance_CassiusTalking`, his own (sharp cheekbones, black crop, thin jawline beard, amber eyes; portraits in `Tools/Blender/configs/heads/refs/`); skin Olive |
| Voice | Pool voice `Voice_Male2_Sawyer`, temporary (Nando uses it too) |
