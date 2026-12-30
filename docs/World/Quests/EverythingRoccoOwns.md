# Quest Spec — EverythingRoccoOwns

> Template version: 1.4
> Status: `ready` (Valentin, 2026-12-30). Prerequisites P1–P6 come first
> Spec path: `docs/World/Quests/EverythingRoccoOwns.md`
> Design with `/quests:design`, build with `/quests:implement EverythingRoccoOwns`, check with `/quests:audit EverythingRoccoOwns`.

Second quest of Fabien (npc-002), after *Food for Fabien* (`HiddenStash.md` → Rewrite). In broad daylight, Fabien keeps Rocco talking outside the gang house while the player gets in by the
balcony and empties it.

**Settled (Valentin, 2026-12-30):** Fabien distracts Rocco at the foot of the ramp; the way in over the rocks and the balcony; everything can be taken, papers included; the locked chest, at
the first level of lockpicking, is a bonus; Rocco suspects them both, threatens them, and still gives work, warily; the player can betray Fabien to Rocco; Fabien dreams of an inn with Aldo.
Also: Fabien points out the locked chest and asks if the player can open a lock, and if not sends them to Aldo first; the player starts the scene by day by telling Fabien; a player who has already robbed
Rocco settles the quest without the scene; both men's routines stop until the scene is over; going too far away resets it, and it can be tried again; **Fabien can't leave for the fort before this
quest is over**. The house and the balcony are off limits, and Fabien tells the player to sneak, because Rocco's men guard the deck below.
**Proposed:** the amounts, and what is marked so below.

## Prerequisites (separate `gds-quick-dev` specs)

| # | Need | Notes |
|---|---|---|
| P1 | Rocco's chests | `spec-rocco-two-chests-gang-house.md`: food, goods, and the locked chest (`GangHouseChest`) with the Beginner lock |
| P2 | The way over the rocks to the balcony | Given to the same session: palisade moved, rocks added, the balcony's end rail removed. Its start should be out of Rocco's sight from the ramp. Spec: `spec-gang-house-balcony-passage.md` (draft) |
| P3 | **Two people who talk aloud to each other** (code) | Doesn't exist: the Talk activity is gestures only. Voiced lines with subtitles, one after the other, heard from inside the house; the scene can be cut at any line |
| P4 | **The distraction sequence** (code) | Sends Fabien and Rocco to the foot of the ramp, plays P3, and ends in one of the ways listed under *The scene*. **Both routines are paused from start to end.** Started by a `DialogueSignalSO` on the player's answer, not by a fact: it can start again after a reset. While it runs, neither man can be talked to |
| P5 | Fabien's head with two black eyes | Copy of his face texture, swapped on `WorldFact_RoccoRobbery_FabienCaught` |
| P6 | **The house and its balcony are restricted areas, and Rocco stands on the ramp by day** (Valentin, 2026-12-30) | He guards the camp door from outside, and gives his work there, so nobody needs to walk in to talk to him. A `RestrictedArea` over the room and the balcony, owners `NPC_StashOwner` and `NPC_GangDoorman`, for everybody and at any hour; the ramp and his spot are outside it. Owners hear a trespasser who walks or runs, through floors too, but not one who sneaks: Ketch is on the deck right below |

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `EverythingRoccoOwns` (asset `Quest_EverythingRoccoOwns`) |
| `title` | Everything Rocco Owns |
| `description` | Fabien wants to rob Rocco again, and this time he wants everything. He'll keep him talking outside the gang house, in broad daylight, while I go in and empty his chests. |

---

## Design

```
weight:  full
story:   none                 # second step of Fabien's friendship (story-spine.md -> Fabien)
turn:    "The player can sell Fabien to Rocco; and what Fabien really wants is an inn."
routes:                       # the result: Rocco's silver plate is out of his chest
  - with Fabien, by day, over the rocks and the balcony: stealth
  - alone, after six, while Rocco is at the gang fire: theft
  - knock Rocco out or kill him: fight
exclusive_steps:  0
facts_read_later: 2           # QuestFact_EverythingRoccoOwns_Completed (his departure) and _FabienCaught (the cell)
```

Betraying Fabien: a player does it for the coin and for Rocco's trust, and it costs them Fabien for good. Helping him earns more, and costs them Rocco's trust.

### Broken states

