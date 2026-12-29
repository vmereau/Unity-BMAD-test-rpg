# Quest Spec — WhatHarlTook

> Template version: 1.1
> Status: `implemented` (2026-12-24; approved by Valentin the same day)
> Spec path: `docs/World/Quests/WhatHarlTook.md`
> Design with `/quests:design`, build with `/quests:implement WhatHarlTook`, check with `/quests:audit WhatHarlTook`.
> Path: middle quest (the test) of the free worker path's acceptance chain (`docs/World/Areas/area-001/free-worker-path.md`).

Old Hobb's hidden test. He tells the player that Guard Zoller took a hurt man's purse, and says he can't ask anyone to go up against
a guard. What the player does tells Hobb whether they are brave (they face Zoller) and good (all the money goes back). The player is
never told it was a test. That comes with the reveal, at the end of the chain. By now the player has done two favours for other
workers, and Hobb has heard about them.

## Story beats

1. **Hobb tells the player** (start). Zoller went through Walter's bedding and took his purse, "for protection". Walter is the quarryman with
   the ruined back, by the fire in the Wretches' Corner. The player may have met him already (`PairOfCrutches`, `TheSweepings`).
2. **Walter** (optional). He lies by the shared fire in the Corner. Twenty coins, saved over a season to send home.
3. **Zoller.** The purse is on him. He stands at a gate all day, with people around. He loves fishing, and from 21:00 to midnight he
   sits alone with his rods at the fishing spot on the lake shore, outside the camp. Hobb tells the player so. The purse can be taken
   anywhere, but that's where nobody sees it. Five ways to get it:

| Way | How | What it shows |
|---|---|---|
| Face him | Tell him to give it back, and fight with fists when he laughs | Brave |
| He already fears the player | If he has lost any fight to the player, he hands it over at a word | Brave |
| Pay | Twenty coins | Kind |
| Steal it | Pickpocket him, or search him after knocking him out | Quick hands |
| Kill him | Take it from his body | Brave, but not what Hobb is looking for |

4. **Giving it back.** The player hands Walter the purse and says it's all there, or keeps ten coins and says some was gone.
5. **Hobb again.** Walter has told him. His answer depends on what the player did.

Losing the fight closes nothing: Zoller robs the player as after any brawl, and the player can try again.

## What Hobb concludes

| Player | Hobb | Path |
|---|---|---|
| All returned, Zoller faced | Impressed, and worried for the player | Opens |
| All returned, paid or stolen | Approves, quietly | Opens |
| All returned, Zoller killed | Troubled: a dead guard brings ten live ones | Opens, and Hobb remembers it |
| Ten coins kept | Disappointed. He says so, and asks the player to give the rest back | Closed until the player gives Walter the other ten |

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `WhatHarlTook` |
| `title` | What Zoller Took |
| `giver` | Hobb |
| `description` | Zoller took a purse from Walter, a quarryman lying hurt in the Wretches' Corner. Hobb told me about it and asked me for nothing. |

---

## Facts

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| `DialogueFact_TentMate_Wat_Told` | `DialogueFact` | `Start_TentMate_Wat` plays: starts the quest |
| `DialogueFact_Wat_Purse_Heard` | `DialogueFact` | Walter tells his side |
| `DialogueFact_RacketGuard_WatPurse_Paid` | `DialogueFact` | "Here's twenty." picked |
| `DialogueFact_RacketGuard_WatPurse_HandedOver` | `DialogueFact` | Zoller, once beaten, gives the purse up at a word |
| `HasItemFact_WatsPurse` | `HasItemFact` | The player carries the purse, or once `DialogueFact_Wat_Returned` is true |
| `DialogueFact_Wat_Returned` | `DialogueFact` | Set by both hand-in choices (`extraFacts`) |
| `DialogueFact_Wat_ReturnedFull` | `DialogueFact` | "It's all there.", or the missing ten given later |
| `DialogueFact_Wat_ReturnedShort` | `DialogueFact` | "Some of it was gone." |
| `DialogueFact_TentMate_WatReport_Heard` | `DialogueFact` | Every version of Hobb's answer |
| `DialogueFact_TentMate_WatRepaid_Heard` | `DialogueFact` | Hobb's word once the missing ten are repaid |
| `Signal_RacketGuard_WatPurse_Fight` | `DialogueSignalSO` | "Or I'll take it off you." picked: starts the fight |
| `HourWindowFact_Night_22_00` | `HourWindowFact` | True from 22:00 to midnight: Zoller is at the fishing spot by then |
| `WorldFact_WatsPurse_Stocked` | `WorldFact` | Done fact of the `FactStock` that puts the purse on Zoller |
| `KilledFact_Wat` | `KilledFact` | Walter dies |
| `QuestFact_WhatHarlTook_Started` / `_Completed` / `_Failed` | `QuestFact` | Computed |

