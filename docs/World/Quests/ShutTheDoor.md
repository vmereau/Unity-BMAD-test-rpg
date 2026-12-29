# Quest Spec — ShutTheDoor

> Template version: 1.1
> Status: `implemented` (2026-12-24; approved by Valentin the same day)
> Spec path: `docs/World/Quests/ShutTheDoor.md`
> Design with `/quests:design`, build with `/quests:implement ShutTheDoor`, check with `/quests:audit ShutTheDoor`.
> Path: the reveal, stage 2 of the free worker path (`docs/World/Areas/area-001/free-worker-path.md`). It follows `BetterWorkBetterFood`.

One evening, in Hobb's hut, he tells the player who he is: the man who keeps the camp's rebels together. The player asks what they want, then
agrees to help or takes time to think.

**Nothing here is final** (Valentin, 2026-12-24). The player who agrees isn't a member yet and can still work for Brossard, as a spy for one side
or the other. The final choice comes at the Free Workers' camp in the wild (stage 3). The Company has its own, in the fort.

## Story beats

1. **The invitation.** It closes `BetterWorkBetterFood`: "Come to my hut tonight, after nine." This quest starts on that line.
2. **By day**, Hobb won't talk about it outside. He asks the player to come after nine.
3. **Hobb's hut, 21:00 to 02:00.** He's awake, sitting on his stool, facing the door. The player may walk in: for once it isn't trespassing.
4. **He tells the player everything**, plainly, then answers questions: who else is in it, how they mean to win, what he knows about the men
   under the keep, and why he chose the player.
5. **What the player did comes back.** The player can bring up Walter's purse, Hobb's box, the name left on the list, or Zoller's death. Only what
   really happened is offered.
6. **The offer**: night work, danger and silence. Nothing to swear yet: the player can stay in the camp, even rise in the Company, and help from there.
   Hobb says clearly that the real decision comes later, when the player meets the others in the wild.
7. **"I'll help you."** Hobb can count on the player. Or **"Not yet."**: the offer stays open, any night, in the same hut.
8. **A player who works for Brossard** can say so. Hobb sees the danger, and the use of it.

---

## The faction

| Field | Value |
|---|---|
| Name shown to the player | **The Free Workers**. Hobb: "We never gave ourselves a name. Free workers, some of us say." |
| Asset / id | `Faction_Rebels`, `rebels` |
| First rank | Free Worker, given at the camp in the wild (stage 3), not here |
| Known from the start | No. The Factions tab shows "? ? ?" until Hobb has told the player |
| Standing | Neutral, then Friendly once the player agrees to help |
| Company | Both stay open until a final choice: at the camp in the wild, or in the fort |
| Gang | No relation. The player can belong to both |
| Who knows | Nobody but Hobb. No guard, Brossard or worker reacts to it |

Lore entries for the Factions tab:

| Title | Text | Shown |
|---|---|---|
| The Free Workers | "Workers who mean to take the camp from the Company. Old Hobb keeps them together, from the hut next to mine." | Once Hobb has told the player |
| The place in the wild | "Some of them got out and live in the wild. The Company hasn't found them. The men in the camp send them what they can." | Once the player has agreed to help |

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `ShutTheDoor` |
| `title` | Shut the Door |
| `giver` | Hobb |
| `description` | Hobb asked me to come to his hut one evening after nine. There's something he wouldn't tell me outside. |

---

## Facts

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| `DialogueFact_TentMate_Reveal_Heard` | `DialogueFact` | Hobb has told the player who he is |
| `DialogueFact_TentMate_Reveal_Agreed` | `DialogueFact` | "I'll help you." picked, with the act that sets the standing to Friendly |
| `DialogueFact_TentMate_CompanyKnows_Heard` | `DialogueFact` | The player has told Hobb he works for Brossard |
| `QuestFact_ShutTheDoor_Started` / `_Completed` / `_Failed` | `QuestFact` | Computed |

### Already exists, or created by an earlier quest of the path

| Asset name | Type | Use |
|---|---|---|
| `DialogueFact_TentMate_FortReport_Heard` | `DialogueFact` | Hobb's invitation: starts the quest, opens his hut |
| `HourWindowFact_Night_21_02` | `HourWindowFact` | He talks from 21:00 to 02:00 |
| `QuestFact_WhatHarlTook_Completed` | `QuestFact` | "Was Walter's purse a test?" |
| `WorldFact_Hobb_BelongingsRummaged` | `WorldFact` | The player took something from his box |
| `DialogueFact_MovingList_LeftWat` / `_LeftJory` | `DialogueFact` | The player left the name on the list |
| `KilledFact_RacketGuard` | `KilledFact` | Zoller is dead |
| `FactionMemberFact_Gang`, `FactionMemberFact_Company` | `FactionMemberFact` | Rocco's man, Company man |
| `KilledFact_TentMate` | `KilledFact` | Failure |

