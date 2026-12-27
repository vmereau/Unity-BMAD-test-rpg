# Quest Spec — ThreeNotches

> Template version: 1.1
> Status: `ready` (approved by Valentin, 2026-12-24). The camp's site stands as massing since 2026-12-26 (`spec-area-1-design-the-halt`), so this quest can be built; its final look comes with `/world:build-site`
> Spec path: `docs/World/Quests/ThreeNotches.md`
> Design with `/quests:design`, build with `/quests:implement ThreeNotches`, check with `/quests:audit ThreeNotches`.
> Path: stage 3 of the free worker path (`docs/World/Areas/area-001/free-worker-path.md`). It follows `ShutTheDoor`.

Hobb sends the player to the Free Workers' camp in the wild. On the way, the player hangs five marks through the forest, so that men who fear
the wild can follow. At the camp, their leader asks for the player's word. **Giving it is final: it closes the Company.**

## Story beats

1. **Hobb, in his hut, after nine.** Two men tried to leave last spring. One got there, the other got lost in the dark. The way needs marks.
2. **Marten, the carpenter.** He's a Free Worker too, the first name the player learns. He carved the marks, and he has never dared to use them.
3. **The way through the firs.** Five marks to hang: under the charcoal smoke, at the half-felled fir, at the fallen root, at the dark glade,
   and by the stream beyond it. Two wolves live between the root and the glade. The lost man's body lies near the glade (optional).
4. **The door in the rocks**, up along the stream. Nye keeps watch there. He lets nobody in before dark.
5. **The Halt.** Eleven men live in a place the first explorers left behind. **Sandro** leads them. He slept in the player's hut before the player did.
6. **The word.** Sandro says what it costs, then asks. Until the player answers yes, nothing is closed, and Brossard's runner may go on spying.
7. **Back in the camp.** Half a day later the Company knows. Its people no longer deal with the player, and Brossard says why only if asked.

---

## The place

| | |
|---|---|
| Name | **The Halt**. The first explorers named it: they slept there when the mountains could only be crossed on foot |
| Where | Hidden, off the beaten path: **a small plateau up in the rocks**, beside a stream that comes down the mountain (Valentin, 2026-12-24). Built as massing on 2026-12-26 in the southern mountain wall, past the dark glade: fire (−57, −365), door (−46.5, −354), lookout (−107, −360) (`Scenes/STARTING_TOWN.md` → The Halt) |
| Way in | Up along the stream, into the rocks. A door of logs closes a cleft there, behind cut branches, barred from inside. Steps climb from it to the plateau |
| What's there | Explorers' stone huts, half fallen and roofed again with branches, a fire that can't be seen from below, the stream, a workbench, a store, a free bed |
| Who | Sandro, Nye, and nine others without a role yet |
| Why the Company never found it | It came by its own road, so it never learned the old foot way |

- **Found early**, the door is barred and nobody answers a knock. Nobody stands outside before this quest. It can't be lockpicked.
- From the glade there's no path. **Small piles of old stones**, knee high, one every 21 to 25 m (five), lead to the stream: the explorers' marks. Then the stream shows the way up.
- The stream comes down through the firs to the last pile, where it sinks into gravel. Up it: the fall, the pool and the door, then steps to the plateau (y 22). All of it
  stands as massing since 2026-12-26. Its final look comes with `/world:build-site`.

## The marks

Wooden tags like the ones woodcutters use, with three notches. Knee high, on the side a man sees when he walks away from the camp. A guard
who sees one thinks the wood camp left it.

| # | Place | Position |
|---|---|---|
| 1 | Where the climb to the charcoal smoke leaves the wood road | about (−135, 0), to set in the scene. The climb is gentle, 85 m, 14° at most |
| 2 | The half-felled fir with the axe left in it | (−132, −118) |
| 3 | The root of the fallen fir | 262 m along the fir path |
| 4 | The south side of the dark glade | (−20, −236) |
| 5 | Where the piles of stones reach the stream | (−101, −284) |

They can be hung in any order, by day or night. Each shows a prompt ("Hang a mark") only while the player carries marks.

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `ThreeNotches` |
| `title` | Three Notches |
| `giver` | Hobb |
| `description` | Hobb asked me to go to the Free Workers' camp in the wild, and to mark the way through the forest for the men who'll come after me. Marten the carpenter has the marks. |

