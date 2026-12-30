# Quest Spec — BetterWorkBetterFood

> Template version: 1.1
> Status: `implemented` (2026-12-24; approved by Valentin the same day)
> Spec path: `docs/World/Quests/BetterWorkBetterFood.md`
> Design with `/quests:design`, build with `/quests:implement BetterWorkBetterFood`, check with `/quests:audit BetterWorkBetterFood`.
> Path: last quest of the free worker path's acceptance chain, just before Hobb's reveal (`docs/World/Areas/area-001/free-worker-path.md`).

The Company moves worn-out men "up to the fort", for lighter work. Nobody ever sees them again. Walter is next. Hobb asks
the player to find out where the men go. The player finds it out alone, so when Hobb shows himself afterwards he doesn't have to
convince anybody. Nobody mentions rebels in this quest.

## Story beats

1. **Hobb, by the newcomers' huts** (start). Walter has been told he's moving up to the fort. He can't lift a bucket. Hobb has seen nine men
   go up and none come down.
2. **Asking around** (two of three, any order). Any two of them lead to the staff house.
   - **Stefan**, at the quarry: he asked for his cutters at the fort's gate. There are none, and there never were.
   - **Marten**, the carpenter, at the timber yard: he makes a coffin for every dead man in the camp. Never one for the fort.
   - **Lambert**, the doctor, at the sick house: he writes down the men who won't work again. He was told it was for lighter duties.
3. **The list**, in the ledger room of the Company staff house, inside the garrison. Off limits to everyone, at all hours. Twenty-three men
   went up. The column for coming back is empty. Walter is the last name, with no date yet.
   Two ways to get to it:
   - **Sneak in**, best at night by the alley gate.
   - **Work for Brossard.** The player does Basile's and Tellier's quests, then becomes Brossard's runner (`CompanyAudience`). A runner walks into the
     garrison freely, and Brossard sends him to the ledger room himself, to count the names in that book. Hobb suggests it to a player who
     asks for another way. It takes longer, and it closes nothing (`docs/World/Areas/area-001/free-worker-path.md` → *Two points of no return*).
4. **Walter's name.** The player decides there and then, with the pen that lies by the book:

| Choice | What happens |
|---|---|
| Cross it out | Walter stays by his fire |
| Leave it | Walter is taken |
| Put the book down for now | Nothing is decided. The player can come back |

5. **The archway under the keep.** The list says "in under the keep, after dark". Beside the archway stands a handcart piled with the men's
   rolled bedding. Nobody took it in. The two guards who share the post can be asked about it (optional): the day guard is sure the
   men leave at night, the night guard is sure they leave by day.
6. **Back to Hobb.** The player tells him what he found and what he did about the name. Hobb asks him to come to his hut that night.
   The reveal is the next quest.

What happens to the men inside stays unknown. That is for the undermining stage.

**A man left on the list is taken twelve hours after the decision**, so the player has time to see him once more.

## What Hobb concludes

| Player | Hobb | Path |
|---|---|---|
| Crossed the name out | Grateful: he never dared to do it himself | Opens |
| Left the name | Sad, but he did no better himself | Opens, and Hobb remembers it at the reveal |
| Gave Hobb's name to Brossard | A guard visits him. He never asks the player for anything again | Closed for good |

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `BetterWorkBetterFood` |
| `title` | Lighter Work |
| `giver` | Hobb |
| `description` | The Company moves worn-out workers up to the fort and promises them lighter work. Hobb has never seen one come back, and he asked me to find out where they go. |

---

