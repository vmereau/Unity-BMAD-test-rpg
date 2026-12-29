# CLAUDE.md — Assets/_Game/Data/NPCs/Ebb

> Loaded when Claude accesses this NPC's data. Character sheet for Nando — read it before writing any dialogue, memory or behaviour for this NPC.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Nando |
| **Nickname / Known As** | Nando |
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
| **Speech level** | Plain |
| **Main trait** | Proud, and exact about coins |
| **Tone** | Terse, gets louder when cornered |
| **Vocabulary** | Plain working words |
| **Quirks** | Talks about coin in exact numbers, but never quotes a stranger the price of a fight (Florian sets it); never says how much he owes (since his loss, the man who beat him knows it is the gang's lender) |
| **Taboo Topics** | How much he owes, home (he told the man who beat him about the contract and the lender, nothing more) |

**Sample line:**
> Pay Florian at the gate, then we see who eats tomorrow.

---

## Background

Nando came on a Company contract that pays less than it promised. He borrowed from the gang's lender to cover the gap,
and the interest grows faster than his wage. The pit is the only place he sees to make up the difference, and he fights
like a man who can't afford to lose.

## Dialogue Writing Rules (NPC-specific)

- Short sentences. He doesn't explain himself to strangers.
- Pit fighting is something camp workers do in the evening for a bit of coin, not a job for Florian (playtest 2026-12-19).
- Before the fight he is tense, never friendly; after losing to the player he is bitter, not hateful.
- After the loss he swallows his pride once: he walks up to the player and asks for his 10 g fee back (`Coins`). Paid → a
  friend (Friendly override), who stands by the player; told to fuck off → a grudge, his greeting turns cold
  (`GreetingGrudge`) and stays so.

---

## Asset Reference

| Asset | Path |
|-------|------|
| Scene | StartingTown `NPCs/Workers/Ebb`; routine 06–19 Stand `Spot_Ebb_Quay`, 19–23 Stand `Spot_Ebb_FightersCorner`, 23–06 Sleep in the east court sleeping shed's west `FloorBed` (NPC approach + anchor added in the scene) (see `Scripts/AI/NPC/CLAUDE.md` → routine cast) |
| Greeting | "Waiting for something?" has two answers: `Dialogues/QuayWork` by day (`HourWindowFact_Day_06_19`, his quay hours: change both together), `Dialogues/Greeting` in the evening. The evening one closes on `WorldFact_Arena_Won_Ebb`; `Dialogues/GreetingFriend` stands in once he is repaid (`GreetingGrudge` if told off) |
| Training | `Dialogues/Training/`: his only answer while he spars (`ArenaSpar_Area1`, opened by `NPCPresence.BusyTopic`; no memory exposes it) |
| Arena | `Data/Arena/ArenaFight_Ebb` (rung 1); his "fight" / "not ready" topics read `WorldFact_Arena_SignedUp_Ebb` and `BareHandedFact_Player` |
| Head | `HeadAppearance_EbbTalking`, Weathered: his own portrait face (`Tools/Blender/configs/heads/ebb.json` + `ebbtalking.json`, refs `ebb_front` / `_side`) |
| After the loss | `NpcApproachTalk` on his scene instance: once `WorldFact_Arena_Won_Ebb` is true and he is up, he walks up when he sees the player within 8 m and opens `Dialogues/Coins` (played fact `Facts/WorldFact_Ebb_CoinsAsked`); `Mem_Ebb_Coins` (unlocked by that played fact, not the win) keeps the plea on Talk until answered. Pay (10 g) → `DialogueFact_Ebb_Repaid` = `_relationshipConditions` (Friendly); refuse → `DialogueFact_Ebb_ToldOff` swaps `Mem_Ebb_Greeting` for `Mem_Ebb_GreetingGrudge` |
| Champion | `Dialogues/Champion/`: one of two one-shot lines once `Data/Arena/WorldFact_Arena_Won_Cassius` is set, by his fee plea's answer: `Mem_Ebb_Champion_Repaid` (+ `DialogueFact_Ebb_Repaid`, a friend's pride) or `Mem_Ebb_Champion_ToldOff` (+ `DialogueFact_Ebb_ToldOff`, bitter). Both set and are closed by `DialogueFact_Ebb_Champion`. No line while his plea is unanswered (spec-arena-fights-8-champion-lines, user 2026-12-19) |
| Voice | Pool voice `Voice_Male2_Sawyer`, temporary |