---

## Quest Conditions

```
startPart:
  fact:  DialogueFact_TentMate_FortReport_Heard
  entry: "Hobb has something to tell me, and he won't say it outside. He asked me to come to his hut after nine."

completedParts:
  - fact:  DialogueFact_TentMate_Reveal_Agreed
    entry: "I told Hobb I'd help the Free Workers. Nobody in the camp can know about it."

failedParts:
  - fact:  KilledFact_TentMate
    entry: "Hobb is dead. Whatever he wanted from me, it died with him."
  # joining the Company does not fail it. The final choice in the fort will, once that quest exists
```

---

## Steps

```
steps:
  - title: "After nine"
    description: "Go to Hobb's hut, next to mine, after nine in the evening. He'll be up until two."
    parts:
      - fact:  DialogueFact_TentMate_Reveal_Heard
        entry: "Hobb leads the workers who want to take the camp from the Company. Others live in the wild, and they're getting ready."
  - title: "An answer"
    description: "Tell Hobb whether I'll help him, in his hut, after nine."
    parts:
      - fact:  DialogueFact_TentMate_Reveal_Agreed
        entry: ""
```

---

## NPC Involvement

```
npcs:
  - npc: TentMate (Old Hobb)
    exists: true
    folder: Assets/_Game/Data/NPCs/TentMate/
    routine change, for good from DialogueFact_TentMate_FortReport_Heard on (he's also up for later talks, and for stage 3):
      21-02 on his stool, facing the door (Spot_TentMate_Night), 02-06 asleep. His days don't change.

    memories:
      - asset: Mem_TentMate_RevealNotHere      # by day, repeatable
        unlock:     [DialogueFact_TentMate_FortReport_Heard]
        invalidate: [HourWindowFact_Night_21_02, DialogueFact_TentMate_Reveal_Agreed]
        dialogue_topic: RevealNotHere
        dialogue:
          - Player: "What did you want to tell me?"
          - NPC: "Not out here. Come to my hut after nine tonight, and I'll tell you all of it."

      - asset: Mem_TentMate_Reveal             # the evening itself
        unlock:     [DialogueFact_TentMate_FortReport_Heard, HourWindowFact_Night_21_02]
        invalidate: [DialogueFact_TentMate_Reveal_Heard]
        dialogue_topic: Reveal
        dialogue:
          - Player: "You asked me to come."
          - NPC: "Come and sit a minute. Shut the door."
          - NPC: "I haven't told you everything about me. There are workers in this camp who want to take it from the Company, and I'm the one who keeps them together. I've been doing it for years."
          - NPC: "Some of us got out. They live in the wild, in a place the Company hasn't found. We send them what we can, and they're getting ready. When we're strong enough, they'll come back here and we'll all fight."
          → HUB   [every answer of the hub sets DialogueFact_TentMate_Reveal_Heard, "I should go." included]

      - asset: Mem_TentMate_RevealAgain        # any later night, until the player agrees
        unlock:     [DialogueFact_TentMate_Reveal_Heard, HourWindowFact_Night_21_02]
        invalidate: [DialogueFact_TentMate_Reveal_Agreed]
        dialogue_topic: RevealAgain
        dialogue:
          - Player: "About what you told me."
          → HUB

      # HUB
          - NPC (choice prompt): "Ask me what you want to know."
          - Player: "Who else is in this?"                    → A, then back to HUB
          - Player: "How do you mean to beat the Company?"    → B, then back to HUB
          - Player: "What happens under the keep?"            → C, then back to HUB
          - Player: "Why did you choose me?"                  → WHY
          - Player: "What do you want from me?"               → OFFER
          - Player: "I should go."                            → END
          # A: NPC: "We never gave ourselves a name. Free workers, some of us say. I won't tell you who they are tonight. If the guards ever get hold of you, you can't give them a name you don't know."
          # B: NPC: "Not by running at the fort with shovels. There aren't many guards, but they have steel and we don't. So first we take away what keeps them strong: their weapons, their food, their alarm bell. Then we fight."
          # C: NPC: "I don't know. Nobody who went in there has come back to tell us. But they're our people, and the day we take that fort, we go in and look for them."

      # WHY
          - NPC (choice prompt): "Because you help people when there's nothing in it for you. I've seen a lot of newcomers get off that cart, and most of them only look after themselves. I've been watching what you do since the day you came."
          - Player: "Was Walter's purse a test?"                 → D, then back to WHY   [gate: QuestFact_WhatHarlTook_Completed]
          - Player: "I'm the one who went through your box."  → E, then back to WHY   [gate: WorldFact_Hobb_BelongingsRummaged]
          - Player: "I left that name on the list."           → F, then back to WHY   [gates: DialogueFact_MovingList_LeftWat / _LeftJory]
          - Player: "Zoller is dead."                           → G, then back to WHY   [gate: KilledFact_RacketGuard]
          - Player: "Let me ask you something else."          → HUB
          # D: NPC: "Yes. Zoller really did take it, and Walter really needed it back. But I also wanted to know what you'd do. I'm sorry I didn't tell you. I couldn't, until I was sure of you."
          # E: NPC: "I thought so. There isn't much in it, and you'd only just got here. I'd rather you'd asked me. Now you've told me, and we don't have to speak about it again."
          # F: NPC: "You did. And I let nine men get on that cart before him, so I'm not asking you to be better than me. I'm asking you to help me stop it."
          # G: NPC: "He is, and the workers paid for it. The guards were rougher with everybody afterwards. I'm not sorry for Zoller. But if you help us, you don't kill anyone unless we've talked about it first."

      # OFFER
          - NPC: "I need somebody who can go out at night and come back, and who the guards don't look at twice. I'm too old for it. It's dangerous. If they catch you, there won't be a fine. You'll go in under the keep with the others."
          - NPC: "You don't have to swear anything tonight. You can still be useful here in the camp, even inside the Company. If Brossard will have you, work your way up, and help us from there."
          - NPC (choice prompt): "When you meet our people in the wild, they'll ask for your word. After that, the Company will surely know where you went, and you can't come back to it. Until then, tell nobody. Will you help us?"
          - Player: "I'll help you."                          → H  [SetStanding Rebels Friendly; sets: DialogueFact_TentMate_Reveal_Agreed]
          - Player: "I work for Brossard."                        → K, then back to the choice   [gate: FactionMemberFact_Company; sets: DialogueFact_TentMate_CompanyKnows_Heard]
          - Player: "I work for Rocco."                       → I, then back to the choice   [gate: FactionMemberFact_Gang]
          - Player: "Not yet."                                → J
          # H: NPC: "Thank you. I've been hoping to hear that from somebody for a long time. Go and get some sleep. I'll have work for you soon, and I'll tell you when I do."
          # I: NPC: "I know you do. We've no quarrel with Rocco, and he doesn't care what we do. Carry his crates if you like. Just don't tell him anything you hear in this hut."
          # J: NPC: "Take your time. You know enough now to get me killed, so please keep it to yourself. If you make up your mind, I'm here every night after nine."
          # K: NPC: "I know. I thought about it for a long time before I asked you in. You can go where we can't, and Brossard talks in front of you. Keep the job. But if you tell him about me, a lot of people will die for it."

      - asset: Mem_TentMate_CompanyKnows       # joined the Company after hearing it all, or never brought it up
        unlock:     [DialogueFact_TentMate_Reveal_Heard, FactionMemberFact_Company, HourWindowFact_Night_21_02]
        invalidate: [DialogueFact_TentMate_CompanyKnows_Heard]
        dialogue_topic: CompanyKnows
        dialogue:
          - Player: "I work for Brossard now."
          - NPC (choice prompt): "I heard. You could be a great help to us there. You could also get us all killed. What have you told him about me?"
          - Player: "Nothing. And I won't."                   → L  [sets: DialogueFact_TentMate_CompanyKnows_Heard]
          - Player: "Nothing. I'm still making up my mind."   → M  [sets: DialogueFact_TentMate_CompanyKnows_Heard]
          # L: NPC: "Then keep the job, and listen when he talks. He'll say things in front of his runner that he'd never say in front of a worker."
          # M: NPC: "Thank you for saying it to my face. I can't stop you either way. When you do make up your mind, tell me before you tell him."
```

