# NPC 035 — Wilf

> id: npc-035
> type: npc
> name: Wilf
> status: implemented
> location: area-001 — worker camp by night, East Court bunkhouse
> faction: faction-001
> role: company guard, night patrol of the fields
> personality: lazy, loud, friendly, not cruel
> unity-asset: Assets/_Game/Data/NPCs/NightGuard/
> quests-given: (none)
> quests-involved: `SnoringGuard`
> events: (none)
> knows-of: the night rounds, badly

---

## Identity

The nameless night patrol until `SnoringGuard` gave him a name. Nobody tells him his name in the camp: the player reads it as the talk starts.

**Looks:** 30s, a guard's face for now: `GuardB`.

---

## Role in Area

The man to get out of the bunkhouse.

**Daily rhythm:** His round is the fields at night, and he doesn't do it: he strolls through the worker camp 20–21, then sleeps in the East Court bunkhouse until 06. Once he is made to leave (`DialogueFact_NightGuard_Bunk_Left`) he patrols the fields 20–06.

---

## Personality

**Tone:** loud and friendly, half asleep
**Vocabulary:** casual
**Quirks:** forgets what he was saying; pretends that everything is part of the patrol
**Taboo topics:** Where he is when he should be on patrol
**Sample line:** "I'm on patrol. I'm patrolling this bed. What do you want?"

---

## Relationships

| NPC | Relationship |
|-----|-------------|
| Ansel | Takes his bed |
| The garrison sergeant | Afraid of him |

---

## Dialogue Topics

| Topic ID | Trigger | Summary |
|----------|---------|---------|
| Bunk | `SnoringGuard` started, he is in the bunkhouse | Get him to leave, or sell him the bed |

---

## Open Threads

- A face and a voice of his own
