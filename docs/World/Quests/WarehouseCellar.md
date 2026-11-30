# Quest Spec — WarehouseCellar

> Template version: 1.1
> Status: `implemented`
> Spec path: `docs/World/Quests/WarehouseCellar.md`
> Design with `/quests:design`, build with `/quests:implement WarehouseCellar`, check with `/quests:audit WarehouseCellar`.

Warden Voss's pointer into the smuggling investigation (`SmugglersTunnel`): the Company's cargo leaves from the
warehouse, so he wants the newcomer to look in the warehouse cellar. He mentions that Osgar Pruitt keeps the key.
A player who earned Osgar's trust (`WarehouseInventory` reported honestly, `DialogueFact_WarehouseManager_Inventory_Clean`; a lie completes that quest but not his trust) gets the key by asking; anyone else gets in another
way (lockpicks, the Warehouse Guard's key, the tunnel from the gang side). The quest ends at the side room's door with
the gang lock, the first step of `SmugglersTunnel`.

## Prerequisites (separate `gds-quick-dev` specs, before `/quests:implement`)

| # | Need | Notes |
|---|---|---|
| P1 | **Osgar Pruitt** placed | See `ManagersBottle.md` P1 |
| P2 | **Cellar trigger** (scene) (done, `spec-warehouse-cellar-entered-trigger`) | `WorldFactTrigger` covering the warehouse cellar's main room (not the side room) → `WorldFact_WarehouseCellar_Entered`, under `SmugglersTunnel/DiscoveryTriggers` |

`Key_WarehouseCellar`, `Warehouse/CellarDoor` (locked, Lockpicking 1) and `WorldFact_Smuggling_CellarEndFound`
(`CellarEndTrigger`) already exist.

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `WarehouseCellar` (asset `Quest_WarehouseCellar`) |
| `title` | A Look in the Cellar |
| `description` | The Company's cargo leaves from the warehouse, and Warden Voss wants to know what's under it. Get into the warehouse cellar and look around. Osgar Pruitt keeps the key, if he trusts you enough to lend it. |

---

## Facts

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| `DialogueFact_Warden_Cellar_Asked` | `DialogueFact` | Start node `Start_Warden_Cellar` |
| `DialogueFact_WarehouseManager_Cellar_KeyGiven` | `DialogueFact` | Start node `Start_WarehouseManager_Cellar` (reward: `Key_WarehouseCellar`) |
| `WorldFact_WarehouseCellar_Entered` | `WorldFact` | `WorldFactTrigger` in the cellar's main room (P2) |
| `QuestFact_WarehouseCellar_Started` / `_Completed` | `QuestFact` | IsStarted / IsCompleted |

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
  entry: "Voss wants me to look in the warehouse cellar. Osgar Pruitt keeps the key, if he trusts me with it."

completedParts:
  - fact:  WorldFact_Smuggling_CellarEndFound
    entry: "In the cellar's side room there's a door with a gang lock on it. Whatever leaves the Company's cellar doesn't all belong to the Company."

failedParts:        # the giver's death (validator V24)
  - fact:  KilledFact_Warden
    entry: "Voss is dead. Nobody's waiting to hear what's under the warehouse."
```

---

## Steps

```
steps:
  - title: "Into the cellar"
    description: "Osgar has the key. Without it, there are other ways through a lock."
    parts:
      - fact:  WorldFact_WarehouseCellar_Entered
        entry: "I'm in the warehouse cellar: casks, crates, sacks, all the Company's."
```

---

## Quest Dependencies

```
reads:
  - QuestFact_SmugglersTunnel_Started: unlocks Voss's topic
  - DialogueFact_WarehouseManager_Inventory_Clean: Osgar lends the key only to a player who reported his crates honestly
read_by:
  - SmugglersTunnel (deferred step "A way into the warehouse"): QuestFact_WarehouseCellar_Started
```

---

## NPC Involvement

```
npcs:
  - npc: Warden (Warden Voss, npc-006)
    exists: true
    folder: Assets/_Game/Data/NPCs/Warden/
    memories:
      - asset: Mem_Warden_Cellar
        unlock:     [QuestFact_SmugglersTunnel_Started]
        invalidate: [DialogueFact_Warden_Cellar_Asked, WorldFact_Smuggling_CellarEndFound, QuestFact_SmugglersTunnel_Completed]
        dialogue_topic: Cellar   # "Where should I start?"
        # Start node sets DialogueFact_Warden_Cellar_Asked.
        dialogue:
          - NPC: "Where the cargo starts. It leaves from the warehouse, so look under the warehouse. The cellar holds what waits for the barges, and nobody goes down there but the clerk and the guard."
          - NPC: "Osgar Pruitt keeps the key, in the tally room. He's a drinker, but an honest one, and he lends nothing to strangers. If he won't trust you with it, I don't want to know how you get in."

  - npc: WarehouseManager (Osgar Pruitt)
    exists: false   # created for ManagersBottle
    memories:
      - asset: Mem_WarehouseManager_Cellar
        unlock:     [DialogueFact_Warden_Cellar_Asked, DialogueFact_WarehouseManager_Inventory_Clean]
        invalidate: [DialogueFact_WarehouseManager_Cellar_KeyGiven, WorldFact_Smuggling_CellarEndFound]
        dialogue_topic: Cellar   # "The Warden wants me to look in your cellar."
        # Start node sets DialogueFact_WarehouseManager_Cellar_KeyGiven (reward gives Key_WarehouseCellar).
        dialogue:
          - NPC: "Does he. The Warden doesn't come down to my tally room, he sends the people he trusts. And you counted my crates straight, so I suppose I'd send you too."
          - NPC: "Here, the cellar key. Bring it back when you're done, and if you find something that isn't on my books, I'd rather hear it from you than from him."
```

A player without Osgar's trust never sees his topic; the quest still completes by any way into the cellar.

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
- [x] `SmugglersTunnel` deferred step added — step 5 "A way into the warehouse", part `QuestFact_WarehouseCellar_Started`
  ("Voss sent me to look in the warehouse cellar. Osgar Pruitt keeps the key.")
- [x] `quest_report WarehouseCellar` shows no Error / Warning (audit: only the pre-existing WardensErrand / WorkersRation issues)