---

## Facts

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| `ElapsedFact_TentMate_Reveal_Agreed_12h` | `ElapsedFact` | Twelve hours after "I'll help you." |
| `DialogueFact_TentMate_Marks_Accepted` | `DialogueFact` | "I'll do it." picked: starts the quest |
| `DialogueFact_Carpenter_Marks_Given` | `DialogueFact` | The player has the five marks (from Marten, or from Hobb if Marten is dead) |
| `WorldFact_Mark_Smoke`, `_HalfFelled`, `_Root`, `_Glade`, `_Stream` | `WorldFact` | A mark hung at each place |
| `WorldFact_LostMan_Found` | `WorldFact` | The player has stood by the lost man's body |
| `DialogueFact_Nye_LetIn` | `DialogueFact` | Nye opens the door |
| `DialogueFact_Rowan_Met` | `DialogueFact` | Sandro's first talk |
| `DialogueFact_Rowan_LostMan_Told` | `DialogueFact` | The player told him about the lost man |
| `DialogueFact_Rowan_Word_Given` | `DialogueFact` | "You have my word." picked: completes the quest |
| `DialogueFact_SideChosen` | `DialogueFact` | Set with it. Shared with the final choice in the fort |
| `DialogueFact_Rowan_Strengths_Heard` | `DialogueFact` | Sandro has named what keeps the camp strong: opens stage 4 |
| `ElapsedFact_Rowan_Word_12h`, `ElapsedFact_Rowan_Word_48h` | `ElapsedFact` | The Company knows; Walter has reached the Halt |
| `DialogueFact_TentMate_WordAfter_Heard`, `DialogueFact_Warden_Runaways_Heard`, `DialogueFact_Wat_Halt_Heard` | `DialogueFact` | One-time talks after it |
| `KilledFact_Rowan`, `KilledFact_Nye` | `KilledFact` | Failure |
| `QuestFact_ThreeNotches_Started` / `_Completed` / `_Failed` | `QuestFact` | Computed |

### Already exists, or created by an earlier quest of the path

| Asset name | Type | Use |
|---|---|---|
| `DialogueFact_TentMate_Reveal_Agreed` | `DialogueFact` | The player agreed to help |
| `HourWindowFact_Night_21_02`, `HourWindowFact_Night_21_06` | `HourWindowFact` | Hobb's evenings; Nye opens the door after dark |
| `FactionMemberFact_Company` | `FactionMemberFact` | Brossard's runner |
| `DialogueFact_MovingList_Crossed`, `DialogueFact_TentMate_Fort_Jory`, `DialogueFact_Wat_Crutches_Given` | `DialogueFact` | Whether Walter can come |
| `KilledFact_TentMate`, `KilledFact_CampWorker_Timber7`, `KilledFact_Wat`, `KilledFact_Warden` | `KilledFact` | Failure, Marten dead, Walter dead, Brossard dead |

### Item

`Item_WayMark`: a wooden tag with three notches on a cord. Quest item, stacks, worth nothing. Five are given, one is used at each place.

---

## Quest Conditions

```
startPart:
  fact:  DialogueFact_TentMate_Marks_Accepted
  entry: "Hobb is sending me to the Free Workers' camp in the wild. Men have got lost on the way, so I'm to mark it as I go."

completedParts:
  - fact:  DialogueFact_Rowan_Word_Given
    entry: "I gave Sandro my word. I'm one of the Free Workers now, and there's no going back to the Company."

failedParts:
  - fact:  KilledFact_TentMate
    entry: "Hobb is dead. Without him, nobody in the wild has any reason to trust me."
  - fact:  KilledFact_Nye
    entry: "I killed the man who watched their door. The Free Workers will never take me in."
  - fact:  KilledFact_Rowan
    entry: "Sandro is dead. The Free Workers will never take me in."
  # the final choice in the fort will fail it too, once that quest exists
```

---

## Steps

