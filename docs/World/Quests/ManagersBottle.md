# Quest Spec — ManagersBottle

> Template version: 1.1
> Status: `implemented`
> Spec path: `docs/World/Quests/ManagersBottle.md`
> Design with `/quests:design`, build with `/quests:implement ManagersBottle`, check with `/quests:audit ManagersBottle`.

First of the Company trust quests (chain: `ManagersBottle` → `WarehouseInventory`, then `WarehouseCellar` for the
smuggling investigation, `SmugglersTunnel`). Osgar Pruitt, the Company's warehouse clerk, drinks. His hands shake by
mid-morning and his counts stop adding up. He asks the newcomer, quietly, for a beer from the canteen. Available from
the start of the game: the player offers him a hand.

## Prerequisites (separate `gds-quick-dev` specs, before `/quests:implement`)

| # | Need | Notes |
|---|---|---|
| P1 | **Osgar Pruitt** (new NPC `WarehouseManager`) (done, `spec-place-warehouse-manager`) | `/NPC:create` with the identity notes below, then placed: a bed in the warehouse tally room (sleeps 21–06), 06–21 at the tally desk, 10–11 and 16–17 standing at the dock end of the warehouse ramp's top, watching the quay. `Faction_Company` (co-owner of `RA_Warehouse` with the Warehouse Guard; the area is restricted 21–06 only since this spec, `WarehouseInventory` P5, so the player can reach his desk by day). Shared by the three trust quests |
| P2 | **`Item_Beer`** (done, `spec-item-beer`; icon pending) | New drink item (ready to eat, small heal like an apple), `buyValue` 10. Art through `items:create`. A few beers in the cookhouse store container (`RA_CookhouseStore`, owned by Aldric), so it can be stolen |

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `ManagersBottle` (asset `Quest_ManagersBottle`) |
| `title` | Something for the Shakes |
| `description` | Osgar Pruitt keeps the Company's counts in the warehouse tally room, when his hands let him. He wants a beer from the canteen to steady the pen, and he'd rather the Warden didn't hear about it. |

---

## Facts

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| `DialogueFact_WarehouseManager_Bottle_Accepted` | `DialogueFact` | "I'll get you one." in `Choice_WarehouseManager_Help` |
| `DialogueFact_WarehouseManager_Bottle_Money` | `DialogueFact` | "I'll need coin for it." in `Choice_WarehouseManager_Bottle` (gold reward) |
| `DialogueFact_WarehouseManager_Bottle_Given` | `DialogueFact` | "Here's your beer." (hands over `Item_Beer`) in `Choice_WarehouseManager_Bottle` |
| `DialogueFact_Cook_Beer_OsgarSent` | `DialogueFact` | "Here's five." in `Choice_Cook_Beer` (once; reward gives one beer) |
| `QuestFact_ManagersBottle_Started` | `QuestFact` | IsStarted |
| `QuestFact_ManagersBottle_Completed` | `QuestFact` | IsCompleted (starts `WarehouseInventory`) |

### Already exists (reference only)

None.

---

## Quest Conditions

```
startPart:
  fact:  DialogueFact_WarehouseManager_Bottle_Accepted
  entry: "Osgar Pruitt, the warehouse clerk, wants a beer from the canteen to steady his hands. Quietly."

completedParts:
  - fact:  DialogueFact_WarehouseManager_Bottle_Given
    entry: "I brought Osgar his beer. His count adds up again, and he owes me one."

failedParts:        # the giver's death (validator V24)
  - fact:  KilledFact_WarehouseManager
    entry: "Osgar is dead. His hands won't shake anymore."
```

**Beer already in the bag.** Beer is sold and stealable from the start, so the player may carry one when Osgar first
asks. His offer then shows "I've got one on me." (hidden otherwise): it hands the beer over and records the start and
completion facts together, so the quest starts and completes at once (same 100 XP).

No steps: getting the beer has no fact (it's in the inventory or it isn't), and the hand-in choice shows red while the
player has none.

---

## Quest Dependencies