### Already exists

| Asset name | Type | Use |
|---|---|---|
| `WorldFact_Toll_HarlBeaten` | `WorldFact` | Zoller has lost a fight to the player |
| `KilledFact_RacketGuard`, `KilledFact_TentMate` | `KilledFact` | Zoller dead, Hobb dead |

---

## Quest Conditions

```
startPart:
  fact:  DialogueFact_TentMate_Wat_Told
  entry: "Zoller took Walter's purse and called it protection. Walter has a ruined back and can't do anything about it. Hobb thought I should know."

completedParts:
  - fact:  DialogueFact_TentMate_WatReport_Heard
    entry: "I told Hobb that Walter has his purse back. He'd already heard him counting."

failedParts:
  - fact:  KilledFact_TentMate
    entry: "Hobb is dead. Nobody else in the camp would have told me about Walter."
  - fact:  KilledFact_Wat
    entry: "Walter is dead. There's no one left to give the purse back to."
```

---

## Steps

```
steps:
  - title: "What Zoller took"
    description: "Get Walter's purse back from Zoller. From nine to midnight he fishes alone on the lake: out by the quarry gate, along the road, over the stream, then down beside the water. He has a small fire there."
    parts:
      - fact:  HasItemFact_WatsPurse
        entry: "I had the purse. It was light, with a W stitched on it in red thread."
  - title: "Back to the Corner"
    description: "Give Walter his purse. From six in the morning to ten at night he sits on a log by the fire in the Wretches' Corner: just inside the arrival gate, on the left. A crooked pole with pale rags stands over it."
    parts:
      - fact:  DialogueFact_Wat_Returned
        entry: "I gave Walter his purse back."
  - title: "Tell Hobb"
    description: "Tell Hobb that Walter has his purse back. He's in the yard by our huts, in the Washing Yard, from six in the morning to nine at night."
    parts:
      - fact:  DialogueFact_TentMate_WatReport_Heard
        entry: ""

notes:
  - fact: DialogueFact_Wat_ReturnedShort
    entry: "I told Walter some of his money was gone. I kept ten of his coins."
  - fact: DialogueFact_Wat_ReturnedFull
    entry: "Walter has all twenty of his coins."
```

Hearing Walter's side is optional, so it is no step.

---

## NPC Involvement

