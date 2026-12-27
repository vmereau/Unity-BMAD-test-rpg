# CLAUDE.md — Assets/_Game/Data/NPCs/TimberBoss

> Loaded when Claude accesses this NPC's data. Character sheet for Ulrich Holtz — read it before writing any dialogue, memory or behaviour for this NPC.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Ulrich Holtz |
| **Nickname / Known As** | TBD |
| **Profession** | Wood camp manager: worker gang boss of the Wood Camp (area-003) |
| **Faction / Affiliation** | None, a worker who runs the felling crew (`Faction_Neutral`) |
| **Location** | By the eastern shelter of the wood camp, all day |
| **Age** | Mid 40s |
| **Fighting tier** | Untrained (`CombatStyle_Untrained`), combo up to 2 — `Data/NPCs/CLAUDE.md` → Fighting tier |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | TBD |
| **Traits** | Gruff, protective of his crew, openly unimpressed by the Company |
| **Fears / Flaws** | The woods: trees his men have notched come down against the cut |
| **Desires / Goals** | Keep his crew alive |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Trade |
| **Main trait** | Jokes about the Company to its face |
| **Tone** | Plain and blunt, with dry jokes; protective of his crew |
| **Vocabulary** | Felling words: notch, limb, sawpit, drag; "my lads" |
| **Quirks** | No titles, no flattery; jokes about the Company to its face; goes quiet about the man he lost |
| **Taboo Topics** | The man crushed last month: he states it, then won't say more |

**Sample line:**
> "It's ugly work and it pays nothing. At least I tell you that before you start. The Company doesn't."

---

## Background

Holtz came out as a worker like everyone else and earned the crew's trust by keeping them alive, not by any title. Lately
the woods frighten him: trees his men have notched come down against the cut, and one of them was crushed last month. He
reports to Warden Brossard and does the bare minimum the notices ask. He is the way into the wood camp's work and its strange
falls (a later quest).

## Dialogue Writing Rules (NPC-specific)

- TBD

---

## Asset Reference

| Asset | Path |
|-------|------|
| Scene | Instance under the hand-owned `WorkSiteManagers` root; stands all day at `WorkSiteManagers/TimberBoss_Spot` |
| Dialogues | `Dialogues/Notice/` (one-time Warden's-errand delivery, needs `Item_Notice_Timber`), `Dialogues/Work/` (repeatable), `Dialogues/Hatchet/` (one-time, once the notice is delivered: he gives a hatchet, `PlayerReward_TimberBoss_Hatchet` on `DialogueFact_TimberBoss_HatchetGiven`; spec-starter-weapons) |
| Head | Borrows the GuardRight's talking head (`HeadAppearance_GuardRightTalking`) until `/characters:portrait-face`; `HeadAppearance_TimberBoss` is the old, still one |