| Case | Answer |
|---|---|
| Fabien dead before the offer / during the quest | Never offered / fails: "Fabien is dead. Nobody will keep Rocco talking for me now, and nobody will laugh about it after." |
| Fabien's friendship closed by the harsh answer | Never offered |
| Rocco dead, before or during | Continues: "I'm ready." is hidden, and Fabien says that nobody is watching the chests now. The rest is the route alone |
| Aldo dead | Continues: nobody buys the plate, so the player keeps it, and the inn line changes |
| The Company emptied Rocco's chests (`SmugglersTunnel`) before or during | Continues: the player tells Fabien, and the quest ends on the talk about the inn |
| Plate already taken before the offer | Continues: "I've already taken it all." at the offer, then the talk about the inn |
| Plate sold, stored or given away | Continues: the fact is the taking, not the having |
| Player caught during the scene | Continues: the ordinary chase. The scene is over for good, and the route alone stays open |
| Player starts the scene and goes away | Continues: the scene resets, both men go back to their day, and Fabien can be asked again as often as needed |
| Game saved during the scene | Continues (*proposed*): loading it counts as a reset |
| Player can't open the locked chest | Continues: it is a bonus. Fabien sends them to Aldo to learn, and the quest can be done without it |
| Player warns Rocco, then robs him alone anyway | Continues: Rocco never sees Fabien come and never pays. Fabien hears nothing of the warning and takes the report as usual |
| Fabien gone to the fort before this quest is over | Can't be: he doesn't leave before the end of this quest (Valentin, 2026-12-30). His departure reads `QuestFact_EverythingRoccoOwns_Completed` |

### Outcomes

| Outcome | Mark: what the player sees, where, when | Earlier line that lets them link it |
|---|---|---|
| Done with Fabien | Two hours later, at the next talk, Rocco threatens them both; he pays less for the Company paper. Aldo speaks of the plate | "I'll go and tell him I'm sorry" |
| Done alone | Two hours later, at the next talk, Rocco says that somebody was in his chest | The theft itself |
| Fabien betrayed | Fabien has two black eyes and never speaks to the player again. Rocco pays | "Tell him you're ready, and leave the rest to me." |
| Fabien dead | His place by the fire is empty, and Rocco says it's one thief less | "He'll love that" |

---

## The scene

- **Start:** the player tells Fabien "I'm ready. Let's go.", from seven in the morning until three in the afternoon. Fabien walks to the gang house. Rocco, who guards his door from the top of
  the ramp, comes down and stands with him on the grass beside it, with his back to the house.
- **No time limit.** Both routines are paused until the scene is over, nightfall included.
- **Ends:**
  1. **Caught:** Rocco or Ketch goes after the player. Fabien leaves. The scene can't be played again: Rocco won't fall for it twice.
  2. **Done:** the player has the plate and has left the house, by any way. Fabien says goodbye, and both men go back to their day.
  3. **Too far:** the player goes away without the plate. Everything resets, and Fabien can be asked again. The distance is measured in the scene: wider than the way over the rocks, and
     counted only once both men are at the ramp.
  4. **Trap:** the player had warned Rocco. He hits Fabien.
  5. One of the two is dead, knocked out or in a fight that isn't about the player's theft: same as 3 if both can still play it, otherwise same as 1.

**What the player hears from inside:**

- Rocco: "What do you want?"
- Fabien: "To say I'm sorry about your chest. And to ask you something. How did you catch me?"
- Rocco: "How? I heard you chewing. My apple, in my house."
- Fabien: "You heard that? From all the way over there? Show me where you were standing."
- Rocco: "Up there, at my door, with my back to you."
- Fabien: "With your back to me! And you still caught me. Tell me again, from the start."

**If the player takes longer** (once each, with silence between them):

- Fabien: "Was it the apple you heard, or the chewing?"
- Rocco: "It's the same thing."
- Fabien: "And if I'd taken bread? Would you have heard bread?"
- Rocco: "...Nobody hears bread."
- Fabien: "What about soup?"

**Done:**

- Fabien: "Well, that's all I wanted to know. Goodbye, Rocco."
- Rocco: "Stay out of my house."

**The trap:**

- Fabien: "I came to say I'm sorry about your chest."
- Rocco: "No, you didn't. You came to keep me talking while somebody empties it."
- Fabien: "...Who told you that?"
- *(Rocco hits him. Fabien falls, gets up and walks back to his fire.)*