## Facts

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| `DialogueFact_TentMate_Fort_Accepted` | `DialogueFact` | "I'll ask around." picked: starts the quest |
| `DialogueFact_TentMate_Fort_Jory` | `DialogueFact` | Set with it when Walter is already dead: Pascal is the man on the list |
| `DialogueFact_QuarryWorker_Fort_Heard` | `DialogueFact` | Stefan's part |
| `DialogueFact_Carpenter_Fort_Heard` | `DialogueFact` | Marten's part |
| `DialogueFact_Doctor_Fort_Heard` | `DialogueFact` | Lambert's part |
| `CountFact_FortWitnesses_1` / `_2` | count fact (new type, see Prerequisites) | One / two of five leads: the three above, `DialogueFact_MovingList_Read` and `DialogueFact_MovingList_Decided`. Reading the list and deciding is two leads, so it closes step 1 without a witness |
| `DialogueFact_MovingList_Read` | `DialogueFact` | The list is read during the quest |
| `DialogueFact_MovingList_Crossed` | `DialogueFact` | "Cross the last name out." |
| `DialogueFact_MovingList_LeftWat` / `_LeftJory` | `DialogueFact` | "Leave it as it is.", for whichever man is on the list |
| `DialogueFact_MovingList_Decided` | `DialogueFact` | Set by each of the three above (`extraFacts`) |
| `ElapsedFact_MovingList_Crossed_12h`, `_LeftWat_12h`, `_LeftJory_12h` | `ElapsedFact` | Twelve hours after the choice |
| `WorldFact_Archway_Seen` | `WorldFact` | The player stands by the handcart after reading the list |
| `DialogueFact_UnderkeepDay_Heard` / `DialogueFact_UnderkeepNight_Heard` | `DialogueFact` | Each archway guard's answer |
| `DialogueFact_Doctor_FortAfter_Heard` | `DialogueFact` | Lambert, told about the list |
| `DialogueFact_Wat_FortAfter_Heard` | `DialogueFact` | Walter, once he wasn't called |
| `DialogueFact_Jory_FortAfter_Heard` | `DialogueFact` | Pascal, once he wasn't called |
| `DialogueFact_TentMate_FortReport_Heard` | `DialogueFact` | Hobb's invitation: completes the quest |
| `DialogueFact_Warden_Hobb_Named` | `DialogueFact` | "Old Hobb." picked with Brossard |
| `ElapsedFact_Warden_Hobb_Named_12h` | `ElapsedFact` | The guard has been to see Hobb |
| `DialogueFact_Warden_BookErrand_Given` | `DialogueFact` | Brossard sends his runner to count the names: the ledger room is legal from then on |
| `DialogueFact_Warden_BookErrand_Reported` | `DialogueFact` | The runner gives Brossard the number |
| `DialogueFact_TentMate_FortBetrayed_Heard` | `DialogueFact` | Hobb's last word on it |
| `KilledFact_Jory` | `KilledFact` | Pascal dies |
| `QuestFact_BetterWorkBetterFood_Started` / `_Completed` / `_Failed` | `QuestFact` | Computed |

### Already exists, or created by an earlier quest of the path

| Asset name | Type | Use |
|---|---|---|
| Favour count, four of eight | count fact | Opens the quest (same new type) |
| `QuestFact_WhatHarlTook_Completed`, `DialogueFact_Wat_ReturnedFull` | | Open the quest |
| `DialogueFact_TentMate_Wat_Told` | `DialogueFact` | Tells whether What Zoller Took was ever offered |
| `KilledFact_RacketGuard`, `KilledFact_Wat`, `KilledFact_TentMate` | `KilledFact` | Other ways in, failure |
| `QuestFact_CompanyAudience_Failed`, `KilledFact_Warden` | | Hobb doesn't suggest working for Brossard when it's no longer possible |
| `DialogueFact_QuarryWorker_ReportLied` | `DialogueFact` | Stefan believes Luc is at the fort |
| `FactionMemberFact_Company` | `FactionMemberFact` | "I work for Brossard." is offered with the answers |

---

## Quest Conditions

```
startPart:
  fact:  DialogueFact_TentMate_Fort_Accepted
  entry: "Men who can't work any more are moved up to the fort. Hobb has seen nine go and none come back. I told him I'd ask around."

completedParts:
  - fact:  DialogueFact_TentMate_FortReport_Heard
    entry: "I told Hobb about the list and the archway. He asked me to come to his hut tonight, after nine."

failedParts:
  - fact:  KilledFact_TentMate
    entry: "Hobb is dead. There's nobody left to tell about the men at the fort."
  - fact:  DialogueFact_Warden_Hobb_Named
    entry: "I told the Warden that Hobb was asking about the fort. He paid me for it."
```

---

## Steps

```
steps:
  - title: "Ask around"
    description: "Ask two people about the men who went up to the fort. Stefan works at the quarry by day, and stands at the fire in the Wretches' Corner from nine to eleven in the evening. Marten's shop is in the timber yard: through the inner gate, then right, by the wood gate. He's there from six in the morning to seven in the evening, except at noon. The doctor is in the sick house at the back of that yard, the one with a white cloth on the porch."
    progressLabel: "Leads"
    parts:
      - fact:  CountFact_FortWitnesses_1
        entry: "I have a first lead on where those men went."
      - fact:  CountFact_FortWitnesses_2
        entry: "Nobody has seen those men again. The Company keeps their names in the staff house, by the garrison."
  - title: "The list"
    description: "Find the list of names. The Company keeps it in the staff house, in the garrison: down the fort road, through the gate under the bell tower. It's the house with the barred pay hatch. I can sneak in, or earn a place with the Company and ask Brossard for work in there."
    parts:
      - fact:  DialogueFact_MovingList_Read
        entry: "Twenty-three men went up to the fort. The column for coming back was empty."
      - fact:  DialogueFact_MovingList_Decided
        entry: "The last man on the list hasn't been taken up yet. I decided what to do about his name."
  - title: "In under the keep"
    description: "The list says the men are taken in under the keep. Look at the archway in the rock under the fort, across the road from the garrison. A guard stands there day and night."
    parts:
      - fact:  WorldFact_Archway_Seen
        entry: "Their bedding was piled on a handcart outside the archway. Nobody had taken it in for them."
  - title: "Tell Hobb"
    description: "Tell Hobb what I found. He's in the yard by our huts, in the Washing Yard, from six in the morning to nine at night."
    parts:
      - fact:  DialogueFact_TentMate_FortReport_Heard
        entry: ""

notes:
  - fact: DialogueFact_QuarryWorker_Fort_Heard
    entry: "Stefan asked for the quarry's cutters at the fort's gate. He was told there are no cutters there."
  - fact: DialogueFact_Carpenter_Fort_Heard
    entry: "Marten makes a coffin for every dead man in the camp. He has never made one for the fort."
  - fact: DialogueFact_Doctor_Fort_Heard
    entry: "The doctor writes down the men who won't work again. He was told they'd get lighter duties."
```

