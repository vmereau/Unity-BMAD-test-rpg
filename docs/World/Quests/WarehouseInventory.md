# Quest Spec — WarehouseInventory

> Template version: 1.1
> Status: `implemented`
> Spec path: `docs/World/Quests/WarehouseInventory.md`
> Design with `/quests:design`, build with `/quests:implement WarehouseInventory`, check with `/quests:audit WarehouseInventory`.

Second Company trust quest, after `ManagersBottle`. A shipment has just come in off the barge, and Basile asks the
newcomer to confirm it against the bill of lading: four crates on the warehouse floor. Everything on the list really is
there. The crates stand empty until the quest starts; the goods land in them when it does (the shipment arrives). While the quest runs the player
may open the crates and even take from them without an alarm, but every take is recorded. A player who took anything
lies whatever he reports. Basile thanks him and says he'll count it himself later: the quest still completes, at
half the XP (75 instead of 150), but only an honest report earns his trust, so a liar never gets the `WarehouseCellar`
key from him (changed 2026-11-29, `spec-warehouse-inventory-lie-semi-success`; lies used to fail the quest). Two game
hours after a lie he has counted the crates himself, and says so when the player asks about the cellar
(`WarehouseCellar.md`, `Mem_WarehouseManager_CellarRefusedLiar`, 2026-12-29).

## Prerequisites (separate `gds-quick-dev` specs, before `/quests:implement`)

| # | Need | Notes |
|---|---|---|
| P1 | **Basile Perrin** placed | See `ManagersBottle.md` P1 |
| P2 | **`ContainerOpenFact`** (new component) (done, `spec-container-open-fact-and-legal-ownership`) | Sets a `WorldFact` the first time the player opens its container (like `ContainerTakeFact`, on open). Quest Explorer setter support (`SceneFactSetters`), as for `ContainerTakeFact` |
| P3 | **Ownership "legal while"** (code) (done, `spec-container-open-fact-and-legal-ownership`) | `Ownership` gains optional facts: legal while ALL of `_legalWhile` are true and NONE of `_legalUntil` are. Here: legal while `QuestFact_WarehouseInventory_Started`, until `_Completed` / `_Failed`. Opening and taking are then not thefts (no witness reaction, goods not marked stolen) |
| P4 | **Four cargo crates** (scene) (done, `spec-warehouse-inventory-crates-and-shipment`; QuestFact wiring pending, see checklist) | `WarehouseInventory/Crate_1..4` on the warehouse floor: `Base_Container` + kit crate model, owned by Basile (`NPC_WarehouseManager`), `PersistentID` + `SaveableObject`, with P3's legal-while facts. **Authored empty.** Each: a `ContainerOpenFact` → `WorldFact_WarehouseInventory_Crate{N}Checked` with `_requiredFact` = `QuestFact_WarehouseInventory_Started`, and a `ContainerTakeFact` (all four items listed) → `WorldFact_WarehouseInventory_GoodsTaken` |
| P4b | **Shipment fill on quest start** (scene, no code) (done, `spec-warehouse-inventory-crates-and-shipment`; QuestFact wiring pending, see checklist) | The shipment (the list): Crate 1 salt pork ×6, Crate 2 bread ×8, Crate 3 onions ×6, Crate 4 iron ingots ×4. Per crate, a hidden source `WarehouseInventory/Shipment/Load_{N}` (`InventorySystem` + `SaveableObject` with a scene `_saveId`, no collider, no interactable) holds that crate's goods, and a `FactSeizure` moves them in: `_facts` = `QuestFact_WarehouseInventory_Started`, `_containers` = `Load_{N}`, `_destination` = `Crate_{N}`, `_doneFact` = `WorldFact_WarehouseInventory_Crate{N}Filled`. Started is computed, so the move lands on the next 1 s poll (no save block: a save in that second reloads as started + not filled, and the move then runs after the load). The Quest Explorer lists these as `[Seizes]` readers of Started |
| P5 | **`RA_Warehouse` night-only** (data) (done, pulled into `spec-place-warehouse-manager`) | Restricted 21–06 only, like `RA_Docks`. Permanent: the warehouse is open by day |

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `WarehouseInventory` (asset `Quest_WarehouseInventory`) |
| `title` | Counted Once More |
| `description` | A shipment has just come in for the Company, and Basile Perrin has the bill of lading that says what's in it. He wants a second pair of eyes on the four crates before he signs for it. Open them, check them against the list, and tell him what you found. |

---

