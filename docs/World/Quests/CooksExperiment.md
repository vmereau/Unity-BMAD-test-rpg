# Quest Spec — CooksExperiment

> Template version: 1.1
> Status: `implemented`
> Spec path: `docs/World/Quests/CooksExperiment.md`
> Design with `/quests:design`, build with `/quests:implement CooksExperiment`, check with `/quests:audit CooksExperiment`.
> Chain: `WorkersRation` → `WorkersSandwich` → **CooksExperiment** (Tonio's cooking tutorial, npc-020).
> **Implemented** 2026-11-26 (`/quests:implement`); prerequisites: `WorldFact_Cooking_MealDiscovered` setter, experiment-only Forager's Stew.

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `CooksExperiment` |
| `title` | Something New |
| `description` | Tonio says a good cook finds dishes by mixing ingredients, not by reading recipes. He only gave me a hint: onion and pork aren't only good on bread, try them with something from the woods. I should experiment at a fire until I find a new dish. |

---

## Prerequisites (outside the quest data)

1. ✅ **`WorldFact_Cooking_MealDiscovered`** **Done** (`spec-tob-cooking-prerequisites`). The asset exists in `Data/Facts/` and is wired on `CookingUI.prefab`. Set by `CookingUI`'s Experiment tab the first time
   it **discovers** a recipe whose output is a Meal (`PotionItemSO.Kind == Meal`), i.e. the cook that shows "New recipe: …".
   Not set by a recipe item, by cooking an already-known recipe, by the failed dish or by a potion. Stored, so it's true
   for discoveries made **before** the quest. Serialized field on `CookingUI` (fact reference), Quest Explorer setter.
2. ✅ **An experiment-only dish** **Done** (2026-11-26) (otherwise a dead end, see *Flow*): proposed `Item_ForagersStew` (Salt Pork + Onion +
   Brown Mushroom), `Recipe_ForagersStew` + `RecipeFact_ForagersStew`, on `CookingStation_Base._recipes`, **no recipe
   item anywhere**. Meal, heal ~30, first-meal bonus **+1 Endurance** (confirmed 2026-11-26). Assets built by `/items:create`, 18 g / 8 g; heal 30 over 60 min; `Recipe_ForagersStew` + `RecipeFact_ForagersStew` on `CookingStation_Base`. Tonio's hint points at it.

---

## Facts

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| `DialogueFact_KitchenHand_Experiment_Offered` | `DialogueFact` | Set when `Start_KitchenHand_ExperimentOffer` plays |
| `DialogueFact_KitchenHand_Experiment_Accepted` | `DialogueFact` | Choice "Give me a hint." |
| `DialogueFact_KitchenHand_Experiment_AlreadyFound` | `DialogueFact` | Gated choice "I've already found a dish of my own." |
| `DialogueFact_KitchenHand_Experiment_Done` | `DialogueFact` | Choice "I'll keep trying things." in `ExperimentReport` |
| `CountFact_CooksExperiment_Told_1` | `CountFact` | 1 of `_Experiment_Done` / `_AlreadyFound` (last step) |
| `QuestFact_CooksExperiment_Started` | `QuestFact` | IsStarted |
| `QuestFact_CooksExperiment_Completed` | `QuestFact` | IsCompleted |

### Already exists (reference only)

| Asset name | Type | Where it lives |
|---|---|---|
| `QuestFact_WorkersSandwich_Completed` | `QuestFact` | created by `WorkersSandwich` |
| `WorldFact_Cooking_MealDiscovered` | `WorldFact` | `Data/Facts/`, set by `CookingUI` (Prerequisite 1) |

---

## Quest Conditions

```
startPart:
  fact:  DialogueFact_KitchenHand_Experiment_Offered
  entry: "Tonio wants me to find a dish of my own by mixing ingredients at a fire."

completedParts:
  - fact:  DialogueFact_KitchenHand_Experiment_Done
    entry: "I found a new dish by experimenting, and Tonio was pleased."
  - fact:  DialogueFact_KitchenHand_Experiment_AlreadyFound
    entry: "I had already found a dish of my own."

failedParts:        # the giver's death (validator V24)
  - fact:  KilledFact_KitchenHand
    entry: "Tonio is dead. There's no one left to show a new dish to."
```

---

## Steps

```
steps:
  - title: "Find a new dish"
    description: "At a fire, put ingredients together in the Experiment tab until something new comes out. The cauldron under the canteen's porch will do. Tonio's hint: onion and pork, with something from the woods."
    parts:
      - fact:  WorldFact_Cooking_MealDiscovered
        entry: "I discovered a new dish. I should tell Tonio."
  - title: "Tell Tonio"
    description: "Tell Tonio I found a new dish. He's at the canteen counter from seven in the morning to nine at night."
    parts:
      - fact:  CountFact_CooksExperiment_Told_1      # either ending; hand-in step, no entry
        entry: ""
```

---

## Quest Dependencies

```
reads:
  - QuestFact_WorkersSandwich_Completed: unlocks Tonio's offer
read_by: []
```

---

## NPC Involvement

```
npcs:
  - npc: KitchenHand (Tonio)
    exists: true
    folder: Assets/_Game/Data/NPCs/KitchenHand/

    memories:
      - asset: Mem_KitchenHand_ExperimentOffer
        unlock:     [QuestFact_WorkersSandwich_Completed]
        invalidate: [DialogueFact_KitchenHand_Experiment_Accepted, DialogueFact_KitchenHand_Experiment_AlreadyFound, QuestFact_CooksExperiment_Completed]
        dialogue_topic: MixingThings       # label "Mixing things"
        dialogue:
          - NPC: "Recipes are fine. But a good cook finds dishes by mixing things, not reading them."   [start node, sets: DialogueFact_KitchenHand_Experiment_Offered]
          - NPC: "Put three things together at a fire and see what comes out. Burn a few. Everyone does."
          - Player: "Give me a hint."                      → Text_KitchenHand_ExperimentHint  [sets: DialogueFact_KitchenHand_Experiment_Accepted]
          - Player: "I've already found a dish of my own." → Text_KitchenHand_ExperimentKnown [sets: DialogueFact_KitchenHand_Experiment_AlreadyFound]  [requires: Mem_KitchenHand_Gate_MealDiscovered]
          - Player: "Later."                               → END
          # Text_KitchenHand_ExperimentHint:  NPC: "Onion and pork aren't only good on bread. Try them with something from the woods. I keep some on the counter."  → END
          # Text_KitchenHand_ExperimentKnown: NPC: "Already? Then keep mixing. Onion and pork go well with something from the woods, if you haven't tried it."  → END

      - asset: Mem_KitchenHand_Gate_MealDiscovered    # gate memory, no start dialogue
        unlock:     [WorldFact_Cooking_MealDiscovered]
        invalidate: []

      - asset: Mem_KitchenHand_ExperimentReport
        unlock:     [QuestFact_CooksExperiment_Started, WorldFact_Cooking_MealDiscovered]
        invalidate: [QuestFact_CooksExperiment_Completed]
        dialogue_topic: FoundADish         # label "I found a dish"
        dialogue:
          - NPC: "You found one yourself? I told you that you could! Eat it slowly. The first time you eat a new dish, it does you the most good."
          - NPC: "I sell a few written recipes too, if you're tired of burning things."
          - Player: "I'll keep trying things."  → END  [sets: DialogueFact_KitchenHand_Experiment_Done]
```

---

## Rewards

```
rewards:
  onStart: null
  onStepCompleted: []
  onCompleted:
    xp: 100
    lp: 0
    gold: 0
    stats: []
  onFailed: null
```

---

## Flow / edge cases

1. `WorkersSandwich` completed → *Mixing things* opens → start node → quest started.
2. "Give me a hint." → player experiments (Pork + Onion + Mushroom → Forager's Stew, or any undiscovered meal) →
   `WorldFact_Cooking_MealDiscovered` → step done → *I found a dish* opens.
3. "I'll keep trying things." → completed (100 XP).

- **Already discovered a meal before** (any time, e.g. Apple Mushroom Sandwich found by experimenting, or the
  Worker's Sandwich found before `WorkersSandwich`): the gate opens, "I've already found a dish of my own." completes the quest at once.
- **Dead end without Prerequisite 2:** a player who bought both recipe items from Tonio's shop (Apple Mushroom, Apple Trout)
  and got the Worker's Sandwich from Tonio would have no meal left to discover. The experiment-only Forager's Stew
  guarantees one.
- Both endings pay the same 100 XP on purpose: "I've already found a dish of my own." needs a dish found by experimenting (validator V20, accepted).
  One roasted rat or wolf meat counts as a dish, so his reply to that answer repeats the hint towards Forager's Stew.
- "Later.": quest started, the topic stays until a choice is made or the quest is completed. The step can still complete in the meantime;
  the report topic then opens alongside it.

---

## Implementation Checklist

- [x] Prerequisites 1–2 done (`spec-tob-cooking-prerequisites`, `/items:create` Forager's Stew)
- [x] Fact assets created
  - `Assets/_Game/Data/NPCs/KitchenHand/Facts/DialogueFact_KitchenHand_Experiment_Offered.asset`, `_Accepted`, `_AlreadyFound`, `_Done`
  - `Assets/_Game/Data/Facts/QuestFact_CooksExperiment_Started.asset`, `QuestFact_CooksExperiment_Completed.asset`
- [x] QuestSO created — `Assets/_Game/Data/Quests/CooksExperiment/Quest_CooksExperiment.asset`
- [x] Dialogue chains created
  - `Data/NPCs/KitchenHand/Dialogues/MixingThings/`: `Start_KitchenHand_MixingThings` ("Mixing things", sets `_Offered`) → `Text_KitchenHand_MixingThings` → `Choice_KitchenHand_MixingThings` → `Text_KitchenHand_ExperimentHint` / `Text_KitchenHand_ExperimentKnown` (gated by `Mem_KitchenHand_Gate_MealDiscovered`) / Later
  - `Data/NPCs/KitchenHand/Dialogues/FoundADish/`: `Start_KitchenHand_FoundADish` ("I found a dish") → `Text_KitchenHand_FoundADish` (spec lines 1–2) → `Choice_KitchenHand_FoundADish` (line 3 as prompt, "I'll keep trying things." sets `_Done`)
- [x] Memory entries created under `Data/NPCs/KitchenHand/Memories/`: `Mem_KitchenHand_ExperimentOffer`, `Mem_KitchenHand_Gate_MealDiscovered`, `Mem_KitchenHand_ExperimentReport` (synced into `NPC_KitchenHand.memories`)
- [x] PlayerRewardSO created — `Assets/_Game/Data/Rewards/PlayerReward_CooksExperiment_Completed.asset` (100 XP, synced to `Player.prefab`)
- [x] Registered — `QuestEventsManager` (synced) and `QuestLogUI._allQuests`
- [x] `quest_report CooksExperiment` shows no Error / Warning (audit: no new issues)