```
npcs:
  - npc: TentMate (Old Hobb)
    exists: true
    folder: Assets/_Game/Data/NPCs/TentMate/

    memories:
      - asset: Mem_TentMate_Wat
        unlock:     [<two of the eight favours done: fact to define, see Prerequisites>]
        invalidate: [DialogueFact_TentMate_Wat_Told, KilledFact_RacketGuard, KilledFact_Wat]
        dialogue_topic: Walter
        dialogue:
          - Player: "You're quiet today, Hobb."
          - NPC: "Zoller took Walter's purse yesterday. Walter's the quarryman with the ruined back, by the fire in the Wretches' Corner. Zoller went through his bedding while he lay there, and called it protection."
          - NPC: "I can't ask you to go up against a guard. I'm telling you because you've helped people here, and because I know where he goes when he's alone."
          - NPC: "All day he's at a gate, with people around him. But he loves fishing. At nine he walks out past the quarry gate to the old fishing spot on the lake, and he's alone there until midnight. Then he goes to stand outside the tavern."   [sets: DialogueFact_TentMate_Wat_Told]

      # Hobb's answer. Player line: "Walter has his purse back.", and what the player did when it was seen:
      # Faced "I made Zoller give it up.", Paid "I paid Zoller for it.", Killed "Zoller is dead." (Quiet and Short add nothing.)
      # Hobb knows the count because he heard Walter counting his coins aloud from his yard; the rest he hears from the player.
      # Every version sets DialogueFact_TentMate_WatReport_Heard and closes on it.
      - asset: Mem_TentMate_WatReport_Faced
        unlock:     [DialogueFact_Wat_ReturnedFull, WorldFact_Toll_HarlBeaten]
        invalidate: [DialogueFact_TentMate_WatReport_Heard, DialogueFact_RacketGuard_WatPurse_Paid, KilledFact_RacketGuard]
        dialogue:
          - NPC: "You stood up to Zoller, and you gave Walter back every coin. Most men here look at the ground when Zoller goes by, and I'm one of them. Be careful now, he won't forget it. And thank you."
      - asset: Mem_TentMate_WatReport_Quiet
        unlock:     [DialogueFact_Wat_ReturnedFull]
        invalidate: [DialogueFact_TentMate_WatReport_Heard, DialogueFact_RacketGuard_WatPurse_Paid, WorldFact_Toll_HarlBeaten, KilledFact_RacketGuard]
        dialogue:
          - NPC: "I heard him counting from here, all the way to twenty. You could have kept them, and nobody would have known. Thank you for doing that for him."
      - asset: Mem_TentMate_WatReport_Paid
        unlock:     [DialogueFact_Wat_ReturnedFull, DialogueFact_RacketGuard_WatPurse_Paid]
        invalidate: [DialogueFact_TentMate_WatReport_Heard, KilledFact_RacketGuard]
        dialogue:
          - NPC: "You paid Zoller twenty coins of your own so Walter could have his purse back. That was generous. It won't stop Zoller from doing it again, but Walter can send his money home, and that's thanks to you."
      - asset: Mem_TentMate_WatReport_Killed
        unlock:     [DialogueFact_Wat_ReturnedFull, KilledFact_RacketGuard]
        invalidate: [DialogueFact_TentMate_WatReport_Heard]
        dialogue:
          - NPC: "You gave Walter his money back, and that was right. But Zoller's dead over it. A dead guard brings ten more round the huts, and it's the workers they'll take it out on. Think of that, the next time you're angry."
      - asset: Mem_TentMate_WatReport_Short
        unlock:     [DialogueFact_Wat_ReturnedShort]
        invalidate: [DialogueFact_TentMate_WatReport_Heard, DialogueFact_Wat_ReturnedFull]
        dialogue:
          - NPC: "I heard him count, and he stopped at ten. There were twenty in that purse, and I don't believe Zoller spent the rest. If you have it, give it back to him. He needs it more than you do."
      - asset: Mem_TentMate_WatRepaid        # only for a player who heard the line above, then repaid Walter
        unlock:     [DialogueFact_TentMate_WatReport_Heard, DialogueFact_Wat_ReturnedShort, DialogueFact_Wat_ReturnedFull]
        invalidate: [DialogueFact_TentMate_WatRepaid_Heard]
        dialogue:
          - Player: "I gave Walter the rest."
          - NPC: "I heard him. All twenty, he counted them twice. It isn't easy to go back and put a thing right, and you did. Thank you."   [sets: DialogueFact_TentMate_WatRepaid_Heard]

  - npc: Wat
    exists: false (also needed by `PairOfCrutches` and `TheSweepings`: whichever is built first creates him)
    identity_notes: "New NPC (folder `Wat`). Quarryman in his 40s with a ruined back, moved to the Wretches' Corner. Sits by the shared fire all day, sleeps in the lean-to beside it. Polite, embarrassed to need help, exact about money because he has so little. No faction. Not a rebel, and knows nothing about Hobb."

    memories:
      - asset: Mem_Wat_Purse
        unlock:     [DialogueFact_TentMate_Wat_Told]
        invalidate: [DialogueFact_Wat_Purse_Heard, DialogueFact_Wat_Returned]
        dialogue_topic: Purse
        dialogue:
          - Player: "Hobb says Zoller took your purse."
          - NPC: "Twenty coins. It took me the whole season, and it was going home on the next barge. He told me a man who can't stand up needs protecting more than most. He thought that was funny."
          - NPC: "Leave it, though. You've two good legs, and I'd hate to be the reason you lost one."   [sets: DialogueFact_Wat_Purse_Heard]
      - asset: Mem_Wat_Return
        unlock:     [DialogueFact_TentMate_Wat_Told, HasItemFact_WatsPurse]
        invalidate: [DialogueFact_Wat_Returned]
        dialogue_topic: Return
        dialogue:
          - Player: "I have your purse."
          - NPC (choice prompt): "That's it. That's my W on it. I didn't think I'd see that again. Is it... is it all there?"
          - Player: "It's all there."          → A  [takes Item_WatsPurse; sets: DialogueFact_Wat_ReturnedFull, DialogueFact_Wat_Returned]
          - Player: "Some of it was gone."     → B  [takes Item_WatsPurse; sets: DialogueFact_Wat_ReturnedShort, DialogueFact_Wat_Returned; player keeps 10 gold]
          - Player: "Give me a moment."        → END
          # A: NPC: "Eighteen, nineteen, twenty. Sorry. I don't doubt you, I just wanted to count it. Thank you. I've nothing to give you for it, and I think you knew that before you went."
          # B: NPC: "Ten. Well. Ten's more than I had this morning. You weren't to know what was in it. Thank you."
      - asset: Mem_Wat_TheRest
        unlock:     [DialogueFact_Wat_ReturnedShort]
        invalidate: [DialogueFact_Wat_ReturnedFull]
        dialogue_topic: TheRest
        dialogue:
          - Player: "I found the rest of your money."
          - NPC (choice prompt): "The other ten? Where was it?"
          - Player: "In my pocket. I'm sorry."  → C  [goldCost 10; sets: DialogueFact_Wat_ReturnedFull]
          - Player: "Zoller had it after all."    → C  [goldCost 10; sets: DialogueFact_Wat_ReturnedFull]
          - Player: "Another time."             → END
          # C: NPC: "Then that's twenty. It's here now, and that's what I'll remember about it."

  - npc: RacketGuard (Guard Zoller)
    exists: true
    folder: Assets/_Game/Data/NPCs/RacketGuard/
    routine change (from the start of the game, quest or not): 21-00 Sit at the fishing spot, 00-06 outside the tavern

    memories:
      # His hobby: both topics are repeatable, with or without the quest.
      - asset: Mem_RacketGuard_Fishing
        unlock:     [HourWindowFact_Night_22_00]
        invalidate: [WorldFact_Toll_HarlBeaten]
        dialogue_topic: Fishing
        dialogue:
          - Player: "What are you doing out here?"
          - NPC (choice prompt): "Fishing, new meat, so keep your voice down. They come in close after dark, where the stream runs into the lake. Best spot on the whole shore, and it's mine."
          - Player: "Have you caught anything?"                → NPC: "A trout as long as my arm, last week. Nobody saw it, so nobody believes me. The sergeant asked if it was wearing boots." END
          - Player: "I didn't take you for a fisherman."       → NPC: "My father taught me. It's quiet out here, and I like it that way." END
      - asset: Mem_RacketGuard_FishingBeaten
        unlock:     [HourWindowFact_Night_22_00, WorldFact_Toll_HarlBeaten]
        invalidate: []
        dialogue_topic: Fishing
        dialogue:
          - Player: "What are you doing out here?"
          - NPC: "Just fishing, pal. You can stay and watch, if you're quiet. No charge."

      - asset: Mem_RacketGuard_WatPurse
        unlock:     [DialogueFact_TentMate_Wat_Told]
        invalidate: [HasItemFact_WatsPurse, WorldFact_Toll_HarlBeaten]
        dialogue_topic: WatPurse
        dialogue:
          - Player: "You took a purse from Walter."
          - NPC (choice prompt): "Took? I'm looking after it, new meat. A man flat on his back can't guard a purse, can he? Tell you what. There's twenty in it, so twenty gets it back. That's a good price, that is. It's what it's worth."
          - Player: "Here's twenty."           → "See? Everybody's happy."  [goldCost 20; gives Item_WatsPurse; sets: DialogueFact_RacketGuard_WatPurse_Paid]
          - Player: "Give it back. Now."       → F
          - Player: "Not now."                 → END
          # F: NPC (choice prompt): "Or what? No, go on, new meat. I'd like to hear the rest of it."
          #    Player: "Or I'll take it off you."   → closesDialogue, no next node  [signal: Signal_RacketGuard_WatPurse_Fight → fist fight, `DialogueBrawl`]
          #    Player: "Forget it."                 → END
      - asset: Mem_RacketGuard_WatPurse_Beaten
        unlock:     [DialogueFact_TentMate_Wat_Told, WorldFact_Toll_HarlBeaten]
        invalidate: [HasItemFact_WatsPurse]
        dialogue_topic: WatPurse
        dialogue:
          - Player: "You took a purse from Walter."
          - NPC: "That? I was only keeping it safe, pal. Here, take it, it's all there, I never opened it. No need to go and make a thing of it, yeah?"   [gives Item_WatsPurse; sets: DialogueFact_RacketGuard_WatPurse_HandedOver]
```