## Facts

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| `DialogueFact_WarehouseManager_Inventory_Accepted` | `DialogueFact` | Start node `Start_WarehouseManager_Inventory` |
| `WorldFact_WarehouseInventory_Crate1Checked` … `_Crate4Checked` | `WorldFact` | `ContainerOpenFact` on each crate (P2, P4) |
| `WorldFact_WarehouseInventory_GoodsTaken` | `WorldFact` | `ContainerTakeFact` on any of the four crates (P4) |
| `WorldFact_WarehouseInventory_Crate1Filled` … `_Crate4Filled` | `WorldFact` | `FactSeizure` done fact, the shipment moved into crate N (P4b) |
| `DialogueFact_WarehouseManager_Inventory_Clean` | `DialogueFact` | "Everything on the list is there." (nothing taken) |
| `DialogueFact_WarehouseManager_Inventory_LiedAll` | `DialogueFact` | "Everything on the list is there." (goods taken) |
| `DialogueFact_WarehouseManager_Inventory_LiedMissing` | `DialogueFact` | "Some of it is missing." (goods taken, blamed on someone else) |
| `CountFact_WarehouseInventory_Told_1` | `CountFact` | 1 of `_Inventory_Clean` / `_LiedAll` / `_LiedMissing` (last step) |
| `QuestFact_WarehouseInventory_Started` / `_Completed` / `_Failed` | `QuestFact` | IsStarted / IsCompleted / IsFailed (P3 legal-while; the cellar key reads `_Inventory_Clean`, not `_Completed`) |

### Already exists (reference only)

| Asset name | Type | Where it lives |
|---|---|---|
| `QuestFact_ManagersBottle_Completed` | `QuestFact` | Created by `/quests:implement ManagersBottle` |

---

## Quest Conditions

```
startPart:
  fact:  DialogueFact_WarehouseManager_Inventory_Accepted
  entry: "A shipment just came in. Basile wants it checked against his list: salt pork, bread, onions and iron in four crates on the warehouse floor. Then I tell him what I found, at his desk in the tally room."

completedParts:
  - fact:  DialogueFact_WarehouseManager_Inventory_Clean
    entry: "Everything on Basile's list was in the crates, and I told him so. He trusts my count now."
  - fact:  DialogueFact_WarehouseManager_Inventory_LiedAll
    entry: "I told Basile the cargo was all there. He took my word for it, for now. He'll count it himself later."
  - fact:  DialogueFact_WarehouseManager_Inventory_LiedMissing
    entry: "I told Basile some of the cargo was missing, as if someone else had taken it. He'll go through the crates himself later."

failedParts:        # the giver's death (validator V24)
  - fact:  KilledFact_WarehouseManager
    entry: "Basile is dead. Nobody will sign for that shipment now."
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
  - title: "Tell Basile"
    description: "Tell Basile what I found. By day he's at his desk in the tally room, the small room on the right in the warehouse. At ten and at four he's at the top of the river ramp instead, an hour each time."
    parts:
      - fact:  CountFact_WarehouseInventory_Told_1      # any of the three answers; hand-in step, no entry
        entry: ""
```

---

## Quest Dependencies

```
reads:
  - QuestFact_ManagersBottle_Completed: unlocks Basile's inventory topic
read_by:
  - WarehouseCellar: Basile's key topic needs DialogueFact_WarehouseManager_Inventory_Clean (the honest report, not just completion);
    either lie, two game hours later (CountFact_WarehouseManager_LieFound_1), opens a refusal of its own instead of the usual one
  - CompanyAudience: any of the three endings counts for the audience (V21, intended)
  - P3 crates: legal while QuestFact_WarehouseInventory_Started, until _Completed / _Failed
  - P4b shipment fill: FactSeizure on QuestFact_WarehouseInventory_Started
  - Gate memories: QuestFact_WarehouseInventory_Started in their unlock
  - Crate ContainerOpenFacts: _requiredFact = QuestFact_WarehouseInventory_Started
  - SmugglersTunnel (deferred step "A friend in the warehouse"): DialogueFact_WarehouseManager_Inventory_Clean (trust, not completion)
```

---

## NPC Involvement