---

## Facts

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| `DialogueFact_BeatenWorker_Rob_Accepted` | `DialogueFact` | "I'm in." |
| `DialogueFact_BeatenWorker_Rob_LockAdvice` | `DialogueFact` | "No. Who could teach me?" Opens Aldo's topic |
| `WorldFact_RoccoRobbery_PlateTaken` | `WorldFact` | A `ContainerTakeFact` on the goods chest (`BrannsStash`), item `Item_SilverPlate` |
| `WorldFact_RoccoRobbery_LockedTaken` | `WorldFact` | A `ContainerTakeFact` on `GangHouseChest`, anything |
| `WorldFact_RoccoRobbery_Together` | `WorldFact` | P4, end 2 |
| `WorldFact_RoccoRobbery_Caught` | `WorldFact` | P4, end 1 |
| `WorldFact_RoccoRobbery_Reset` | `WorldFact` | P4, end 3, the first time. Only changes what Fabien says |
| `QuestFact_EverythingRoccoOwns_Completed` | `QuestFact` | IsCompleted. Fabien's departure reads it |
| `WorldFact_RoccoRobbery_FabienCaught` | `WorldFact` | P4, end 4 |
| `DialogueFact_BeatenWorker_Rob_Done` | `DialogueFact` | Any answer in the report. Completes |
| `DialogueFact_BeatenWorker_Rob_PlateShared` | `DialogueFact` | "Here's his plate." |
| `DialogueFact_BeatenWorker_Rob_LockedTold` | `DialogueFact` | "I opened his locked chest, too." |
| `DialogueFact_StashOwner_Rob_Warned` | `DialogueFact` | "Fabien is going to rob you." |
| `DialogueFact_StashOwner_Rob_Paid` | `DialogueFact` | Rocco pays the informer |
| `ElapsedFact_RoccoRobbery_Together_2h`, `ElapsedFact_RoccoRobbery_PlateTaken_2h` | `ElapsedFact` | Rocco's reaction |
| `WorldFact_StashOwner_Robbery_Spoken` | `WorldFact` | `played` of both of Rocco's reactions: one closes the other. Also "he is wary" |
| `WorldFact_StashOwner_FabienDead_Spoken` | `WorldFact` | `played` of his line on Fabien's death |
| `DialogueFact_StashOwner_Paper_FullPay` | `DialogueFact` | Extra fact of the hand-in choices of `CompanyPaper` while he isn't wary: 5 gold |
| `DialogueFact_Cook_RoccosPlate_Heard` | `DialogueFact` | Aldo's line |

### Already exists (reference only)

| Asset name | Type | Used for |
|---|---|---|
| `QuestFact_HiddenStash_Completed` | `QuestFact` | Opens the offer |
| `DialogueFact_BeatenWorker_Mocked` | `DialogueFact` | Friendship closed |
| `SkillFact_BeginnerLockpicking_Learned` | `SkillFact` | "Yes, I can." |
| `DialogueFact_Cook_Intro_Done`, `DialogueFact_Cook_ThiefSide_Revealed` | `DialogueFact` | Aldo's topic; the second one opens his lessons |
| `HourWindowFact_Day_07_15` | `HourWindowFact` | "I'm ready." |
| `WorldFact_Smuggling_GoodsSeized` | `WorldFact` | The Company emptied the chests |
| `DialogueFact_StashOwner_Gate_Clean` | `DialogueFact` | The player carried Emil's coin honestly |
| `KilledFact_BeatenWorker`, `KilledFact_StashOwner`, `KilledFact_Cook` | `KilledFact` | Broken states |

---

## Quest Conditions

```
startPart:
  fact:  DialogueFact_BeatenWorker_Rob_Accepted
  entry: "Fabien wants to rob Rocco again. He'll keep him talking outside, and I'll empty his chests."

completedParts:
  - fact:  DialogueFact_BeatenWorker_Rob_Done
    entry: "Rocco's chests are empty. If Fabien were rich, he'd buy an inn, let Aldo run it, and sit at the best table."
  - fact:  WorldFact_RoccoRobbery_FabienCaught
    entry: "I told Rocco everything. He was waiting for Fabien, and he hit him. Fabien knows it was me."

failedParts:
  - fact:  KilledFact_BeatenWorker
    entry: "Fabien is dead. Nobody will keep Rocco talking for me now, and nobody will laugh about it after."

notes:
  - fact:  DialogueFact_BeatenWorker_Rob_LockAdvice
    entry: "One of Rocco's chests is locked. Aldo, at the canteen, can teach me to open it. The more I can open, the more we take."
```