---

## Rewards

```
rewards:
  onStart: null
  onStepCompleted: none
  onCompleted: { xp: 150, lp: 0, gold: 0, stats: [] }
  onFailed: null
```

No armour and no rank: the player joins at the camp in the wild.

---

## What it changes in the Company's path

Nothing closes on either side:

- **Brossard's audience stays open** to a player who agreed to help Hobb. **Hobb stays open** to a Company runner, from the first favour to this evening.
- **Brossard knows nothing** about it. Nothing the player does here reaches him.
- The two final choices are described in `docs/World/Areas/area-001/free-worker-path.md` → *Two points of no return*.

## Walkthrough

1. Hobb's invitation → quest starts, his hut opens to the player, and he stays up from 21:00 to 02:00.
2. By day → "Not out here."
3. After nine, in the hut → "You asked me to come." → Hobb tells him → step 1 done, "? ? ?" becomes The Free Workers in the Factions tab.
4. Questions, in any order, as many as the player wants.
5. "What do you want from me?" → what it means → "I'll help you." → standing Friendly, completed. Or "Not yet." → "About what you told me." every night after nine.

Checked for dead ends:

- **The player leaves in the middle:** `Reveal_Heard` is set by the player's first answer to "Ask me what you want to know." Before it, the whole topic plays again. After it, "About what you told me."
- **The player never comes:** Hobb stays up every night, and the quest waits.
- **The player comes after two in the morning:** he's asleep, and the daytime line answers until nine. The step's text gives the hours.
- **The player works for Brossard already:** Hobb invites him all the same, and "I work for Brossard." is offered with the answers.
- **The player joins the Company after hearing it, or after agreeing:** "I work for Brossard now." appears the next night. Nothing closes.
- **The player is Rocco's man:** he can help too. Hobb already knows.
- **What Zoller Took never happened (Zoller or Walter dead before it):** the question about the purse isn't offered.
- **Hobb dies:** the quest fails, and the path is closed.

