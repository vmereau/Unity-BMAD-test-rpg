# Quest Spec — PairOfCrutches

> Template version: 1.1
> Status: `implemented` (2026-12-24; approved by Valentin the same day)
> Spec path: `docs/World/Quests/PairOfCrutches.md`
> Design with `/quests:design`, build with `/quests:implement PairOfCrutches`, check with `/quests:audit PairOfCrutches`.
> Path: one of the eight favours of the free worker path (`docs/World/Areas/area-001/free-worker-path.md`).

The carpenter has made crutches for Walter, a quarryman whose back gave out. Take them to him in the Wretches' Corner. It's a
short walk and a kind word, and it introduces Walter, who matters in `WhatHarlTook` and in the fort investigation.

## Story beats

1. **The carpenter** is at his block in the timber yard. He made the crutches for nothing, and he can't take them himself.
2. **Walter** sits by the fire in the Wretches' Corner. He never asked for them, and worries about paying.
3. **The choice:** tell him they're his, or make him pay five coins.
4. **Afterwards** the carpenter says what he thinks of it. If the player was kind, Hobb thanks him too.

| Ending | Reward | Counts as a favour |
|---|---|---|
| "You don't have to. He made them for you." | 50 XP | Yes |
| "That'll be five coins." | 50 XP and 5 gold | No |

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `PairOfCrutches` |
| `title` | A Pair of Crutches |
| `giver` | Marten, the carpenter |
| `description` | Marten, the camp's carpenter, made a pair of crutches for Walter, a quarryman whose back gave out. Walter can't walk to the timber yard to fetch them. He sits by the fire in the Wretches' Corner. |

---

## Facts

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| `DialogueFact_Carpenter_Crutches_Accepted` | `DialogueFact` | "I'll take them to him." picked: starts the quest and gives `Item_Crutches` |
| `DialogueFact_Wat_Crutches_Given` | `DialogueFact` | "You don't have to. He made them for you." picked. **The favour's credit** |
| `DialogueFact_Wat_Crutches_Charged` | `DialogueFact` | "That'll be five coins." picked |
| `DialogueFact_Wat_Crutches_Delivered` | `DialogueFact` | Set by both of them (`extraFacts`) |
| `DialogueFact_Carpenter_CrutchesAfter_Heard` | `DialogueFact` | Either of the carpenter's closing lines played |
| `DialogueFact_Jory_Crutches_Given` | `DialogueFact` | "Take them, Pascal." picked, once Walter has been taken to the fort. Counts as a favour too |
| `ElapsedFact_Wat_Crutches_Charged_12h` | `ElapsedFact` | Twelve hours after `DialogueFact_Wat_Crutches_Charged`: Walter has had time to tell Marten |
| `CountFact_WatGoneJoryDead_2` | `CountFact` | Walter taken to the fort and Pascal dead: nobody can take the crutches (shared with `TheSweepings`) |
| `WorldFact_Hobb_CrutchesThanks_Played` | `WorldFact` | Hobb's thanks has played (talk opener) |
| `KilledFact_Wat` | `KilledFact` | Walter dies (shared with `WhatHarlTook`) |
| `QuestFact_PairOfCrutches_Started` / `_Completed` / `_Failed` | `QuestFact` | Computed |

### Already exists

| Asset name | Type | Use |
|---|---|---|
| `KilledFact_CampWorker_Timber7` | `KilledFact` | The carpenter dead |

---

## Quest Conditions

```
startPart:
  fact:  DialogueFact_Carpenter_Crutches_Accepted
  entry: "Marten the carpenter made crutches for Walter, a quarryman whose back gave out. Walter can't come and fetch them, so I said I'd take them to him."

completedParts:
  - fact:  DialogueFact_Wat_Crutches_Given
    entry: "I gave Walter his crutches. He'd been crawling to the water barrel."
  - fact:  DialogueFact_Wat_Crutches_Charged
    entry: "I gave Walter his crutches and took five coins for them. It was his bread money."
  - fact:  DialogueFact_Jory_Crutches_Given
    entry: "Walter was gone, so I gave the crutches to Pascal. He has a bad knee."

failedParts:
  - fact:  KilledFact_Wat
    entry: "Walter is dead. He won't need the crutches."
  - fact:  KilledFact_CampWorker_Timber7
    entry: "Marten is dead. I never told him whether the crutches reached Walter."
  - fact:  CountFact_WatGoneJoryDead_2
    entry: "Now Pascal is dead. There's nobody left in the Corner to take the crutches."

notes:
  - fact:  ElapsedFact_MovingList_LeftWat_12h
    entry: "Walter has been taken up to the fort. Pascal still sits by the fire in the Wretches' Corner."
```