## Steps

```
steps:
  - title: "Empty Rocco's chests"
    description: "Rocco keeps his things in the gang house, the big lodge on the lake shore, next to the wilderness gate. When I'm ready, I tell Fabien, between seven in the morning and three in
      the afternoon, and he draws Rocco away from his door, down to the grass. The way in is over the rocks, between the palisade and the house, then the balcony. I have to sneak: Rocco's men guard the deck below. Or I go alone after six, when Rocco is at
      the gang's fire in Pitside."
    parts:
      - fact:  WorldFact_RoccoRobbery_PlateTaken
        entry: "I have Rocco's silver plate. Fabien will want to see this. He sits by the fire in the Washing Yard, the one with the iron kettle, beside the warehouse ramp. He sleeps from ten at
          night until six."
```

*Directions not checked in the scene:* the way over the rocks isn't built (P2).

## Quest Dependencies

```
reads:
  - QuestFact_HiddenStash_Completed: opens the offer
read_by:
  - CompanyPaper: Rocco pays 10 instead of 15 while he is wary
  - Fabien's departure (to design): QuestFact_EverythingRoccoOwns_Completed. He never leaves before
  - The cell under the keep (to design): _FabienCaught
```

`GatePayment` doesn't change: its honest ending, "now I know you don't steal from me", ends his wariness, and it is the joke.

---

## NPC Involvement

### Fabien (`BeatenWorker`)

Every memory below also closes on `DialogueFact_BeatenWorker_Mocked` and `WorldFact_RoccoRobbery_FabienCaught`. The second one closes all his other topics too.

**`Mem_BeatenWorker_Rob`** — unlock `QuestFact_HiddenStash_Completed`; closes on `_Rob_Accepted`

- Player (topic label): "What are you going to do about Rocco?"
- NPC: "Rob him again. Everything he has this time, in broad daylight, with him standing right outside."
- NPC: "I'll go and tell him I'm sorry, and then I'll ask him how he caught me. He'll love that. He'll tell it twice."
- NPC (choice prompt): "While he talks, you climb over the rocks between the palisade and his house, go in by the balcony, and empty his chests. Are you in?"
- Player: "I'm in." → [sets: `_Rob_Accepted`]
  - NPC (choice prompt): "Good. Two of his chests are open, but the one by the camp door is locked. Can you open a lock?"
    - Player: "Yes, I can." → [requires: `SkillFact_BeginnerLockpicking_Learned`]
      - NPC: "Then we'll have the lot. Come and tell me when you're ready, between seven in the morning and three in the afternoon."
    - Player: "No. Who could teach me?" → [hidden once the skill is learned, or if Aldo is dead] [sets: `_Rob_LockAdvice`]
      - NPC: "Aldo, at the canteen. He'll want paying, but he's good. Tell him I sent you. Learn first and come back after, because the more you can open, the more we take."
    - Player: "No. I'll leave that one." → "Your choice, but it's a shame. Come and tell me when you're ready, between seven in the morning and three in the afternoon."
- Player: "I've already taken it all." → [requires: `PlateTaken`] [sets: `_Rob_Accepted`, `_Rob_Done`]
  - NPC: "Without me? I had a whole speech ready! Well, it's done, and he deserved it." → *The inn*
- Player: "Not now." → "Think about it. He isn't going anywhere, and neither are his chests."
- *Rocco dead, or the Company got there first (gated, instead of the last three lines of the NPC):* "I was going to rob him again. Somebody else got to him first, and I never had my turn."
  [sets: `_Rob_Accepted`, `_Rob_Done`] → *The inn*

**`Mem_BeatenWorker_RobReady`** — unlock `_Rob_Accepted`; closes on `_Caught`, `PlateTaken`; can be used again after a reset

- Player (topic label): "About Rocco's chests."
- NPC (choice prompt): "Are you ready? I've been practising my sorry face."
  - *After a reset:* "Where did you go? I ran out of questions, and I had to ask him about soup. Are you ready this time?"