```
steps:
  - title: "Marten's marks"
    description: "Fetch the marks from Marten, the carpenter, at the timber yard."
    parts:
      - fact:  DialogueFact_Carpenter_Marks_Given
        entry: "I have five wooden tags with three notches cut in them. A guard would take them for a woodcutter's."

  - title: "The way through the firs"
    description: "Hang the five marks: where the climb to the charcoal smoke leaves the wood road, at the half-felled fir, at the root of the fallen fir, at the far side of the dark glade, and where the old piles of stones reach the stream."
    parts:
      - fact:  WorldFact_Mark_Smoke
        entry: "The first mark hangs by the wood road, under the charcoal burner's smoke."
      - fact:  WorldFact_Mark_HalfFelled
        entry: "I hung a mark on the half-felled fir. Somebody left his axe in it."
      - fact:  WorldFact_Mark_Root
        entry: "There's a mark on the root of the fallen fir."
      - fact:  WorldFact_Mark_Glade
        entry: "I marked the far side of the dark glade, where the path stops."
      - fact:  WorldFact_Mark_Stream
        entry: "The last mark is by the stream. From there I only have to follow the water up."

  - title: "The door in the rocks"
    description: "Follow the stream up into the rocks, after dark, and find the Free Workers' door."
    parts:
      - fact:  DialogueFact_Nye_LetIn
        entry: "Nye keeps the door. He let me in."

  - title: "My word"
    description: "Talk to Sandro, who leads the Free Workers. If I give him my word, I can never go back to the Company."
    parts:
      - fact:  DialogueFact_Rowan_Word_Given
        entry: ""

notes:
  - fact:  WorldFact_LostMan_Found
    entry: "A worker lies dead near the dark glade. He must be the man who got lost last spring."
```

---

## NPC Involvement

