# CLAUDE.md — Assets/_Game/Data/NPCs/Doctor

> Loaded when Claude accesses this NPC's data. Character sheet for Lambert Sayle, the camp's doctor — read it before writing any dialogue, memory or behaviour for this NPC.
>
> **Provisional:** generic for now; the user designs him in detail later. World sheet: `docs/World/NPCs/npc-030-lambert-sayle.md`.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Lambert Sayle |
| **Nickname / Known As** | Sayle; "the doctor" |
| **Profession** | Doctor of the sick house |
| **Faction / Affiliation** | Posted by the Company, but Neutral in the game (`Faction` Neutral), like the storekeeper |
| **Location** | The timber yard's sick house: treatment room 06–08, ward 08–19 (noon on the porch), treatment room 19–06 (restricted) |
| **Age** | Late 30s |
| **Fighting tier** | Untrained (`CombatStyle_Untrained`), combo up to 2 — `Data/NPCs/CLAUDE.md` → Fighting tier |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | Good, and tired of it |
| **Traits** | Precise, tired, dry, decent |
| **Fears / Flaws** | Keeps to his ward and says less than he sees |
| **Desires / Goals** | Fewer men on his cots |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Educated |
| **Main trait** | Dry humour |
| **Tone** | Quiet, exact, dry; kinder than he sounds |
| **Vocabulary** | Plain body words: bone, fever, stitches, clean water; no learned Latin |
| **Quirks** | Looks at how people walk before he looks at their faces; gives instructions twice |
| **Taboo Topics** | Who his patients are and how they were hurt; why he accepted this post |

**Sample line:**
> "Keep it clean, keep it dry, and don't come back proud that you did neither."

---

## Background

The Company sent him north a short while ago, to a post that had stood empty since its barber-surgeon left. The carpenter (`CampWorker_Timber7`) set the bones until then. He never met the man before him. What he guesses about him is left open on purpose (the world sheet's open threads).

---

## Dialogue Writing Rules (NPC-specific)

- He is **not** the barber-surgeon who left: never give him that man's past
- He has treated workers since he came, so he may speak of injuries by trade, never by name
- No healing, medicine or lesson for sale yet: no line may promise one

---

## Asset Reference

| Asset | Path |
|-------|------|
| Scene | StartingTown `NPCs/Company/Doctor`; hours in `Scripts/AI/NPC/CLAUDE.md` → Camp cast. An owner of `RA_SickHouseTreatment` |
| Topics | `Dialogues/Welcome` (one-shot, `DialogueFact_Doctor_Welcomed`), `SickHouse`, `Work`; unvoiced |
| BetterWorkBetterFood | `Dialogues/Fort/`: he writes down the men who won't work again, and was told they would get lighter duties. `FortAfter/`: once the player has read the list |
| Head, voice | `DoctorTalking`, tone Fair; `Voice_Male3_Philip`, lent (`_voiceIsTemporary`) |
| Glossary | `Data/Glossary/People/Glossary_Doctor` (The camp) |
| Made by | `Tools/NPCs/2. Create Camp Cast Assets`, `3. Settle Camp Cast`. Wears `Armor_CompanyWorkClothes`, like the workers |
