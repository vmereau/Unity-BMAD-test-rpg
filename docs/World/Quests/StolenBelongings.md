# Quest Spec — StolenBelongings

> Template version: 1.1
> Status: `implemented`
> Spec path: `docs/World/Quests/StolenBelongings.md`
> Build spec: `spec-stolen-belongings-quest` (playtest 2026-12-23, notes 14 and 16). Origins: `docs/World/player-origins.md`.

The recruiter promised that the player's belongings would travel ahead on the Company's baggage cart. They sit in an
unlocked crate in the warehouse cellar. Every origin that had belongings starts the game with this quest; the **Wretch**
gets no quest, no crate and no line with Brossard.

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `StolenBelongings` (asset `Quest_StolenBelongings`) |
| `title` | What Was Sent Ahead |
| `giver` | none: it starts with the game |
| `description` | The recruiter promised that my belongings would travel ahead on the Company's baggage cart. There is no cart at the camp, but my things must be somewhere in it. |

---

## Facts

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| `WorldFact_Belongings_Found` | `WorldFact` | `ContainerOpenFact` on the crate: first time the player opens it, if his origin had belongings |
| `WorldFact_Belongings_CrateFilled` | `WorldFact` | `FactStock` done fact: the crate got the origin's items, never again |
| `QuestFact_StolenBelongings_Completed` | `QuestFact` | IsCompleted (reward) |

### Already exists (reference only)

| Asset name | Type | Where it lives |
|---|---|---|
| `WorldFact_Origin_HadBelongings` | `WorldFact` | `Data/Facts/`, set on the new-game boot for every origin but the Wretch |
| `WorldFact_Origin_Wretch` | `WorldFact` | `Data/Facts/`, removes the crate |
| `DialogueFact_Warden_Belongings` | `DialogueFact` | `Data/Facts/`, set when Brossard is asked |

---

## Quest Conditions

```
startPart:
  fact:  WorldFact_Origin_HadBelongings
  entry: "The recruiter had me send my belongings ahead on the Company's baggage cart. I walked in with nothing, and I have seen no cart. My things must be somewhere in this camp."

completedParts:
  - fact:  WorldFact_Belongings_Found
    entry: "My belongings were in a crate in the warehouse cellar, set aside with the rest of the Company's goods. They were never going to give them back."

failedParts:        # none: no giver, and nobody can take the crate away

notes:              # a stored fact, not a pickpocket consequence
  - fact:  DialogueFact_Warden_Belongings
    entry: "I asked Warden Brossard. He says there is no cart, and that if there was one, it was lost on the road. I don't believe him. Everything that comes into this camp goes through the warehouse."
```

---

## Steps

```
steps:
  - title: "Find my belongings"
    description: "Search the camp for my belongings. Someone put them away somewhere."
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
          - Player: "Where are my belongings? They were sent ahead on the Company baggage cart."
          - NPC: "There is no baggage cart. There has never been one, and I don't care who you think promised you otherwise."
          - NPC: "And if there had been, it went off the road below the pass. Carts do. Nobody wrote down what was on it."   # new
          - NPC: "You came through that gate with what's on your back, and that is all the ledger says you own. Forget the rest. Your debt is the only thing you should be thinking about now."
```

---

## The crate

`Quests/StolenBelongings` in `StartingTown`: `BelongingsCrate` ("Crate", unlocked, no `Ownership`, no owner), in front of the
sacks on the south side of the cellar's main room. `FactStock` fills it from `OriginSO.belongings` of the picked origin.
The cellar is a restricted area: being there is still trespass.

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
- [x] `quest_report StolenBelongings` shows no Error / Warning
