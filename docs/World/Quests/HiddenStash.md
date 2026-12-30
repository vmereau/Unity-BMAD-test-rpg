# Food for Fabien (The Hidden Stash)

- ID: quest-001 / `HiddenStash` (id, asset and fact names kept from the original stash quest; the journal title is "Food for Fabien").
- Location: Company Encampment. Optional theft path: the gang house by the lake.
- Giver: Fabien (he points, never assigns). Optional stash owner: Rocco (npc-003).
- Status: implemented, in its first version. **The rewrite below is agreed (Valentin, 2026-12-30), status `ready`, not built yet.**

Fabien's stash topic ("Is there really nothing I can do for you?") only appears after the player offers help in his opener, and never after mocking him. He says he is hungry and doesn't care where food comes from. Either answer starts the quest (`DialogueFact_HiddenStash_Asked`, set when the topic ends): "I'll find you something." or "I don't have any money for food.", which also makes him point at Rocco's chest (`DialogueFact_HiddenStash_Hint`).

The quest ends by handing Fabien food through his "I brought you something to eat." topic, which opens the Give window:

| Ending | Choice | Accepted items | Fact | Reward |
|---|---|---|---|---|
| Base | "Here, this should help." | Ready-to-eat food: Apple, Bread (`PotionItemSO._readyToEat`) | `DialogueFact_HiddenStash_FedFood` | 50 XP |
| Better | "Here, I've got something even better than you hoped for." (only shown while the player holds a meal) | Any cooked meal | `DialogueFact_HiddenStash_FedMeal` | 100 XP, fact kept for later content |

The given item moves into Fabien's inventory. "Not yet." leaves the topic open, and "I don't have any money for food." replays the chest hint from that topic too.

**Optional theft path:** Rocco stands on the ramp, before the gang house door, from 06:00 to 18:00 and goes to the gang fire from 18:00 to 06:00. The room and the balcony are a restricted area at any hour (his and Ketch's). Ketch is on the deck below from 06:00 to 21:00 and in the basement from 02:00 to 03:00: he hears a player who walks by the food chest, not one who sneaks. He has two unlocked chests against the lake wall, behind him and with no restock: the food chest holds five bread and two apples, the goods chest 25 gold coins and things of other quests and loot (Rocco's tally slips, the tunnel and basement keys, a silver plate): taking only those does not count here. Taking food or a coin sets `World.HiddenStash.Taken` (journal only); merely opening a chest does not. Collected coins immediately increase the player's gold balance. After the hint, telling Fabien "You were right about Rocco's chest. I helped myself." (true for food or gold) gives 25 XP and does **not** complete the quest.

Mocking Fabien closes every quest topic for good. Being seen stealing uses the normal theft pursuit/scold and does not fail the quest; being caught in the room or on the balcony, even with empty hands, is one warning, then a fight within a day. Killing Rocco frees his property using the normal ownership rule. Facts and remaining contents survive save/load.

## Journal

The journal shows NEXT as soon as the quest starts, before Fabien has said anything about Rocco. So the optional step's description only says to find food (Aldo sells bread), and where the chest is comes with the entry of its first part (`DialogueFact_HiddenStash_Hint`). The start entry says where Fabien sits and when he sleeps. Progress label: "Rocco's chest".

## Authored data

`Assets/_Game/Data/Quests/HiddenStash/Quest_HiddenStash.asset` reads:

| Fact | Setter | Purpose |
|---|---|---|
| `Dialogue.Played.HiddenStash.Asked` | Fabien's StashHint start node (topic end) | Start |
| `Dialogue.Played.HiddenStash.Hint` | Fabien's "no money" choices (StashHint, Feed) | Optional step, part 1 |
| `World.HiddenStash.Taken` | `ContainerTakeFact` on `HiddenStashQuest/BrannsFoodChest` (food) and `BrannsStash` (gold) | Optional step, part 2 |
| `Dialogue.Played.HiddenStash.FedFood` | Fabien's Feed choice (ReadyFood) | Completion (base) |
| `Dialogue.Played.HiddenStash.FedMeal` | Fabien's Feed choice (Meal) | Completion (better) |
| `Dialogue.Played.HiddenStash.Reported` | Fabien's StashReported start node | Side reward only (not read by the quest) |
| `KilledFact_BeatenWorker` | Fabien's death | Failed part: "Fabien is dead. Food won't help him now." |

