# Quest Spec — SealedPassage

> Template version: 1.1
> Status: `implemented` — 2026-11-18: quest data (Part A), the door route (Part B1, `spec-sealed-passage-door-route`), the goat-track route (Part B2, `spec-sealed-passage-goat-track`) the report rework (truth / lie / latch, `spec-sealed-passage-report-rework`) and Luc's ring, the goat-track drop and the found-him-first row (`spec-sealed-passage-odo-ring-drop`).
> Spec path: `docs/World/Quests/SealedPassage.md`
> World id: quest-002 (The Sealed Passage) · area-002 Stone Quarry · giver npc-009 Stefan
> Design with `/quests:design`, build with `/quests:implement SealedPassage`, check with `/quests:audit SealedPassage`.

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `SealedPassage` |
| `title` | The Sealed Passage |
| `description` | The Company sealed the crack in the quarry's south face with a locked door overnight, without warning. Stefan believes his lad Luc slipped in the night before and was walled in. The lock is simple, and Krantz keeps the key in his hut. There is also an old goat track over the rock from the wilderness, but nobody goes out there. Get inside and find out what became of Luc. |

---

## Story

Last season the south-face crew broke into a crack wide enough for a man, with open rock behind it. Krantz started a
new cut in there with a few skilled, trusted cutters; the rest of the workers were told to keep clear (not formally
forbidden, just "not for the likes of us"). Workers said you could hear something through the crack at night, slow,
like breathing. Luc, a young worker Stefan has looked after since they came off the same cart, was drawn to it. The
quarry night watch is one sleepy guard by a brazier, so Luc slipped in one night. The next morning a Company door
with an iron lock closed the crack, put up overnight, and Luc's bedroll was cold. The hand-picked cutters were
"moved up to the fort", and Stefan has never seen one of them since (unanswered hook).

Beyond the door: the abandoned new cut (Company layer per `Assets/_Game/Art/Environment/ANCIENT_CIVILIZATION.md`:
timber scaffolding, a few left tools, painted survey numbers on the ancient stone; the ancient stone itself is never
cut), then the Ruins 2 ring. Luc sits against the ancient stone, facing it, with no mark on him. He never tried the
door. Nothing answers what happened here (canon: the ruins never explain themselves; the survivors' warnings elsewhere are the exception, and the
cutters fell ill in there: `docs/World/Story/story-spine.md`, 2026-12-29).

The cleft stays sealed for the world: `WorldFact_QuarryPassageOpened` is no longer part of this quest and is kept
for a later Company event (e.g. the Company reopening the cut).

---

## Facts

