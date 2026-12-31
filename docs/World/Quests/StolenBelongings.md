# Quest Spec — StolenBelongings

> Template version: 1.1
> Status: `implemented`
> Spec path: `docs/World/Quests/StolenBelongings.md`
> Build spec: `spec-stolen-belongings-quest` (playtest 2026-12-23, notes 14 and 16); start and texts changed by
> `spec-pass-evening-playtest-fixes` (playtest 2026-12-31, note 1a). Origins: `docs/World/player-origins.md`.

The player's belongings cross the mountains with him, on the convoy's wagon. When the group reaches the camp, the wagon goes to the
docks to be unloaded, and the belongings end up in an unlocked crate in the warehouse cellar. Every origin that had belongings gets this
quest at the camp's gate, not before; the **Wretch** gets no quest, no crate and no line with Brossard.

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `StolenBelongings` (asset `Quest_StolenBelongings`) |
| `title` | Unloaded at the Docks (until 2026-12-31: What Was Sent Ahead) |
| `giver` | none: it starts at the camp's gate |
| `description` | My belongings came over the mountains on the Company's wagon. It went on to the docks to be unloaded, and I haven't seen my things since. |

---

## Facts

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| `WorldFact_Belongings_Found` | `WorldFact` | `ContainerOpenFact` on the crate: first time the player opens it, if his origin had belongings |
| `WorldFact_Belongings_CrateFilled` | `WorldFact` | `FactStock` done fact: the crate got the origin's items, never again |
| `CountFact_Belongings_Unloaded_2` | `CountFact` | Both `WorldFact_Origin_HadBelongings` and `WorldFact_Pass_Done` |
| `QuestFact_StolenBelongings_Completed` | `QuestFact` | IsCompleted (reward) |

### Already exists (reference only)

| Asset name | Type | Where it lives |
|---|---|---|
| `WorldFact_Origin_HadBelongings` | `WorldFact` | `Data/Facts/`, set on the new-game boot for every origin but the Wretch |
| `WorldFact_Pass_Done` | `WorldFact` | `Data/Facts/`, set by `PassOpening` at the camp's gate, on the skip, and for a save that was already past it |
| `WorldFact_Origin_Wretch` | `WorldFact` | `Data/Facts/`, removes the crate |
| `DialogueFact_Warden_Belongings` | `DialogueFact` | `Data/Facts/`, set when Brossard is asked |

---

## Quest Conditions

```
startPart:
  fact:  CountFact_Belongings_Unloaded_2
  entry: "We've reached the camp. The wagon with my belongings goes straight to the docks to be unloaded, so that's where I have to get them back."

completedParts:
  - fact:  WorldFact_Belongings_Found
    entry: "My belongings were in a crate in the warehouse cellar, set aside with the rest of the Company's goods. They were never going to give them back."

failedParts:        # none: no giver, and nobody can take the crate away

notes:              # a stored fact, not a pickpocket consequence
  - fact:  DialogueFact_Warden_Belongings
    entry: "I asked Warden Brossard. He says that everything that is unloaded from the wagon is counted as the Company's, my things as well. Then they must still be somewhere in the warehouse."
```

---

## Steps

```
steps:
  - title: "Get my belongings back"
    description: "Find out where my belongings were put when the wagon was unloaded. The docks are by the river, behind the Company's warehouse: up the long ramp beside the Washing Yard."
    progressLabel: ""
    parts:
      - fact:  WorldFact_Belongings_Found
        entry: ""          # the outcome entry says it
```

---

## Quest Dependencies

```
reads:   none
read_by: none
```

---

## NPC Involvement

```
npcs:
  - npc: Warden
    exists: true
    folder: Assets/_Game/Data/NPCs/Warden/
    memories:
      - asset: Mem_Warden_Belongings            # exists; one invalidation added
        unlock:     [WorldFact_Origin_HadBelongings, WorldFact_Arrival_Done]
        invalidate: [DialogueFact_Warden_Belongings, WorldFact_Belongings_Found]
        dialogue_topic: Belongings
        dialogue:
          - Player: "Where are my belongings? They came here with me, on the Company's wagon."
          - NPC: "Everything that is unloaded from that wagon at the docks is counted as the Company's, down to the last nail."
          - NPC: "It was a Company wagon, and a Company wagon carries Company goods. Did anybody promise you in writing that you would get something back? No. They never do."
          - NPC: "You came through that gate with what's on your back, and that is all the ledger says you own. Forget the rest. Your debt is the only thing you should be thinking about now."
```

---

## The crate

`Quests/StolenBelongings` in `StartingTown`: `BelongingsCrate` ("Crate", unlocked, no `Ownership`, no owner), in front of the
sacks on the south side of the cellar's main room. `FactStock` fills it from `OriginSO.belongings` of the picked origin.
The cellar is a restricted area: being there is still trespass.
`UnloadedWagon`, on the beach west of the quay, is the convoy's wagon, empty.

| Origin | In the crate |
|---|---|
| Blacksmith's Apprentice | Iron Ingot ×2, Tin Mug, 30 gold |
| Joiner's Apprentice | Whittled Figure, Wooden Bowl, Wooden Spoon, 20 gold |
| Pickpocket | Lockpick ×3, Pewter Goblet, 10 gold |
| Pit Fighter | Beer, Bread, Salt Pork, 25 gold |

---

## Rewards

```
rewards:
  onCompleted:
    xp: 100        # as the other small Area 1 quests
```

---

## Implementation Checklist

- [x] Facts
- [x] `Quest_StolenBelongings`, registered in the quest log and the events manager
- [x] Brossard's extra line and the topic's second invalidation
- [x] `PlayerReward_StolenBelongings_Completed`
- [x] Crate, `FactStock`, `FactRemovedObject` in `StartingTown`
- [x] Start at the camp's gate, new texts, `UnloadedWagon` (2026-12-31)
- [x] `quest_report StolenBelongings` shows no Error / Warning
