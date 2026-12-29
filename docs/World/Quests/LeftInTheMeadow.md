# Quest Spec — LeftInTheMeadow

> Template version: 1.1
> Status: `implemented` (2026-12-24; approved by Valentin the same day, with his idea that Tellier talked Pim into going)
> Spec path: `docs/World/Quests/LeftInTheMeadow.md`
> Design with `/quests:design`, build with `/quests:implement LeftInTheMeadow`, check with `/quests:audit LeftInTheMeadow`.
> Path: one of the eight favours of the free worker path (`docs/World/Areas/area-001/free-worker-path.md`).

Reeve Tellier told Pim he'd be "really grateful" if somebody did something about the wolves. Pim took his scythe and went. A wolf
stood up, and he dropped the scythe and ran. It belongs to the Company, so Tellier will put it on his debt if he finds out. The
player fetches it from under the wolves' noses, and decides who gets it: Pim, or Tellier, who pays for it and says he never asked
Pim to go.

## Story beats

1. **Pim** asks for help at the edge of the wheat. He went because of what Tellier said, and he's too scared to go back.
2. **The meadow.** The scythe lies on the drag mark just past the big bare beech, close to the wolves. A careful player can take it
   and leave without a fight. The wolves can also be killed first, for Tellier's quest or not.
3. **Who gets it:**

| Ending | What happens | Reward | Counts as a favour |
|---|---|---|---|
| Back to Pim | He's overjoyed, and asks about the wolves | 50 XP | Yes |
| To Tellier | He pays five coins, puts ten on Pim's debt, and denies having sent him | 50 XP and 5 gold | No |

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `LeftInTheMeadow` |
| `title` | Left in the Meadow |
| `giver` | Pim |
| `description` | Reeve Tellier hinted that somebody should do something about the wolves, so Pim went up to the meadow with his scythe. He ran as soon as a wolf stood up, and left the scythe behind. It belongs to the Company, and Tellier will put it on his debt if he finds out. |

---

## Facts

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| `DialogueFact_FieldHand_Scythe_Accepted` | `DialogueFact` | "I'll get it for you." or "I've already found it." picked: starts the quest |
| `DialogueFact_FieldHand_Scythe_Returned` | `DialogueFact` | Pim has his scythe back. **The favour's credit** |
| `DialogueFact_FarmReeve_Scythe_Given` | `DialogueFact` | Tellier got the scythe |
| `DialogueFact_Scythe_HandedOver` | `DialogueFact` | Set with either of them (`extraFacts`) |
| `DialogueFact_FieldHand_ScytheAfter_Heard` | `DialogueFact` | Pim's line after Tellier got it has played |
| `HasItemFact_PimsScythe` | `HasItemFact` | The player carries the scythe, or once `DialogueFact_Scythe_HandedOver` is true |
| `WorldFact_Hobb_ScytheThanks_Played` | `WorldFact` | Hobb's line has played (talk opener) |
| `QuestFact_LeftInTheMeadow_Failed` | `QuestFact` | IsFailed: closes Tellier's `Scythe` topic, so a failed quest can't be completed. Created 2026-12-29 (quest audit); nothing needs `_Started` / `_Completed` |

### Already exists

| Asset name | Type | Use |
|---|---|---|
| `QuestFact_WolvesAtTheFarm_Step0` | `QuestFact` | Both wolves dead, whether Tellier's quest is started or not |
| `DialogueFact_FarmReeve_Shortfall_BlamedPim` | `DialogueFact` | The player named Pim as the grain thief |
| `ElapsedFact_FarmReeve_Shortfall_BlamedPim_12h` | `ElapsedFact` | Pim has been taken away |
| `KilledFact_FieldHand_Pim` | `KilledFact` | Pim dead |

---

## Quest Conditions

