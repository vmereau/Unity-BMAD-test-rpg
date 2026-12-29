# CLAUDE.md — Assets/_Game/Data/NPCs/LeadHunter

> Loaded when Claude accesses this NPC's data. Character sheet for Esteban Ibarra — read it before writing any dialogue, memory or behaviour for this NPC.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Esteban Ibarra (npc-010) |
| **Nickname / Known As** | Lead Hunter |
| **Profession** | Lead hunter and manager of the Hunting Grounds (area-004) |
| **Faction / Affiliation** | The Company in name only (`Faction_Company`); independent-minded |
| **Location** | Hunting camp: spare snares 05–07, by the fire 07–19, a log by the fire 19–22, asleep in the lodge 22–05 |
| **Age** | Late 30s |
| **Fighting tier** | Trained (`CombatStyle_Trained`), combo up to 3 — `Data/NPCs/CLAUDE.md` → Fighting tier |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | TBD |
| **Traits** | Calm, observant, quietly amused by the camp's hierarchy |
| **Fears / Flaws** | TBD |
| **Desires / Goals** | To be left alone; find what has been taking his snares |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Trade |
| **Main trait** | Dry humour, at the expense of the camp's bosses |
| **Tone** | Measured, dry, quietly amused |
| **Vocabulary** | Outdoorsman's words: snares, sign, game, wind |
| **Quirks** | Speaks to the player as an equal, the first in the camp to do so; teases the camp's hierarchy; reads people the way he reads tracks |
| **Taboo Topics** | None, but he keeps the snare thief between him and people he trusts |

**Sample line:**
> "I'd tell him the deer have heard about his quotas, but he wouldn't laugh."

---

## Background

Ash keeps the Company fed and in return is mostly left alone, which suits him. He tolerates Warden Brossard and the arrow
count. Something has been taking his snares whole, stakes and all, and leaving no tracks he knows. He is a seed of the
independent path (with npc-004, the hunter across the river).

## Dialogue Writing Rules (NPC-specific)

- TBD

---

## Quest Role — WolvesAtTheFarm (`docs/World/Quests/WolvesAtTheFarm.md`)

`Wolves`: why Tellier's letters had no answer (too few men who can handle a wolf), plus a tip on the way round to the den.
Open while the quest runs and a wolf is alive.

---

## Quest Role — SnareLine, ShoreRats (`docs/World/Quests/`)

He gives both: `Snares` / `SnaresReport` / `StakeHoles`, then `Rats` / `RatsReport` / `RatsAfter` (24 game hours after the report). He pays the rats from his own money. About the holes past
the sixth snare he says what he found and that he doesn't know who does it.

---

## Asset Reference

| Asset | Path |
|-------|------|
| Scene | Instance under the hand-owned `WorkSiteManagers` root; spots `LeadHunter_Spot`, `LeadHunter_SpareSnares` there; bed and seat under `/Camp/HuntingCamp` |
| Dialogues | `Dialogues/Notice/` (one-time Warden's-errand delivery, needs `Item_Notice_Hunting`), `Dialogues/Work/` (the introduction: said once, its `DialogueFact_LeadHunter_Work_Heard` opens `Snares`) |
| Head | `HeadAppearance_CorvinTalking` (portrait source `HeadAppearance_Corvin`); `HeadAppearance_LeadHunter` is the old, still one |
| Gear | `Armor_CompanyHunterClothes`, `Weapon_HuntingBow`, 12 arrows (scene `_startingItems`) |