---

## The list (a book the player can read)

On the desk of the ledger room, by its candle. It opens the dialogue window with no speaker: the text of the page, then the player's choices.

```
before the quest:
  - PAGE: "The list is headed "Moved up to the fort. Lighter work: cleaning and mending." There are twenty-three names, each with a work site. The column for the men who came back down is empty."
  - Player: "Close the book."  → END

during the quest, Walter on the list:
  - PAGE: "The list is headed "Moved up to the fort. Lighter work: cleaning and mending. Take them in under the keep, after dark." It has four columns: name, work site, went up, came down."   [sets: DialogueFact_MovingList_Read]
  - PAGE (choice prompt): "Twenty-three men went up, and six of them were quarry cutters who left on the same day. Nobody is written down as coming back. The last line has no date yet: Walter, quarry. A pen lies next to the book."
  - Player: "Cross the last name out."            → END  [sets: DialogueFact_MovingList_Crossed, DialogueFact_MovingList_Decided]
  - Player: "Leave it as it is."                  → END  [sets: DialogueFact_MovingList_LeftWat, DialogueFact_MovingList_Decided]
  - Player: "Put the book down for now."          → END

during the quest, Pascal on the list (DialogueFact_TentMate_Fort_Jory):
  - same pages with "Pascal, quarry" and DialogueFact_MovingList_LeftJory in place of _LeftWat

once decided:
  - PAGE: "The list of men moved up to the fort. The ink is dry."
  - Player: "Close the book."  → END
```

The choice is final. "Put the book down for now" is the way out for a player who wants to think, or to see the archway first.

---

## NPC Involvement

