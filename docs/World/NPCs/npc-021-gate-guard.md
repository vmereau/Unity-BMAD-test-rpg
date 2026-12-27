# NPC 021 — Emil Maurer (Gate Guard)

> id: npc-021
> type: npc
> name: Emil Maurer
> status: draft
> location: area-001 — wilderness gate (night, 21–06); garrison barracks (sleeps by day; the garrison is closed to anyone outside the Company)
> faction: faction-001 (the Company; secretly paid by the gang)
> role: accomplice / informant (SmugglersTunnel "the gate")
> personality: nervous, apologetic, guilty
> unity-asset: Assets/_Game/Data/NPCs/GateGuard/
> quests-given: (none)
> quests-involved: SmugglersTunnel
> events: (TBD)
> knows-of: the gang's night boats on the lake; Rocco's payments; the tunnel key in his chest

---

## Identity

Emil signed on with the Company to send a wage home to the kingdom, where his daughter lies sick with a fever.
The healer there asks more than a month of his pay. Rocco's people found him on the night gate and offered five
coin a boat to watch the road while the gang's boats slip by on the lake. He carries nothing and touches nothing,
and tells himself that makes it not quite a crime.

---

## Role in Area

Holds the wilderness gate from 21 to 06 (Zoller holds it 14–21) and turns night walkers back to the tents. The gate
stands right above the smuggling tunnel: he lets the gang's boats pass and keeps the gate road clear. Sleeps by day
in a garrison barracks bed; the chest beside it holds a `Key_GangTunnel` copy, which is evidence against him.

---

## Personality

**Tone:** Polite, anxious, apologetic even when giving an order
**Vocabulary:** Plain soldier's words
**Quirks:** Says "sorry" and "please"; blames the rules ("I don't make the hours"); repeats himself when cornered
**Taboo topics:** The boats on the lake, the gang's money, his daughter (until cornered)
**Sample line:** "Gate's shut till dawn. I'm sorry, I don't make the hours. Back to the tents, please."

---

## Relationships

| NPC | Relationship |
|-----|-------------|
| npc-007 Racket Guard (Zoller) | Holds the same gate on the earlier shift |
| npc-003 Rocco (Stash Owner) | Pays him five coin a boat |
| npc-013 Dock Guard | Fellow accomplice ("the dock man") |
| npc-006 The Warden (Brossard) | His commander; the man he fears finding out |

---

## State Changes

| Condition | Change |
|-----------|--------|
| `Mem_GateGuard_GateTally` or `_GateKey` known | Evidence choices open in the Smuggling topic |
| `DialogueFact_GateGuard_Smuggling_Named` | He has confessed his part |

---

## Dialogue Topics (to be written)

| Topic ID | Trigger | Summary |
|----------|---------|---------|
| Greeting | Always | Gate shut till dawn, apologetic |
| Smuggling | `QuestFact_SmugglersTunnel_Started` | Denies the boats; confesses with the tally or the key as evidence |

---

## Open Threads

- Head / skin tone not assigned
