# Quest Spec — TheSweepings

> Template version: 1.1
> Status: `implemented` (2026-12-24; approved by Valentin the same day)
> Spec path: `docs/World/Quests/TheSweepings.md`
> Design with `/quests:design`, build with `/quests:implement TheSweepings`, check with `/quests:audit TheSweepings`.
> Path: one of the eight favours of the free worker path (`docs/World/Areas/area-001/free-worker-path.md`).

Old Gerrit has a sack of grain swept off the threshing floor. Reeve Tellier says it's too dirty to count, and wants it on the dung
heap. Gerrit would rather see it eaten, but he is out in the fields all day and has no time to carry it. The player carries it to
the hungry men of the Wretches' Corner, or sells it to Aldo at the canteen.

## Story beats

1. **Gerrit** explains at the threshing floor, and hands over the sack.
2. **Across the camp** with the sack: from the farm, through the fields gate, to the fire of the Wretches' Corner. No danger.
3. **Who gets the grain:**

| Ending | What happens | Reward | Counts as a favour |
|---|---|---|---|
| Given to Walter | He shares it with the men who can't work any more | 50 XP | Yes |
| Sold to Aldo | He pays eight coins, and it goes into the canteen's soup | 50 XP and 8 gold | No |

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `TheSweepings` |
| `title` | The Sweepings |
| `giver` | Gerrit |
| `description` | Gerrit has a sack of grain swept off the threshing floor. Reeve Tellier wants it thrown on the dung heap. Gerrit wants it to go to the men of the Wretches' Corner, who don't have enough to eat, but he's out in the fields all day and can't take it himself. |

---

## Facts

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| `DialogueFact_BarnWorker_Sweepings_Accepted` | `DialogueFact` | "I'll take it to them." picked: starts the quest, gives the sack |
| `DialogueFact_Wat_Sweepings_Given` | `DialogueFact` | Walter got the grain. **The favour's credit** |
| `DialogueFact_Cook_Sweepings_Sold` | `DialogueFact` | Aldo bought it |
| `DialogueFact_Sweepings_Settled` | `DialogueFact` | Set with either of them (`extraFacts`) |
| `ElapsedFact_Sweepings_Settled_12h` | `ElapsedFact` | Twelve hours after `DialogueFact_Sweepings_Settled`: Gerrit has had time to see Walter |
| `DialogueFact_BarnWorker_SweepingsAfter_Heard` | `DialogueFact` | Either of Gerrit's closing lines played |
| `DialogueFact_Jory_Sweepings_Given` | `DialogueFact` | Pascal got the grain, once Walter has been taken to the fort. Counts as a favour too |
| `WorldFact_Hobb_SweepingsThanks_Played` | `WorldFact` | Hobb's line has played (talk opener) |
| `QuestFact_TheSweepings_Started` / `_Completed` / `_Failed` | `QuestFact` | Computed |

### Shared with other quests

| Asset name | Type | Use |
|---|---|---|
| `KilledFact_Wat` | `KilledFact` | Walter dead (created by `PairOfCrutches` or `WhatHarlTook`, whichever is built first) |

| `CountFact_WatGoneJoryDead_2` | `CountFact` | Walter taken to the fort and Pascal dead: nobody can share out the grain (shared with `PairOfCrutches`) |

### Already exists

| Asset name | Type | Use |
|---|---|---|
| `KilledFact_BarnWorker_Gerrit` | `KilledFact` | Gerrit dead |
| `DialogueFact_FarmReeve_Shortfall_BlamedPim` | `DialogueFact` | The player named Pim as the grain thief: Gerrit doesn't ask |
| `DialogueFact_Cook_Intro_Done` | `DialogueFact` | Aldo's other topics need it |

---

## Quest Conditions

```
startPart:
  fact:  DialogueFact_BarnWorker_Sweepings_Accepted
  entry: "Gerrit gave me a sack of grain that Tellier wanted thrown away. It's for the men in the Wretches' Corner."

completedParts:
  - fact:  DialogueFact_Wat_Sweepings_Given
    entry: "I gave the grain to Walter. Six men will eat tonight. Carefully, because of the stones."
  - fact:  DialogueFact_Cook_Sweepings_Sold
    entry: "I sold Gerrit's grain to Aldo for eight coins. The men in the Corner got nothing."
  - fact:  DialogueFact_Jory_Sweepings_Given
    entry: "Walter was gone, so I gave the grain to Pascal. The men in the Corner will eat tonight."

failedParts:
  - fact:  KilledFact_Wat
    entry: "Walter is dead. There's nobody left to share out the grain."
  - fact:  KilledFact_BarnWorker_Gerrit
    entry: "Gerrit is dead. The grain was his idea."
  - fact:  CountFact_WatGoneJoryDead_2
    entry: "Now Pascal is dead. There's nobody left in the Corner to share out the grain."

notes:
  - fact:  ElapsedFact_MovingList_LeftWat_12h
    entry: "Walter has been taken up to the fort. Pascal still sits by the fire in the Wretches' Corner."
```

