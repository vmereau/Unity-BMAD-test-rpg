# Quest Spec — WarehouseInventory

> Template version: 1.1
> Status: `ready`
> Spec path: `docs/World/Quests/WarehouseInventory.md`
> Design with `/quests:design`, build with `/quests:implement WarehouseInventory`, check with `/quests:audit WarehouseInventory`.

Second Company trust quest, after `ManagersBottle`. Osgar asks the newcomer to check a ready-to-ship cargo against
his list: four crates on the warehouse floor. Everything on the list really is there. While the quest runs the player
may open the crates and even take from them without an alarm, but every take is recorded. A player who took anything
lies whatever he reports, and Osgar, who counted behind him, stops trusting him: the trust path closes for good
(no `WarehouseCellar` key from Osgar).

## Prerequisites (separate `gds-quick-dev` specs, before `/quests:implement`)

| # | Need | Notes |
|---|---|---|
| P1 | **Osgar Pruitt** placed | See `ManagersBottle.md` P1 |
| P2 | **`ContainerOpenFact`** (new component) (done, `spec-container-open-fact-and-legal-ownership`) | Sets a `WorldFact` the first time the player opens its container (like `ContainerTakeFact`, on open). Quest Explorer setter support (`SceneFactSetters`), as for `ContainerTakeFact` |
| P3 | **Ownership "legal while"** (code) (done, `spec-container-open-fact-and-legal-ownership`) | `Ownership` gains optional facts: legal while ALL of `_legalWhile` are true and NONE of `_legalUntil` are. Here: legal while `QuestFact_WarehouseInventory_Started`, until `_Completed` / `_Failed`. Opening and taking are then not thefts (no witness reaction, goods not marked stolen) |
| P4 | **Four cargo crates** (scene) | `WarehouseInventory/Crate_1..4` on the warehouse floor: `Base_Container` + kit crate model, owned by Osgar (`NPC_WarehouseManager`), `PersistentID` + `SaveableObject`, with P3's legal-while facts. Contents (the list): Crate 1 salt pork ×6, Crate 2 bread ×8, Crate 3 onions ×6, Crate 4 iron ingots ×4. Each: a `ContainerOpenFact` → `WorldFact_WarehouseInventory_Crate{N}Checked`, and a `ContainerTakeFact` (all four items listed) → `WorldFact_WarehouseInventory_GoodsTaken` |
| P5 | **`RA_Warehouse` night-only** (data) (done, pulled into `spec-place-warehouse-manager`) | Restricted 21–06 only, like `RA_Docks`. Permanent: the warehouse is open by day |

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `WarehouseInventory` (asset `Quest_WarehouseInventory`) |
| `title` | Counted Once More |
| `description` | Osgar Pruitt has a cargo packed for the next barge and a list that says what's in it. He wants a second pair of eyes on the four crates before he signs. Open them, check them against the list, and tell him what you found. |

---

## Facts

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| `DialogueFact_WarehouseManager_Inventory_Accepted` | `DialogueFact` | Start node `Start_WarehouseManager_Inventory` |
| `WorldFact_WarehouseInventory_Crate1Checked` … `_Crate4Checked` | `WorldFact` | `ContainerOpenFact` on each crate (P2, P4) |
| `WorldFact_WarehouseInventory_GoodsTaken` | `WorldFact` | `ContainerTakeFact` on any of the four crates (P4) |
| `DialogueFact_WarehouseManager_Inventory_Clean` | `DialogueFact` | "Everything on the list is there." (nothing taken) |
| `DialogueFact_WarehouseManager_Inventory_LiedAll` | `DialogueFact` | "Everything on the list is there." (goods taken) |
| `DialogueFact_WarehouseManager_Inventory_LiedMissing` | `DialogueFact` | "Some of it is missing." (goods taken, blamed on someone else) |
| `QuestFact_WarehouseInventory_Started` / `_Completed` / `_Failed` | `QuestFact` | IsStarted / IsCompleted / IsFailed (P3 legal-while, `WarehouseCellar` gate) |

### Already exists (reference only)

| Asset name | Type | Where it lives |
|---|---|---|
| `QuestFact_ManagersBottle_Completed` | `QuestFact` | Created by `/quests:implement ManagersBottle` |

---

## Quest Conditions

```
startPart:
  fact:  DialogueFact_WarehouseManager_Inventory_Accepted
  entry: "Osgar wants a ready cargo checked against his list: salt pork, bread, onions and iron in four crates on the warehouse floor."

completedParts:
  - fact:  DialogueFact_WarehouseManager_Inventory_Clean
    entry: "Everything on Osgar's list was in the crates, and I told him so. He trusts my count now."

failedParts:
  - fact:  DialogueFact_WarehouseManager_Inventory_LiedAll
    entry: "I told Osgar the cargo was all there. He'd counted behind me. He won't trust me again."
  - fact:  DialogueFact_WarehouseManager_Inventory_LiedMissing
    entry: "I told Osgar some of the cargo was missing, as if someone else had taken it. He'll look into it himself, and he won't need me for it."
```

---

## Steps