```
reads: []
read_by:
  - WarehouseInventory: Mem_WarehouseManager_Inventory unlocks on QuestFact_ManagersBottle_Completed
```

---

## NPC Involvement

```
npcs:
  - npc: WarehouseManager (Osgar Pruitt)
    exists: false
    identity_notes: >
      Company warehouse clerk, early 50s, keeps the counts and the keys of the warehouse (tally room, cellar). Honest,
      tired, a drinker whose hands shake before the first beer; ashamed of it, polite about everything else. Precise
      with numbers, vague with himself. Not in on the smuggling and doesn't suspect it. Talks in counts and columns
      ("that's two in my book"). Sleeps in the tally room; 06–21 at his desk, twice a day on the ramp top watching
      the quay. Faction_Company. Run /NPC:create.

    memories:
      - asset: Mem_WarehouseManager_Help
        unlock:     []
        invalidate: [DialogueFact_WarehouseManager_Bottle_Accepted, DialogueFact_WarehouseManager_Bottle_Given]
        dialogue_topic: Help   # "Need a hand with anything?"
        dialogue:
          - NPC: "A hand? Look at mine. Forty-one sacks of meal, and I've written forty-four, then thirty-one, then something that might be a seven. It's not the count, it's the morning. A beer would settle it. One. From the canteen."
          - NPC (choice prompt): "I can't fetch it myself, not with the Warden's office looking down on the yard. Would you?"
          - Player: "I'll get you one."  → Text_WarehouseManager_Help_Yes  [sets: DialogueFact_WarehouseManager_Bottle_Accepted]
          - Player: "I've got one on me."  → Text_WarehouseManager_Help_AlreadyGot  [sets: DialogueFact_WarehouseManager_Bottle_Accepted + extraFacts DialogueFact_WarehouseManager_Bottle_Given]  [requiredItem: Item_Beer (consumed), hideWhenMissing]
          - Player: "Not my business."  → END
          - NPC (AlreadyGot): "One on you already? Then give it here, quick, before the yard sees it. Ah. That's it, that's the one. Look at that, steady as a plumb line. Forty-one sacks. I knew it was forty-one. I owe you, and I write down what I owe."
          - NPC (Yes): "Good. Quietly, mind. Aldric at the canteen sells it by the cup, or by the bottle if you smile. I'll be here, where I always am."

      - asset: Mem_WarehouseManager_Bottle
        unlock:     [DialogueFact_WarehouseManager_Bottle_Accepted]
        invalidate: [DialogueFact_WarehouseManager_Bottle_Given]
        dialogue_topic: Bottle   # "About your beer."
        dialogue:
          - NPC (choice prompt): "Well? Don't wave it about if you've got it."
          - Player: "Here's your beer."  → Text_WarehouseManager_Bottle_Given  [sets: DialogueFact_WarehouseManager_Bottle_Given]  [requiredItem: Item_Beer (consumed)]
          - Player: "I'll need coin for it."  → Text_WarehouseManager_Bottle_Money  [sets: DialogueFact_WarehouseManager_Bottle_Money]  [requires: Mem_WarehouseManager_GateNoMoney]
          - Player: "Not yet."  → END
          - NPC (Given): "Ah. That's it, that's the one. Look at that, steady as a plumb line. Forty-one sacks. I knew it was forty-one. I owe you, and I write down what I owe."
          - NPC (Money): "Fair. Here, five, it's half of what Aldric asks. Tell him Osgar sent you, he'll knock the rest off. He owes me for a crate of salt he never paid for."

      - asset: Mem_WarehouseManager_GateNoMoney   # gate memory, no start dialogue
        unlock:     [DialogueFact_WarehouseManager_Bottle_Accepted]
        invalidate: [DialogueFact_WarehouseManager_Bottle_Money, DialogueFact_WarehouseManager_Bottle_Given]

  - npc: Cook (Aldric Sorn)
    exists: true
    folder: Assets/_Game/Data/NPCs/Cook/
    # Beer at its full price (10 g) is in Aldric's shop, open once his intro has played ("What do you sell?", 10 beers in stock,
    # no restock; spec-cook-beer-shop). Only the discount is a quest topic.

    memories:
      - asset: Mem_Cook_Beer
        unlock:     [DialogueFact_WarehouseManager_Bottle_Money, DialogueFact_Cook_Intro_Done]   # intro gate: spec-aldric-introduction-thief-reveal
        invalidate: [DialogueFact_Cook_Beer_OsgarSent]
        dialogue_topic: Beer   # "Osgar sent me for a beer."
        dialogue:
          - NPC (choice prompt): "Osgar, is it? Then you'll be wanting it at his price. Five coin, and not a word to the Warden."
          - Player: "Here's five."  → Text_Cook_Beer_OsgarSent  [goldCost: 5]  [sets: DialogueFact_Cook_Beer_OsgarSent]
          - Player: "Not today."  → END
          - NPC (OsgarSent): "There you are. I still owe Osgar for a crate of salt, so the other half is on me. Tell him we're square now, would you?"

  - npc: KitchenHand (Tob)
    exists: true
    folder: Assets/_Game/Data/NPCs/KitchenHand/

    memories:
      - asset: Mem_KitchenHand_Beer
        unlock:     [DialogueFact_WarehouseManager_Bottle_Accepted]
        invalidate: [DialogueFact_WarehouseManager_Bottle_Given]
        dialogue_topic: Beer   # "Can I get a beer here?" (repeatable while the quest runs)
        dialogue:
          - NPC: "Beer? Not from my pot. Aldric sees to the drink, I see to the food. Ask him at the table. Now, if you want something that'll do you good, the stew's nearly there."
```