```
npcs:
  - npc: TentMate (Old Hobb)
    exists: true
    folder: Assets/_Game/Data/NPCs/TentMate/

    memories:
      - asset: Mem_TentMate_MarksByDay          # so the player knows there is work
        unlock:     [ElapsedFact_TentMate_Reveal_Agreed_12h]
        invalidate: [DialogueFact_TentMate_Marks_Accepted, HourWindowFact_Night_21_02]
        dialogue_topic: MarksByDay
        dialogue:
          - Player: "Is there anything for me to do?"
          - NPC: "Yes. Come to my hut after nine and I'll explain it. Not out here."

      - asset: Mem_TentMate_Marks
        unlock:     [ElapsedFact_TentMate_Reveal_Agreed_12h, HourWindowFact_Night_21_02]
        invalidate: [DialogueFact_TentMate_Marks_Accepted]
        dialogue_topic: Marks
        dialogue:
          - Player: "You said you'd have work for me."
          - NPC: "I do. It's time you met our people in the wild. Two men left to join them last spring. One got there. The other lost his way in the dark, and nobody has seen him since."
          - NPC: "There are more men here who'd go, and that's what stops them. So we're going to mark the way. Marten, the carpenter, carved the marks. He's one of us, so now you know one name. He'll give them to you."
          - NPC (choice prompt): "Hang them as you go, and you'll end up at our people's door. It's a long walk through the firs, and there are wolves. Take a torch and something to fight with. Will you do it?"
          - Player: "I'll do it."                       → A  [sets: DialogueFact_TentMate_Marks_Accepted]
          - Player: "How do I find the way?"            → B, then back to the choice
          - Player: "Won't the guards see the marks?"   → C, then back to the choice
          - Player: "Not tonight."                      → END
          # A: NPC: "Thank you. Go and see Marten first. When you reach the door, say I sent you. And go after dark, they don't open it by day."
          # B: NPC: "Take the wood road until you're under the charcoal burner's smoke, and climb up to it. A path goes on from there to an open glade, deep in the firs. Past the glade, little piles of old stones lead to a stream. Follow the water up into the rocks. The door is there."
          # C: NPC: "They will, and they'll think a woodcutter left them. The wood camp marks trees all day long."

      - asset: Mem_TentMate_Marks_NoMarten      # Marten is dead: same topic
        unlock:     [ElapsedFact_TentMate_Reveal_Agreed_12h, HourWindowFact_Night_21_02, KilledFact_CampWorker_Timber7]
        invalidate: [DialogueFact_TentMate_Marks_Accepted]
        dialogue_topic: Marks
        # Mem_TentMate_Marks is also closed by KilledFact_CampWorker_Timber7
        # Same dialogue, but the second line and answer A change. "I'll do it." also gives 5 Item_WayMark and sets DialogueFact_Carpenter_Marks_Given.
          - NPC (second line): "There are more men here who'd go, and that's what stops them. So we're going to mark the way. Marten carved the marks before he died. He was one of us, and I'd like to see them used."
          # A: NPC: "Thank you. Here they are, five of them. When you reach the door, say I sent you. And go after dark, they don't open it by day."

      - asset: Mem_TentMate_MarksWay            # directions again, repeatable
        unlock:     [DialogueFact_TentMate_Marks_Accepted, HourWindowFact_Night_21_02]
        invalidate: [DialogueFact_Nye_LetIn]
        dialogue_topic: MarksWay
        dialogue:
          - Player: "Tell me the way again."
          → B, then END
      - asset: Mem_TentMate_MarksLost           # Marten died after "I'll do it."
        unlock:     [DialogueFact_TentMate_Marks_Accepted, KilledFact_CampWorker_Timber7, HourWindowFact_Night_21_02]
        invalidate: [DialogueFact_Carpenter_Marks_Given]
        dialogue_topic: MarksLost
        dialogue:
          - Player: "Marten is dead. I never got the marks."
          - NPC: "I know. I went and fetched them from his bench before anybody else did. Here, five of them. Hang them for him."   [sets: DialogueFact_Carpenter_Marks_Given; gives 5 Item_WayMark]

      - asset: Mem_TentMate_WordAfter
        unlock:     [DialogueFact_Rowan_Word_Given, HourWindowFact_Night_21_02]
        invalidate: [DialogueFact_TentMate_WordAfter_Heard]
        dialogue_topic: WordAfter
        dialogue:
          - Player: "I gave Sandro my word."
          - NPC: "Then you're one of us. I'm glad, and I'm sorry too, because it only gets harder from here. How is he?"
          - Player: "He's well. He says he's still alive."
          - NPC: "He was the first one I ever sent out there. I didn't sleep for a week. Brossard will hear about you soon, if he hasn't already. His people will stop talking to you, but they won't lock you up. He doesn't think we're worth the trouble."   [sets: DialogueFact_TentMate_WordAfter_Heard]

  - npc: Carpenter (Marten)
    exists: partly (his sheet is created by `PairOfCrutches`; add: he's a Free Worker, and nothing before this quest may show it)

    memories:
      - asset: Mem_Carpenter_Marks
        unlock:     [DialogueFact_TentMate_Marks_Accepted]
        invalidate: [DialogueFact_Carpenter_Marks_Given]
        dialogue_topic: Marks
        dialogue:
          - Player: "Hobb sent me for the marks."
          - NPC: "So it's you. Good. Here, five of them. They look like a woodcutter's tags, except for the three notches. Hang them at knee height, on the side a man sees when he walks away from the camp."   [sets: DialogueFact_Carpenter_Marks_Given; gives 5 Item_WayMark]
          - NPC (choice prompt): "I've carved every one of them, and I've never been past the wood camp myself."
          - Player: "Why don't you go?"      → D
          - Player: "I'll hang them."        → E
          # D: NPC: "Because I'm afraid of the forest, like everybody else here. I tell myself they need me for the coffins. When your marks are up, I'll have no excuse left."
          # E: NPC: "Thank you. Go carefully. I'd rather make you a chair than a coffin."

  - npc: Nye
    exists: false
    identity_notes: "New NPC (folder `Nye`), 30s, the Free Workers' watchman. Escaped from the wood camp. Short sentences, suspicious, then friendly at once. Stands outside the door at all hours, under a roof of branches, from the start of this quest. Faction Rebels."

    memories:
      - asset: Mem_Nye_ByDay
        unlock:     [QuestFact_ThreeNotches_Started]
        invalidate: [DialogueFact_Nye_LetIn, HourWindowFact_Night_21_06]
        dialogue_topic: ByDay
        dialogue:
          - Player: "Hobb sent me."
          - NPC: "Then he told you we don't open by day. The woodcutters could see our smoke. Come back after nine."
      - asset: Mem_Nye_NoMarks
        unlock:     [QuestFact_ThreeNotches_Started, HourWindowFact_Night_21_06]
        invalidate: [DialogueFact_Nye_LetIn, <all five marks hung>]
        dialogue_topic: NoMarks
        dialogue:
          - Player: "Hobb sent me."
          - NPC: "With marks to hang, he said. They aren't all up. I'm not being difficult. The next man who comes this way will be alone in the dark, and he'll need every one. Finish it, and I'll open the door."
      - asset: Mem_Nye_LetIn
        unlock:     [WorldFact_Mark_Smoke, WorldFact_Mark_HalfFelled, WorldFact_Mark_Root, WorldFact_Mark_Glade, WorldFact_Mark_Stream, HourWindowFact_Night_21_06]
        invalidate: [DialogueFact_Nye_LetIn]
        dialogue_topic: LetIn
        dialogue:
          - Player: "Hobb sent me. The marks are up."
          - NPC: "All of them? Then you've done more for us tonight than I have all year. I'm Nye. Go in, it's open. Sandro's by the fire, and he'll want to talk to you."   [sets: DialogueFact_Nye_LetIn; the door opens and stays open]

  - npc: Rowan
    exists: false
    identity_notes: "New NPC (folder `Rowan`), about 40, leads the Free Workers in the wild. The first man Hobb helped to escape; he had the player's hut. Calm, honest about what things cost, never makes speeches. Faction Rebels, its authority. By the fire in the evening, asleep 01-06."

    memories:
      - asset: Mem_Rowan_Meet
        unlock:     [DialogueFact_Nye_LetIn]
        invalidate: [DialogueFact_Rowan_Met]
        dialogue_topic: Meet
        dialogue:
          - Player: "Are you Sandro?"
          - NPC: "I am. You'll have the hut next to Hobb's. It was mine, before I came out here. He showed me my bed, told me where to eat, and a year later he told me how to get away."
          - NPC: "There are eleven of us. We hunt, we mend the tools and blades that Hobb gets out to us, and nobody tells us when to get up. Come and sit down."   [sets: DialogueFact_Rowan_Met]
          → HUB

      - asset: Mem_Rowan_Again                  # any later visit, until the word
        unlock:     [DialogueFact_Rowan_Met]
        invalidate: [DialogueFact_Rowan_Word_Given, DialogueFact_SideChosen]
        dialogue_topic: Again
        dialogue:
          - Player: "Can we talk?"
          → HUB

      # HUB
          - NPC (choice prompt): "What do you want to know?"
          - Player: "What is this place?"                       → F, then back to HUB
          - Player: "Does the Company know about you?"          → G, then back to HUB
          - Player: "Eleven men can't take that camp."          → H, then back to HUB
          - Player: "I found a dead man near the glade."        → I, then back to HUB   [gate: WorldFact_LostMan_Found, closed by DialogueFact_Rowan_LostMan_Told]
          - Player: "What do you want from me?"                 → WORD
          - Player: "I should go."                              → END
          # F: NPC: "We call it the Halt. The first explorers slept here, when the only way over the mountains was on foot. Then the Company cut its road, and everybody forgot the old way. The Company never knew it, so it's never looked here."
          # G: NPC: "It knows we exist. Brossard knows that some men get away and don't die. He thinks we're a few starving runaways, so he doesn't waste guards on us, and he doesn't talk about us either. I'd like him to go on thinking that."
          # H: NPC: "No. But there's a whole camp of men in there who hate it as much as we do. They won't fight while the guards have steel, food and walls. Somebody has to take those away first, from inside. We can't walk in there. You can."
          # I: NPC: "Grey hair, and a scarf round his neck? That's Simon. We waited for him three nights at the door. Thank you for telling me. We'll go and bury him tomorrow."   [sets: DialogueFact_Rowan_LostMan_Told]

      # WORD
          - NPC: "Your word that you're one of us. It means you don't walk away when it gets hard, and that you never sell us, whatever they offer you."
          - NPC (choice prompt): "Think before you answer, because you can't take it back. Brossard will hear of it, and the Company will never have you again. You can still walk into the camp, but his people won't deal with you. Will you stand with us?"
          - Player: "You have my word."                                    → J  [Join Rebels as Free Worker; sets: DialogueFact_Rowan_Word_Given, DialogueFact_SideChosen]   [gate: not a Company member]
          - Player: "You have my word. I'm done with Brossard."                → J  [Leave Company, Join Rebels as Free Worker; same facts]                                         [gate: FactionMemberFact_Company]
          - Player: "I'm Brossard's runner. I'm more use to you there."        → K  [gate: FactionMemberFact_Company]
          - Player: "I need more time."                                    → L
          # J: NPC: "Then you're one of us. Welcome. There's a bed for you here, and a place by the fire, whenever you need them. And tell Hobb his old neighbour is still alive. He worries."
          # K: NPC: "You are, for now. Go back, keep your eyes open, and tell Hobb what you hear. But one day you'll have to pick a side, and I'd rather you did it before Brossard makes you."
          # L: NPC: "Take it. I'd worry more about a man who said yes without thinking. You know where our door is now, so please be careful who you talk to."

      - asset: Mem_Rowan_Strengths              # opens stage 4
        unlock:     [DialogueFact_Rowan_Word_Given]
        invalidate: [DialogueFact_Rowan_Strengths_Heard]
        dialogue_topic: Strengths
        dialogue:
          - Player: "Where do we start?"
          - NPC: "With what keeps the camp strong. The guards' weapons are in the armoury, in the garrison. Their food is in the tithe barn. Their alarm bell hangs in the garrison's gate tower. Every one of those we take away means fewer of us die."
          - NPC: "The fort is harder. The guards up there are better than the others, and they answer to a mage. I don't know how to beat him yet. Start with the camp, and talk to Hobb. He knows every corner of it."   [sets: DialogueFact_Rowan_Strengths_Heard]

  - npc: Warden (Brossard)
    exists: true
    folder: Assets/_Game/Data/NPCs/Warden/

    memories:
      - asset: Mem_Warden_Runaways              # optional, story-critical: the only thing a Company man says about it
        unlock:     [ElapsedFact_Rowan_Word_12h]
        invalidate: [DialogueFact_Warden_Runaways_Heard]
        dialogue_topic: Runaways
        dialogue:
          - Player: "Your people won't deal with me any more."
          - NPC: "Those are my orders. My guards see who goes into the firs at night, and who comes back. I know there are runaways out there, living on roots. They're not worth one guard's boots, and you won't hear me speak of them again."
          - NPC (choice prompt): "But somebody in my camp showed you the way. Who?"
          - Player: "Nobody. I found it myself."     → M  [sets: DialogueFact_Warden_Runaways_Heard]
          - Player: "I won't tell you."              → N  [sets: DialogueFact_Warden_Runaways_Heard]
          # M: NPC: "In the dark, through that forest? No. There's a man in this camp who sends people out, and one day I'll have his name. Get out of my sight. You still owe the Company, and touch anything of ours and you go up to the fort."
          # N: NPC: "Then I'll find out without you. I'm in no hurry. Get out of my sight. You still owe the Company, and touch anything of ours and you go up to the fort."
      # Mem_Warden_Audience and Mem_Warden_AudienceClosed: also invalidated by DialogueFact_SideChosen

  - npc: Wat
    exists: false (created by an earlier quest of the path)

    memories:
      - asset: Mem_Wat_Halt                     # at the Halt, by the fire
        unlock:     [ElapsedFact_Rowan_Word_48h]
        invalidate: [DialogueFact_Wat_Halt_Heard]
        dialogue_topic: Halt
        dialogue:
          - Player: "Walter! You got here."
          - NPC: "It took me all night. I went from one mark to the next, and I sat down at every one of them. Hobb told me you hung them. I'd never have dared without that. Nobody here asks me what I can carry."   [sets: DialogueFact_Wat_Halt_Heard]
```