- Player: "I'm ready. Let's go." → [requires: `HourWindowFact_Day_07_15`, Rocco alive] [signal: starts the scene; the dialogue closes after his answer]
  - NPC: "Give me time to walk there. When he's outside with me, go. And sneak, all the way in and all the way out. Rocco's men guard the deck right below the balcony, and they'll hear your steps."
- Player: "Not yet." → "Take your time. He isn't going anywhere."
- *Outside those hours:* "It's too late to start today. Come back in the morning, after seven."
- *Rocco dead:* "He's dead, so nobody's watching his chests now. Go and empty them, and come back and tell me."

**`Mem_BeatenWorker_RobCaught`** — unlock `_Caught`; closes on `PlateTaken`

- Player (topic label): "It didn't work."
- NPC: "I noticed. I can't do it twice, he isn't that stupid. But he's at the gang's fire from six in the evening. Go in then."

**In both memories above, once the Company has emptied the chests:**

- Player: "The Company got there first. His chests are empty." → [requires: `WorldFact_Smuggling_GoodsSeized`] [sets: `_Rob_Done`]
  - NPC: "So Brossard robs him, and I never have my turn? That's not fair." → *The inn*

**`Mem_BeatenWorker_RobReport_Together`** — unlock `_Rob_Accepted`, `_Together`; closes on `_Rob_Done`

- Player (topic label): "It's done. I have his things."
- NPC: "I asked him if he could hear soup. He thought about it! Come on, show me."

**`Mem_BeatenWorker_RobReport_Alone`** — unlock `_Rob_Accepted`, `PlateTaken`; closes on `_Rob_Done`, `_Together`, `_Caught`

- Player (topic label): "It's done. I have his things."
- NPC: "You did it on your own? Where's the fun in that? Well, show me anyway."

**`Mem_BeatenWorker_RobReport_After`** — the player was caught, and has the plate all the same. Unlock `_Rob_Accepted`, `_Caught`, `PlateTaken`; closes on `_Rob_Done`, `_Together`

- Player (topic label): "It's done. I have his things."
- NPC: "You got them after all? Show me!"

**All three reports, then:**

- Player: "Here's his plate." → [requires: `Item_SilverPlate` (consumed), Aldo alive] [sets: `_Rob_Done`, `_Rob_PlateShared`: 40 gold]
  - NPC: "Look at that. He eats off silver and he counts his apples. Aldo gave me the money for it: forty for you, and forty for me."
- Player: "I'm keeping the plate." → [sets: `_Rob_Done`]
  - NPC: "Keep it, then. You carried it."

Papers and keys stay with the player: other quests use them, and Fabien doesn't ask for them.

**The inn** (after either answer)

- NPC: "Sit down and eat with me. Rocco's paying."
- NPC: "You know what I'd do if I were rich? I'd buy an inn. Aldo had one in the capital, and he misses it. Don't tell him I told you. He'd run it, and I'd sit at the best table and eat."
  - *Aldo dead:* "You know what I'd do if I were rich? I'd buy an inn. Aldo was going to run it. I'd still sit at the best table and eat."
- Player: "That's all?" → "Roast every day, and nobody hits me for it. What more do you want?"
- Player: "Is there a table for me?" → "Right next to mine. And you'd eat for free."
- NPC (both): "Rocco's things won't buy an inn, though. I need something bigger, and I haven't found it yet."

**`Mem_BeatenWorker_RobLocked`** — unlock `_Rob_Done`, `LockedTaken`; closes on `_Rob_LockedTold`

- Player (topic label): "I opened his locked chest, too." [sets: `_Rob_LockedTold`]
- NPC: "The one by the door? He told everybody that nobody could open it. I'm going to laugh every time I see him."

**`Mem_BeatenWorker_Betrayed`** — unlock `_FabienCaught`; repeatable, his only topic

- Player (topic label): "Fabien..."
- NPC: "You told him. He was waiting for me. Get away from me."

### Rocco (`StashOwner`)

**`Mem_StashOwner_RobWarn`** — unlock `_Rob_Accepted`; closes on `_Caught`, `PlateTaken`, `_Rob_Warned`, `_Rob_Done`

- Player (topic label): "Fabien is going to rob you."
- NPC (choice prompt): "Him again? Go on. How, and when?"
- Player: "He'll keep you talking outside while I empty your chests." → [sets: `_Rob_Warned`]
  - NPC: "Will he? Then go along with it. Tell him you're ready, and leave the rest to me. You'll get twenty coin when it's done."