---

## Steps

```
steps:
  - title: "Dirty grain"
    description: "Take the sack to Walter, and he'll share it out. From six in the morning to ten at night he sits on a log by the fire in the Wretches' Corner: just inside the arrival gate, on the left. A crooked pole with pale rags stands over it."
    parts:
      - fact:  DialogueFact_Sweepings_Settled
        entry: ""
```

Selling it isn't written in the journal: the player finds it by talking to Aldo with the sack in hand.

---

## Quest Dependencies

```
reads:
  - TitheBarnShortfall (Pim blamed): Gerrit doesn't offer the quest. Once accepted, it goes on normally
read_by:
  - the favour count (four of eight): counts on DialogueFact_Wat_Sweepings_Given
  - Hobb's talk opener (below)
```

---

## NPC Involvement

```
npcs:
  - npc: BarnWorker (Gerrit)
    exists: true
    folder: Assets/_Game/Data/NPCs/BarnWorker/

    memories:
      - asset: Mem_BarnWorker_Sweepings
        unlock:     []
        invalidate: [DialogueFact_BarnWorker_Sweepings_Accepted, DialogueFact_FarmReeve_Shortfall_BlamedPim, KilledFact_Wat, ElapsedFact_MovingList_LeftWat_12h]
        dialogue_topic: Sweepings
        dialogue:
          - Player: "What's in that sack?"
          - NPC: "Grain, off the threshing floor. It's got dust in it, and stones, and I'd rather not say what else. Tellier won't count it, so he told me to throw it on the dung heap."
          - NPC (choice prompt): "There are men in the Wretches' Corner who can't work any more, and they don't get enough to eat. I want them to have it. Would you take it to them?"
          - Player: "I'll take it to them."          → A  [sets: DialogueFact_BarnWorker_Sweepings_Accepted; gives Item_GrainSweepings]
          - Player: "Why don't you take it?"         → B, then back to the choice
          - Player: "Not now."                       → END
          # A: NPC: "Good. Ask for Walter, he sits by the fire down there. He'll share it out fairly. And tell him to pick the stones out first, he's got few enough teeth."
          # B: NPC: "Because I haven't got the time. I'm out in the fields from morning until evening, and Tellier notices when a man misses work. If I wait until I'm free, the mice will have it."

      - asset: Mem_BarnWorker_SweepingsAfter
        unlock:     [DialogueFact_Wat_Sweepings_Given, ElapsedFact_Sweepings_Settled_12h]
        invalidate: [DialogueFact_BarnWorker_SweepingsAfter_Heard]
        dialogue_topic: SweepingsAfter
        dialogue:
          - Player: "Walter has the grain."
          - NPC: "I know, I went to see him. They ate until the pot was empty, and one of them broke a tooth on a stone. He said it was worth it. Thank you for taking it."   [sets: DialogueFact_BarnWorker_SweepingsAfter_Heard]
      - asset: Mem_BarnWorker_SweepingsAfterSold
        unlock:     [DialogueFact_Cook_Sweepings_Sold, ElapsedFact_Sweepings_Settled_12h]
        invalidate: [DialogueFact_BarnWorker_SweepingsAfter_Heard]
        dialogue_topic: SweepingsAfter
        dialogue:
          - Player: "About that grain."
          - NPC: "You sold it to Aldo. I went down to the Corner, and nobody there had heard of any grain. Six men went hungry so you could have eight coins. Next time I'll carry it myself and take my chances."   [sets: DialogueFact_BarnWorker_SweepingsAfter_Heard]

  - npc: Wat
    exists: false (new NPC, created by `PairOfCrutches` or `WhatHarlTook`, whichever is built first)

    memories:
      - asset: Mem_Wat_Sweepings
        unlock:     [DialogueFact_BarnWorker_Sweepings_Accepted]
        invalidate: [DialogueFact_Sweepings_Settled]
        dialogue_topic: Sweepings
        dialogue:
          - Player: "I have a sack of grain."
          - NPC (choice prompt): "Grain? I haven't seen a whole sack since I stopped working. What are you doing with it down here?"
          - Player: "It's from Gerrit. It's for all of you."   → C  [takes Item_GrainSweepings; sets: DialogueFact_Wat_Sweepings_Given, DialogueFact_Sweepings_Settled]
          - Player: "Nothing. I'll come back."                 → END
          # C: NPC (choice prompt): "For us? There are six of us who can't work, and we had two loaves between us today. Thank you. And thank Gerrit for me."
          #    Player: "Pick the stones out first."   → NPC: "I've eaten at the canteen for a year. I know how to chew around a stone." END
          #    Player: "Eat well."                    → NPC: "We will. We'll boil it tonight, all of it, before anyone can take it off us." END

  - npc: Cook (Aldo Serra)
    exists: true
    folder: Assets/_Game/Data/NPCs/Cook/

    memories:
      - asset: Mem_Cook_Sweepings
        unlock:     [DialogueFact_Cook_Intro_Done, DialogueFact_BarnWorker_Sweepings_Accepted]
        invalidate: [DialogueFact_Sweepings_Settled, KilledFact_Wat, KilledFact_BarnWorker_Gerrit, CountFact_WatGoneJoryDead_2]
        dialogue_topic: Sweepings
        dialogue:
          - Player: "Would you buy a sack of grain?"
          - NPC (choice prompt): "Let me see. Dust, stones, and is that a feather? It'll do for soup. I'll give you eight coins for it."
          - Player: "Deal."                           → D  [takes Item_GrainSweepings; sets: DialogueFact_Cook_Sweepings_Sold, DialogueFact_Sweepings_Settled; gives 8 gold]
          - Player: "No. It's for somebody else."     → E
          # D: NPC: "Here you are. Now, will you be staying for the soup? No? Can't say I blame you." END
          # E: NPC: "Then take it to them, friend. They'll want to pick the stones out first, won't they?" END

  - npc: TentMate (Old Hobb)
    exists: true
    folder: Assets/_Game/Data/NPCs/TentMate/
    talk opener (`NPCPresence._talkOpeners`; no memory):
      condition: DialogueFact_Wat_Sweepings_Given
      played:    WorldFact_Hobb_SweepingsThanks_Played
      topic:     Start_TentMate_SweepingsThanks
        - NPC: "You carried Gerrit's grain to the Wretches' Corner. Walter and the others have a proper meal because of you. Thank you."
```

