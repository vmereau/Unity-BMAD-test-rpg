# Quest Spec — WolvesAtTheFarm

> Template version: 1.1
> Status: `implemented`
> Spec path: `docs/World/Quests/WolvesAtTheFarm.md`
> Design with `/quests:design`, build with `/quests:implement WolvesAtTheFarm`, check with `/quests:audit WolvesAtTheFarm`.

Side quest for Reeve Tellier (npc-016). Two wolves den in the meadow beside the Company farm and have taken a calf.
Tellier never asks anyone to go: he only says he would be "really grateful". He said the same to a field hand, whose body lies
in the den. Killing the wolves is the quest. Finding the man, and what Tellier says about him, is optional.

The place, the trail, the body, the calf and the wolves are already built: `Scenes/STARTING_TOWN.md` → Wolf meadow.

## Story beats

1. **The hint** (start). The player asks Tellier if something is wrong. Wolves here don't run from people, and two of them den
   at the edge of his barley. They took a calf. The guards won't go, the hunters don't answer, the Warden has no time. Tellier
   can't order anyone up there, but he would be "really grateful". He says nothing about a missing man.
2. **Asking around** (optional). Vogel, at the fields gate, brushes it off. Esteban Ibarra says he has too few capable men for the
   whole region, and gives a tip: come over the hill from the cave side.
3. **The trail and the den.** Trodden fence → drag mark → pack → the den. The wolves dragged the farmhand inside: his body lies in the
   chamber behind a low passage the player must crouch through (the wolves follow him in). Entering the chamber adds a journal
   note. His purse and pockets can be searched; a torch lies by the way in.
4. **The wolves.** Both must die.
5. **The report.** The player's word is enough. The line only shows once both are dead, so there is no way to lie. Tellier pays,
   and puts the player's name before the Warden: the quest counts towards the Company audience (see Company audience).
6. **The man in the meadow** (optional, any time after the body is found). Tellier admits he "hinted" to a field hand, with the
   same words he used on the player. Nobody looked for him: workers are replaced within the week, a calf has to be
   accounted for. The player can leave it there, or hit him: a fist fight, nobody dies.