---

## Rewards

```
rewards:
  onStart: null
  onStepCompleted: none
  onCompleted: { xp: 100, lp: 0, gold: 0, stats: [] }
  onFailed: null
```

No gold for the honest ending. That is the point, and Walter says so.

---

## Walkthrough

1. Two of the eight favours done → "You're quiet today, Hobb." → quest starts, and the purse is on Zoller.
2. The player goes to Walter (optional) or straight to Zoller: at a gate by day, alone at the fishing spot from 21:00 to midnight.
3. Fight won → `HarlBeaten` → the player searches him, or talks to him again and he hands the purse over.
4. Purse in hand → step 1 done, "I have your purse." appears on Walter.
5. Either answer → step 2 done, "Walter has his purse back." appears on Hobb.
6. Hobb's version plays → completed.
7. Lighter Work (`BetterWorkBetterFood`: Hobb's next quest, about Walter again) opens on four favours, `DialogueFact_Wat_ReturnedFull` and
   `QuestFact_WhatHarlTook_Completed`.

Checked for dead ends:

- **Kept ten, then repaid Walter before seeing Hobb:** the full versions play, never the disappointed one.
- **Kept ten, heard Hobb, then repaid:** the quest was already completed, and the path opens on the repayment. Hobb thanks the player.
- **Zoller already beaten at a toll gate:** he hands the purse over at a word. Paid or not, the toll itself plays no part.
- **Not enough coins, and the fight lost:** the purse can still be stolen, or the fight tried again.
- **Zoller dead before the quest:** Hobb doesn't offer it, and the investigation opens on four favours alone.
- **The player doesn't want to wait for the night:** every way of getting the purse also works at his gates, with witnesses.
- **Zoller killed during the quest:** the purse is on his body.
- **The player works for Brossard:** Hobb offers it all the same (Valentin, 2026-12-24: joining the Company doesn't close Hobb's path).

## Prerequisites and checks before building

- **A fact that counts favours** (two of eight, then four). `SealedPassage` and `HiddenStash` are in the game today, so this quest can
  be built before the six new ones.
- **Zoller's spot:** the fishing spot is built (`Wilds/FishingSpot`, about (109, 11), some 55 m past the quarry gate). It needs a `Seat` on its log
  (107.6, 10.0) and a new block in his routine, taken from his night outside the tavern. His toll hours (06:00 to 21:00) don't change.
  No fishing clip exists: he sits on the log beside the two rods, already propped on their sticks. He keeps his torch, so the player sees him from the road: the cove has no light of its own.
- **To check in play:** his walk from the bridge to the shore and back, and pickpocketing or fighting him from his seat.
- **`Item_WatsPurse`:** a quest item (`isQuestItem`), so it can't be sold, dropped or put away. Listed in Zoller's `PickpocketPockets` (light).
- **The purse reaches Zoller when the quest starts:** a `FactStock` on `DialogueFact_TentMate_Wat_Told`, so nobody can rob him of it before.
- **Zoller hands over the purse he carries** (new, small): today a dialogue can only give the player a new item, so Zoller would keep the
  first one. It needs the opposite of `giveToNpc`: a dialogue fact that moves an item from the NPC's inventory to the player.
- **Ten coins on `DialogueFact_Wat_ReturnedShort`:** a `PlayerRewardSO` of type Dialogue, built.
- **`DialogueBrawl` on Zoller:** built, needs its signal and event set. Any fight he loses to the player counts as beaten (`TollGate`), at a
  gate or not. To check in play: the fight started right in front of his toll gate.
- **To check in play:** a player who loses to Zoller while carrying the purse. If he takes it back, his topic must open again.
- **Pickpocket note (V26):** Zoller doesn't need the purse for anything, so no consequence note is planned.
- **Walter:** folder, sheet, head and voice, a seat by the fire at (−8.5, 36.5), the lean-to's bed at night.
- **Voice:** all new lines play as subtitles until recorded.

## Settled

- Zoller has a known spot where he is alone, close to the camp (Valentin, 2026-12-24): the fishing spot. Fishing is a real hobby of his, not a cover.
- If Zoller is dead before the quest, Hobb skips it and goes on to the investigation, which must then introduce Walter.
- If Walter dies, the quest fails. The investigation then takes another name from the Corner.
- A player who robbed Hobb's own box can still do this quest. Hobb mentions it at the reveal.

---

## Implementation Checklist

- [x] `Data/Quests/WhatHarlTook/Quest_WhatHarlTook`, facts in `Data/Facts/`, rewards `PlayerReward_WhatHarlTook_KeptTen / _Told`
- [x] `Item_WatsPurse` (script-built model, its icon is a render of it), in Zoller's pockets
- [x] Hobb `Wat`, five `WatReport_*`, `WatRepaid`; Zoller `WatPurse`, `WatPurse_Beaten`, `Fishing`, `FishingBeaten`; Walter's purse topics. `DialogueHandover` gives the purse when he gives in
- [x] Zoller's evening: he sits at the cove 21-00, then stands outside the tavern. His seat is at the other end of the log, and a small fire burns there in place of his torch
- [x] Played: the quest from Hobb to the report. Not played: picking the purse from his pocket while he sits, taking it from his body, `FishingBeaten`
- [ ] Lines recorded