---

## Rewards

```
rewards:
  onStart: null
  onStepCompleted: []
  onCompleted:
    xp: 100
  onDialogue:   # PlayerRewardSO with RewardFactType = Dialogue
    - fact: DialogueFact_WarehouseManager_Bottle_Money
      gold: 5
    - fact: DialogueFact_Cook_Beer_OsgarSent
      items: [{item: Item_Beer, count: 1}]
  onFailed: null
```

---

## Implementation Checklist

- [x] Prerequisites P1–P2 shipped (P2's icon still to generate)
- [x] Fact assets created — `Assets/_Game/Data/Facts/`: `DialogueFact_WarehouseManager_Bottle_Accepted` / `_Money` /
  `_Given`, `DialogueFact_Cook_Beer_OsgarSent`, `QuestFact_ManagersBottle_Started` / `_Completed`
- [x] QuestSO created — `Assets/_Game/Data/Quests/ManagersBottle/Quest_ManagersBottle.asset`
- [x] NPC created — `WarehouseManager` (existing, P1)
- [x] Dialogue chains + memories created
  - `Data/NPCs/WarehouseManager/Dialogues/Help/` (`Start_`, `Text_`, `Choice_`, `Text_…_Help_Yes`),
    `Dialogues/Bottle/` (`Start_`, `Choice_`, `Text_…_Bottle_Given`, `Text_…_Bottle_Money`)
  - `Data/NPCs/WarehouseManager/Memories/Mem_WarehouseManager_Help`, `_Bottle`, `_GateNoMoney`
  - `Data/NPCs/Cook/Dialogues/Beer/` (`Start_`, `Choice_`, `Text_Cook_Beer_OsgarSent`), `Memories/Mem_Cook_Beer`
  - `Data/NPCs/KitchenHand/Dialogues/Beer/` (`Start_`, `Text_`), `Memories/Mem_KitchenHand_Beer`
  - Aldric's shop sells the beer (spec-cook-beer-shop)
- [x] PlayerRewardSO assets created — `Assets/_Game/Data/Rewards/PlayerReward_ManagersBottle_Completed` (100 XP),
  `_Money` (5 gold), `_BeerOsgarSent` (1 `Item_Beer`); synced to `Player.prefab`
- [x] Registered — `QuestEventsManager` (auto-synced) and `QuestLogUI._allQuests`
- [x] `quest_report ManagersBottle` shows no Error / Warning (audit: only the pre-existing WardensErrand / WorkersRation issues)