7. **Aftermath.** Tellier counts eight calves. Pim misses Klaas (the dead man's only naming). Gerrit counts what Tellier left out.

**Hitting Tellier** never fails this quest: the wolves can still be reported and are still paid, before or after the fight. It
only costs Tellier's word: the quest no longer counts towards the Company audience. The audience itself stays open, and other
quests can make up for it.

Fail: Tellier dies before the report.

---

## Decisions (settled with the user, 2026-12-22)

| Question | Decision |
|---|---|
| Farmhand | Tellier gives no hint of him at the offer. Once the body is found the player can ask, and he admits the "hint" and the promised reward. Asked why nobody looked: workers are expendable and replaced the week after |
| Hunters | Esteban Ibarra has one topic: not enough capable men to cover the region. The snare thief is not mentioned, so the two stay separate |
| Guards, Brossard | Vogel gets one line. Brossard gets none |
| Completion | Both wolves dead, then report. No pelt needed |
| Early answers | "They're already dead" (starts and completes at once) and "I've seen your calf" |
| Reward | 30 gold, 2 bread, 100 XP, and Tellier's word: the quest **counts towards** the Company audience, but is not required for it. No faction standing act |
| Confronting Tellier | After his whole explanation, the player can start a non-lethal fight with him, always one against one. The quest still succeeds, but doesn't count towards the Company audience. It never locks the player out |
| Aftermath | Tellier, Pim and Gerrit |
| Title | One Calf Short |

---

## Prerequisites

| # | Need | Why | Notes |
|---|---|---|---|
| P1 | **A dialogue choice that starts a brawl**: `DialogueBrawl`, **built** (`spec-dialogue-brawl`) | Nothing generic answered a `DialogueSignalSO` with a fight | On the NPC: signal, `_useFists`, `_solo`, `OnDialogueSignal`. Fights once the dialogue has closed. Tellier qualifies: melee attacker, `DetectionRange` 8, Untrained |
| P2 | **Counting quests for the Company audience** (own spec, **not blocking**: this quest can ship first) | Today the audience needs a fixed list of four quests, all of them. "Counts, but isn't required" can't be written with memory conditions, which are all-true | See Company audience |

The two detection zones use the existing `WorldFactTrigger` (see Scene work).

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `WolvesAtTheFarm` (asset `Quest_WolvesAtTheFarm`) |
| `title` | One Calf Short |
| `giver` | Reeve Tellier |
| `description` | Two wolves den in the meadow beside the Company farm, and they have taken a calf. The guards won't go, the hunters don't answer and the Warden has no time for it. Reeve Tellier would be really grateful if somebody did something. |

---

## Facts

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| `DialogueFact_FarmReeve_Wolves_Accepted` | `DialogueFact` | Three choices in `Choice_FarmReeve_Wolves`: "I'll see to your wolves.", "I've seen your calf…", "They're already dead…" |
| `DialogueFact_FarmReeve_Wolves_Reported` | `DialogueFact` | "They're dead, both of them." in `Choice_FarmReeve_WolvesReport`; also `extraFacts` of "They're already dead…" |
| `DialogueFact_FarmReeve_Farmhand_Admitted` | `DialogueFact` | "What was he doing out there?" in `Choice_FarmReeve_Farmhand` |
| `DialogueFact_FarmReeve_Farmhand_Struck` | `DialogueFact` | "You did to him what you did to me…" in `Choice_FarmReeve_Farmhand_4`. The same choice raises `Signal_Farmhand_Strike` (`DialogueSignalSO`, in `FarmReeve/Dialogues/Farmhand/`), which starts the fight (P1) |
| `WorldFact_WolfMeadow_FarmhandFound` | `WorldFact` | `WorldFactTrigger` filling the den's chamber, no gate |
| `WorldFact_WolfMeadow_CalfSeen` | `WorldFact` | `WorldFactTrigger` on the den's shelf, no gate |
| `QuestFact_WolvesAtTheFarm_Started` | `QuestFact` | IsStarted |
| `QuestFact_WolvesAtTheFarm_Completed` | `QuestFact` | IsCompleted |
| `QuestFact_WolvesAtTheFarm_Failed` | `QuestFact` | IsFailed |
| `QuestFact_WolvesAtTheFarm_Step0` | `QuestFact` | Step 0: both wolves dead. True even before the quest starts (`IsStepCompleted` doesn't check it), so it serves as the single "both dead" gate |

### Already exists (reference only)

| Asset name | Type | Where it lives |
|---|---|---|
| `KilledFact_Monster_FantasyWolf_Meadow_A` / `_B` | `KilledFact` | `Data/Enemies/StartingTown/Generic/`, wired on `Enemies/MeadowWolves` |
| `KilledFact_FarmReeve` | `KilledFact` | Tellier's `PersistentID` |
| `WorldFact_Arrival_Done` | `WorldFact` | `Data/Facts/`, set by `ArrivalSequence` |
| `HourWindowFact_Night_00_03` | `HourWindowFact` | `Data/Facts/`, pull-only (Vogel's topic) |
| `WorldFact_TitheBarn_ThiefCaught`, `DialogueFact_FarmReeve_Shortfall_ReportedGuard`, `DialogueFact_FarmReeve_Shortfall_BlamedPim` | | `Data/Facts/` (TitheBarnShortfall) |

---

## Quest Conditions

```
startPart:
  fact:  DialogueFact_FarmReeve_Wolves_Accepted
  entry: "Two wolves den beside the Company farm, and they've taken a calf. Reeve Tellier didn't ask me to do anything about it. He only said he'd be really grateful if somebody did."

completedParts:
  - fact:  DialogueFact_FarmReeve_Wolves_Reported
    entry: "I told Tellier the wolves are dead. He counted out thirty coin, fifteen a head, and two loaves."

failedParts:
  - fact:  KilledFact_FarmReeve
    entry: "Tellier is dead. There's nobody left to be grateful."

notes:              # optional discoveries: shown once the quest is started, no progress, no toast
  - fact:  WorldFact_WolfMeadow_FarmhandFound
    entry: "Inside the wolves' den I found a dead man in work clothes. They had dragged him in. Nobody at the farm had said a word about anyone missing."
  - fact:  DialogueFact_FarmReeve_Farmhand_Admitted
    entry: "Tellier admitted he'd hinted to one of the field hands that he'd be really grateful. The same words he used on me. The man went up there alone, and nobody went to look for him."
  - fact:  DialogueFact_FarmReeve_Farmhand_Struck
    entry: "I hit Tellier for it. Whatever good word he had for me with the Warden, he won't be saying it now."
```

---

## Steps

```
steps:
  - title: "The wolves by the farm"
    description: "Two wolves den above the meadow, east of the barley. The drag mark from the broken fence leads to them."
    progressLabel: "Wolves killed"
    parts:
      - fact:  KilledFact_Monster_FantasyWolf_Meadow_A
        entry: "The wolf that slept nearest the calf is dead."
      - fact:  KilledFact_Monster_FantasyWolf_Meadow_B
        entry: "The wolf that slept by the mouth of the den is dead."
  - title: "Back to Tellier"
    description: "Tell Tellier that the wolves are dead. He stands by the door of his house, just past the fields gate."
    parts:
      - fact:  DialogueFact_FarmReeve_Wolves_Reported   # also the completed part, so its entry stays empty
        entry: ""
```

**No step for the farmhand.** The Journal's NEXT line shows the first open step after the last completed one
(`JournalPageModel.NextLead`), so an optional "find the farmhand" step would tell the player to look for him after the wolves
are dead. The body is a note instead. The report step was added 2026-12-29 (quest audit), so NEXT says where to report.

---

## Quest Dependencies

```
reads:
  - WorldFact_Arrival_Done: Tellier's offer only opens after the arrival
read_by:
  - Company audience count (P2, not built yet): counts while _Completed is true and DialogueFact_FarmReeve_Farmhand_Struck is false
  - Mem_FarmReeve_WolvesReport, Mem_BarnGuard_Wolves, Mem_LeadHunter_Wolves: unlock on _Started
  - Mem_FarmReeve_WolvesAfter, Mem_FieldHand_WolvesAfter, Mem_BarnWorker_WolvesAfter: unlock on _Completed
  - Mem_FarmReeve_GateWolvesAlive / _GateWolvesDead / _GateWolvesDeadStruck / _GateCalfSeen, Mem_LeadHunter_Wolves: read _Step0
```

`TitheBarnShortfall` doesn't change, and hitting Tellier doesn't take away the credit for it.

## Company audience

| Player | Counts towards the audience |
|---|---|
| Wolves reported, Tellier never confronted over the farmhand | Yes, always |
| Tellier hit, before or after the report | No. The credit is lost, the audience stays reachable through other quests |
| Quest never taken, or failed | No. Same: nothing is locked |

**Direction (user, 2026-12-22):** Brossard will ask for about 10 finished quests out of about 15, spread over the NPCs of the camp
and the work sites (`docs/IDEAS.md` → Company audience: a number of quests, not a fixed list). This quest is one of them.

**Until P2 exists** the audience keeps its four quests and this one has no effect on it. `CompanyAudience`, its three memories
and `CompanyJoinDataTests` are **not** touched by this quest: adding it to today's all-required list would make it mandatory,
and hitting Tellier would lock the player out. What P2 must read is ready: `QuestFact_WolvesAtTheFarm_Completed` and
`DialogueFact_FarmReeve_Farmhand_Struck`.

---

## NPC Involvement

Line length limit: 300 characters per node. No em-dashes in dialogue.

```
npcs:
  - npc: FarmReeve (Reeve Tellier, npc-016)
    exists: true
    folder: Assets/_Game/Data/NPCs/FarmReeve/

    memories:
      - asset: Mem_FarmReeve_Wolves
        unlock:     [WorldFact_Arrival_Done]
        invalidate: [DialogueFact_FarmReeve_Wolves_Accepted, DialogueFact_FarmReeve_Wolves_Reported]   # Reported too: the paying fact closes every topic that sets it
        dialogue_topic: Wolves   # "Something wrong on the farm?"
        dialogue:
          - NPC (Text): "Wrong? There are wolves denning at the edge of my barley, that's what's wrong. Anywhere else a wolf sees a man and runs. Here they lie on their hill and watch us work, as if they knew nobody would ever do a thing about it."
          - NPC (Text_2): "The other night they trod down my east fence and took a calf. I had nine. I've had to write eight in the book every evening since, and every evening I look up at that hill while I write it."
          - NPC (Text_3): "The guards say wolves aren't in their orders. The hunters I've written to twice, without a word back. And the Warden has a quarry, a fort and a ledger to mind, so he's no time to count calves with me."
          - NPC (Choice): "I can't order anyone up there, you understand. It isn't farm work. But if somebody were to do something about those wolves, I would be really grateful. Really grateful. He wouldn't lose by it."
          - Player: "I'll see to your wolves."  → Text_Accept  [sets: DialogueFact_FarmReeve_Wolves_Accepted]  [requires: Mem_FarmReeve_GateWolvesAlive]
          - Player: "I've seen your calf. It's dead. I'll see to the wolves."  → Text_CalfSeen  [sets: DialogueFact_FarmReeve_Wolves_Accepted]  [requires: Mem_FarmReeve_GateCalfSeen]
          - Player: "They're already dead, both of them."  → Text_AlreadyDead  [sets: DialogueFact_FarmReeve_Wolves_Accepted + extraFacts DialogueFact_FarmReeve_Wolves_Reported]  [requires: Mem_FarmReeve_GateWolvesDead]
          - Player: "Not my problem."  → END
          - NPC (Accept): "I didn't ask you to, I want that understood. I only said I'd be grateful. There are two of them. Start from the broken fence on the east side of the barley and follow the drag mark. And walk round the strips, not across them, they're sown."
          # Accept → Text_Letters
          - NPC (CalfSeen): "Dead. I expected that. Then it stays at eight, and I can close the line in my book. You know where they den, so I needn't tell you. And I didn't ask you to go back, mind. I only said I'd be grateful."
          # CalfSeen → Text_Letters
          - NPC (Letters): "And if your work takes you up to the hunting camp, you might ask Esteban Ibarra whether he had my letters. Both of them. I kept copies."
          - NPC (AlreadyDead): "Both? Before I'd so much as mentioned it? That's irregular. I've no column for work done before it was wanted. I shall have to put it under today."
          # AlreadyDead → Text_FarmReeve_WolvesReport (the shared payment lines below)

      - asset: Mem_FarmReeve_GateWolvesAlive   # gate memory, no start dialogue
        unlock:     []
        invalidate: [QuestFact_WolvesAtTheFarm_Step0]

      - asset: Mem_FarmReeve_GateWolvesDead    # gate memory: gates the early answer and the ordinary report
        unlock:     [QuestFact_WolvesAtTheFarm_Step0]
        invalidate: [DialogueFact_FarmReeve_Farmhand_Struck]

      - asset: Mem_FarmReeve_GateWolvesDeadStruck   # gate memory: the report after hitting him
        unlock:     [QuestFact_WolvesAtTheFarm_Step0, DialogueFact_FarmReeve_Farmhand_Struck]
        invalidate: []

      - asset: Mem_FarmReeve_GateCalfSeen      # gate memory, closed once both wolves are dead
        unlock:     [WorldFact_WolfMeadow_CalfSeen]
        invalidate: [QuestFact_WolvesAtTheFarm_Step0]

      - asset: Mem_FarmReeve_WolvesReport
        unlock:     [QuestFact_WolvesAtTheFarm_Started]
        invalidate: [DialogueFact_FarmReeve_Wolves_Reported, QuestFact_WolvesAtTheFarm_Failed]
        dialogue_topic: WolvesReport   # "About those wolves."   shunnedAccess QuestInProgress, shunnedQuest Quest_WolvesAtTheFarm
        dialogue:
          - NPC (Choice): "Well? I lie awake listening for them, and then I count the calves again, since I'm up."
          - Player: "They're dead, both of them."  → Text_FarmReeve_WolvesReport  [sets: DialogueFact_FarmReeve_Wolves_Reported]  [requires: Mem_FarmReeve_GateWolvesDead]
          - Player: "They're dead, both of them."  → Text_ReportStruck  [sets: DialogueFact_FarmReeve_Wolves_Reported]  [requires: Mem_FarmReeve_GateWolvesDeadStruck]
          - Player: "Not yet."  → END
          - NPC (Report): "Both of them. Then that's a line I can close. Fifteen a head, that's thirty, and two loaves from the farm's own flour. You'll want to count it. No? I would."
          - NPC (Report_2): "I said I'd be grateful, and I am. I'll go further. I'll put your name in front of the Warden, as somebody who finishes a thing without being asked twice. He reads what I send him. In his own time, but he reads it."
          - NPC (ReportStruck): "Then here's your thirty, and two loaves. I said he wouldn't lose by it, and I pay what I owe, even with my jaw the way it is. But I had a letter half written to the Warden with your name in it, and it's gone in the stove."

      - asset: Mem_FarmReeve_Farmhand          # optional; stays available after the quest is completed
        unlock:     [QuestFact_WolvesAtTheFarm_Started, WorldFact_WolfMeadow_FarmhandFound]
        invalidate: [DialogueFact_FarmReeve_Farmhand_Admitted]
        dialogue_topic: Farmhand   # "There's a dead man in the wolves' den."
        dialogue:
          - NPC (Choice): "A dead man. In work clothes, I suppose. No, don't describe him to me, it makes no difference to the entry. What is it you want to know?"
          - Player: "What was he doing out there?"  → Text_Farmhand  [sets: DialogueFact_FarmReeve_Farmhand_Admitted]
          - Player: "Nothing. I thought you should know."  → END   # sets nothing: he can still be asked later
          - NPC (Text): "I may have hinted to one of the field hands that something ought to be done. Hinted, I say. I never told him to go. I said that if somebody were to see to those wolves I'd be really grateful, and that he wouldn't lose by it."
          - NPC (Choice_2): "He seems to have taken it for a promise. People hear what they like to hear, and I can't be held to account for that."
          - Player: "That's what you said to me."  → Choice_3
          - Player: "Why has nobody gone to look for him?"  → Text_NoSearch
          - NPC (Choice_3): "So I did. It's a perfectly good sentence, and I see no reason to write a new one each time. And you came back alive, so I can't see the harm in it."
          - Player: "Why has nobody gone to look for him?"  → Text_NoSearch   # the only answer: everyone hears the whole story
          - NPC (NoSearch): "Look for him with whom? If I send a second man and he dies as well, I'm two short. Hands wear out or wander off, and the week after there's a new one off the cart. The work gets done all the same."
          - NPC (Choice_4): "A worker I can replace. A calf I have to account for."
          - Player: "You did to him what you did to me. You deserve your face bashed in."  → END, closesDialogue  [sets: DialogueFact_FarmReeve_Farmhand_Struck]  [signal: Signal_Farmhand_Strike → fist fight, P1]
          - Player: "I've heard enough."  → END

      - asset: Mem_FarmReeve_WolvesAfter       # repeatable
        unlock:     [QuestFact_WolvesAtTheFarm_Completed]
        invalidate: [DialogueFact_FarmReeve_Farmhand_Struck]
        dialogue_topic: WolvesAfter   # "How are the calves?"
        dialogue:
          - NPC: "Eight last night and eight this morning. I counted a third time, for the pleasure of it. The east fence is still down, so I've put that next on the list."

      - asset: Mem_FarmReeve_WolvesAfter_Struck   # repeatable
        unlock:     [QuestFact_WolvesAtTheFarm_Completed, DialogueFact_FarmReeve_Farmhand_Struck]
        invalidate: []
        dialogue_topic: WolvesAfter   # "How are the calves?"
        dialogue:
          - NPC: "Eight. And I'll thank you to ask me from over there, out of arm's reach. I've written that down as well, with the date."

  - npc: BarnGuard (Otto Vogel, npc-017)
    exists: true
    folder: Assets/_Game/Data/NPCs/BarnGuard/

    memories:
      - asset: Mem_BarnGuard_Wolves            # repeatable while the quest runs, by day
        unlock:     [QuestFact_WolvesAtTheFarm_Started]
        invalidate: [QuestFact_WolvesAtTheFarm_Completed, QuestFact_WolvesAtTheFarm_Failed, HourWindowFact_Night_00_03, WorldFact_TitheBarn_ThiefCaught, DialogueFact_FarmReeve_Shortfall_ReportedGuard]
        dialogue_topic: Wolves   # "Can't the guards do something about the wolves?"
        dialogue:
          - NPC: "Wolves? They live on the far side of the fence, friend, and I'm paid to watch this side of it. If one comes up the road and asks to be let in, I'll turn it away, you have my word. Anything past that is between Tellier and the wolves."

  - npc: LeadHunter (Esteban Ibarra, npc-010)
    exists: true
    folder: Assets/_Game/Data/NPCs/LeadHunter/

    memories:
      - asset: Mem_LeadHunter_Wolves           # repeatable until both wolves are dead
        unlock:     [QuestFact_WolvesAtTheFarm_Started]
        invalidate: [QuestFact_WolvesAtTheFarm_Step0, QuestFact_WolvesAtTheFarm_Failed]
        dialogue_topic: Wolves   # "Tellier says he's had no word from your hunters."
        dialogue:
          - NPC (Text): "He wrote twice, and the second letter was the first one again with the sums corrected. I should have answered, but all I could have told him was no."
          - NPC (Choice): "I've a whole region to cover, and only a handful of men who can hunt a wolf. The rest can skin a deer, once somebody else has killed it. So Tellier has to wait, like everybody else."
          - Player: "Any advice for someone who'd go anyway?"  → Text_Advice
          - Player: "I'll manage."  → END
          - NPC (Advice): "Don't cross the open straw, they'll have you in sight the whole way. Go round by the cave side, if you can stomach the spiders, and over the hill. You'll come down above the den. And there are two, so never let one get behind you while you look at the other."

  - npc: FieldHand (Pim, npc-018)
    exists: true
    folder: Assets/_Game/Data/NPCs/FieldHand/

    memories:
      - asset: Mem_FieldHand_WolvesAfter       # repeatable
        unlock:     [QuestFact_WolvesAtTheFarm_Completed]
        invalidate: [DialogueFact_FarmReeve_Shortfall_BlamedPim]
        dialogue_topic: WolvesAfter   # "The wolves are gone, Pim."
        dialogue:
          - NPC: "I know. I slept right through it. Klaas would have been glad. He went up there after the calf, because he thought the reeve would thank him for it. He never came back, and there's a new man in his place already. He snores. Klaas didn't."

  - npc: BarnWorker (Gerrit, npc-019)
    exists: true
    folder: Assets/_Game/Data/NPCs/BarnWorker/

    memories:
      - asset: Mem_BarnWorker_WolvesAfter      # repeatable
        unlock:     [QuestFact_WolvesAtTheFarm_Completed]
        invalidate: []
        dialogue_topic: WolvesAfter   # "The wolves are dead."
        dialogue:
          - NPC: "So I hear. That's two wolves, one calf and one man. Think about it: which of those isn't in the reeve's book? Tellier's the third reeve I've worked for, and none of them ever wrote down a dead worker's name."
```

**Klaas** is only a name in Pim's line: no NPC, no glossary entry. Tellier never says it.

---

## Rewards

```
rewards:
  onStart: null
  onStepCompleted: null       # the wolves already pay their own kill XP and loot (1 pelt, 2 raw meat each)

  onCompleted:                # one outcome only, so one reward on IsCompleted (V20 clear)
    xp: 100
    lp: 0
    gold: 30
    stats: []
    items: [{item: Item_Bread, count: 2}]

  onFailed: null
```

Tellier's word for the player is the quest's completion itself (see Company audience): no faction act. Hitting him keeps the full
reward and loses his word.

---

## The fight with Tellier

- **Fists, one against one** (`useFists: true, solo: true`, as in the arena). Two humans who aren't hostile can only knock each
  other out, so nobody dies unless the player executes him afterwards, which is a murder with its usual consequences.
- **Nobody joins:** a solo fight is skipped by the defence and assist scans, so guards and workers stay out on both sides. It
  gathers no crowd either.
- **Losing:** Tellier takes some of the player's gold, as after any lost brawl. **Winning:** the usual one-time knockout XP.
- Either way the quest stops counting for the audience: the fact is set by the words, not by the result. No Company standing
  change, no fine.

---

## Scene work (StartingTown)

Hand-owned root `Quests/WolvesAtTheFarm`, two `WorldFactTrigger`s (child trigger box on Ignore Raycast, no gate, nothing blocks the
player, not in the NavMesh bake):

| Object | Around | Box | Sets |
|---|---|---|---|
| `FarmhandTrigger` | the den's chamber, `Body` (93.35, −133.65) at y 5 | the chamber only, under the hill: never set from the ground above it | `WorldFact_WolfMeadow_FarmhandFound` |
| `CalfTrigger` | `Calf` (83.25, −128.35), on the shelf at y ≈ 5 | about 5 × 5 m, 3 m high | `WorldFact_WolfMeadow_CalfSeen` |

The calf is recognised from about 4 m, so keep its box that small. Nothing is added to the calf or the pack; the body's search box is `Quests/WolvesAtTheFarm/FarmhandBody`. If a
piece is moved by hand, its trigger must be moved too: add a line to `Scenes/STARTING_TOWN.md` → Hand-owned in the meadow.

---

## Edge cases

| Situation | Result |
|---|---|
| Both wolves dead before the offer | "They're already dead" replaces the two accept lines. Starts and completes at once, full reward, every outcome text shown |
| One wolf dead before the offer | Normal offer. The Journal already shows the first kill |
| Calf seen, wolves alive | Both "I'll see to your wolves." and the calf answer show |
| Body found before the offer | The note shows once the quest starts, and Tellier's farmhand topic opens then |
| Body found after the report | The farmhand topic still opens (Started stays true) |
| Body found in a save made when it lay on the trail | The fact and the note stay; the body in the den and its loot are there to be found |
| Body never found | Pim's aftermath line is the late hint that a man went up there |
| Pelts sold or left behind | Irrelevant |
| A wolf killed by someone else | Counts (the KilledFact is set anyway); only the kill XP depends on credit |
| Tellier hit before the report | The report still works, with its own answer and full pay. Doesn't count towards the audience |
| Tellier hit after the report | Quest stays completed, but stops counting. An offer Brossard has already made should stay open (rule for P2) |
| Tellier hit by a player who is already a Runner | Only the fight and Tellier's lines. Membership is not touched |
| Tellier knocked out in any other brawl | Nothing here changes: only the confrontation costs the credit |
| "I've heard enough." picked | The topic is closed, and so is the chance to hit him over it |
| Tellier dies before the report | Quest failed. No effect on the audience from this quest (`TitheBarnShortfall` has its own rule) |
| Tellier dies before the offer | The quest can't be taken |
| Vogel reported, caught, or 00–03 | His wolf topic is hidden |
| Pim blamed for the grain | His aftermath is hidden; Gerrit's stays |

## Known limits

- **Tellier's promise has no effect until P2.** He says he'll put the player's name before the Warden, which is only a line until
  the audience counts quests.
- **Notes raise no toast.** Finding the body only adds a Journal entry; the new Tellier topic is the player's to discover.
- **Esteban's tip** is written from the map (second way in, past the cairn, spider outside the cave mouth). Whether it helps
  in the fight is not tested.

---

## Implementation Checklist

- [x] `DialogueBrawl` (P1, built) on Tellier's scene instance, wired to `Signal_Farmhand_Strike` and `OnDialogueSignal`, fists and solo on
- [x] Facts created in `Data/Facts/`: 4 `DialogueFact`, 2 `WorldFact`, 4 `QuestFact`
- [x] `Data/Quests/WolvesAtTheFarm/Quest_WolvesAtTheFarm` created (`giver` Reeve Tellier, 3 notes) and registered (`QuestEventsManager`, `QuestLogUI`)
- [x] Dialogue: `FarmReeve/Dialogues/Wolves/`, `WolvesReport/`, `Farmhand/`, `WolvesAfter/`; `BarnGuard/Dialogues/Wolves/`;
      `LeadHunter/Dialogues/Wolves/`; `FieldHand/Dialogues/WolvesAfter/`; `BarnWorker/Dialogues/WolvesAfter/`
- [x] Memories: 9 for Tellier (4 of them gates), 1 each for Vogel, Esteban, Pim and Gerrit
- [x] `Data/Rewards/PlayerReward_WolvesAtTheFarm_Completed` (100 XP, 30 gold, 2 bread)
- [x] Company audience: nothing to change here (P2)
- [x] Scene: `Quests/WolvesAtTheFarm` root with the two triggers
- [x] Docs: `world-index.md`, `STARTING_TOWN.md`, and the Quest Role section of the five NPC `CLAUDE.md` files
- [x] `quest_report WolvesAtTheFarm` and `quest_report audit` show no new Error / Warning
- [x] Play test (StartingTown, After Arrival; dialogue, wolf kills and the player's blows driven by script): normal route, both
      early answers, both triggers, the farmhand topic before and after the report, Tellier hit before the report (lost and won)
      and after it, Tellier's death failing the quest. Vogel, 12 m away, stayed out
- [ ] Not played: walking the trail and fighting the wolves by hand, saving during the fight with Tellier, how the Journal
      page reads on screen

- [x] Added by `LeftInTheMeadow` (2026-12-24): in Tellier's `Farmhand` topic, "You said the same thing to Pim.", for a player who heard Pim (`Mem_FarmReeve_GateHeardPim`). Not played