---

## Steps

```
steps:
  - title: "Crutches for Walter"
    description: "Take the crutches to Walter. From six in the morning to ten at night he sits on a log by the fire in the Wretches' Corner: just inside the arrival gate, on the left. A crooked pole with pale rags stands over it."
    parts:
      - fact:  DialogueFact_Wat_Crutches_Delivered
        entry: ""
```

---

## Quest Dependencies

```
reads:   none. The favour is offered from the start of the game.
read_by:
  - the favour count (four of eight): counts on DialogueFact_Wat_Crutches_Given
  - WhatHarlTook: same Walter. Hobb's words there fit whether the player knows him or not
```

---

## NPC Involvement

```
npcs:
  - npc: Carpenter (Marten)
    exists: partly (nameless `CampWorker_Timber7`: scene instance, head, routine and purse exist; no sheet, no dialogue)
    identity_notes: "Carpenter of the timber yard. He set the camp's bones until the doctor came, and still makes the crutches and the coffins. Straightforward, tired of coffins, proud of careful work. No faction. Routine unchanged: at the shop's block, 12-13 on the sick house porch with the doctor, evenings in the Warren."

    memories:
      - asset: Mem_Carpenter_Crutches
        unlock:     [HourWindowFact_Day_06_19]        # his shop hours: the talk is about what is on his block
        invalidate: [DialogueFact_Carpenter_Crutches_Accepted, KilledFact_Wat, DialogueFact_MovingList_LeftWat]
        dialogue_topic: Crutches
        dialogue:
          - Player: "What are you making?"
          - NPC: "Crutches. They're for Walter, a quarryman. His back gave out, so they moved him to the Wretches' Corner. He's been crawling to the water barrel since."
          - NPC (choice prompt): "They're finished, but I've two coffins to do before dark, and he'll be asleep by the time I'm done. Would you take them to him?"
          - Player: "I'll take them to him."     → A  [sets: DialogueFact_Carpenter_Crutches_Accepted; gives Item_Crutches]
          - Player: "What do I get for it?"      → B, then back to the choice
          - Player: "Not today."                 → END
          # A: NPC: "Thank you. He's by the fire in the Wretches' Corner. Tell him to put his weight on his hands, not under his arms."
          # B: NPC: "Nothing. Nobody's paying me for them either. He needs them, that's all."

      - asset: Mem_Carpenter_WhereIsWat
        unlock:     [DialogueFact_Carpenter_Crutches_Accepted]
        invalidate: [DialogueFact_Wat_Crutches_Delivered, KilledFact_Wat, ElapsedFact_MovingList_LeftWat_12h]
        dialogue_topic: WhereIsWat
        dialogue:
          - Player: "Where do I find Walter?"
          - NPC: "In the Wretches' Corner, by the fire. He can't have gone far without those."

      - asset: Mem_Carpenter_CrutchesGiven
        unlock:     [DialogueFact_Wat_Crutches_Given]
        invalidate: [DialogueFact_Carpenter_CrutchesAfter_Heard]
        dialogue_topic: CrutchesAfter
        dialogue:
          - Player: "Walter has his crutches."
          - NPC: "Thank you for taking them. I've made eleven coffins this season, and one pair of crutches. I liked making the crutches."   [sets: DialogueFact_Carpenter_CrutchesAfter_Heard]

      - asset: Mem_Carpenter_CrutchesCharged
        unlock:     [DialogueFact_Wat_Crutches_Charged, ElapsedFact_Wat_Crutches_Charged_12h]
        invalidate: [DialogueFact_Carpenter_CrutchesAfter_Heard]
        dialogue_topic: CrutchesAfter
        dialogue:
          - Player: "Walter has his crutches."
          - NPC: "He told me you made him pay for them. I made those for nothing, and you took five coins off a man who can't walk. I won't ask you again."   [sets: DialogueFact_Carpenter_CrutchesAfter_Heard]

  - npc: Wat
    exists: false (new NPC, identity in `WhatHarlTook.md`)
    identity_notes: "In the scene from the start of the game. By day he sits by the fire of the Wretches' Corner; at night he sleeps in the lean-to beside it."

    memories:
      - asset: Mem_Wat_Crutches
        unlock:     [DialogueFact_Carpenter_Crutches_Accepted]
        invalidate: [DialogueFact_Wat_Crutches_Delivered]
        dialogue_topic: Crutches
        dialogue:
          - Player: "The carpenter made these for you."
          - NPC (choice prompt): "Crutches? I never asked him for any. I can't pay him for them."
          - Player: "You don't have to. He made them for you."   → A  [takes Item_Crutches; sets: DialogueFact_Wat_Crutches_Given, DialogueFact_Wat_Crutches_Delivered]
          - Player: "That'll be five coins."                     → B  [takes Item_Crutches; sets: DialogueFact_Wat_Crutches_Charged, DialogueFact_Wat_Crutches_Delivered; gives 5 gold]
          - Player: "I'll come back."                            → END
          # A: NPC (choice prompt): "Then thank him for me. And thank you for carrying them all this way. I've been crawling to the water barrel since they moved me here."
          #    Player: "Put your weight on your hands, not under your arms."  → NPC: "On my hands. I'll remember that." END
          #    Player: "Good luck with them."                                 → NPC: "I'll fall over a few times first. That's all right." END
          # B: NPC: "Five. That was for my bread this week. Here, take it." END

  - npc: TentMate (Old Hobb)
    exists: true
    folder: Assets/_Game/Data/NPCs/TentMate/
    talk opener (`NPCPresence._talkOpeners`, like his line about the rummaged box; no memory):
      condition: DialogueFact_Wat_Crutches_Given
      played:    WorldFact_Hobb_CrutchesThanks_Played
      topic:     Start_TentMate_CrutchesThanks
        - NPC: "You took Walter his crutches. He's already trying them out. Thank you for that."
```