```
startPart:
  fact:  DialogueFact_FieldHand_Scythe_Accepted
  entry: "Tellier talked Pim into going after the wolves. Pim ran and left his scythe up there. If Tellier finds out, it goes on Pim's debt, so I said I'd get it."

completedParts:
  - fact:  DialogueFact_FieldHand_Scythe_Returned
    entry: "Pim has his scythe back, and Tellier never found out who lost it."
  - fact:  DialogueFact_FarmReeve_Scythe_Given
    entry: "I gave the scythe to Tellier. He paid me five coins, put ten on Pim's debt, and said he'd never asked him to go."

failedParts:
  - fact:  KilledFact_FieldHand_Pim
    entry: "Pim is dead. He won't need his scythe."
  - fact:  ElapsedFact_FarmReeve_Shortfall_BlamedPim_12h
    entry: "Pim is gone from the farm, because I told Tellier he was the thief. He won't need his scythe."
```

---

## Steps

```
steps:
  - title: "Pim's scythe"
    description: "Find the scythe by the big bare beech in the meadow, beside the farm. Two wolves lie close to it."
    parts:
      - fact:  HasItemFact_PimsScythe
        entry: "I found the scythe on the drag mark just past the beech, a few steps from the wolves."
  - title: "Back to the farm"
    description: "Give the scythe back to Pim. He's at the edge of the wheat from six in the morning to nine at night."
    parts:
      - fact:  DialogueFact_Scythe_HandedOver
        entry: ""
```

Giving it to Tellier isn't written in the journal: the player finds it by talking to him with the scythe in hand.

---

## Quest Dependencies

```
reads:
  - QuestFact_WolvesAtTheFarm_Step0: Pim's words change once the wolves are dead
  - TitheBarnShortfall (Pim blamed): no offer, and a started quest fails when he's taken away
read_by:
  - the favour count (four of eight): counts on DialogueFact_FieldHand_Scythe_Returned
  - Hobb's talk opener (below)
```

**With `WolvesAtTheFarm`:** same meadow, so a player can do both in one trip. Neither needs the other.

- **Tellier's sentence comes three times:** to Pim, to the player, and to Klaas, the man who died in the den. A player who hears Pim
  first recognises it when Tellier says it to them, and understands what happened to the dead man.
- **Order of events:** Klaas went first and never came back. Then Tellier said the same thing to Pim.
- **Pim doesn't mention Klaas here.** His name stays for the end of Tellier's quest.
- Pim's story also points a new player to Tellier's quest.

---

## NPC Involvement