```
npcs:
  - npc: TentMate (Old Hobb)
    exists: true
    folder: Assets/_Game/Data/NPCs/TentMate/

    memories:
      - asset: Mem_TentMate_Fort
        unlock:     [<four of the eight favours done>, QuestFact_WhatHarlTook_Completed, DialogueFact_Wat_ReturnedFull]
        invalidate: [DialogueFact_TentMate_Fort_Accepted, KilledFact_Wat]
        dialogue_topic: Fort
        dialogue:
          - Player: "Something's bothering you, Hobb."
          - NPC: "They've told Walter he's moving up to the fort. He's the quarryman with the ruined back, in the Wretches' Corner. A place came free, and they picked him. Lighter work, they said, cleaning and mending. Walter can't even bend down for a broom. Why would they pick him?"
          - NPC: "I've seen nine men go up there, and every one of them was too old or too hurt to work. Not one has come back down, not even to say hello."
          - NPC (choice prompt): "I want to know where they go, before Walter goes too. Stefan lost men from the quarry that way. Marten the carpenter and the doctor might know something. Would you ask them?"
          - Player: "I'll ask around."      → A  [sets: DialogueFact_TentMate_Fort_Accepted]
          - Player: "Why me?"               → B, then back to the choice
          - Player: "I work for Brossard."      → V, then back to the choice   [gate: FactionMemberFact_Company]
          - Player: "Not now."              → END
          # A: NPC: "Thank you. Be careful who hears you. The Company doesn't like that question."
          # B: NPC: "Because you've helped people here when you had nothing to gain by it. And if I start asking, I'll be on the next cart. I'm old enough for it."
          # V: NPC: "I know. He sends you all over the camp, so nobody will wonder why you're asking. But please don't tell him that I asked."
      - asset: Mem_TentMate_Fort_NoHarl        # Zoller died before What Zoller Took was offered. Same topic
        unlock:     [<four of the eight favours done>, KilledFact_RacketGuard]
        invalidate: [DialogueFact_TentMate_Wat_Told, DialogueFact_TentMate_Fort_Accepted, KilledFact_Wat]
        dialogue_topic: Fort
      - asset: Mem_TentMate_Fort_Jory          # Walter is dead: Pascal is next
        unlock:     [<four of the eight favours done>, KilledFact_Wat]
        invalidate: [DialogueFact_TentMate_Fort_Accepted, KilledFact_Jory]
        dialogue_topic: Fort_Jory
        # Same dialogue with Pascal for Walter. "I'll ask around." also sets DialogueFact_TentMate_Fort_Jory.
          - NPC (first line): "They've told Pascal he's moving up to the fort. He sat with Walter in the Wretches' Corner, and he has a bad knee. A place came free, and they picked him. Lighter work, they said, cleaning and mending. Pascal can't stand for an hour. Why would they pick him?"

      - asset: Mem_TentMate_FortWhere          # so the player is never stuck, even with two of the three dead
        unlock:     [DialogueFact_TentMate_Fort_Accepted]
        invalidate: [DialogueFact_MovingList_Read, DialogueFact_Warden_Hobb_Named]
        dialogue_topic: FortWhere
        dialogue:
          - Player: "Would the Company write their names down?"
          - NPC (choice prompt): "I suppose so, they write everything down. But they'd keep it in the garrison, and workers don't get in there. I've never been past the gate myself."
          - Player: "How could I get in?"          → W  [shown by gate memory Mem_TentMate_GateRunnerIdea: closed by FactionMemberFact_Company, QuestFact_CompanyAudience_Failed, KilledFact_Warden]
          - Player: "I'm Brossard's runner now."       → X  [shown by gate memory Mem_TentMate_GateRunner: FactionMemberFact_Company, closed by KilledFact_Warden]
          - Player: "I'll find it."                → END
          # W: NPC: "Earn a place with them. Do Brossard a few favours, and get on with the Company's people, like Basile at the warehouse and Tellier at the farm. If they make you one of theirs, you can walk in and nobody will ask why."
          # X: NPC: "Then they'll let you through the gate. Ask Brossard for work in the staff house. If he sends you in himself, nobody will stop you."

      - asset: Mem_TentMate_FortReport
        unlock:     [DialogueFact_MovingList_Decided, WorldFact_Archway_Seen]
        invalidate: [DialogueFact_TentMate_FortReport_Heard, DialogueFact_Warden_Hobb_Named]
        dialogue_topic: FortReport
        dialogue:
          - Player: "I found out where they take the men."
          - NPC (choice prompt): "Tell me."
          - Player: "In under the keep. There's a list of twenty-three men, and none of them came back."   → next node
          - NPC (choice prompt): "Twenty-three. I'd counted nine. Who's the last one on it, and what did you do about it?"
          - Player: "I crossed his name out."             → C  [shown by gate memory Mem_TentMate_GateCrossed: DialogueFact_MovingList_Crossed]
          - Player: "I left his name where it was."       → D  [shown by Mem_TentMate_GateLeftWat / _GateLeftJory]
          - Player: "I'll tell you later."                → END
          # C: NPC: "You walked into their ledger room and took a man off that list. I've watched men climb onto that cart, and I never dared to do a thing about it. Thank you."   → E
          # D: NPC: "I wish you'd crossed it out. But I've watched men climb onto that cart and said nothing, so I've no right to shout at you for it."   → E
          # E: NPC: "Now you know what they do with us when we can't work. There's more I can tell you, but not out here. Come to my hut tonight, after nine."   [sets: DialogueFact_TentMate_FortReport_Heard]

      - asset: Mem_TentMate_FortBetrayed
        unlock:     [ElapsedFact_Warden_Hobb_Named_12h]
        invalidate: [DialogueFact_TentMate_FortBetrayed_Heard]
        dialogue_topic: FortBetrayed
        dialogue:
          - Player: "Are you all right, Hobb?"
          - NPC: "A guard came to my hut. He knew I'd been asking about the fort, and you're the only one I told. I'll still tell you where things are, the same as I do for anybody. Don't ask me for more than that."   [sets: DialogueFact_TentMate_FortBetrayed_Heard]

  - npc: QuarryWorker (Stefan)
    exists: true
    folder: Assets/_Game/Data/NPCs/QuarryWorker/

    memories:
      - asset: Mem_QuarryWorker_Fort
        unlock:     [DialogueFact_TentMate_Fort_Accepted]
        invalidate: [DialogueFact_QuarryWorker_Fort_Heard, DialogueFact_QuarryWorker_ReportLied, QuestFact_BetterWorkBetterFood_Completed]
        dialogue_topic: Fort
        dialogue:
          - Player: "What happened to the men who went up to the fort?"
          - NPC: "Six cutters, all on the same day, and the best we had. I took a load of stone up there last week and I asked for them by name. The man on the gate said there are no cutters at the fort, and there never were."
          - NPC: "And they didn't pick them out, mind you. A guard read their names off a sheet, so somebody wrote that sheet."   [sets: DialogueFact_QuarryWorker_Fort_Heard]
      - asset: Mem_QuarryWorker_Fort_Lied      # the player told him Luc was at the fort
        unlock:     [DialogueFact_TentMate_Fort_Accepted, DialogueFact_QuarryWorker_ReportLied]
        invalidate: [DialogueFact_QuarryWorker_Fort_Heard, QuestFact_BetterWorkBetterFood_Completed]
        dialogue_topic: Fort_Lied
        dialogue:
          - Player: "What happened to the men who went up to the fort?"
          - NPC: "I've taken a load of stone up there since you told me, and I asked for Luc and the other lads by name. The man on the gate said there are no cutters at the fort, and there never were."
          - NPC: "You told me Luc was up there, friend. I think you were being kind to me. A guard read the others' names off a sheet, so if you want to know where they went, find out who wrote it."   [sets: DialogueFact_QuarryWorker_Fort_Heard]

  - npc: Carpenter (Marten)
    exists: partly (his sheet is created by `PairOfCrutches`)

    memories:
      - asset: Mem_Carpenter_Fort
        unlock:     [DialogueFact_TentMate_Fort_Accepted]
        invalidate: [DialogueFact_Carpenter_Fort_Heard, QuestFact_BetterWorkBetterFood_Completed]
        dialogue_topic: Fort
        dialogue:
          - Player: "Do you make the coffins for the fort too?"
          - NPC: "I make them for the whole camp. When a man dies, the staff house sends me a slip with his number on it. I've had slips from the quarry, the farm, the docks and the wood camp. I've never had one from the fort."
          - NPC: "They only send old men and hurt men up there. Some of them should have died by now, and nobody has asked me for a coffin. The clerks keep the names in the staff house, by the garrison. I'd like to know what's written next to them."   [sets: DialogueFact_Carpenter_Fort_Heard]

  - npc: Doctor (Lambert Sorel)
    exists: true
    folder: Assets/_Game/Data/NPCs/Doctor/

    memories:
      - asset: Mem_Doctor_Fort
        unlock:     [DialogueFact_TentMate_Fort_Accepted]
        invalidate: [DialogueFact_Doctor_Fort_Heard, QuestFact_BetterWorkBetterFood_Completed]
        dialogue_topic: Fort
        dialogue:
          - Player: "Who decides which men go up to the fort?"
          - NPC (choice prompt): "The Company does. Once a month they ask me which men won't be fit for their work again, and I write the names down. They told me it was for lighter duties. I thought it was the one decent thing they did here."
          - Player: "Nobody has seen those men since."     → A
          - Player: "Did you write the last name?"         → B, then back to the choice
          - Player: "I see."                               → A
          # A: NPC: "I've asked how they're getting on. I was told they're getting on well. My sheet goes to the staff house, and the clerks copy it into a book in the ledger room. If you ever see that book, come and tell me what I've been signing."   [sets: DialogueFact_Doctor_Fort_Heard]
          # B: NPC: "Yes. I wrote that he'd never do heavy work again. It was true, and I thought it would get him a chair and a dry roof."
      - asset: Mem_Doctor_FortAfter             # optional
        unlock:     [DialogueFact_Doctor_Fort_Heard, DialogueFact_MovingList_Read]
        invalidate: [DialogueFact_Doctor_FortAfter_Heard]
        dialogue_topic: FortAfter
        dialogue:
          - Player: "I've seen the book. None of them came back."
          - NPC: "Then I've been choosing them, and I didn't know it. They won't get another name from me. From now on every man in this camp is getting better, whatever state he's in."   [sets: DialogueFact_Doctor_FortAfter_Heard]

  - npc: Wat
    exists: false (created by an earlier quest of the path)

    memories:
      - asset: Mem_Wat_Fort                     # optional
        unlock:     [DialogueFact_TentMate_Fort_Accepted]
        invalidate: [ElapsedFact_MovingList_Crossed_12h, DialogueFact_TentMate_Fort_Jory]   # stays until the cart: a last talk is possible after the choice
        dialogue_topic: Fort
        dialogue:
          - Player: "I hear you're going up to the fort."
          - NPC (choice prompt): "A guard came and told me. Work I can do sitting down, he said, and meat twice a week. I didn't ask why they picked me. I was afraid he'd change his mind."
          - Player: "Don't go, Walter."          → NPC: "And do what? I can't work and I can't run. If it's true, it's the best thing that's happened to me here. If it isn't, I'd rather not know until I get there." END
          - Player: "When do you leave?"      → NPC: "On the next cart. They'll call my name when it's time." END
      - asset: Mem_Wat_FortCrossed              # optional, once the cart has gone without him
        unlock:     [ElapsedFact_MovingList_Crossed_12h]
        invalidate: [DialogueFact_Wat_FortAfter_Heard, DialogueFact_TentMate_Fort_Jory]
        dialogue_topic: FortCrossed
        dialogue:
          - Player: "You're still here, Walter."
          - NPC (choice prompt): "The cart came, and they never called my name. The guard says I'm not on his list. I'd already said goodbye to everybody."
          - Player: "I took you off it. Nobody comes back from there."   → NPC: "Nobody? Then I've been angry all day about the best luck I ever had. Thank you. I mean that." END  [sets: DialogueFact_Wat_FortAfter_Heard]
          - Player: "You're better off here."                            → NPC: "In the Wretches' Corner? You're the first one to say so. Well, I'm here, so I hope you're right." END  [sets: DialogueFact_Wat_FortAfter_Heard]

  - npc: Jory
    exists: false
    identity_notes: "New NPC (folder `Jory`). Farm hand turned quarryman, 50s, with a bad knee. Sits at the same fire as Walter in the Wretches' Corner, from the start of the game, and sleeps in the Corner. Cheerful, talks too much, sure that things are about to get better. No faction, not a rebel."

    memories:
      - asset: Mem_Jory_Corner                  # his everyday topic, repeatable
        unlock:     []
        invalidate: [ElapsedFact_MovingList_LeftWat_12h, KilledFact_Wat]
        dialogue_topic: Corner
        dialogue:
          - Player: "How long have you been here?"
          - NPC: "Since my knee went. It isn't so bad. Walter keeps the fire in and I do the talking, so we both do what we're good at."
      - asset: Mem_Jory_WatGone                 # Walter was left on the list
        unlock:     [ElapsedFact_MovingList_LeftWat_12h]
        invalidate: []
        dialogue_topic: WatGone
        dialogue:
          - Player: "Where's Walter?"
          - NPC: "Gone up to the fort on the cart. He gave me his blanket, because he won't need it up there. I hope they pick me next."
      - asset: Mem_Jory_Fort                    # only when Pascal is the man on the list
        unlock:     [DialogueFact_TentMate_Fort_Jory]
        invalidate: [ElapsedFact_MovingList_Crossed_12h]
        dialogue_topic: Fort
        dialogue:
          - Player: "I hear you're going up to the fort."
          - NPC: "That's right! Work I can do sitting down, and meat twice a week. I told everybody it would come right in the end. I leave on the next cart."
      - asset: Mem_Jory_FortCrossed             # optional, once the cart has gone without him
        unlock:     [ElapsedFact_MovingList_Crossed_12h, DialogueFact_TentMate_Fort_Jory]
        invalidate: [DialogueFact_Jory_FortAfter_Heard]
        dialogue_topic: FortCrossed
        dialogue:
          - Player: "You're still here, Pascal."
          - NPC (choice prompt): "The cart came and they didn't call me! I'd told everybody I was going. They'll take me next time, I'm sure of it."
          - Player: "I crossed your name out. Nobody comes back from there."   → NPC: "Nobody? Then I'm staying by this fire. Thank you. I'll tell everybody it was you." END  [sets: DialogueFact_Jory_FortAfter_Heard]
          - Player: "I'm glad you're still here."                              → END  [sets: DialogueFact_Jory_FortAfter_Heard]

  - npc: CompanyGuard_UnderkeepDay / CompanyGuard_UnderkeepNight (the two archway guards, no names)
    exists: true (data in Assets/_Game/Data/NPCs/CampGuard/)

    memories:                                   # optional, both
      - asset: Mem_UnderkeepDay_Men
        unlock:     [DialogueFact_MovingList_Read]
        invalidate: []
        dialogue_topic: Men
        dialogue:
          - Player: "What happens to the men who go in here?"
          - NPC (choice prompt): "They work. That's all I've been told. I have the day post, and I've never seen one come out, so they must let them out at night."   [sets: DialogueFact_UnderkeepDay_Heard]
          - Player: "The night guard says they come out by day."   → A  [shown by gate memory Mem_UnderkeepDay_GateOther: DialogueFact_UnderkeepNight_Heard]
          - Player: "And their bedding?"                           → B, then back to the choice
          - Player: "I see."                                       → END
          # A: NPC: "He said that? Well, they don't. I'd have seen them. Look, I'm paid to stand here. Go and stand somewhere else."
          # B: NPC: "They won't need it inside. That's what I was told. It gets burned when there's enough of it."
      - asset: Mem_UnderkeepNight_Men
        unlock:     [DialogueFact_MovingList_Read]
        invalidate: []
        dialogue_topic: Men
        dialogue:
          - Player: "What happens to the men who go in here?"
          - NPC (choice prompt): "The cart brings them after dark, and they go in. I've never seen one come out. They must let them out by day, when I'm asleep."   [sets: DialogueFact_UnderkeepNight_Heard]
          - Player: "The day guard says they come out at night."   → A  [shown by gate memory Mem_UnderkeepNight_GateOther: DialogueFact_UnderkeepDay_Heard]
          - Player: "I see."                                       → END
          # A: NPC: "At night? No. I'm here all night, every night. I'd rather you hadn't told me that. Go on, move along."

  - npc: Warden (Brossard)
    exists: true
    folder: Assets/_Game/Data/NPCs/Warden/

    memories:
      - asset: Mem_Warden_BookErrand            # the runner's way to the list
        unlock:     [DialogueFact_TentMate_Fort_Accepted, FactionMemberFact_Company]
        invalidate: [DialogueFact_Warden_BookErrand_Given, DialogueFact_MovingList_Read, DialogueFact_Warden_Hobb_Named]
        dialogue_topic: BookErrand
        dialogue:
          - Player: "Anything to do in the staff house?"
          - NPC: "Yes. There's a book on the desk in the ledger room, with the men we've moved up to the fort. Count the names that have a date, and bring me the number. The guards will let you through. Count them, I said. I didn't say read them."   [sets: DialogueFact_Warden_BookErrand_Given]
      - asset: Mem_Warden_BookErrandReport      # optional
        unlock:     [DialogueFact_Warden_BookErrand_Given, DialogueFact_MovingList_Read]
        invalidate: [DialogueFact_Warden_BookErrand_Reported]
        dialogue_topic: BookErrandReport
        dialogue:
          - Player: "Twenty-three men in the book."
          - NPC: "Twenty-three. That is the number I gave the fort. Ten coins for your trouble. Now forget it."   [sets: DialogueFact_Warden_BookErrand_Reported; gives 10 gold]
      - asset: Mem_Warden_FortQuestions
        unlock:     [DialogueFact_TentMate_Fort_Accepted]
        invalidate: [DialogueFact_Warden_Hobb_Named, QuestFact_BetterWorkBetterFood_Completed, KilledFact_TentMate]
        dialogue_topic: FortQuestions
        dialogue:
          - Player: "Somebody's asking about the men at the fort."
          - NPC (choice prompt): "Then somebody hasn't enough work to do. Those men are fed and housed, and that's all this camp needs to know. Who's asking?"
          - Player: "Old Hobb."                        → A  [sets: DialogueFact_Warden_Hobb_Named; gives 30 gold]
          - Player: "Nobody. I was curious myself."    → B
          - Player: "I didn't catch his name."         → B
          # A: NPC: "The old man by the newcomers' huts. I'll send a guard round to cure him of it. Here, thirty coins. Bring me more like that and I'll remember your face for the right reasons."
          # B: NPC: "Then you're wasting my time. There's always room on that cart for people with questions. Get back to work."
```