```
steps:
  - title: "Check the crates"
    description: "Four crates on the warehouse floor, one list. Open each and see that it matches."
    parts:
      - fact:  WorldFact_WarehouseInventory_Crate1Checked
        entry: "Salt pork, six."
      - fact:  WorldFact_WarehouseInventory_Crate2Checked
        entry: "Bread, eight."
      - fact:  WorldFact_WarehouseInventory_Crate3Checked
        entry: "Onions, six."
      - fact:  WorldFact_WarehouseInventory_Crate4Checked
        entry: "Iron, four ingots."
```

---

## Quest Dependencies

```
reads:
  - QuestFact_ManagersBottle_Completed: unlocks Osgar's inventory topic
read_by:
  - WarehouseCellar: Osgar's key topic needs QuestFact_WarehouseInventory_Completed
  - P3 crates: legal while QuestFact_WarehouseInventory_Started, until _Completed / _Failed
  - SmugglersTunnel (deferred step "A friend in the warehouse"): QuestFact_WarehouseInventory_Completed
```

---

## NPC Involvement

```
npcs:
  - npc: WarehouseManager (Osgar Pruitt)
    exists: false   # created for ManagersBottle
    memories:
      - asset: Mem_WarehouseManager_Inventory
        unlock:     [QuestFact_ManagersBottle_Completed]
        invalidate: [DialogueFact_WarehouseManager_Inventory_Accepted]
        dialogue_topic: Inventory   # "Anything else I can do?"
        # Start node sets DialogueFact_WarehouseManager_Inventory_Accepted.
        dialogue:
          - NPC: "Since you ask, and since you didn't drink my beer on the way. The next barge takes four crates off this floor, and I sign for what's in them. I'd like a second pair of eyes before I sign. Mine aren't always my own."
          - NPC: "Salt pork, six. Bread, eight. Onions, six. Iron, four ingots. Open them, count, tell me. Nobody will stop you, I've told the guard you're with me. And mind, I sign for every one of them."

      - asset: Mem_WarehouseManager_InventoryReport
        unlock:     [DialogueFact_WarehouseManager_Inventory_Accepted]
        invalidate: [DialogueFact_WarehouseManager_Inventory_Clean, DialogueFact_WarehouseManager_Inventory_LiedAll, DialogueFact_WarehouseManager_Inventory_LiedMissing]
        dialogue_topic: InventoryReport   # "About your crates."
        dialogue:
          - NPC (choice prompt): "Well? Does my list match my crates?"
          - Player: "Everything on the list is there."  → Text_WarehouseManager_Inventory_Clean  [sets: DialogueFact_WarehouseManager_Inventory_Clean]  [requires: Mem_WarehouseManager_GateCountedClean]
          - Player: "Everything on the list is there."  → Text_WarehouseManager_Inventory_LiedAll  [sets: DialogueFact_WarehouseManager_Inventory_LiedAll]  [requires: Mem_WarehouseManager_GateCountedTaken]
          - Player: "Some of it is missing."  → Text_WarehouseManager_Inventory_LiedMissing  [sets: DialogueFact_WarehouseManager_Inventory_LiedMissing]  [requires: Mem_WarehouseManager_GateCountedTaken]
          - Player: "Not finished yet."  → END
          - NPC (Clean): "All of it. Good. That's the first count this month I'd put my name under without a drink first. You've a straight eye, and I don't meet many. If I need one again, I know where to look."
          - NPC (LiedAll): "All there, you say. I counted after you, I always count after. That cargo is short, and I'd have signed for it on your word. Go on. I don't need eyes I can't trust."
          - NPC (LiedMissing): "Missing. Yes, it is, I counted after you. And you're the only one I let near those crates. Thank you for telling me, I suppose. I'll look into it myself. Don't come back with offers of help."

      - asset: Mem_WarehouseManager_GateCountedClean   # gate memory
        unlock:     [WorldFact_WarehouseInventory_Crate1Checked, WorldFact_WarehouseInventory_Crate2Checked, WorldFact_WarehouseInventory_Crate3Checked, WorldFact_WarehouseInventory_Crate4Checked]
        invalidate: [WorldFact_WarehouseInventory_GoodsTaken]

      - asset: Mem_WarehouseManager_GateCountedTaken   # gate memory
        unlock:     [WorldFact_WarehouseInventory_Crate1Checked, WorldFact_WarehouseInventory_Crate2Checked, WorldFact_WarehouseInventory_Crate3Checked, WorldFact_WarehouseInventory_Crate4Checked, WorldFact_WarehouseInventory_GoodsTaken]
        invalidate: []
```

The two "Everything on the list is there." rows never show together (one gate needs the take fact, the other is closed
by it). The player can't confess: a take means any report is a lie, and both close the path.

---

## Rewards

```
rewards:
  onStart: null
  onStepCompleted: []
  onCompleted:
    xp: 150
  onFailed: null
```

---

## Implementation Checklist

- [ ] Prerequisites P1–P5 shipped
- [ ] Fact assets created
- [ ] QuestSO created — `Assets/_Game/Data/Quests/WarehouseInventory/Quest_WarehouseInventory.asset`
- [ ] Dialogue chains + memories created (WarehouseManager)
- [ ] PlayerRewardSO assets created
- [ ] Registered — `QuestEventsManager` (auto-synced) and `QuestLogUI._allQuests`
- [ ] `quest_report WarehouseInventory` shows no Error / Warning