Rewards: `Data/Rewards/PlayerReward_HiddenStash_FedFood` / `_FedMeal` / `_Reported` (Dialogue fact type, on `Player.prefab` `PlayerRewards`).

`HiddenStashQuest` is a hand-owned root outside `Area1_Blockout`. Its two chests and Rocco have distinct PersistentID facts; a chest's killed identity is also its save key. Builders never own the encounter. A layout change to the gang house requires checking these hand-owned placements.

## Verification route

New game → talk to Fabien, offer help → stash topic, either answer → Feed topic with no food (food row red, meal row hidden), Cancel the Give window once, then give an apple (base) or a cooked meal (better) on another save. Separately: "no money" → take from Rocco's chest after dusk → "You were right about Rocco's chest. I helped myself." (+25 XP, quest still open). Save/load after each phase and confirm no restock, duplicate loot, or duplicate rewards.

---

# Rewrite of 2026-12-30: a mischievous Fabien

> Status: `ready`. Build with `/quests:implement HiddenStash`. Everything above describes what the game plays today.
> Who he is now: `docs/World/NPCs/npc-002-beaten-worker.md`.

**What changes:** who Fabien is and what he says. He isn't starving, he loves good food, and his black eye comes from Rocco. **What stays:** the structure. Handing him food or a
cooked meal ends the quest, and telling him about Rocco's chest is a bonus that doesn't.

## Design

```
weight:  light                # a short errand that introduces him; the big robbery of Rocco comes next, as a full quest (to design)
story:   none                 # first step of Fabien's friendship (story-spine.md -> Fabien)
turn:    none
routes:
  - buy or pick up bread or an apple: trade
  - cook a meal: craft
  - take it from Rocco's chest: theft
exclusive_steps:  0
facts_read_later: 1           # DialogueFact_HiddenStash_FedMeal: "I won't forget it", for the cell under the keep (to design)
```

| Broken state | Answer |
|---|---|
| Fabien dead before the offer / during the quest | Never offered / fails: "Fabien is dead. Food won't help him now." |
| Aldo dead (he sells the bread) | Continues: food is found elsewhere, Rocco's chest included. The bonus plays without the line about Aldo (exists) |
| Rocco dead | Continues: his chest belongs to nobody. The answer to "I don't have any money for food." changes (below), and the bonus topic closes: robbing a dead man is no trick. Aldo's note (`StrangeNote`) still leads to Aldo |
| Food already in the bag before the offer | Continues: the hand-over topic is there as soon as the quest starts |
| Food eaten, sold or stored | Continues: any other food will do |
| Rocco's chest emptied before meeting Fabien | Continues: the bonus topic shows once the quest has started |
| Fabien gone to the fort before he is fed | Can't be: he doesn't leave before the end of his next quest (`EverythingRoccoOwns.md`), which this one opens |

| Outcome | Mark | Link |
|---|---|---|
| Fed (food or meal) | He becomes Friendly. Hobb: "Fabien told me you brought him something to eat. That was good of you." (exists) | Hobb names him and the food |
| Fed a cooked meal | To design: what is left of "I won't forget it" in the cell under the keep | The same words |
| Told about Rocco's chest | Aldo: "Fabien thinks well of you, and he doesn't say that of many people." (exists) | Fabien said that Aldo would hear about the player |
| Friendship closed by the harsh answer | Only "...Not really, no. I'm tired. Leave me be." is left (exists) | The answer itself |
| Fabien dead | His place by the fire is empty | |

## Dialogue

*(exists)*: the text in the game stays, with its recording.

### The first talk (`Greeting/`)

- Player (topic label): "What happened to your eye?"
- NPC: "Rocco hit me. I was in the gang house at noon, with my hand in his food chest, and he was standing at his door with his back to me. I'd have got away with it, too, if I
  hadn't stopped to eat one of his apples. He heard me chewing."
- Player: "Let me help you." [sets `DialogueFact_BeatenWorker_OfferedHelp`]
  - NPC: "That's kind of you. The eye will mend by itself. The apple was worth it, by the way. I'm Fabien."
- Player: "You're a thief. He should have hit you harder." [sets `DialogueFact_BeatenWorker_Mocked`: closes the friendship for good]
  - NPC: "...Right. I thought you'd be better company than that. Leave me be."
- Player: "Then I'll leave you be." [no fact, the talk stays open]
  - NPC: "Come back when you like. I'll be here, looking handsome."

### The offer (`StashHint/`)

