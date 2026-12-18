# CLAUDE.md — Assets/_Game/Data/NPCs/Ebb

> Loaded when Claude accesses this NPC's data. Character sheet for Ebb — read it before writing any dialogue, memory or behaviour for this NPC.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Ebb |
| **Nickname / Known As** | Ebb |
| **Profession** | Porter on the warehouse quay; rung 1 of the arena ladder (spec-arena-fights) |
| **Faction / Affiliation** | Camp workers (`Faction_Neutral`); owes the gang's lender |
| **Location** | Warehouse quay by day, the fight pit's fighters' corner in the evening (StartingTown) |
| **Age** | Late 20s |
| **Fighting tier** | Untrained (`CombatStyle_Untrained`, combo max 2): wild swings, rarely blocks, leaves openings — parry and punish. HP 100, `_attackDamage` 7: a fresh player (40 HP, no armor) goes down on the sixth punch (user, 2026-12-18) |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | Decent man pushed to the edge |
| **Traits** | Proud, short-tempered, ashamed, stubborn |
| **Fears / Flaws** | Being seen as a beggar; the lender's men; fights wild and doesn't guard |
| **Desires / Goals** | Send money home and pay off his debt to the gang |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Tone** | Terse, gets louder when cornered |
| **Vocabulary** | Plain working words |
| **Quirks** | Talks about coin in exact numbers; never says what he owes or to whom |
| **Taboo Topics** | His debt, home |

**Sample line:**
> Ten coins at the gate, then we see who eats tomorrow.

---

## Background

Ebb came on a Company contract that pays less than it promised. He borrowed from the gang's lender to cover the gap,
and the interest grows faster than his wage. The pit is the only place he sees to make up the difference, and he fights
like a man who can't afford to lose.

## Dialogue Writing Rules (NPC-specific)

- Short sentences. He doesn't explain himself to strangers.
- Before the fight he is tense, never friendly; after losing to the player he is bitter, not hateful.

---

## Asset Reference

| Asset | Path |
|-------|------|
| Scene | StartingTown `NPCs/Workers/Ebb`; routine 06–19 Stand `Spot_Ebb_Quay`, 19–23 Stand `Spot_Ebb_FightersCorner`, 23–06 Sleep in the east court sleeping shed's west `FloorBed` (NPC approach + anchor added in the scene) (see `Scripts/AI/NPC/CLAUDE.md` → routine cast) |
| Arena | `Data/Arena/ArenaFight_Ebb` (rung 1); his "fight" / "not ready" topics read `WorldFact_Arena_SignedUp` and `BareHandedFact_Player` |
| Head | Borrows `HeadAppearance_BanditTalking` (the Quarry Overseer wears it too, at the quarry) until a face of his own |
| Voice | Pool voice `Voice_Male2_Sawyer`, temporary |