- Player: "Forget it. I made a mistake." → "Then don't waste my time."

**`Mem_StashOwner_RobPaid`** — unlock `_FabienCaught`; closes on `_Rob_Paid`

- Player (topic label): "Fabien came, as I said." [sets: `_Rob_Paid`: 20 gold]
- NPC: "He did, and he won't come again. Here's your twenty. You could have robbed me, and you told me instead. I'll remember that."

**Talk openers** (both `played` = `WorldFact_StashOwner_Robbery_Spoken`, `cancelWhenWitnessed`: if he saw the theft, he has already said so)

- *Together, two hours later:* "Fabien came to my door to say he was sorry, and he talked and talked. The same day, my silver plate was gone. And you turned up in this camp not long before that."
  - Player: "I had nothing to do with it." → "I can't prove it, newcomer. But I've got my eye on both of you. Sleep with one eye open."
  - Player: "I carried your coin to Emil, all ten of it." [requires: `Gate_Clean`] → "You did, and that's the only reason you're still standing here. But I've got my eye on both of you. Sleep with
    one eye open."
- *Alone, two hours later:* "Somebody's been in my chest, newcomer, and my silver plate is gone. If I find out it was you, you'll need eyes in the back of your head."
- *Fabien dead* (`played` = `_FabienDead_Spoken`): "Fabien's dead, I hear. That's one thief less near my chests."

**`CompanyPaper`, while he is wary** (the two hand-in answers, instead of "Fifteen coin"):

- "Blank, stamped, and nobody shouting about it. Ten coin. You'd get fifteen if I trusted you."
- "You had them on you already? Ten coin. You'd get fifteen if I trusted you."

### Aldo (`Cook`)

**`Mem_Cook_RobLesson`** — unlock `DialogueFact_Cook_Intro_Done`, `_Rob_LockAdvice`; closes on `DialogueFact_Cook_ThiefSide_Revealed`. Needed because his lessons open today only for a player who told
Fabien about robbing Rocco's chest in the first quest.

- Player (topic label): "Fabien says you can teach me to open a lock." [sets: `DialogueFact_Cook_ThiefSide_Revealed`, which opens his lessons]
- NPC: "Does he? Then he must like you, because he doesn't say that to many people. Yes, I can teach you, and no, it isn't free. Shall we start?"

**`Mem_Cook_RoccosPlate`** — unlock `_Rob_PlateShared`; closes on `DialogueFact_Cook_RoccosPlate_Heard`

- Player (topic label): "Did you like the plate?"
- NPC: "What plate? I haven't seen a plate, and certainly not a silver one. Would you like something to eat, on the house?"

---

## Rewards

```
rewards:
  onStart: null
  onStepCompleted:
    - stepIndex: 0
      xp: 50
  onDialogue:
    - fact: DialogueFact_BeatenWorker_Rob_Done
      xp: 150
    - fact: DialogueFact_BeatenWorker_Rob_PlateShared
      gold: 40          # the plate sells for 30 elsewhere
    - fact: DialogueFact_BeatenWorker_Rob_LockedTold
      xp: 50
    - fact: DialogueFact_StashOwner_Rob_Paid
      gold: 20
    - fact: DialogueFact_StashOwner_Paper_FullPay
      gold: 5           # and the existing reward on _Paper_Given goes from 15 to 10
  onFailed: null
```

## Open

- **His voice** (soft and calm) has to carry the scene with Rocco: listen to it on "What about soup?" first.

## Implementation Checklist

- [ ] Prerequisites P1–P6
- [ ] Fact assets created
- [ ] QuestSO created — `Assets/_Game/Data/Quests/EverythingRoccoOwns/Quest_EverythingRoccoOwns.asset`
- [ ] Dialogue chains and memories (Fabien, Rocco, Aldo); Rocco's talk openers in the scene
- [ ] PlayerRewardSO assets created, `PlayerReward_CompanyPaper_PaperGiven` lowered to 10
- [ ] Registered — `QuestEventsManager` and `QuestLogUI._allQuests`
- [ ] `docs/World/Areas/area-001/quest-directions.md` completed, directions checked in the scene
- [ ] `quest_report EverythingRoccoOwns` shows no Error / Warning
