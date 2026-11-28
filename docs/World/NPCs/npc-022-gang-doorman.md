# NPC 022 — Ketch (Gang Doorman)

> id: npc-022
> type: npc
> name: Ketch
> status: draft
> location: area-001 — gang house deck by the hidden door (06–21); gang basement (02–03); sleeps in the gang house
> faction: Brann's gang (none / `Faction_Neutral`)
> role: accomplice / gatekeeper (SmugglersTunnel "the door")
> personality: slow to speak, literal, loyal for pay
> unity-asset: Assets/_Game/Data/NPCs/GangDoorman/
> quests-given: (none)
> quests-involved: SmugglersTunnel
> events: (TBD)
> knows-of: the hidden door and the tunnel; the nightly count with the Dock Guard; Brann's tally (his docked pay)

---

## Identity

Ketch came to the camp on a work contract and was too big to be left hauling sacks. Brann saw a man who would
stand where he was put and not ask why, and now he keeps the gang's door for a cut of the count. He took the Dock
Guard's coin for the tunnel the same way he takes Brann's: without thinking about where it goes.

---

## Role in Area

Stands on the gang house deck by the hidden door (behind the drying nets) from 06 to 21 and turns the curious away
to Brann. From 02 to 03 he is in the basement settling the count with the Dock Guard (the smuggling meeting).
Sleeps in the gang house. Carries `Key_GangTunnel` and `Key_GangBasement`, lootable after a knockout.

---

## Personality

**Tone:** Flat, unhurried; a quiet threat he never raises his voice for
**Vocabulary:** Few, plain words; short sentences and fragments
**Quirks:** States the obvious as if it ends the matter; passes decisions up to Brann; speaks of himself through the door
**Taboo topics:** What's behind the nets, the basement, the tunnel, the money
**Sample line:** "Nets. Drying. Nothing to see. Brann's inside if you want him. If he wants you, he'll call."

---

## Relationships

| NPC | Relationship |
|-----|-------------|
| npc-003 Brann (Stash Owner) | His boss and paymaster; docked him two coin for sleeping on watch |
| npc-013 Dock Guard | Meets him 02–03 in the basement to settle the count ("the dock man") |
| npc-021 Edwy Marl (Gate Guard) | Fellow accomplice ("the gate") |

---

## State Changes

| Condition | Change |
|-----------|--------|
| `Mem_GangDoorman_GateTally` or `_GateMeeting` known | Evidence choices open in the Smuggling topic |
| `DialogueFact_GangDoorman_Smuggling_Named` | He has admitted his part |
| Knocked out | Both gang keys lootable |

---

## Dialogue Topics (to be written)

| Topic ID | Trigger | Summary |
|----------|---------|---------|
| Greeting | Always | Nets drying, nothing to see, Brann's inside |
| Smuggling | `QuestFact_SmugglersTunnel_Started` | "Behind the nets there's a wall"; admits with the tally or the meeting as evidence |

---

## Open Threads

- Dialogue scripts and memories not yet built (`/quests:implement SmugglersTunnel`)
- Scene placement, routine, gang house bed, keys in `_startingItems`, `KilledFact_GangDoorman`
- Add to `MeetingTrigger._extraRequiredNpcs` and `RA_GangBasement` owners
- Head / skin tone not assigned