---

## Rewards

```
rewards:
  onStart: null
  onStepCompleted:
    - step 2 (The list): { xp: 50 }
  onCompleted: { xp: 150, lp: 0, gold: 0, stats: [] }
  onFailed: null
```

Two `PlayerRewardSO` of type Dialogue: `DialogueFact_Warden_Hobb_Named` gives 30 gold, `DialogueFact_Warden_BookErrand_Reported` gives 10.

---

## What it changes in the other quests

Walter can now leave the camp, so two favours need an answer. **Pascal** gives it: he sits at the same fire, and he's only ever on the list when Walter is already dead.

| Quest | Not started when Walter leaves | Started when Walter leaves |
|---|---|---|
| `PairOfCrutches` | Marten stops offering it (`DialogueFact_MovingList_LeftWat` closes the offer) | Pascal takes the crutches: "Walter's gone up to the fort. My knee's bad, so I could use them, if Marten doesn't mind." Sets `DialogueFact_Jory_Crutches_Given`: completes the quest and counts as a favour |
| `TheSweepings` | Gerrit names Pascal in place of Walter | Pascal takes the sack: "For us? All of it? I told them something good was coming." Sets `DialogueFact_Jory_Sweepings_Given`: completes the quest and counts as a favour |

Hobb's thanks for these two: "You gave Pascal the crutches. He's walking better already. Thank you for that." and "You carried Gerrit's grain to the
Wretches' Corner. Pascal and the others have a proper meal because of you. Thank you."

