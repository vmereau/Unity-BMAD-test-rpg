# NPC 027 — Gregor

> id: npc-027
> type: npc
> name: Gregor
> status: draft
> location: area-001 — work spot by day, the pit's fighters' corner 19–23
> faction: Company worker (`Faction_Neutral`)
> role: arena rung 2, the heavy quarryman (spec-arena-fights)
> personality: slow-spoken, proud, stubborn
> unity-asset: Assets/_Game/Data/NPCs/Gorm/
> quests-given: (none)
> quests-involved: ArenaGorm (rung 2)
> events: (TBD)
> knows-of: the quarry, the pit's purses

---

## Identity

Gregor came north on a Company contract to cut stone. The pit pays better than the quarry, and every purse goes into the
passage money for his younger brother. He fights the way he works: one heavy blow after another.

---

## Role in Area

A quarryman by day. In the evening he waits by the pit for anyone who signs up against him. He teaches the player to
dodge rather than block: his hits break a guard.

---

## Personality

**Tone:** slow, flat, a little proud
**Vocabulary:** stone and tool words
**Quirks:** short sentences; compares men to stone
**Taboo topics:** his brother's debts
**Sample line:** "I break stone all day. You're softer than stone."

---

## Relationships

| NPC | Relationship |
|-----|-------------|
| Florian | Pays his purses |
| Jean | Respects him; has never beaten him |

---

## State Changes

| Condition | Change |
|-----------|--------|
| Signed up to fight him (`WorldFact_Arena_SignedUp_Gorm`) | "Ready?" topic (bare-handed) or the not-ready line |
| Beaten in the pit (`WorldFact_Arena_Won_Gorm`) | Florian pays the purse; his greeting gives way to "How's the jaw?" |

---

## Dialogue Topics

| Topic ID | Trigger | Summary |
|----------|---------|---------|
| Greeting | until he is beaten | Short, proud |
| Beaten | after his loss | He was wrong about the player; no hard feelings |
| Fight / NotReady | signed up for him | Challenge, or what to take off |

---

## Open Threads

- A face and a voice of his own