## Prerequisites and checks before building

- **`BetterWorkBetterFood`** and what it needs.
- **A routine that follows a fact** (new, already needed by `SnoringGuard`): keeps Hobb on his stool from 21:00 to 02:00, every night from the invitation on.
- **His hut:** `worker-mate/RestrictedArea` already has a "legal while" window. Set it on `DialogueFact_TentMate_FortReport_Heard`. His box and his bed stay his.
- **`Faction_Rebels`**: asset, first rank, the two lore entries, reveal fact `DialogueFact_TentMate_Reveal_Heard`, listed in `FactionCatalog`. Relation to the Company: exclusive only once
  `DialogueFact_SideChosen` is true (set by the two final choices, created with the first of them). Hobb himself stays a neutral worker in his data, so nothing gives him away.
- **The Factions tab** gets a fourth card. To check: that "? ? ?" from the start of the game doesn't look wrong with one more unknown.
- **Glossary:** Hobb's entry gets a later note once `DialogueFact_TentMate_Reveal_Heard` is true (the glossary has them).
- **To check in play:** at 21:00 he may still be on his way in from the campfire, a few metres off. If the player can start the talk outside, open
  it at 21:15 or on his place in the hut.
- **Voice:** all Hobb's lines are recorded in his voice today. These play as subtitles until recorded (asks first: it costs credits).

## Open points

- **The spy.** From here the player can work for both sides: a Free Worker who listens to Brossard, or a Company runner who reports on Hobb. What Brossard asks,
  and what can be told or hidden, belongs to the Company path's design.
- **The next quest** (stage 3, `ThreeNotches`) starts from "I'll have work for you soon". Until it's built, that line promises nothing
  precise, so stages 1 and 2 can be played on their own.

---

## Implementation Checklist

- [x] `Data/Quests/ShutTheDoor/Quest_ShutTheDoor`, facts in `Data/Facts/`, reward `PlayerReward_ShutTheDoor_Completed`
- [x] `Data/Factions/Faction_Rebels` (The Free Workers, one rank), in the `FactionCatalog`; shown once `DialogueFact_TentMate_Reveal_Heard`. It excludes the Company only on `DialogueFact_SideChosen`, which nothing sets yet (the camp in the wild will)
- [x] Hobb `RevealNotHere`, `Reveal`, `RevealAgain`, `CompanyKnows` and seven gates. `Reveal_Heard` is set by his answers, so a player who leaves before asking anything hears the talk again
- [x] Hobb's evening: he sits on the stool in his hut 21-02 once invited (`PlayersZone/HobbsStool`), his candle burns meanwhile (`Quests/ShutTheDoor`), and his hut is no longer forbidden to the player
- [x] Agreeing sets the standing with the Free Workers to Friendly. Glossary: a later note on Hobb
- [x] Played: the day line, the evening with every question, "Not yet." then yes, in and out of the Company, bed at two. Not played: "I work for Rocco.", Hobb dead
- [ ] Lines recorded