---

## Walkthrough

1. Four favours done, and all of Walter's money returned → "Something's bothering you, Hobb." → "I'll ask around." → quest starts.
2. Two of Stefan, Marten and Lambert → step 1 done. Any two of them name the staff house.
3. The garrison, at night by the alley gate, or in daylight as Brossard's runner once he has sent the player → the ledger room → the list → read, then decide.
4. The archway → the handcart → step 3 done. The guards can be asked, by day and by night.
5. Hobb → what the player did about the name → "Come to my hut tonight, after nine." → completed.
6. Until then, Walter (or Pascal) can still be talked to about the fort. Twelve hours after the choice he is gone from the fire, or he tells how
   the cart left without him.

Checked for dead ends:

- **Two of the three witnesses dead:** Hobb tells where the list is ("Would the Company write their names down?").
  Reading the list and deciding about the name are two leads, so step 1 closes with step 2.
- **The player was rude to Stefan at first:** that closes his own quest, not this topic.
- **The player goes straight to the ledger room:** the list can be read and decided at once.
- **The player goes to the archway first:** it counts only after reading the list, which gives a reason to look.
- **The player read the book before the quest:** it has no choices then, and opens again with Walter's line once the quest starts.
- **The player closes the book without deciding:** it stays open to him, and Walter isn't taken before a choice.
- **Zoller died before What Zoller Took:** `Mem_TentMate_Fort_NoHarl` opens the quest on four favours.
- **Walter died before the quest:** Pascal is on the list. **Both dead:** Hobb has nobody to name, and the path stops there (see Open points).
- **Walter dies during the quest:** nothing breaks. Hobb's answers speak of what the player did, not of how Walter is.
- **The player works for Brossard, before or during the quest:** nothing closes. The garrison's yard and staff house are open to him.
  The ledger room is too, once Brossard has sent him there. He can also sneak in without asking.