```
npcs:
  - npc: WarehouseManager (Basile Perrin)
    exists: false   # created for ManagersBottle
    memories:
      - asset: Mem_WarehouseManager_Inventory
        unlock:     [QuestFact_ManagersBottle_Completed]
        invalidate: [DialogueFact_WarehouseManager_Inventory_Accepted]
        dialogue_topic: Inventory   # "Anything else I can do?"
        # Start node sets DialogueFact_WarehouseManager_Inventory_Accepted.
        dialogue:
          - NPC: "Since you ask, yes. The barge just put four crates on this floor, and I have to sign for what's in them. I'd like somebody else to count them first. I don't always trust my own eyes."
          - NPC: "Salt pork, six. Bread, eight. Onions, six. Iron, four ingots. Open them, count, tell me, and leave everything where it is. Nobody will stop you, I'll tell the guard you're with me. And mind, I sign for every one of them."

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
          - NPC (Clean): "All of it. Good. That's the first count this month I'm happy to sign. You count well, and I don't meet many who do. If I need somebody again, I'll ask you."
          - NPC (LiedAll): "All there. Thank you. I always count after, you know, but I'll take your word on this one, for now. I'll go through the crates myself later."
          - NPC (LiedMissing): "Missing? Then I'm glad you told me. I'll go through those crates myself later, line by line, and see where it went."

      - asset: Mem_WarehouseManager_GateCountedClean   # gate memory
        unlock:     [QuestFact_WarehouseInventory_Started, WorldFact_WarehouseInventory_Crate1Checked, WorldFact_WarehouseInventory_Crate2Checked, WorldFact_WarehouseInventory_Crate3Checked, WorldFact_WarehouseInventory_Crate4Checked]
        invalidate: [WorldFact_WarehouseInventory_GoodsTaken]

      - asset: Mem_WarehouseManager_GateCountedTaken   # gate memory
        unlock:     [QuestFact_WarehouseInventory_Started, WorldFact_WarehouseInventory_Crate1Checked, WorldFact_WarehouseInventory_Crate2Checked, WorldFact_WarehouseInventory_Crate3Checked, WorldFact_WarehouseInventory_Crate4Checked, WorldFact_WarehouseInventory_GoodsTaken]
        invalidate: []
```

**Only opens during the quest count (decided 2026-11-29).** A crate opened before the quest starts is empty and must
not count as checked. Each crate's `ContainerOpenFact._requiredFact` = `QuestFact_WarehouseInventory_Started`
(`spec-container-open-fact-required-fact`): an earlier open is ignored, the first open after the start sets
`Crate{N}Checked`. The gate memories also list Started in their `unlock` (belt and braces).

The two "Everything on the list is there." rows never show together (one gate needs the take fact, the other is closed
by it). The player can't confess: a take means any report is a lie. Both lies complete the quest at 75 XP and close the trust path (no cellar key).
Goods put back in a crate don't undo the take (`ContainerTakeFact` never resets), so Basile now warns the player to leave everything where it is.

---

## Rewards

```
rewards:
  onStart: null
  onStepCompleted: []
  onCompleted: null   # paid per report instead, so a lie doesn't earn the full 150
  onDialogue:
    - fact: DialogueFact_WarehouseManager_Inventory_Clean
      xp: 150
    - fact: DialogueFact_WarehouseManager_Inventory_LiedAll
      xp: 75
    - fact: DialogueFact_WarehouseManager_Inventory_LiedMissing
      xp: 75
  onFailed: null
```

---

## Implementation Checklist

- [x] Prerequisites P1–P5 shipped (P4 + P4b built in the scene)
- [x] QuestFacts wired into the P4 / P4b scene objects (`StartingTown` → `WarehouseInventory`): each `Crate_{N}`
  `Ownership._legalWhile` = `QuestFact_WarehouseInventory_Started`, `_legalUntil` = `_Completed` + `_Failed`,
  `ContainerOpenFact._requiredFact` = `_Started`; each `Shipment/Load_{N}` `FactSeizure._facts` = `_Started`
- [x] Fact assets created
  - `Data/Quests/WarehouseInventory/`: `WorldFact_WarehouseInventory_Crate{1-4}Checked`, `_Crate{1-4}Filled`,
    `_GoodsTaken`, the crates' `KilledFact_WarehouseInventory_Crate{1-4}` (from P4)
  - `Data/Facts/`: `DialogueFact_WarehouseManager_Inventory_Accepted` / `_Clean` / `_LiedAll` / `_LiedMissing`,
    `QuestFact_WarehouseInventory_Started` / `_Completed` / `_Failed`
- [x] QuestSO created — `Assets/_Game/Data/Quests/WarehouseInventory/Quest_WarehouseInventory.asset`
- [x] Dialogue chains + memories created (WarehouseManager)
  - `Data/NPCs/WarehouseManager/Dialogues/Inventory/` (`Start_` with `_Accepted`, `Text_`, `Text_…_Inventory_2`)
  - `Data/NPCs/WarehouseManager/Dialogues/InventoryReport/` (`Start_`, `Choice_WarehouseManager_InventoryReport`,
    `Text_WarehouseManager_Inventory_Clean` / `_LiedAll` / `_LiedMissing`)
  - `Data/NPCs/WarehouseManager/Memories/Mem_WarehouseManager_Inventory`, `_InventoryReport`, `_GateCountedClean`,
    `_GateCountedTaken`
- [x] PlayerRewardSO assets created — `Assets/_Game/Data/Rewards/PlayerReward_WarehouseInventory_Clean` (150 XP), `_LiedAll` / `_LiedMissing` (75 XP each), all dialogue-fact rewards
- [x] Registered — `QuestEventsManager` (auto-synced) and `QuestLogUI._allQuests`
- [x] `quest_report WarehouseInventory` shows no Error / Warning (audit: only the pre-existing WardensErrand / WorkersRation issues)