- Player (topic label): "Are you still hungry?" [sets `DialogueFact_HiddenStash_Asked`: starts the quest]
- NPC: "I never say no to that question."
- NPC (choice prompt): "If you come across a little something to eat, I'd gladly take it."
- Player: "I'll find you something."
  - NPC: "Take your time. The longer I wait, the better it tastes."
- Player: "I don't have any money for food." [sets `DialogueFact_HiddenStash_Hint`]
  - NPC: "Rocco keeps bread and apples in a chest in the gang house, down by the lake. He guards it all day like a hen on her eggs, but after six he goes off to the
    gang fire."
  - NPC: "I'd go myself, but with this eye he'd know me from the other side of the lake. He hasn't had a good look at you yet. And if it comes out of his chest, it'll taste even
    better."
  - Rocco dead, instead of these two: "Rocco's dead, so nobody is guarding his food any more. It's in the chest in the gang house, down by the lake. Help yourself, and bring me
    an apple."

### Handing it over (`Feed/`)

- Player (topic label) *(exists)*: "I brought you something to eat."
- NPC (choice prompt) *(exists)*: "For me? Let's see what you've got, then. You didn't have to, you know."
- Player *(exists)*: "Here, this should help." [bread or an apple; sets `DialogueFact_HiddenStash_FedFood`, 50 XP, completes]
  - NPC: "Well, it's a start. No, I mean it, thank you. I'll close my eyes and call it a roast." (replaces both texts of today)
- Player *(exists)*: "Here, I've got something even better than you hoped for." [a cooked meal; sets `DialogueFact_HiddenStash_FedMeal`, 100 XP, completes]
  - NPC *(exists)*: "A cooked meal? Out here? Somebody stood over a pot for this, and then you carried it all the way over to me."
  - NPC *(exists)*: "I don't know what to say. Nobody's done something like this for me in years, and I'd stopped expecting it. I won't forget it, I promise you that."
- Player *(exists)*: "Not yet." NPC *(exists)*: "That's alright. Bring it when you can."
- Player *(exists)*: "I don't have any money for food." The same answers as in the offer.

The cooked meal is the one time he is serious. Keep it that way: the cell under the keep comes back to it.

### The bonus (`StashReported/`)

- Player (topic label) *(exists)*: "You were right about Rocco's chest. I helped myself." [sets `DialogueFact_HiddenStash_Reported`, 25 XP, doesn't complete the quest]
- NPC: "You did? Then that's the best news I've had all week. Did he look stupid? He always looks stupid. Keep it out of sight, though, because he counts everything."
- NPC *(exists)*: "And if that sort of work comes easy to you, you might go and have a word with Aldo at the canteen. He likes folk who are quick with their hands, and he'll hear
  about you from me before you get there." (left out when Aldo is dead, as today)

## Journal

| Where | Text |
|---|---|
| Description | Fabien has a black eye from Rocco and a weakness for good food. Bread or an apple would do, and something cooked would please him more. If it came out of Rocco's chest in the gang house, he'd enjoy it twice. |
| Start | Fabien never says no to something to eat. Bread or an apple would do. He sits by the fire in the Washing Yard, the one with the iron kettle, beside the warehouse ramp. He sleeps from ten at night until six. |

The other entries stay.

## What to build

- **Texts:** 12 new NPC texts to record, plus the copy used when Aldo is dead, and 3 new player texts. `Text_BeatenWorker_Greetings_Help_2` and
  `Text_BeatenWorker_Feed_Food_2` are no longer used.
- **`Mem_BeatenWorker_StashReported` and `_AldricDead`:** drop `DialogueFact_HiddenStash_Hint` from the unlocks (his first line already names the chest), and add
  `KilledFact_StashOwner` to the invalidations.
- **"I don't have any money for food.":** two gated rows per choice node, on `KilledFact_StashOwner` true or not.
- **No beating behind him any more:** his wounds and his recovery wait for the arrival's rework (session *Rework the introduction as an interactive tutorial*), and so does
  `_availableAfter` = `WorldFact_Arrival_Done`.
- **Rocco's chest** is split in two since 2026-12-30, food on one side, documents and goods on the other (`spec-rocco-two-chests-gang-house`). Check every "chest" above, and "He keeps those slips
  in the chest in the gang house, with his bread" (`BarnTally`).
- **His voice** was cast soft and calm: listen to it on a funny line before recording the rest.
- `docs/World/Areas/area-001/quest-directions.md` repeats the journal entries: update it with the assets.
