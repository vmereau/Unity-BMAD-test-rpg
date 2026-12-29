# NPC 024 — Nando

> id: npc-024
> type: npc
> name: Nando
> status: draft
> location: area-001 — warehouse quay (06–19), fight pit fighters' corner (19–23)
> faction: none (camp worker, `Faction_Neutral`); owes the gang's lender
> role: arena fighter, rung 1 of the ladder (spec-arena-fights)
> personality: proud, short-tempered, ashamed
> unity-asset: Assets/_Game/Data/NPCs/Ebb/
> quests-given: (none)
> quests-involved: arena ladder fight 1 (quest in arena story 6)
> events: (TBD)
> knows-of: Florian and the pit's rules; the gang's lender

---

## Identity

Nando came on a Company contract that pays less than it promised. He borrowed from the gang's lender to cover the gap,
and the interest grows faster than his wage. The pit is the only place he sees to make up the difference.

---

## Role in Area

A porter on the warehouse quay by day. In the evening he waits at the pit's fighters' corner; once the player pays Florian,
he walks into the ring and is the player's first opponent: wild swings, rarely a block, openings to parry and punish.

---

## Personality

**Tone:** terse, gets louder when cornered
**Vocabulary:** plain working words
**Quirks:** talks about coin in exact numbers; never says how much he owes; only the man who beat him hears it is the gang's lender
**Taboo topics:** his debt, home
**Sample line:** "Pay Florian at the gate, then we see who eats tomorrow."

---

## Relationships

| NPC | Relationship |
|-----|-------------|
| Florian | Takes his fights' fees and pays him; Nando resents him and needs him |

---

## State Changes

| Condition | Change |
|-----------|--------|
| Player signs up with Florian | Leaves his routine, waits in the ring |
| Player beaten by Nando | Nando robs him as after any knockout |
| Nando beaten | Florian owes the player the purse; the next rung opens once it is claimed (story 6, spec-arena-silas-dialogue-pass) |

---

## Dialogue Topics (to be written)

| Topic ID | Trigger | Summary |
|----------|---------|---------|
| Greeting | always | Short, tense: he needs the money |
| Fight | signed up and bare-handed | Accepts the challenge |
| NotReady | signed up, armor or weapon on | Tells the player to strip and put the steel away |
| Coins | beaten, once he has asked | Asks for his ten back: paid = friend, told off = grudge |
| GreetingFriend | paid back, in the evening | He won't fight the man who gave him his ten back |
| Champion | Cesare beaten, plea answered | Proud of a friend, or bitter |

---

## Open Threads

- A face and a voice of his own