- **The player wants to work for Brossard but can't any more** (one of the four quests failed, he's Rocco's man, or Brossard is dead): Hobb doesn't suggest it, and sneaking in still works.
- **The player names Hobb to Brossard:** the quest fails, and the path is closed.

## Prerequisites and checks before building

- **A fact that counts** (new, already needed by the favours): "at least N of these facts are true". Used here for two witnesses out of three.
- **A thing the player can read, with choices** (new, small): it opens the dialogue window with no speaker, picks its text by facts and offers
  choices that set facts. Nothing in the game does it today: objects have no dialogue. It will also serve for letters and notices.
- **The book** on the ledger room's desk, inside `RA_GarrisonStores` (always off limits). The room is open and already used at night.
- **The ledger room needs its own restricted area.** Today it shares `RA_GarrisonStores` with the armoury, which must stay closed to a runner. Split it, and set
  its "legal while" on `DialogueFact_Warden_BookErrand_Given`.
- **The handcart** with rolled bedding beside the archway, clear of the guard's place (−4.6, −38.1), of the archway and of the road (x < −6).
  It's there from the start of the game, since nothing can show an object on a fact. A `WorldFactTrigger` box around it, outside the
  restricted area, with `DialogueFact_MovingList_Read` as its required fact.
- **Under the keep:** an empty dungeon, two levels since 2026-12-30, behind locked doors whose keys nobody holds yet. Getting in there is designed later, as a way to start this
  investigation sooner (Valentin, 2026-12-24): `docs/IDEAS.md` → *Under the keep*. This quest can be built without it.
