# Quest Spec — WarehouseCellar

> Template version: 1.1
> Status: `implemented`
> Spec path: `docs/World/Quests/WarehouseCellar.md`
> Design with `/quests:design`, build with `/quests:implement WarehouseCellar`, check with `/quests:audit WarehouseCellar`.

Warden Brossard's pointer into the smuggling investigation (`SmugglersTunnel`): most goods pass through the docks, so he
sends the newcomer to Basile Perrin, who runs the warehouse. Brossard names neither the cellar nor the key; Basile does.
A player who earned Basile's trust (`WarehouseInventory` reported honestly, `DialogueFact_WarehouseManager_Inventory_Clean`; a lie completes that quest but not his trust) gets the key by asking; anyone else gets in another
way (lockpicks, the Warehouse Guard's key, the tunnel from the gang side). The quest ends at the side room's door with
the gang lock, the first step of `SmugglersTunnel`.

## Prerequisites (separate `gds-quick-dev` specs, before `/quests:implement`)

| # | Need | Notes |
|---|---|---|
| P1 | **Basile Perrin** placed | See `ManagersBottle.md` P1 |
| P2 | **Cellar trigger** (scene) (done, `spec-warehouse-cellar-entered-trigger`) | `WorldFactTrigger` covering the warehouse cellar's main room (not the side room) → `WorldFact_WarehouseCellar_Entered`, under `SmugglersTunnel/DiscoveryTriggers` |

`Key_WarehouseCellar`, `Warehouse/CellarDoor` (locked, Lockpicking 1) and `WorldFact_Smuggling_CellarEndFound`
(`CellarEndTrigger`) already exist.

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `WarehouseCellar` (asset `Quest_WarehouseCellar`) |
| `title` | Down at the Docks |
| `description` | The Company's goods are going missing. Warden Brossard wants me to start at the docks, where the barges load, and talk to Basile Perrin, who runs the warehouse. |

---

## Facts

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| `DialogueFact_Warden_Cellar_Asked` | `DialogueFact` | Start node `Start_Warden_Cellar` |
| `DialogueFact_WarehouseManager_Cellar_KeyGiven` | `DialogueFact` | Start node `Start_WarehouseManager_Cellar` (reward: `Key_WarehouseCellar`) |
| `DialogueFact_WarehouseManager_Cellar_Refused` | `DialogueFact` | Start node `Start_WarehouseManager_CellarRefused` (he doesn't trust the player yet) |
| `DialogueFact_WarehouseManager_Cellar_RefusedLiar` | `DialogueFact` | Start node `Start_WarehouseManager_CellarRefusedLiar` (he counted the crates again and found the lie) |
| `ElapsedFact_WarehouseManager_Inventory_LiedAll_2h` / `_LiedMissing_2h` | `ElapsedFact` | Two game hours after either lie of `WarehouseInventory` |
| `CountFact_WarehouseManager_LieFound_1` | `CountFact` | One of the two `ElapsedFact`s: Basile knows the player lied |
| `CountFact_OsgarOnTheMissingGoods_1` | `CountFact` | One of `_KeyGiven`, `_Refused`, `_RefusedLiar`: the player talked to Basile (step 1) |
| `WorldFact_WarehouseCellar_Entered` | `WorldFact` | `WorldFactTrigger` in the cellar's main room (P2) |
| `QuestFact_WarehouseCellar_Started` / `_Completed` / `_Failed` | `QuestFact` | IsStarted / IsCompleted / IsFailed |

### Already exists (reference only)

| Asset name | Type | Where it lives |
|---|---|---|
| `QuestFact_SmugglersTunnel_Started` / `_Completed` | `QuestFact` | `Data/Facts/` |
| `DialogueFact_WarehouseManager_Inventory_Clean` | `DialogueFact` | Created by `/quests:implement WarehouseInventory` (the honest report) |
| `WorldFact_Smuggling_CellarEndFound` | `WorldFact` | `CellarEndTrigger` (side room, in front of `TunnelDoor_Cellar`) |

---

## Quest Conditions

```
startPart:
  fact:  DialogueFact_Warden_Cellar_Asked
  entry: "Goods are going missing, and most of them pass through the docks. Brossard sent me to talk to Basile Perrin at the warehouse."

completedParts:
  - fact:  WorldFact_Smuggling_CellarEndFound
    entry: "In the cellar's side room there's a door with a gang lock on it. The gang is using the Company's cellar."

failedParts:        # the giver's death (validator V24)
  - fact:  KilledFact_Warden
    entry: "Brossard is dead. Nobody's waiting to hear where the goods go."

notes:              # shown while the quest runs, never part of its progress
  - fact:  KilledFact_WarehouseManager
    entry: "Basile is dead, so I can't ask him about the cellar. Its door is under the warehouse, on the river side. I'd have to pick the lock or find another key."
```

---

## Steps

```
steps:
  - title: "Basile's books"
    description: "Talk to Basile Perrin about the missing goods. By day he's at his desk in the tally room: up the long ramp beside the Washing Yard to the warehouse, then the small room on the right. At ten and at four he's at the top of the river ramp instead, an hour each time."
    parts:
      - fact:  CountFact_OsgarOnTheMissingGoods_1
        entry: "Basile says his books are right. The goods wait in the warehouse cellar before they go out on the barges, and he keeps it locked."
  - title: "Into the cellar"
    description: "Look around the warehouse cellar. Its door is under the warehouse, on the river side. Basile lends the key to people he trusts. Without it, I'd have to pick the lock or find another key."
    parts:
      - fact:  WorldFact_WarehouseCellar_Entered
        entry: "I'm in the warehouse cellar: casks, crates, sacks, all the Company's."
```

---

## Quest Dependencies

```
reads:
  - QuestFact_SmugglersTunnel_Started: unlocks Brossard's topic
  - DialogueFact_WarehouseManager_Inventory_Clean: Basile lends the key only to a player who reported his crates honestly
  - DialogueFact_WarehouseManager_Inventory_LiedAll / _LiedMissing (two hours later): Basile's refusal to a liar
read_by:
  - SmugglersTunnel (note): QuestFact_WarehouseCellar_Started
  - CompanyAudience: QuestFact_WarehouseCellar_Completed opens Brossard's audience, _Failed fails it
```

---

## NPC Involvement

```
npcs:
  - npc: Warden (Warden Brossard, npc-006)
    exists: true
    folder: Assets/_Game/Data/NPCs/Warden/
    memories:
      - asset: Mem_Warden_Cellar
        unlock:     [QuestFact_SmugglersTunnel_Started]
        invalidate: [DialogueFact_Warden_Cellar_Asked, QuestFact_SmugglersTunnel_Completed]
        # Stays open once the cellar's end is found (2026-12-29): asking then starts and completes the quest at once.
        dialogue_topic: Cellar   # "Where should I start?"
        # Start node sets DialogueFact_Warden_Cellar_Asked.
        dialogue:
          - NPC: "Start at the docks. Most of what comes into this camp or leaves it goes by barge. If goods are going missing, somebody down there has seen something."
          - NPC: "Talk to Basile Perrin, he runs the warehouse. Tell him I sent you."

  - npc: WarehouseManager (Basile Perrin)
    exists: false   # created for ManagersBottle
    memories:
      - asset: Mem_WarehouseManager_Cellar
        unlock:     [DialogueFact_Warden_Cellar_Asked, DialogueFact_WarehouseManager_Inventory_Clean]
        invalidate: [DialogueFact_WarehouseManager_Cellar_KeyGiven, WorldFact_Smuggling_CellarEndFound]
        dialogue_topic: Cellar   # "The Warden sent me about the missing goods."
        # Start node sets DialogueFact_WarehouseManager_Cellar_KeyGiven (reward gives Key_WarehouseCellar).
        dialogue:
          - NPC: "My books are right. But the barge goods wait in the cellar, and I can't swear to what happens down there."
          - NPC: "You counted my crates straight, so here's the key. I'll write your name beside it."
      - asset: Mem_WarehouseManager_CellarRefused   # he doesn't trust the player yet
        unlock:     [DialogueFact_Warden_Cellar_Asked]
        invalidate: [DialogueFact_WarehouseManager_Cellar_Refused, DialogueFact_WarehouseManager_Cellar_KeyGiven, DialogueFact_WarehouseManager_Inventory_Clean, WorldFact_Smuggling_CellarEndFound, CountFact_WarehouseManager_LieFound_1]
        dialogue_topic: CellarRefused   # same player line; the start node sets DialogueFact_WarehouseManager_Cellar_Refused
        dialogue:
          - NPC: "My books are right. The barge goods wait in the cellar, it's locked, and I only lend the key to somebody who has counted crates for me, and counted them right."
      - asset: Mem_WarehouseManager_CellarRefusedLiar   # he has counted the crates himself since the lie
        unlock:     [DialogueFact_Warden_Cellar_Asked, CountFact_WarehouseManager_LieFound_1]
        invalidate: [DialogueFact_WarehouseManager_Cellar_RefusedLiar, DialogueFact_WarehouseManager_Cellar_KeyGiven, WorldFact_Smuggling_CellarEndFound]
        dialogue_topic: CellarRefusedLiar   # same player line; the start node sets DialogueFact_WarehouseManager_Cellar_RefusedLiar
        # Shows even if the usual refusal was heard before the lie.
        dialogue:
          - NPC: "My books are right. The barge goods wait in the cellar, and it's locked. I counted those four crates after you, line by line. My list was right, and what you told me wasn't. You won't have the key from me."
```

A player without Basile's trust hears that the cellar is locked and what would earn the key, and gets the key topic once he has counted
the crates honestly. A liar never does. The quest completes by any way into the
cellar, even without talking to Basile.

---

## Rewards

```
rewards:
  onStart: null
  onStepCompleted: []
  onCompleted:
    xp: 100
  onDialogue:
    - fact: DialogueFact_WarehouseManager_Cellar_KeyGiven
      items: [{item: Key_WarehouseCellar, count: 1}]
  onFailed: null
```

---

## Implementation Checklist

- [x] Prerequisites P1–P2 shipped
- [x] Fact assets created — `Data/Facts/`: `DialogueFact_Warden_Cellar_Asked`, `DialogueFact_WarehouseManager_Cellar_KeyGiven`,
  `QuestFact_WarehouseCellar_Started` / `_Completed` (`WorldFact_WarehouseCellar_Entered` from P2)
- [x] QuestSO created — `Assets/_Game/Data/Quests/WarehouseCellar/Quest_WarehouseCellar.asset`
- [x] Dialogue chains + memories created
  - `Data/NPCs/Warden/Dialogues/Cellar/` (`Start_Warden_Cellar` with `_Asked`, `Text_Warden_Cellar`, `_2`),
    `Data/NPCs/Warden/Memories/Mem_Warden_Cellar`
  - `Data/NPCs/WarehouseManager/Dialogues/Cellar/` (`Start_WarehouseManager_Cellar` with `_KeyGiven`,
    `Text_WarehouseManager_Cellar`, `_2`), `Data/NPCs/WarehouseManager/Memories/Mem_WarehouseManager_Cellar`
- [x] PlayerRewardSO assets created — `Assets/_Game/Data/Rewards/PlayerReward_WarehouseCellar_Completed` (100 XP),
  `PlayerReward_WarehouseCellar_Key` (`Key_WarehouseCellar` ×1 on `_KeyGiven`)
- [x] Registered — `QuestEventsManager` (auto-synced) and `QuestLogUI._allQuests`
- [x] `SmugglersTunnel` deferred step added — step 5 "Down at the docks", part `QuestFact_WarehouseCellar_Started`
  ("Brossard sent me to the docks, to talk to Basile Perrin at the warehouse.")
- [x] `quest_report WarehouseCellar` shows no Error / Warning (audit: only the pre-existing WardensErrand / WorkersRation issues)
