# Quest Spec — WorkersSandwich

> Template version: 1.1
> Status: `implemented`
> Spec path: `docs/World/Quests/WorkersSandwich.md`
> Design with `/quests:design`, build with `/quests:implement WorkersSandwich`, check with `/quests:audit WorkersSandwich`.
> Chain: `WorkersRation` → **WorkersSandwich** → `CooksExperiment` (Tonio's cooking tutorial, npc-020).
> **Implemented** 2026-11-26 (`/quests:implement`); `quest_report WorkersSandwich` clean.

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `WorkersSandwich` |
| `title` | Bread, Onion and Pork |
| `description` | Tonio gave me his recipe for the sandwich the workers carry to the quarry: bread, onion and salt pork. He sells the onion and the pork himself. I should cook one at a fire. |

---

## Prerequisites (outside the quest data)

1. ✅ **`CraftedFact`** **Done** (`spec-tob-cooking-prerequisites`). Computed fact type (`Game/Facts/Crafted Fact`, field `_recipe` = a `RecipeFact`), true when
   `WorldStateManager.GetRecipeCraftCount(recipe) > 0`. Key `Crafted.{recipeId}` (debug only). `AddRecipeCraft` must
   raise `OnFactChanged` with that key on the **first** craft (0 → 1). An Experiment cook that matches the recipe counts
   (it already calls `AddRecipeCraft`), so learning the sandwich by experimenting also sets it.
2. ✅ **New items** **Done** (2026-11-26) (`/items:create`, Meshy models + icons):
   - `Item_Onion`, `Item_SaltPork` — ingredients (`isIngredient`), sold by Tonio (his shop, open once `WorkersRation` is completed; scene stock, `/NPC:shop-dialogue`). Built by `/items:create` (Onion 3 g / 1 g, Salt Pork 6 g / 2 g); Tonio stock done (5 each, StartingTown; moved from the Storekeeper by `spec-tob-food-shop`); raw food (heal 4 / 8 over 20 / 30 min).
   - `Item_WorkersSandwich` — `PotionItemSO` Meal, heal ~25 over time, first-meal bonus **+5 Max HP** (decided 2026-11-26). Assets built by `/items:create`, 15 g / 7 g; heal 25 over 60 min.
3. ✅ **Recipe** **Done** (2026-11-26) — `Recipe_WorkersSandwich` (Bread + Onion + Salt Pork → `Item_WorkersSandwich`),
   `RecipeFact_WorkersSandwich` (`_recipeId` `WorkersSandwich`), added to `CookingStation_Base._recipes`.
4. ✅ **Recipe item** **Done** (2026-11-26; prefab copied from the Apple Trout recipe, its icon reused) — `Item_Recipe_WorkersSandwich` (`RecipeItemSO`), **not sold**: only given by Tonio (reward below).

---

## Facts

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| `DialogueFact_KitchenHand_Sandwich_Offered` | `DialogueFact` | Set when `Start_KitchenHand_SandwichOffer` plays |
| `DialogueFact_KitchenHand_Sandwich_RecipeTaken` | `DialogueFact` | Choice "Show me." — triggers the recipe item reward |
| `DialogueFact_KitchenHand_Sandwich_AlreadyKnown` | `DialogueFact` | Gated choice "I already know this meal." |
| `DialogueFact_KitchenHand_Sandwich_Done` | `DialogueFact` | Choice "Thanks, Tonio." in `SandwichReport` |
| `RecipeFact_WorkersSandwich` | `RecipeFact` | Experiment discovery or using `Item_Recipe_WorkersSandwich` (Prerequisite 3) |
| `CraftedFact_WorkersSandwich` | `CraftedFact` (new) | First successful cook of the sandwich |
| `CountFact_WorkersSandwich_Told_1` | `CountFact` | 1 of `_Sandwich_Done` / `_AlreadyKnown` (last step) |
| `QuestFact_WorkersSandwich_Started` | `QuestFact` | IsStarted |
| `QuestFact_WorkersSandwich_Step1` | `QuestFact` | Step 1 (cooked) |
| `QuestFact_WorkersSandwich_Completed` | `QuestFact` | IsCompleted — starts `CooksExperiment` |

### Already exists (reference only)

| Asset name | Type | Where it lives |
|---|---|---|
| `QuestFact_WorkersRation_Completed` | `QuestFact` | created by `WorkersRation` |

---

## Quest Conditions

```
startPart:
  fact:  DialogueFact_KitchenHand_Sandwich_Offered
  entry: "Tonio wants to teach me the sandwich the workers carry to the quarry."

completedParts:
  - fact:  DialogueFact_KitchenHand_Sandwich_Done
    entry: "I cooked Tonio's sandwich and he approved."
  - fact:  DialogueFact_KitchenHand_Sandwich_AlreadyKnown
    entry: "I already knew how to make Tonio's sandwich."

failedParts:        # the giver's death (validator V24)
  - fact:  KilledFact_KitchenHand
    entry: "Tonio is dead. There's no one left to taste the sandwich."
```

---

## Steps

```
steps:
  - title: "Learn the recipe"
    description: "Ask Tonio for his sandwich recipe, then read it. He's at the canteen, the slate roof beside the stage, from seven in the morning to nine at night."
    parts:
      - fact:  RecipeFact_WorkersSandwich
        entry: "I know how to make the Worker's Sandwich."
  - title: "Cook it"
    description: "Get bread, onion and salt pork (Tonio sells all three), then cook them. The cauldron under the canteen's porch will do."
    parts:
      - fact:  CraftedFact_WorkersSandwich
        entry: "I cooked a Worker's Sandwich. I should tell Tonio."
  - title: "Tell Tonio"
    description: "Tell Tonio I cooked his sandwich. He's at the canteen counter from seven in the morning to nine at night."
    parts:
      - fact:  CountFact_WorkersSandwich_Told_1      # either ending; hand-in step, no entry
        entry: ""
```

---

## Quest Dependencies

```
reads:
  - QuestFact_WorkersRation_Completed: unlocks Tonio's offer
read_by:
  - Mem_KitchenHand_ExperimentOffer: unlocks on QuestFact_WorkersSandwich_Completed (starts CooksExperiment)
```

---

## NPC Involvement

```
npcs:
  - npc: KitchenHand (Tonio)
    exists: true
    folder: Assets/_Game/Data/NPCs/KitchenHand/

    memories:
      - asset: Mem_KitchenHand_SandwichOffer
        unlock:     [QuestFact_WorkersRation_Completed]
        invalidate: [DialogueFact_KitchenHand_Sandwich_RecipeTaken, DialogueFact_KitchenHand_Sandwich_AlreadyKnown, QuestFact_WorkersSandwich_Completed]
        # Not invalidated by _Offered: "Later." keeps the topic, so the recipe can't be lost.
        # _Completed closes it for a player who said "Later.", cooked it anyway and finished through the report topic.
        dialogue_topic: SomethingToCarry   # label "Something to carry"
        dialogue:
          - NPC: "Soup's fine, but a worker needs something to carry to the quarry."   [start node, sets: DialogueFact_KitchenHand_Sandwich_Offered]
          - NPC: "Bread, onion, salt pork. I sell the onion and the pork, now you've had your soup."
          - Player: "Show me."                  → Text_KitchenHand_SandwichGiven  [sets: DialogueFact_KitchenHand_Sandwich_RecipeTaken]
          - Player: "I already know this meal." → Text_KitchenHand_SandwichKnown  [sets: DialogueFact_KitchenHand_Sandwich_AlreadyKnown]  [requires: Mem_KitchenHand_Gate_SandwichKnown]
          - Player: "Later."                    → END
          # Text_KitchenHand_SandwichGiven:  NPC: "Here, I wrote it down. The cauldron under the porch will do. Don't burn the onion."  → END
          # Text_KitchenHand_SandwichKnown:  NPC: "You do? Ha! Found it on your own. You've got the knack."     → END

      - asset: Mem_KitchenHand_Gate_SandwichKnown      # gate memory, no start dialogue
        unlock:     [RecipeFact_WorkersSandwich]
        invalidate: []

      - asset: Mem_KitchenHand_SandwichReport
        unlock:     [QuestFact_WorkersSandwich_Started, QuestFact_WorkersSandwich_Step1]
        invalidate: [QuestFact_WorkersSandwich_Completed]
        dialogue_topic: TheSandwich        # label "I made your sandwich"
        dialogue:
          - NPC: "You made it? Let me smell. Yes, that's right."
          - NPC: "That'll keep you on your feet till evening."
          - Player: "Thanks, Tonio."  → END  [sets: DialogueFact_KitchenHand_Sandwich_Done]
```

---

## Rewards

```
rewards:
  onDialogue:                      # PlayerRewardSO, FactType = Dialogue
    - fact: DialogueFact_KitchenHand_Sandwich_RecipeTaken
      items: [Item_Recipe_WorkersSandwich]   # "Received: …" toast
  onStart: null
  onStepCompleted: []
  onCompleted:
    xp: 75
    lp: 0
    gold: 0
    stats: []
  onFailed: null
```

---

## Flow / edge cases

1. `WorkersRation` completed → *Something to carry* opens → start node → quest started.
2. "Show me." → recipe item given → player uses it → step 0 done.
3. Player buys onion + pork, cooks at a cooking station (the canteen cauldron, the tavern oven, the garrison hearth or the sick-house brazier; other fires don't cook) → `CraftedFact` → step 1 done → *I made your sandwich* opens.
4. "Thanks, Tonio." → completed (75 XP) → `CooksExperiment` offer unlocks.

- **Already learned by experimenting** (Bread + Onion + Salt Pork before the offer): the gate opens, "I already know this
  meal." completes the quest at once (75 XP, no recipe item). Steps 0 and 1 are already true too (an experiment cook counts as a craft).
- "Later.": quest started, no recipe; the topic stays until a choice is made or the quest is completed.
- Both endings pay the same 75 XP on purpose: "I already know this meal." needs the dish found and cooked by experimenting (validator V20, accepted).
- Player learns the recipe by experimenting **after** "Show me.": both steps complete on their own, the recipe item
  can only be sold (`RecipeItemSO.CanUse` false).

---

## Implementation Checklist

- [x] Prerequisites 1–4 done (`gds-quick-dev` spec + `/items:create` + Tonio shop stock)
- [x] Fact assets created
  - `Assets/_Game/Data/NPCs/KitchenHand/Facts/DialogueFact_KitchenHand_Sandwich_Offered.asset`, `_RecipeTaken`, `_AlreadyKnown`, `_Done`
  - `Assets/_Game/Data/Facts/CraftedFact_WorkersSandwich.asset` (`_recipe` = `RecipeFact_WorkersSandwich`)
  - `Assets/_Game/Data/Facts/QuestFact_WorkersSandwich_Started.asset`, `_Step1.asset`, `_Completed.asset`
- [x] QuestSO created — `Assets/_Game/Data/Quests/WorkersSandwich/Quest_WorkersSandwich.asset`
- [x] Dialogue chains created
  - `Data/NPCs/KitchenHand/Dialogues/SomethingToCarry/`: `Start_KitchenHand_SomethingToCarry` → `Text_KitchenHand_SomethingToCarry` → `Choice_KitchenHand_SomethingToCarry` (→ `Text_KitchenHand_SandwichGiven` / `Text_KitchenHand_SandwichKnown` / end)
  - `Data/NPCs/KitchenHand/Dialogues/TheSandwich/`: `Start_KitchenHand_TheSandwich` → `Text_KitchenHand_TheSandwich` → `Choice_KitchenHand_TheSandwich`
- [x] Memory entries created under `Data/NPCs/KitchenHand/Memories/` — `Mem_KitchenHand_SandwichOffer`, `Mem_KitchenHand_Gate_SandwichKnown`, `Mem_KitchenHand_SandwichReport` (synced into `NPC_KitchenHand.memories`)
- [x] PlayerRewardSO created — `Data/Rewards/PlayerReward_WorkersSandwich_Recipe.asset` (Dialogue `_RecipeTaken` → 1 × `Item_Recipe_WorkersSandwich`), `Data/Rewards/PlayerReward_WorkersSandwich_Completed.asset` (75 XP); synced to `Player.prefab`
- [x] Registered — `QuestEventsManager` and `QuestLogUI._allQuests`
- [x] `quest_report WorkersSandwich` shows no Error / Warning