- **`FactRemovedObject`** for Walter (`ElapsedFact_MovingList_LeftWat_12h`) and for Pascal (`_LeftJory_12h`), like Vogel and Pim. Built.
- **Pascal:** folder, sheet, head and voice, a place at Walter's fire and a bed in the Corner.
- **The two archway guards** need their first dialogue topic. Check that they can be talked to at their post.
- **Hobb's hut at night** is off limits to the player today: the reveal's spec must open it for that evening.
- **Voice:** all new lines play as subtitles until recorded.

## Settled

- Becoming Brossard's runner is one way to investigate, never a required one. (Valentin, 2026-12-24)
- The player can only cross the name out or leave it. Putting another man's name in its place was removed. (Valentin, 2026-12-24)

## Open points

- **Walter and Pascal both dead before the quest:** the path stops. Suggestion: accept it, as it takes two killings.

---

## Implementation Checklist

- [x] `Data/Quests/BetterWorkBetterFood/Quest_BetterWorkBetterFood` (four steps, three notes), facts in `Data/Facts/`, `CountFact_FortWitnesses_1` / `_2`; rewards `PlayerReward_BetterWorkBetterFood_List / _Completed / _HobbNamed / _BookErrand`
- [x] The list is a book: `ReadableObject` on `Quests/BetterWorkBetterFood/MovingList`, pages in `Data/Readables/MovingList/Dialogues/` (Before, Walter, Pascal, Decided)
- [x] `RestrictedAreas/RA_GarrisonLedgerRoom` is its own area, legal while `DialogueFact_Warden_BookErrand_Given`; the stores next to it stay forbidden
- [x] `MovedMensCart` with the bedding and the `ArchwaySeen` trigger in front of the archway
- [x] Hobb `Fort`, `Fort_Jory`, `FortWhere`, `FortReport`, `FortBetrayed`; Stefan, Marten, the doctor, Walter, Pascal (npc-038, new), Gerrit, Brossard, and both archway guards, who now have folders (`UnderkeepDay`, `UnderkeepNight`)
- [x] Walter, his crutches or Pascal leave the camp 12 h after their name was left on the list (`FactRemovedObject`)
- [x] Pascal takes the crutches and the sweepings once Walter is gone: `PlayerReward_PairOfCrutches_GivenJory`, `PlayerReward_TheSweepings_GivenJory`
- [x] Played: name left and name crossed out, Brossard's errand, Hobb named to Brossard, Pascal on the list, both guards' answers about each other. Not played: Stefan after a lie (`Fort_Lied`), Walter's "work for Brossard" answer
- [x] Audit fixes of 2026-12-29: counted leads, hours in the steps, a last talk before the cart, Pascal's `FortCrossed`. Not played
- [ ] Lines recorded