---

## Rewards

```
rewards:
  onStart: null
  onStepCompleted: none
  onCompleted: { xp: 50, lp: 0, gold: 0, stats: [] }
  onFailed: null
```

Two `PlayerRewardSO` of type Dialogue: `DialogueFact_BarnWorker_Sweepings_Accepted` gives `Item_GrainSweepings`,
`DialogueFact_Cook_Sweepings_Sold` gives 8 gold.

---

## Walkthrough

1. Threshing floor, 06:00 to 21:00 → "What's in that sack?" → "I'll take it to them." → quest starts, the sack is in the bag.
2. Wretches' Corner, by day → Walter at the fire → "It's from Gerrit. It's for all of you." → completed. Hobb's line opens the next
   talk with him, and Gerrit has a word twelve hours later. Or Aldo at the canteen → eight coins, no credit.

Checked for dead ends:

- The sack only exists once Gerrit hands it over, so nothing can be found or done early.
- It's a quest item (`isQuestItem`): it can't be sold in a shop, dropped or put in a chest.
- A player who hasn't met Aldo yet only sees the sale after his introduction.
- Walter and Gerrit don't need to have been met before.
- If Walter has been taken to the fort and Pascal is dead, the quest fails, and Aldo stops buying the sack.

## Prerequisites

- **`Item_GrainSweepings`:** quest item with an icon (a patched, half-full sack). It's never seen in the world, so no world model.
- **A sack by Gerrit** on the threshing floor, so the first line makes sense. `FactRemovedObject` hides it once the quest is accepted.
- **Walter**, see above. He sits by the fire of the Wretches' Corner by day.
- No new system.
- **Voice:** all new lines play as subtitles until recorded.

## Open points

- **Walter can be taken to the fort** (`BetterWorkBetterFood`). Pascal, the other man at Walter's fire, then takes the sack in his place, and it
  still counts. Lines and facts: that spec, *What it changes in the other quests*.

---

## Implementation Checklist

- [x] `Data/Quests/TheSweepings/Quest_TheSweepings`, facts in `Data/Facts/`
- [x] `Item_GrainSweepings`; its icon is a render of the pack's grain sack, a stand-in for a painted one
- [x] Gerrit `Sweepings`, `SweepingsAfter`, `SweepingsAfterSold`; Walter `Sweepings`; Aldo `Sweepings`; Hobb's talk opener `SweepingsThanks`
- [x] Rewards `PlayerReward_TheSweepings_Accepted / _Given / _Sold` (paid on the outcome facts, not on the quest's end)
- [x] Scene `Quests/TheSweepings/Sack_Gerrit`, hidden once accepted
- [x] Played: both endings, Gerrit's closing lines the next day, Hobb's thanks
- [ ] Lines recorded