Who sets each type: `Assets/_Game/Data/Facts/CLAUDE.md`.

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| `DialogueFact_QuarryWorker_Friendly` | `DialogueFact` | Stefan's opener, choice "Any advice for a newcomer?" |
| `DialogueFact_QuarryWorker_Rude` | `DialogueFact` | Stefan's opener, choice "Mind your own business, old man." |
| `DialogueFact_QuarryWorker_PassageAccepted` | `DialogueFact` | "The south face", choice "I'll find out what happened to him." |
| `DialogueFact_QuarryWorker_ReportToken` | `DialogueFact` | "I found Luc", ring choice (`requiredItem` = `Armor_Odo_Ring`, `giveToNpc`: it goes into Stefan's inventory, even when worn) |
| `DialogueFact_QuarryWorker_ReportTold` | `DialogueFact` | "I found Luc" → truth, "I couldn't bring anything back." |
| `DialogueFact_QuarryWorker_ReportLied` | `DialogueFact` | "I found Luc", the kind lie "He got out. He's up at the fort with the other cutters." (read by the Report invalidation, the quest's completed part, its reward and `Mem_QuarryWorker_After_Lied`; nothing in the world reacts to the lie yet, kept for a later beat) |
| `DialogueFact_QuarryWorker_ReportLatch` | `DialogueFact` | "I found Luc" → truth, "The door opens from the inside." (hides the line once said) |
| `WorldFact_SealedPassage_Unlatched` | `WorldFact` | `DoorLatch._unlatchedFact` on the cleft door's `InsideLatch`: the player lifted it from the inside |
| `WorldFact_SealedPassage_RingEntered` | `WorldFact` | **New setter:** a reach trigger inside the sealed area, past both the door and the goat track's descent |
| `WorldFact_SealedPassage_TokenTaken` | `WorldFact` | `ContainerTakeFact` on Luc's remains (existing setter, HiddenStash pattern); the name predates the ring |
| `KilledFact_QuarryWorker` | `KilledFact` | Stefan's scene `PersistentID` (`Game/World/Generate Missing KilledFacts`); same asset on `NPC_QuarryWorker._killedFact` |
| `CountFact_SealedPassage_Told_1` | `CountFact` | 1 of `_ReportToken` / `_ReportTold` / `_ReportLied` (last step) |
| `QuestFact_SealedPassage_Started` | `QuestFact` | computed — IsStarted |
| `QuestFact_SealedPassage_Completed` | `QuestFact` | computed — IsCompleted |
| `QuestFact_SealedPassage_Step0` | `QuestFact` | computed — step 0 completed (read by `PlayerReward_SealedPassage_Step0`) |

### Already exists (reference only)

| Asset name | Type | Where it lives |
|---|---|---|
| `WorldFact_Arrival_Done` | `WorldFact` | `Assets/_Game/Data/Facts/` (set by `ArrivalSequence`) |
| `Skill_Begginer_Lockpicking` | skill (not a fact) | `Assets/_Game/Data/Skills/Lockpicking/` — required by the door's `Lockable` |

---

## Quest Conditions

```
startPart:
  fact:  DialogueFact_QuarryWorker_PassageAccepted
  entry: "Stefan's lad Luc slipped through the crack in the quarry's south face the night before the Company sealed it with a door. Stefan wants to know what became of him."

completedParts:     # ANY true → completed
  - fact:  DialogueFact_QuarryWorker_ReportToken
    entry: "I gave Luc's ring to Stefan. At least he knows now."
  - fact:  DialogueFact_QuarryWorker_ReportTold
    entry: "I told Stefan what I found beyond the door."
  - fact:  DialogueFact_QuarryWorker_ReportLied
    entry: "I told Stefan that Luc got out and went up to the fort. He wanted to believe it."

failedParts:        # ANY true → failed
  - fact:  KilledFact_QuarryWorker
    entry: "Stefan is dead. There is no one left to tell."
```

---

## Steps

```
steps:
  - title: "Past the sealed crack"
    description: "The crack is in the quarry's south face, shut behind a Company door. I could pick its lock, or take the key from Krantz's hut, the shed standing alone on the quarry floor. Or I could brave the old goat track: it starts at a pile of stones in the forest, east of the quarry."
    parts:
      - fact:  WorldFact_SealedPassage_RingEntered
        entry: "I made it past the sealed crack."

  - title: "Find Luc"
    description: "Search the new cut and the old stones beyond it for Luc. If he left anything behind, bring it back to Stefan."
    parts:
      - fact:  WorldFact_SealedPassage_TokenTaken
        entry: "I found Luc, and took the ring from his hand. Now I have to tell Stefan."

  - title: "Tell Stefan"
    description: "Tell Stefan what became of Luc. He works at the quarry from six in the morning to nine at night, then stands at the fire in the Wretches' Corner until eleven."
    parts:
      - fact:  CountFact_SealedPassage_Told_1      # any of the three reports; hand-in step, no entry
        entry: ""
```

The report is the completion itself. The last step reads a `CountFact` (1 of the three reports), so NEXT still says where to go once Luc is found.

---

## Routes past the seal (any one works)

| Route | Requirement | Risk |
|---|---|---|
| **Pick the door** | `Skill_Begginer_Lockpicking` + 1 `Item_Lockpick` (existing `LockpickRules` gate) | Door owned by Krantz (`Ownership`): a witnessed pick is a crime |
| **Krantz's key** | `Item_Key_QuarrySouthDoor`, an owned pickup in Krantz's hut | Taking it while seen is a theft |
| **Goat track** | None — a steep path from the forest edge south-east of the quarry, over the ring's rim and down into it on foot | A small group of existing hostile creatures along the track |

---

## Quest Dependencies

```
reads:
  - WorldFact_Arrival_Done: Stefan only talks after the arrival (event-001)
read_by:
  - Mem_QuarryWorker_Waiting: unlocks on QuestFact_SealedPassage_Started
  - Mem_QuarryWorker_After_{Token,Told,Lied}: each unlocks on its report fact
  - Hobb's thanks (his talk opener) and CountFact_Favours_2 / _4: read QuestFact_SealedPassage_Completed, any ending (quest_report doesn't list these readers)
```

---

## NPC Involvement

Voice for Stefan: **campfire storyteller** — plain and unhurried, long sentences joined with "and" / "so", work
vocabulary (benches, tally, cart, sledge), dry understatement, "the lads", "mind you". No ellipses or stage pauses.
See the Voice section of `Assets/_Game/Data/NPCs/DIALOGUE.md`. Nodes over 300 characters are split at a sentence
boundary during implementation.

```
npcs:
  - npc: QuarryWorker (Stefan, npc-009)
    exists: false            # /NPC:create
    folder: Assets/_Game/Data/NPCs/QuarryWorker/
    identity_notes: >
      Stefan, quarryman in his 40s, two years in the camp. Worn, patient, stubborn, dry humour. Has looked after Luc,
      a young worker, since they came off the same cart. No faction (worker). Works the quarry floor by day, sleeps
      in the tent camp. Voice: campfire storyteller (above). Calls the player "friend" once he warms up.

    memories:
      - asset: Mem_QuarryWorker_Greeting         # greeting opener (DIALOGUE.md pattern)
        unlock:     [WorldFact_Arrival_Done]
        invalidate: [DialogueFact_QuarryWorker_Friendly, DialogueFact_QuarryWorker_Rude]
        dialogue_topic: Greeting                  # label: "You look like you've been here a while."
        dialogue:
          - NPC: "Long enough that the dust doesn't wash out any more. You're one of the new ones off the last cart, I'd guess. You've got that look, like you're still waiting for someone to tell you it was all a mistake."
          - Player: "Any advice for a newcomer?"  → NPC: "Make your tally every day, don't argue with the guards, and don't borrow money from anyone here, however friendly they are about it. That's what I've learned in two years." END  [sets: DialogueFact_QuarryWorker_Friendly]
          - Player: "Mind your own business, old man."  → NPC: "Fair enough. I'll leave you alone, then." END  [sets: DialogueFact_QuarryWorker_Rude]
          - Player: "I have to go."  → END  (no fact: opener stays available)

      - asset: Mem_QuarryWorker_SouthFace
        unlock:     [WorldFact_Arrival_Done, DialogueFact_QuarryWorker_Friendly]
        invalidate: [DialogueFact_QuarryWorker_PassageAccepted, DialogueFact_QuarryWorker_Rude]
        dialogue_topic: SouthFace                 # label: "What's behind that door in the south face?"
        dialogue:
          - NPC: "So you've seen it. Everybody has, and nobody talks about it. The Company put that door up in one night, and it's safer not to ask Krantz why."
          - NPC: "Last season the lads on the south face broke into a crack wide enough for a man, and the rock opens up behind it. So Krantz starts a new cut in there. Not with the likes of us, mind you. He took his best cutters, men he trusts, and told the rest of us to stay at our own benches."
          - NPC: "Luc, the lad I've looked after since we came off the same cart, couldn't leave it alone. He swore you could hear something through that crack at night, slow, like breathing. I told him it was the wind in the rock. He didn't believe me, and I'm not sure I did either."
          - NPC: "There's one guard on the quarry at night, and he falls asleep before his fire does. Then one morning Luc's bedroll was cold, and there was a door over the crack, Company timber with an iron lock. They'd put it up while we slept."
          - NPC (choice prompt): "He went in the night before, I'm sure of it, and they shut him in. I can't go and look myself. If Krantz catches me near that door I'll be hauling till I drop, and I'm too old to run from his guards."
          - Player: "What happened to the men who worked in there?"  → NPC: "Gone up to the fort, they told us. Lighter work, cleaning and mending. Funny thing, though: I carry stone up to that fort every week, and I've never once seen any of them up there." → back to the choice
          - Player: "How would I get in?"  → NPC: "The lock's nothing special. Anyone who's been taught to use a lockpick could open it. Or there's Krantz's key. He leaves it lying about in his hut, down on the quarry floor." → NPC: "There's the old goat track over the rock from the wilderness side too, but I wouldn't. Things out there have eaten better men than us." → back to the choice
          - Player: "I'll find out what happened to him."  → NPC: "You'd do that for a stranger? Then I owe you, friend, and I don't forget what I owe. Whatever you find in there, good or bad, come and tell me. Not knowing is the worst of it." END  [sets: DialogueFact_QuarryWorker_PassageAccepted]
          - Player: "Not my business."  → NPC: "No, it isn't. That's what everybody here tells me." END  (no fact: topic stays)
          - Player [requiredMemory: Mem_QuarryWorker_FoundFirst]: "I've been behind that door already. I found him."  [sets: DialogueFact_QuarryWorker_PassageAccepted]
              → NPC: "You've been in? Before I'd even asked? Then you know more than I do, friend, and I've waited long enough." → Choice_QuarryWorker_Report (the report below, ring row included)

      - asset: Mem_QuarryWorker_Waiting           # repeatable reminder
        unlock:     [QuestFact_SealedPassage_Started]
        invalidate: [WorldFact_SealedPassage_TokenTaken]
        dialogue_topic: Waiting                   # label: "About Luc."
        dialogue:
          - NPC: "Any luck? No, I can see it on you. Pick the lock if you've the skill, or lift Krantz's key from his hut while he's out on the floor. And if you go round by the goat track, take a proper weapon. I mean it." END

      - asset: Mem_QuarryWorker_Report
        unlock:     [WorldFact_SealedPassage_TokenTaken, QuestFact_SealedPassage_Started]
        invalidate: [DialogueFact_QuarryWorker_ReportToken, DialogueFact_QuarryWorker_ReportTold, DialogueFact_QuarryWorker_ReportLied]
        dialogue_topic: Report                    # label: "I found Luc."
        dialogue:
          - NPC (choice prompt): "You found him? Then tell me straight. I've had enough of people being kind to me with half the story."
          - Player: "He's dead. He sat against the old stones, facing them, without a mark on him."
              → NPC (choice prompt, Choice_QuarryWorker_Report_Truth): "Dead, then. I knew it the morning I saw that door, and it still lands like a dropped block. Facing the stones, like he was waiting on something. Go on, friend, tell me the rest."
              - Player [requiredMemory: Mem_QuarryWorker_KnowsLatch]: "The door opens from the inside. He could have walked out."  [sets: DialogueFact_QuarryWorker_ReportLatch]
                  → NPC: "Opens from the inside? Then nobody shut him in at all. He sat there with the way out at his back and stayed. I've been angry at the Company for a month, friend, and now I don't know who to be angry at."
                  → NPC (choice prompt, Choice_QuarryWorker_Report_Rest): "Well. That's one more thing to lie awake over. Go on, then, friend, was there anything of his left to bring back?" → the ring / nothing rows below
              - Player: "Here. His ring."  [requiredItem: Armor_Odo_Ring, giveToNpc (into Stefan's inventory; a worn ring is unequipped), hideWhenMissing]
                  → NPC: "That's his ring. His grandfather's, he said, and he never once took it off, swore it kept the rock off his head. Didn't keep much off in the end, did it?"
                  → NPC: "I'll wear it for him, somebody should. Here, take this, friend. It's not much, but I'd rather it went to you than to Krantz's ledger." END  [sets: DialogueFact_QuarryWorker_ReportToken]
              - Player: "I couldn't bring anything back."
                  → NPC: "What was he listening to in there, that he'd sit and wait like that? Don't answer, I don't think I want to know. At least I know where he is now, and that's more than the Company ever gave me." END  [sets: DialogueFact_QuarryWorker_ReportTold]
          - Player: "He got out. He's up at the fort with the other cutters."
              → NPC: "Up at the fort, with the lads I never see when I carry stone up there. Well, I'll look harder next week, then. Thank you for telling me, friend." END  [sets: DialogueFact_QuarryWorker_ReportLied]

      - asset: Mem_QuarryWorker_FoundFirst        # gate-only (no topic): the SouthFace "I found him already" row
        unlock:     [WorldFact_SealedPassage_TokenTaken]
        invalidate: [DialogueFact_QuarryWorker_PassageAccepted]

      - asset: Mem_QuarryWorker_KnowsLatch        # gate-only (no topic)
        unlock:     [WorldFact_SealedPassage_Unlatched]
        invalidate: [DialogueFact_QuarryWorker_ReportLatch]

      # One repeatable After topic per ending, label "How are you holding up?"
      - asset: Mem_QuarryWorker_After_Token
        unlock: [DialogueFact_QuarryWorker_ReportToken]
        dialogue:
          - NPC: "I wear his ring on my little finger, it's the only one it fits. Some days I cut a few blocks more than my tally, and I tell myself those are his." END
      - asset: Mem_QuarryWorker_After_Told
        unlock: [DialogueFact_QuarryWorker_ReportTold]
        dialogue:
          - NPC: "Cutting my tally, same as always. Some nights I still hear it through the rock, that slow breathing, and I lie there and tell myself it's the wind. I'm getting better at believing it." END
      - asset: Mem_QuarryWorker_After_Lied
        unlock: [DialogueFact_QuarryWorker_ReportLied]
        invalidate: [DialogueFact_TentMate_Fort_Accepted]   # from BetterWorkBetterFood on, Fort_Lied takes over: he has been to the fort
        dialogue:
          - NPC: "I keep thinking of him up at the fort, eating better than the rest of us. Thank you for that, friend. I've not had a load to carry up since you told me, but next time I do, I'll ask around for him." END

  - npc: QuarryOverseer (Overseer Krantz, npc-014)
    exists: true
    folder: Assets/_Game/Data/NPCs/QuarryOverseer/
    role: owns the door (`Ownership`) and his hut's key pickup. His Warden's-notice line (`Text_QuarryOverseer_Notice_3`)
      calls the door "Company business" and never denies the cut was worked.
```

Note: a rude answer in the opener closes Stefan's south-face topic for good, so the quest can be missed
(Consequence pillar). Intended.

---

## World Set-up (implemented with the quest)

- **Door in the cleft** — replace the `CleftBlocker` `Seal` with a planks-and-rubble wall holding a locked Company door:
  `DoorInteractable` + `Lockable` (`_requiredSkill` = `Skill_Begginer_Lockpicking`, new `_keyItem` =
  `Item_Key_QuarrySouthDoor`) + `Ownership` (Krantz) + `SaveableObject`. From the inside it opens without the lock
  check (no trap). Keep the seal's `FactRemovedObject` / `WorldFact_QuarryPassageOpened` wiring and the fact asset
  for a later Company event. Keep the NavMesh closed while the door is shut, as the carving obstacle does today.
- **Key support (new code)** — `Lockable._keyItem`: a player holding the key opens the lock with no skill and no
  lockpick (resolved in `DoorSystem` and `ContainerSystem`, `LockpickRules` extended and tested).
- **`Item_Key_QuarrySouthDoor`** — new quest-flagged key item (placeholder icon), owned pickup in **Krantz's hut**, a new
  small overseer's shed on the quarry floor near his sledge spot (`WorkSiteManagers/QuarryOverseer_Spot`).
- **Goat track** — steep but walkable path from the forest edge south-east of the quarry, over the ring's rim onto a
  ledge, then a drop through the gap in the invisible `Quarry/RuinsRing` colliders into a pit on the ring's
  floor. The drop is **one-way** since 2026-12-26: the player slides off ground too steep to walk, so the pit's face can't
  be climbed back, and the way out is the cleft door's `InsideLatch` (no key or skill needed). The invisible
  `DropBlockers` stay removed (2026-11-19). A small group of existing hostile creatures along it.
- **Ring-entry trigger (new setter)** — a trigger volume that sets `WorldFact_SealedPassage_RingEntered` when the player
  enters (reuse an existing fact-setting trigger if one exists; otherwise a small `WorldFactTrigger`).
- **The new cut** — Company layer dressing past the door: scaffolding, a few left tools, painted survey numbers.
- **Luc's remains** — a container at the foot of the ancient stone, seated and facing it, with `ContainerTakeFact` →
  `WorldFact_SealedPassage_TokenTaken`, `SaveableObject`. Contents: `Armor_Odo_Ring` and a few worthless belongings.
- **Luc's ring** — `Data/Items/Quest/Armor_Odo_Ring.asset` (`ArmorSO`, Ring1, +1 defense, buy 6 / sell 2, not a quest
  item; the old token asset converted in place, same GUID and `itemId`): a thin worn copper heirloom with LUC scratched
  inside, worth too little to rob. Model `Art/Items/OdoRing/` (Blender), icon `Art/UI/Items/Item_OdoRing_Icon.png`
  (Blender render), world prefab `Prefabs/Items/Armor_Odo_Ring.prefab`.

---

## Rewards

```
rewards:
  onStart: null

  onStepCompleted:
    - stepIndex: 0          # past the sealed crack
      xp: 50
      lp: 0
      gold: 0
      stats: []

  onCompleted: null         # rewards hang on the three report facts instead

  onFact:                   # PlayerRewardSO with FactType = Dialogue
    - fact: DialogueFact_QuarryWorker_ReportToken
      xp: 150
      gold: 10              # Stefan's "it's not much"
    - fact: DialogueFact_QuarryWorker_ReportTold
      xp: 150
      gold: 0
    - fact: DialogueFact_QuarryWorker_ReportLied
      xp: 150
      gold: 0

  onFailed: null
```

Scale reference: WardensErrand completion 100 XP, HiddenStash meal ending 100 XP.

---

## Player Flow

1. After the arrival, Stefan's opener ("You look like you've been here a while."). Friendly answer → "What's behind that
   door in the south face?" opens. Rude answer → Stefan's quest is closed for good.
2. Stefan tells the story; accepting sets `PassageAccepted` → quest starts; "About Luc." becomes his reminder.
3. The player gets past the seal by one of three routes (lockpick, Krantz's key, goat track) → `RingEntered` → step 0
   (+50 XP).
4. Through the abandoned new cut to Luc's remains → takes the ring → `TokenTaken` → step 1 done, "About Luc." closes,
   "I found Luc." opens.
5. Report: the truth, then the ring (into Stefan's inventory, +150 XP, +10 gold) or nothing (+150 XP), with "the door opens from
   the inside" as an extra row if the player left through the latch (after the goat-track drop, unless the door was already unlocked); or the kind lie (+150 XP,
   ring kept) → quest completed → the matching
   "How are you holding up?".

## Design Checks

- No soft-lock: the goat track is always open without skill or key; its drop is one-way (since 2026-12-26), and the door
  opens from inside with no key or skill, so that latch must always work.
- The ring can be worn, sold or dropped: a worn ring still shows the ring row; a sold one leaves "brought nothing back".
- Explored first: entering the ring and taking the ring before accepting sets `RingEntered` / `TokenTaken` anyway. Stefan's
  SouthFace then offers "I've been behind that door already. I found him.", which starts the quest (both steps already
  done) and goes straight into the report.
- Stefan dead before accepting: the quest never appears. Stefan dead after completion: `failedParts` would also be true —
  **verify `QuestSO` state priority during implementation**; if failed wins, gate the fail on "not completed".
- New setters required (V3 flags them until built): `RingEntered` trigger, and key support for the door.

---

## Implementation Checklist

**Part A — quest data (done 2026-11-18)**

- [x] Facts in `Assets/_Game/Data/Facts/`: `DialogueFact_QuarryWorker_Friendly` / `_Rude` / `_PassageAccepted` /
      `_ReportToken` / `_ReportTold`, `WorldFact_SealedPassage_RingEntered` / `_TokenTaken`,
      `QuestFact_SealedPassage_Started` / `_Completed` / `_Step0`
- [x] QuestSO — `Assets/_Game/Data/Quests/SealedPassage/Quest_SealedPassage.asset` (start, 2 steps, 2 completed parts; no failed part yet)
- [x] NPC data — `Assets/_Game/Data/NPCs/QuarryWorker/` (`NPC_QuarryWorker.asset` copied from Fabien: Neutral faction,
      base head, no relationship override; identity `CLAUDE.md`), `docs/World/NPCs/npc-009-quarry-worker.md`
- [x] Dialogue chains — `Data/NPCs/QuarryWorker/Dialogues/{Greeting,SouthFace,Waiting,Report,After}/`
- [x] Memories — `Data/NPCs/QuarryWorker/Memories/Mem_QuarryWorker_{Greeting,SouthFace,Waiting,Report,After}.asset` (5 synced to `NPCEntity.memories`)
- [x] Items — `Assets/_Game/Data/Items/Quest/Item_Key_QuarrySouthDoor.asset`, `Item_Odo_TallyToken.asset` (data only,
      placeholder icon copied from the notices, no world prefab)
- [x] Rewards — `Assets/_Game/Data/Rewards/PlayerReward_SealedPassage_{Step0,ReportToken,ReportTold}.asset` (synced to `PlayerRewards`)
- [x] Registered — `QuestEventsManager` and `QuestLogUI._allQuests`
- [x] `world-index.md` / `area-001-company-encampment.md` — quest-002 and npc-009 rows updated
- [x] `quest_report SealedPassage`: only the two expected V3 errors (`RingEntered`, `TokenTaken` never set — their
      setters are scene objects built in Part B). `quest_report audit`: no new issues.

**Part B — code + world set-up (`gds-quick-dev`)**

- [x] Code — `Lockable._keyItem` (+ `DoorSystem` / `ContainerSystem` / `LockpickRules.Key`, tests); `WorldFactTrigger`
      (ring entry, indexed by the Quest Explorer); `QuestSO.IsFailed` returns false once completed (+ test); `DoorLatch`
      opens the door from inside
- [x] Stefan placed in StartingTown (`WorkSiteManagers/QuarryWorker`, routine quarry floor 06–21 / Wretches' Corner fire),
      `Data/Enemies/StartingTown/Generic/KilledFact_QuarryWorker.asset` on `NPC_QuarryWorker._killedFact` and as the
      quest's failed part
- [x] Scene — door in the cleft (`Area1SitesBuilder`: `CleftBlocker/Seal/CompanyDoor` + `InsideLatch`), StartingTown
      root `SealedPassage` (Krantz's hut + owned key pickup `Prefabs/Items/Item_Key_QuarrySouthDoor.prefab`, new-cut
      dressing, survey marks, Luc's remains + `OdoBundle` with `ContainerTakeFact`, `RingEntryTrigger`)
- [x] Goat track (B2, `spec-sealed-passage-goat-track`) — `layout.json` `path-goat-track` graded by `Tools/World/Grade Area 1 Goat Track`
      (sculpt captured, NavMesh rebaked), `RuinsRing` gap from `Area1SitesBuilder.BuildRuinsRing`, `SealedPassage/GoatTrack`
      (cairns + 3 darkness spiders on the shelf), `RingEntryTrigger/Shape_GoatTrack`; the cleft door's leaf defers to
      `InsideLatch` from inside (no theft); `Mem_QuarryWorker_Report` also needs `QuestFact_SealedPassage_Started`
- [x] `quest_report SealedPassage` clean (no issues); `quest_report audit` no new issues; status → `implemented`

**Part C — report rework (`spec-sealed-passage-report-rework`, 2026-11-18)**

- [x] `DoorLatch._unlatchedFact` (+ `RecordUnlatch`, tests) → `WorldFact_SealedPassage_Unlatched` on the cleft `InsideLatch`
      (scene + `Area1SitesBuilder`); Quest Explorer indexes it (`FactLinkSource.DoorLatch`, `FactGuidInBlock`)
- [x] Report: `Choice_QuarryWorker_Report` (truth / lie) → `_Truth` (latch / token / nothing) → latch reaction →
      `_Rest` (token / nothing); gate-only `Mem_QuarryWorker_KnowsLatch`; `ReportLied` completion + reward
- [x] After topics split into `Mem_QuarryWorker_After_{Token,Told,Lied}`; Krantz's `Text_QuarryOverseer_Notice_3` rewritten
- [x] `quest_report SealedPassage` clean; `quest_report audit` no new issues

**Part D — Luc's ring, goat-track drop, found him first (`spec-sealed-passage-odo-ring-drop`, 2026-11-18)**

- [x] `Item_Odo_TallyToken` → `Armor_Odo_Ring` (`ArmorSO`, same GUID / `itemId`), Blender model + icon + world prefab
- [x] `ChoiceOption.giveToNpc` + worn `requiredItem` support in `DialogueSystem` (`ChoiceItemRules`, tests); ring rows give to Stefan
- [x] Stefan's ring lines and After_Token rewritten; SouthFace found-first row + `Mem_QuarryWorker_FoundFirst`
- [x] Goat track: ledge + `drops` + drop pit (`Area1FortRamp`), invisible `SealedPassage/GoatTrack/DropBlockers` (a terrain
      face is jump-climbable at any steepness), `Tools/World/Check Goat Track Drop` (CharacterController simulation) passes,
      sculpt captured, NavMesh rebaked, `Shape_GoatTrackDrop` trigger over the pit
- [x] 2026-11-19 (`0e871d8`): `DropBlockers` removed by design — the drop is no longer one-way, so
      the `Tools/World/Check Goat Track Drop` tool and its tests were deleted.
- [x] 2026-12-26 (spec-player-steep-slope-slide): the player slides off steep ground, so the drop is one-way again,
      without `DropBlockers`.