---

## Rewards

```
rewards:
  onStart: null
  onStepCompleted: { step 2 (the marks): xp 100 }
  onCompleted: { xp: 300, lp: 0, gold: 0, stats: [] }
  onFailed: null
```

- Rank **Free Worker**, from the choice itself.
- A **bed** the player may use at the Halt.
- No armour for now (open point).

---

## What giving the word changes

| | |
|---|---|
| **At once** | The player is a Free Worker. A runner stops being one. Brossard's offer to join is gone for good |
| **12 hours later** | The Company shuns the player: its people refuse to talk or trade, and its restricted areas stop being open to him. The lines they already have fit: "I've orders not to deal with you, so don't ask." |
| **What it isn't** | Nobody attacks him, nobody locks him up, and nobody explains. Brossard doesn't think the Free Workers are a threat. The player still walks about the camp, or stage 4 couldn't be played |
| **48 hours later** | Walter is at the Halt, if the player crossed his name out and gave him his crutches |
| **Unchanged** | Workers, the gang, the pit, and the player's hut. Workers don't know about it |

- **Shunning already exists** in the game (it follows a murder). Here it comes from the relation between the two factions: *the Company shuns
  members of the Free Workers*, turned on by `ElapsedFact_Rowan_Word_12h`. It can't be paid off with a fine.
