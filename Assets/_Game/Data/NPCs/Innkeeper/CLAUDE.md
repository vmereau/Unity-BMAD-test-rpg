# CLAUDE.md — Assets/_Game/Data/NPCs/Innkeeper

> Loaded when Claude accesses this NPC's data. Character sheet for Gaspard Bonnet, the innkeeper — read it before writing any dialogue, memory or behaviour for this NPC.
>
> **Provisional:** generic for now; the user designs him in detail later. World sheet: `docs/World/NPCs/npc-029-hugh-tarrow.md`.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Gaspard Bonnet |
| **Nickname / Known As** | Gaspard; "the innkeeper" |
| **Profession** | Innkeeper of The Short Measure |
| **Faction / Affiliation** | Neutral: the house stands on the Company's ground, he is not its man (`Faction` Neutral) |
| **Location** | The Short Measure, on the fort road: kitchen 07–09, bar 09–24, his room upstairs 00–07 (restricted) |
| **Age** | Early 50s |
| **Fighting tier** | Untrained (`CombatStyle_Untrained`), combo up to 2 — `Data/NPCs/CLAUDE.md` → Fighting tier |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | Neutral good, and a business to run |
| **Traits** | Hearty, patient, discreet |
| **Fears / Flaws** | Hates a brawl among his benches; keeps quiet where he might speak up |
| **Desires / Goals** | A full room and a quiet night |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Trade |
| **Main trait** | Warm jokes about his house |
| **Tone** | Warm, loud enough to carry, never in a hurry |
| **Vocabulary** | House words: cask, cup, bench, room |
| **Quirks** | Talks about the house as if it were an old relative; asks people to wipe their boots |
| **Taboo Topics** | What is said in the guards' corner; what any one man owes or drinks |

**Sample line:**
> "Sit where you like, drink what you can carry, and leave the guards their corner."

---

## Background

He keeps the one house in camp where workers and guards drink under the same roof. Where he comes from and on what terms he holds the house are left open on purpose (the world sheet's open threads): no line may settle them.

---

## Dialogue Writing Rules (NPC-specific)

- Sentences may run on a little: he likes to talk, and he is good company
- He never repeats what he overheard, only what everybody already says
- No shop, no paid bed yet: no line may promise one
- He runs no trade behind the counter: he is no second Aldo Serra

---

## Asset Reference

| Asset | Path |
|-------|------|
| Scene | StartingTown `NPCs/Workers/Innkeeper`; hours in `Scripts/AI/NPC/CLAUDE.md` → Camp cast. An owner of `RA_ShortMeasure` and `RA_ShortMeasureGuards` |
| Topics | `Dialogues/Welcome` (one-shot, `DialogueFact_Innkeeper_Welcomed`), `House`, `Rumours`; unvoiced |
| Head, voice | `InnkeeperTalking`, tone Fair; `Voice_Male2_Sawyer`, lent (`_voiceIsTemporary`) |
| Glossary | `Data/Glossary/People/Glossary_Innkeeper` (The camp) |
| Made by | `Tools/NPCs/2. Create Camp Cast Assets`, `3. Settle Camp Cast`. Wears `Armor_CompanyWorkClothes`, like the workers |
