# NPC 024 — Ebb

> id: npc-024
> type: npc
> name: Ebb
> status: draft
> location: area-001 — warehouse quay (06–19), fight pit fighters' corner (19–23)
> faction: none (camp worker, `Faction_Neutral`); owes the gang's lender
> role: arena fighter, rung 1 of the ladder (spec-arena-fights)
> personality: proud, short-tempered, ashamed
> unity-asset: Assets/_Game/Data/NPCs/Ebb/
> quests-given: (none)
> quests-involved: arena ladder fight 1 (quest in arena story 6)
> events: (TBD)
> knows-of: Silas and the pit's rules; the gang's lender

---

## Identity

Ebb came on a Company contract that pays less than it promised. He borrowed from the gang's lender to cover the gap,
and the interest grows faster than his wage. The pit is the only place he sees to make up the difference.

---

## Role in Area

A porter on the warehouse quay by day. In the evening he waits at the pit's fighters' corner; once the player pays Silas,
he walks into the ring and is the player's first opponent: wild swings, rarely a block, openings to parry and punish.

---

## Personality

**Tone:** terse, gets louder when cornered
**Vocabulary:** plain working words
**Quirks:** talks about coin in exact numbers; never says what he owes or to whom
**Taboo topics:** his debt, home
**Sample line:** "Ten coins at the gate, then we see who eats tomorrow."

---

## Relationships

| NPC | Relationship |
|-----|-------------|
| Silas | Takes his fights' fees and pays him; Ebb resents him and needs him |

---

## State Changes

| Condition | Change |
|-----------|--------|
| Player signs up with Silas | Leaves his routine, waits in the ring |
| Player beaten by Ebb | Ebb robs him as after any knockout |
| Ebb beaten | Silas owes the player the purse; the next rung opens once it is claimed (story 6, spec-arena-silas-dialogue-pass) |

---

## Dialogue Topics (to be written)

| Topic ID | Trigger | Summary |
|----------|---------|---------|
| Greeting | always | Short, tense: he needs the money |
| Fight | signed up and bare-handed | Accepts the challenge |
| NotReady | signed up, armor or weapon on | Tells the player to strip and put the steel away |

---

## Open Threads

- A face and a voice of his own