- **Company quests still open** when the player gives his word can't be handed in any more. Hobb and Sandro both say it before he answers.
- **The Company's relation "exclusive"** is turned on by `DialogueFact_SideChosen`: it refuses any later join.

## Walkthrough

1. The night after "I'll help you." → Hobb's hut after nine → "I'll do it." → quest starts.
2. Marten, at the timber yard by day → five marks → step 1 done.
3. Wood road, up to the smoke, fir path, glade, piles of stones, stream → five marks → step 2 done, 100 XP. About 390 m from the wood gate to the glade, then about 95 m of stone piles and 100 m up the stream to the door.
4. After nine, Nye → the door opens → step 3 done.
5. Sandro → questions → "What do you want from me?" → the cost → the word → completed.
6. "Where do we start?" → stage 4 opens.
7. Hobb, the next evening. Brossard, if the player goes to him.

Checked for dead ends:

- **The player finds the door before the quest:** barred, no answer. Nothing is given away.
- **He goes there by day, or with marks missing:** Nye says what to do. If both are true, he gives the daytime line first.
- **He won't give his word:** the quest stays open at its last step, as long as he likes. Brossard knows nothing.
- **Marten is dead:** Hobb gives the marks, before or after the quest starts.
- **The player is Brossard's runner:** he can visit the Halt, and go back to work for Brossard.
- **Company quests are still running:** see above. They stay in the log; to check whether the shunned rules should fail them.
- **Brossard is dead:** the shunning comes all the same. His talk isn't offered.
- **Walter left on the list, dead, or without his crutches:** he doesn't come. If Pascal was the man on the list, Walter was already dead.
- **`TheSweepings` still running when Walter leaves:** Pascal takes the sack, as when Walter is taken to the fort.
- **Hobb, Nye or Sandro dies before the word:** the quest fails and the path is closed.