```
npcs:
  - npc: FieldHand (Pim)
    exists: true
    folder: Assets/_Game/Data/NPCs/FieldHand/

    memories:
      - asset: Mem_FieldHand_Scythe
        unlock:     []
        invalidate: [DialogueFact_FieldHand_Scythe_Accepted, QuestFact_WolvesAtTheFarm_Step0, DialogueFact_FarmReeve_Shortfall_BlamedPim]
        dialogue_topic: Scythe
        dialogue:
          - Player: "Is something wrong, Pim?"
          - NPC: "Reeve Tellier told me two wolves had taken a calf. He said he'd be really grateful if somebody did something about them. So I took my scythe and went up to the meadow."
          - NPC (choice prompt): "One of them stood up, and I dropped the scythe and ran. It's the Company's. If Tellier finds out, he'll put it on my debt. I can't go back up there. Would you get it for me?"
          - Player: "I'll get it for you."        → A  [sets: DialogueFact_FieldHand_Scythe_Accepted]
          - Player: "Did Tellier order you to go?"   → B, then back to the choice
          - Player: "I've already found it."      → C  [requires: Mem_FieldHand_GateHasScythe; takes Item_PimsScythe; sets: DialogueFact_FieldHand_Scythe_Accepted, DialogueFact_FieldHand_Scythe_Returned, DialogueFact_Scythe_HandedOver]
          - Player: "Not now."                    → END
          # A: NPC: "You will? Thank you! It's by the big bare beech in the meadow. The wolves lie a bit further up. Go slowly and stay low, and they might not see you."
          # B: NPC: "No. He said he couldn't order anyone. But he was looking right at me when he said it. And I thought wolves ran away from people. This one yawned at me."
          # C: NPC: "You've got it? You went up there before I even asked? Thank you! I've been hiding from Tellier all day."

      - asset: Mem_FieldHand_ScytheWolvesDead
        unlock:     [QuestFact_WolvesAtTheFarm_Step0]
        invalidate: [DialogueFact_FieldHand_Scythe_Accepted, DialogueFact_FarmReeve_Shortfall_BlamedPim]
        dialogue_topic: Scythe
        dialogue:
          - Player: "Is something wrong, Pim?"
          - NPC: "Before somebody killed those wolves, Reeve Tellier said he'd be really grateful if I did something about them. So I went up there with my scythe. One of them stood up, and I dropped it and ran."
          - NPC (choice prompt): "I know they're dead now, but I still can't make myself go back up there. It's the Company's scythe, and Tellier will put it on my debt. Would you get it for me?"
          - Player: "I'll get it for you."        → D  [sets: DialogueFact_FieldHand_Scythe_Accepted]
          - Player: "I've already found it."      → C  (same as above)
          - Player: "Not now."                    → END
          # D: NPC: "Thank you! It's by the big bare beech in the meadow. I know it's silly to be scared of it now."

      - asset: Mem_FieldHand_ScytheReturn
        unlock:     [DialogueFact_FieldHand_Scythe_Accepted, HasItemFact_PimsScythe]
        invalidate: [DialogueFact_Scythe_HandedOver]
        dialogue_topic: ScytheReturn
        dialogue:
          - Player: "I have your scythe."
          - NPC (choice prompt): "That's mine! There's the notch I cut in the handle. Did the wolves see you?"
          - Player: "They never saw me."           → E
          - Player: "They did, and I ran too."     → F
          - Player: "They won't see anyone now."   → G  [requires: Mem_FieldHand_GateWolvesDead]
          - Player: "I'll bring it to you later."  → END
          # E, F and G take Item_PimsScythe and set DialogueFact_FieldHand_Scythe_Returned and DialogueFact_Scythe_HandedOver
          # E: NPC: "You walked right up to them and they never saw you? Thank you! I'm not going back to that meadow, however grateful Tellier is."
          # F: NPC: "You ran too? That makes me feel a lot better. And you still brought it back. Thank you!"
          # G: NPC: "You killed them? Both of them? That's what I went up there to do. And you still thought of my scythe. Thank you!"

      # Gate memories, no dialogue of their own
      - asset: Mem_FieldHand_GateWolvesDead
        unlock:     [QuestFact_WolvesAtTheFarm_Step0]
        invalidate: []
      - asset: Mem_FieldHand_GateHasScythe        # hides "I've already found it." without the scythe
        unlock:     [HasItemFact_PimsScythe]
        invalidate: []

      - asset: Mem_FieldHand_ScythePell
        unlock:     [DialogueFact_FarmReeve_Scythe_Given]
        invalidate: [DialogueFact_FieldHand_ScytheAfter_Heard]
        dialogue_topic: ScytheAfter
        dialogue:
          - Player: "About your scythe."
          - NPC: "You gave it to Tellier. He's put ten coins on my debt, and he says he never asked me to go up there. You said you'd get it for me. Why did you do that?"   [sets: DialogueFact_FieldHand_ScytheAfter_Heard]

  - npc: FarmReeve (Reeve Tellier)
    exists: true
    folder: Assets/_Game/Data/NPCs/FarmReeve/

    memories:
      - asset: Mem_FarmReeve_Scythe
        unlock:     [DialogueFact_FieldHand_Scythe_Accepted, HasItemFact_PimsScythe]
        invalidate: [DialogueFact_Scythe_HandedOver, QuestFact_LeftInTheMeadow_Failed]
        dialogue_topic: Scythe
        dialogue:
          - Player: "I found this scythe in the meadow."
          - NPC (choice prompt): "That's one of ours. Eleven scythes, and every one of them in my book. Who left it out there?"
          - Player: "Pim did. He went after your wolves, and ran."  → H  [takes Item_PimsScythe; sets: DialogueFact_FarmReeve_Scythe_Given, DialogueFact_Scythe_HandedOver; gives 5 gold]
          - Player: "I don't know. I'll find out."          → END
          # H: NPC: "I never told Pim to go. I said I'd be grateful, and that's all I said. But he left a Company scythe in the grass and kept quiet about it. That's ten coins on his debt, and five for you."

  - npc: TentMate (Old Hobb)
    exists: true
    folder: Assets/_Game/Data/NPCs/TentMate/
    talk opener (`NPCPresence._talkOpeners`; no memory):
      condition: DialogueFact_FieldHand_Scythe_Returned
      played:    WorldFact_Hobb_ScytheThanks_Played
      topic:     Start_TentMate_ScytheThanks
        - NPC: "Pim told me you got his scythe back from the meadow. Tellier had no business talking him into going after wolves. Thank you for helping him."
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

One `PlayerRewardSO` of type Dialogue: `DialogueFact_FarmReeve_Scythe_Given` gives 5 gold.

---

## Walkthrough

1. Farm, daytime → "Is something wrong, Pim?" → "I'll get it for you." → quest starts.
2. The meadow → the scythe by the beech → step 1 done.
3. Pim → "I have your scythe." → completed, and Hobb's line opens the next talk with him. Or Tellier → five coins, no credit.

Checked for dead ends:

- The scythe lies in the meadow from the start of the game. A player who picks it up early gets "I've already found it."
- It's a quest item (`isQuestItem`), so it can't be sold, dropped or put in a chest.
- The wolves can be alive or dead at any point: Pim's words follow.
- If Pim is blamed for the grain before the offer, he doesn't make it. If it happens later, the quest fails when he's taken away. Tellier can still
  be given the scythe during those twelve hours. Once the quest has failed (Pim taken away or dead), his topic is closed.
- If Tellier is dead, only Pim's ending is left. Pim still says Tellier will put it on his debt: add a line without Tellier's name if it's
  worth recording.

## Prerequisites

- **`Item_PimsScythe`** (shown as "Worker's Scythe": it can be found before the quest, so it names nobody): quest item with an icon and a world model. The project only has a war scythe (`SM_WarScythe`, a
  weapon with a straight blade): look at it first, a farm scythe may have to be made.
- **The spot:** in the straw on the wolves' side of `OldBeech` (73, −134). The wolves lie at (81.8, −126.6) and (83.4, −130.6)
  and notice a walking player from about x = 77. Set it in Play, so that sneaking works and walking upright is a risk.
- **Visible in the straw:** the scythe must show from the drag mark's side, handle up against the trunk if it's lost in the grass.
- Once Pim has his scythe back he mows the standing wheat with it by day, at `Spot_FieldHand_Reap` (playtest 2026-12-26, note 4).
- Everything else exists: both men, their routines, the meadow and the wolves. No new system.
- **Voice:** all new lines play as subtitles until recorded.

## Change to `WolvesAtTheFarm`

- **A new answer for the player** (approved 2026-12-24; that quest is already in the game): when he admits he "hinted" to the dead
  man, a player who took Pim's quest can say "You said the same thing to Pim." Tellier: "I say it to everyone. It isn't an order, so nobody can say I
  gave one."

---

## Implementation Checklist

- [x] `Data/Quests/LeftInTheMeadow/Quest_LeftInTheMeadow`, facts in `Data/Facts/`
- [x] `Item_PimsScythe` and its pickup; script-built model `Art/Environment/Camp/models/quest props/Scythe.fbx` (a snath with two grips and the notch); its icon is a render of it
- [x] Pim `Scythe`, `ScytheWolvesDead`, `ScytheReturn`, `ScythePell` and two gate memories; Tellier `Scythe`; Hobb's talk opener `ScytheThanks`
- [x] Tellier's new answer in `WolvesAtTheFarm`: "You said the same thing to Pim." (`Mem_FarmReeve_GateHeardPim`), then back to the choice
- [x] Rewards `PlayerReward_LeftInTheMeadow_Returned / _Pell`
- [x] Scene `Quests/LeftInTheMeadow/PimsScythe_Pickup` at (75.3, −129.2), on the drag mark just past the beech: in the straw it can't be seen. A player standing 2 m before it is noticed in a few seconds, a sneaking one is not (over 8 m away, seen within 6)
- [x] Played: both endings, wolves alive and dead, scythe found first, Hobb's thanks. Not played: Tellier's new answer
- [ ] Lines recorded
