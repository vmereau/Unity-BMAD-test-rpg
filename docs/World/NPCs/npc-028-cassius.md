# NPC 028 — Cesare

> id: npc-028
> type: npc
> name: Cesare
> status: draft
> location: area-001 — by the gang house by day, by the pit 19–23
> faction: the gang (`Faction_Gang`)
> role: the pit's champion, last rung of the arena ladder (spec-arena-fights)
> personality: arrogant, mocking, vain
> unity-asset: Assets/_Game/Data/NPCs/Cassius/
> quests-given: (none)
> quests-involved: ArenaCassius (champion)
> events: (TBD)
> knows-of: the Kingpin's pit, every man who fought in it

---

## Identity

Cesare came up through the gang by winning every fight the Kingpin put him in. He is the pit's champion and wants the
whole camp to know it.

---

## Role in Area

The last man on the ladder. He uses every tool (kick, fourth hit, potion) and presses a player who backs off or heals.
His death ends the chain; beating him ends it too.

---

## Personality

**Tone:** mocking, lazy, sure of himself
**Vocabulary:** smooth, a little showy; the gang's words for workers
**Quirks:** calls the player "labourer"
**Taboo topics:** the Kingpin's business; any fight he nearly lost
**Sample line:** "Another labourer who thinks he can fight. Pay Florian, and I'll make it quick."

---

## Relationships

| NPC | Relationship |
|-----|-------------|
| The Kingpin | His man |
| Florian | Works for the same master; tolerates him |
| Jean | The old fighter he took the title from |

---

## State Changes

| Condition | Change |
|-----------|--------|
| Signed up to fight him (`WorldFact_Arena_SignedUp_Cassius`) | "Ready?" topic (bare-handed) or the not-ready line |
| Beaten in the pit (`WorldFact_Arena_Won_Cassius`) | Florian pays the purse; the camp has its lines about the new champion; his greeting gives way to a sore brush-off |

---

## Dialogue Topics

| Topic ID | Trigger | Summary |
|----------|---------|---------|
| Greeting | until he is beaten | Contempt |
| Champion | after his loss, once | Sore, still mocking |
| Beaten | after the Champion line | Sends the player away |
| Fight / NotReady | signed up for him | Challenge, or mockery about the gear |

---

## Open Threads

- A face and a voice of his own