## Prerequisites and checks before building

- **`ShutTheDoor`** and what it needs. `Faction_Rebels` gets Sandro as its authority, and the two relations above in `FactionCatalog`.
- **The Halt** stands as massing (stream, plateau, cleft, door, huts, fire, thirteen beds, lookout), checked: hidden from below and from the vista points. Still missing: its people, the door's fact,
  the marks, the lookout's find.
- **The piles of stones** from the glade to the stream, and the two wolves near the fir path (existing wolf prefab). The firs have no creature today.
- **A spot to press that takes an item and sets a fact** (new, small): one per mark, showing the mark once hung.
- **An object shown by a fact** (new, already needed by earlier quests of the path): Nye outside his door, Walter at the Halt.
- **The door** opens with `FactRemovedObject` on `DialogueFact_Nye_LetIn`, like the quarry's blocker.
- **"All five marks hung" as one fact**, for Nye's line about missing marks: the counting fact that the favours already need.
- **Walter** hidden in the Corner by `ElapsedFact_Rowan_Word_48h` and shown at the Halt, both only if `DialogueFact_MovingList_Crossed` and `DialogueFact_Wat_Crutches_Given` are true and
  `DialogueFact_TentMate_Fort_Jory` and `KilledFact_Wat` are not. His talks in the Corner close at the same time.
- **Brossard's topic** is marked story-critical, or shunning hides it.
- **To check:** which men serve the Company without being its fighters (Basile, Tellier, the store, the doctor), since shunning also closes the store and the doctor to the player.
- **Voices:** Hobb's and Brossard's lines play as subtitles until recorded (asks first: it costs credits). Sandro and Nye need a voice and a head.

## Open points

- **The Halt's final look** (`/world:build-site`), before or after the quest.
- **How hard the Company's reaction is.** Proposed: it only turns its back on the player. Harder versions would be a search at the gates or guards who throw him out, but stage 4 needs him inside the camp.
- **A Free Worker's outfit** as a reward, like the runner's armour.
- **What Brossard does with his suspicion** ("one day I'll have his name") belongs to the design of what the Company knows.
