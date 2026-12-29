# CLAUDE.md — Assets/_Game/Data/NPCs/Silas

> Loaded when Claude accesses this NPC's data. Character sheet for Florian — read it before writing any dialogue, memory or behaviour for this NPC.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Florian |
| **Nickname / Known As** | Florian, the tally-man |
| **Profession** | The gang's arena organiser: takes the fees, pays the purses, keeps the book |
| **Faction / Affiliation** | The gang (`Faction_Gang`); answers to the Kingpin |
| **Location** | The fight pit: betting table by day, outside the gateway 19–23 (StartingTown) |
| **Age** | 40s |
| **Fighting tier** | Trained (`CombatStyle_Trained`, combo max 3) |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | Loyal to coin and the Kingpin, to no one else |
| **Traits** | Shrewd, smooth, cold, patient |
| **Fears / Flaws** | Losing the Kingpin's trust; underestimates men he thinks are poor |
| **Desires / Goals** | A full book and a pit that never stops paying |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Educated |
| **Main trait** | Polite, with a threat under it |
| **Tone** | Polite on the surface, a threat underneath |
| **Vocabulary** | Counting-house words: the book, the box, what's owed, the purse |
| **Quirks** | Calls everyone "friend"; never raises his voice |
| **Taboo Topics** | The Kingpin's business beyond the pit |

**Sample line:**
> Ten in the box, friend. The pit doesn't open its mouth for free.

---

## Background

Florian kept accounts for a merchant house until a ledger went missing with him. The Kingpin found a use for a man who
can count and keep quiet, and gave him the pit. He takes every fee, pays every purse to the copper, and remembers every
man who owes.

## Dialogue Writing Rules (NPC-specific)

- Never threatens openly; the threat is in what he leaves unsaid.
- Only men live in the camp: no wife, daughter or mother there (SPEC constraint).

---

## Asset Reference

| Asset | Path |
|-------|------|
| Scene | StartingTown `NPCs/Gang/Silas`; routine 06–19 Stand `Spot_Silas_Fire` (by the pit's crowd fire), 19–23 Stand `Spot_Silas_Gateway`, 23–06 Stand `Spot_Silas_Night` by the gang's quarters (no free gang bed) (see `Scripts/AI/NPC/CLAUDE.md` → routine cast) |
| Arena | Sign-up topic (fee = its choice `goldCost`, signal `Signal_Arena_SignUp_<Fighter>`; only after his "Who are you?" reply "Understood.", `DialogueFact_Silas_Introduced`, and once the last fight's purse is claimed; a second sign-up is `SignUpAgain_<Fighter>`: the last fee is gone), purse topic per fight (pays and offers the next fight in words, no book talk) (`PlayerReward_Arena_Purse_<Fighter>`), a one-shot "What about X?" line per dead man (`Mem_Silas_Dead_<Fighter>`); gives the four fight quests `Arena<Fighter>` (his `KilledFact` fails them) — `Scripts/World/Arena/CLAUDE.md` |
| Head | `HeadAppearance_SilasTalking`, Olive: his own portrait face (`Tools/Blender/configs/heads/silas.json` + `silastalking.json`, refs `silas_front` / `_side`) |
| Voice | Pool voice `Voice_Male1_Wyatt`, temporary |