---

## Rewards

```
rewards:
  onStart: null            # Item_Crutches comes with DialogueFact_Carpenter_Crutches_Accepted
  onStepCompleted: none
  onCompleted: { xp: 50, lp: 0, gold: 0, stats: [] }   # paid by the two ending facts, not by the quest state (V20)
  onFailed: null
```

Three `PlayerRewardSO` of type Dialogue: `DialogueFact_Carpenter_Crutches_Accepted` gives 1 `Item_Crutches`,
`DialogueFact_Wat_Crutches_Given` 50 XP, `DialogueFact_Wat_Crutches_Charged` 50 XP and 5 gold.

---

## Walkthrough

1. Timber yard, daytime → "What are you making?" → "I'll take them to him." → quest starts, crutches in the bag.
2. Wretches' Corner → "The carpenter made these for you." appears on Walter.
3. Kind answer → completed, 50 XP, the favour counts. Or five coins → completed, no credit.
4. The carpenter's closing line, once. Hobb's thanks opens the next talk with him (kind ending only).

Checked for dead ends:

- The crutches are a quest item (`isQuestItem`), so they can't be sold, dropped or put in a chest. The player always has them.
- Every "Not today" and "I'll come back" leaves the topic open.
- If Walter dies before the offer, the carpenter doesn't make it.
- If Walter has been taken to the fort and Pascal is dead, the quest fails (`CountFact_WatGoneJoryDead_2`).

## Prerequisites

- **`Item_Crutches`**: quest item with an icon. No world model needed, since it can't be dropped.
- **Walter**: folder, sheet, head, voice, scene instance, seat by the fire and a bed (`/NPC:create`). He also needs a greeting.
- **The carpenter**: his own folder and sheet in place of the nameless worker's, with his scene instance, head and routine kept.
- **Nice to have:** a pair of crutches leaning by Walter's seat once `DialogueFact_Wat_Crutches_Delivered` is true.
- **Voice:** all new lines play as subtitles until recorded.

## Open points

- **Walter can be taken to the fort** (`BetterWorkBetterFood`). If the crutches weren't accepted by then, Marten stops offering them. If
  they were, Pascal, the other man at Walter's fire, takes them, and it still counts. Lines and facts: that spec, *What it changes in the other quests*.
- `WhatHarlTook`: the five coins are Walter's bread money, not part of the twenty in his purse.

## Implementation Checklist

- [x] `Data/Quests/PairOfCrutches/Quest_PairOfCrutches`, registered in the quest log and the events manager
- [x] Facts in `Data/Facts/`; `KilledFact_Wat` in `Data/NPCs/Wat/Facts/`
- [x] `Item_Crutches`; the model `Art/Environment/Camp/models/quest props/Crutch.fbx` (script-built); its icon is a render of the model, a stand-in for a painted one
- [x] Marten: `Data/NPCs/Carpenter/` (npc-032). Walter: `Data/NPCs/Wat/` (npc-031), with a greeting (`Welcome`) and `Back`, written at the build
- [x] Marten's closing line is two topics, `CrutchesGiven` and `CrutchesCharged`
- [x] Rewards `PlayerReward_PairOfCrutches_Accepted / _Given / _Charged`
- [x] Hobb's talk opener `CrutchesThanks`; also his thanks for `SealedPassage` and `HiddenStash`
- [x] The crutches lean on Walter's log once delivered (`FactRemovedObject`, shown while true)
- [ ] Lines recorded; a face and a voice of his own for Walter
