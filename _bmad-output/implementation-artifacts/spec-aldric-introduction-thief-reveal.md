---
title: 'Aldric introduction, thief-side reveal through Tam, Dexterity lessons and meals'
type: 'feature'
created: '2026-12-02'
status: 'done'
baseline_commit: 'a5c8e18c'
context:
  - '{project-root}/Assets/_Game/Data/NPCs/DIALOGUE.md'
  - '{project-root}/Assets/_Game/Data/NPCs/TEACHING.md'
  - '{project-root}/Assets/_Game/Data/NPCs/Cook/CLAUDE.md'
  - '{project-root}/Assets/_Game/Data/NPCs/BeatenWorker/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Aldric shows every topic, including all four thief lessons, to a stranger. Nothing introduces him, and nothing ties his secret trade to the rest of the camp.

**Approach:** On the first visit he has a single "Who are you?" topic. After it, he shows his shop and the quest lines, plus a "What else do you do?" question. That question gets a brush-off, unless Tam has sent the player (Tam does this after the player stole from Brann's stash). Then Aldric reveals his thief side and opens his teaching: +1 Dexterity, lockpicking and pickpocketing. Tam's lore becomes "Aldric's secret accomplice". The intro and thieves' quests come in a later spec.

## Boundaries & Constraints

**Always:**
- **Facts:**
  - `DialogueFact_Cook_Intro_Done` (set by the intro topic's start node)
  - `DialogueFact_Cook_ThiefSide_Revealed` (set by the reveal topic's start node)
  - Tam's referral reuses the existing `DialogueFact_BeatenWorker_StashReported`.
- **Intro** `Dialogues/Intro/`: "Who are you?" plays once (`Mem_Cook_Intro`, invalidated by Intro_Done). Lines:
  1. "Aldric Sorn, and this is my canteen, for whatever a cookhouse and a few benches are worth. I'm the cook on paper, but Tob back there does most of the real work at the pots, and I've learned not to get in his way."
  2. "What I do myself is pour. Beer for anyone with the coin, and a heel of bread or a cut of salt pork for those who can't wait for the ration. Now, what brings you to my table?"
- **Intro_Done gate:** added to the `unlockConditions` of `Mem_Cook_Shop`, `_Beer`, `_BarnTip` and `_Tally`. Their other conditions stay.
- **"What else do you do? If your hand manages all of the cooking, you seem to have a lot of free time."** Two memories share this label:
  - **`Dialogues/FreeTime/`**, `Mem_Cook_FreeTime`, repeatable. Unlock: Intro_Done. Invalidated by StashReported. Line: "Free time? I wipe the tables, I count the barrels and I listen to every man in this camp complain about the Company, which fills a day nicely. If you're not here to buy, there's no shortage of people with more time to chat than I have. Go and keep one of them company, hm?"
  - **`Dialogues/ThiefSide/`**, `Mem_Cook_ThiefSide`, plays once. Unlock: Intro_Done + StashReported. Invalidated by Revealed. Lines:
    1. "Free time, he says. You'd be the one who went through Brann's chest, wouldn't you? Don't look at the door, friend, I'm not about to tell him. A camp this size keeps very few secrets, and I make a point of knowing the ones it does."
    2. "Tam thinks well of you, and Tam doesn't think well of many. So, what else do I do? Locks, pockets, and the things people would rather keep to themselves. I've work for quick hands, and I can teach a pair to be quicker. Ask what I can teach you, and we'll see where it leads."
- **Teaching:** `Mem_Cook_Teach` unlocks on Revealed, so all of its rows stay hidden until the reveal. A new first row in `TeachChoice_Cook_Teach` is "+1 Dexterity": StatBased, 50 g, cap 30. Its texts loop back to the list:
  - Confirm: "Again. Lift the cup and set it down, and I shouldn't hear it touch the table. There, quicker than this morning already. Hands are like dough, friend: work them every day and they do what you tell them."
  - At cap: "Your hands are as quick as I can make them. What's left to learn, you'll learn on the job, and faster than I could ever teach it."
- **Tam:** `Text_BeatenWorker_StashReported` chains to a new `_2`: "And if that sort of work comes easy to you, you might go and have a word with Aldric at the canteen. He likes folk who are quick with their hands, and he'll hear about you from me before you get there."
- **Tam's lore:** he is visibly a beaten, worn-out worker, and secretly Aldric's accomplice: a thief nobody suspects. His stash hint tests the newcomer. Rewrite his `CLAUDE.md` (profession, background, a hidden-side row) and `docs/World/NPCs/npc-002`. Note the link in `Cook/CLAUDE.md` and `npc-011`.
- **Shop:** Aldric's `Cook` scene instance gets `Item_Bread` ×5 and `Item_SaltPork` ×5, added to his beer (`NpcShopEditor` or `SerializedObject`).
- Dialogue rules: at most 300 characters per node, no em-dashes, each node's `_id` set to its own GUID.

**Ask First:** any code change; changing a line above.

**Never:** design the intro or thieves' quests; change the lockpick `FactStock`; touch the TMP fallback asset or `Assets/_Recovery/`.

## I/O & Edge-Case Matrix

| Scenario | State | Expected |
|----------|-------|----------|
| First talk | nothing set | only "Who are you?" |
| After the intro | Intro_Done | Shop, FreeTime (+ Beer / BarnTip / Tally when their facts hold); no Teach |
| Not referred | Intro_Done, no StashReported | FreeTime brush-off, can be asked again |
| Referred | StashReported | the same label opens ThiefSide; afterwards Teach shows, FreeTime is gone |
| Tam mocked or dead before reporting | no StashReported | the brush-off for good (no other road yet) |
| Dexterity at 30 | base DEX 30 | at-cap line, nothing charged |

</frozen-after-approval>

## Code Map

- `Data/NPCs/Cook/Memories/*`, `Dialogues/*`, `Teachings/Teach/*` -- topics, gates, teach rows
- `Data/NPCs/BeatenWorker/Dialogues/StashReported/` -- Tam's referral
- `Data/NPCs/BlackSmith/Teachings/Training/TeachChoice_Blacksmith_Training.asset` -- StatBased row pattern (`statToUpgrade` 1 = Dexterity)
- `Editor/NPCs/NpcShopEditor` and `Scenes/StartingTown.unity` -- Cook stock
- `NPCMemoriesAutoSync` (`Game/Dev/Sync All NPC Memories`) -- adds the new memories to `NPC_Cook.memories`

## Tasks & Acceptance

**Execution:**
- [x] `Data/NPCs/Cook/` -- 2 facts, Intro / FreeTime / ThiefSide topics and memories, gate edits, the Dexterity row and its texts (`Text_Cook_Dexterity_Confirm` / `_AtCap`), memory sync, `_id` check
- [x] `Data/NPCs/BeatenWorker/Dialogues/StashReported/` -- `_2` node
- [x] `StartingTown.unity` -- food in the Cook's stock, save the scene
- [x] Docs -- Cook and Tam `CLAUDE.md`, `npc-002`, `npc-011`, `Scenes/STARTING_TOWN.md` (Cook stock line, if it is listed there)
- [x] `quest_report audit` + Quest Explorer validator, EditMode tests

**Acceptance Criteria:**
- Given a new game, when the player talks to Aldric, then only "Who are you?" shows. After it, the shop sells beer, bread and salt pork.
- Given Tam's stash report played, when the player asks Aldric "What else do you do?", then he reveals his thief side and the teach topic shows +1 Dexterity plus the lockpicking and pickpocket rows (subject to their existing gates).
- Given the audit, then no new error or warning appears.

## Spec Change Log

- **2026-12-02, review (3 reviewers, Valentin's decisions):**
  - **Intent gap, Valentin chose (c):** Worker's Soup and Worker's Sandwich each carry a +5 Max HP first-meal bonus and
    are the payoffs of Tob's `WorkersRation` (soup "sold by no one") and `WorkersSandwich` quests; selling them would
    skip both. Aldric sells `Item_Bread` ×5 and `Item_SaltPork` ×5 instead (no bonus), and his intro line now says
    "a heel of bread or a cut of salt pork for those who can't wait for the ration". The frozen block was updated to match.
    KEEP: no meal with a first-meal bonus in Aldric's starting stock.
  - **Single road, Valentin chose (a), accepted for now:** the reveal needs Tam's stash report, which needs the
    "I don't have any money for food." hint; the kind path, a mocked Tam or a dead Tam close it (and with it all of
    Aldric's teaching). Deferred: more roads later.
  - **Fact name:** the frozen text's `DialogueFact_BeatenWorker_StashReported` is the existing
    `DialogueFact_HiddenStash_Reported` (`Data/Quests/HiddenStash/`), set at the end of Tam's StashReported chain.
  - **Patches:** quest docs list the intro gate on `Mem_Cook_Beer` / `_BarnTip` / `_Tally`; Tam's sheet note about the
    arrival beating moved back out of the hidden-side paragraph; the Dexterity row is documented as 50 g + 1 LP.
  - **Deferred:** Dexterity at-cap line unreachable while the row is unaffordable (teach system); Tam still refers the
    player to a dead Aldric.
  - **Rejected:** facts written on chain start (they are written at chain end), intro ending closes the dialogue (the
    topic list returns), enum values (StatBased 1 / Dexterity 1 verified), Tam's lockpick (in his pocket), teach-row
    index shift (teach rows have no seen state), old saves (dev saves only).

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode -- all green
- MCP `quest_report audit` -- no new issues

**Manual checks:**
- Play StartingTown through MCP: talk to Aldric (intro only), set StashReported, then check the reveal, the teach rows and the Dexterity cap. Screenshots to Valentin.

## Suggested Review Order

**Gating (entry point)**

- Two same-label memories: the reveal needs the intro and Tam's referral, and plays once.
  [`Mem_Cook_ThiefSide.asset:15`](../../Assets/_Game/Data/NPCs/Cook/Memories/Mem_Cook_ThiefSide.asset#L15)

- The repeatable brush-off, hidden once Tam has referred the player.
  [`Mem_Cook_FreeTime.asset:15`](../../Assets/_Game/Data/NPCs/Cook/Memories/Mem_Cook_FreeTime.asset#L15)

- Intro: the only topic until it has played.
  [`Mem_Cook_Intro.asset:15`](../../Assets/_Game/Data/NPCs/Cook/Memories/Mem_Cook_Intro.asset#L15)

- Teaching now waits for the reveal; Shop (and Beer / BarnTip / Tally) for the intro.
  [`Mem_Cook_Teach.asset:15`](../../Assets/_Game/Data/NPCs/Cook/Memories/Mem_Cook_Teach.asset#L15)
  [`Mem_Cook_Shop.asset:15`](../../Assets/_Game/Data/NPCs/Cook/Memories/Mem_Cook_Shop.asset#L15)

**Dialogue**

- Aldric's intro: cook on paper, Tob cooks, he pours.
  [`Text_Cook_Intro.asset:15`](../../Assets/_Game/Data/NPCs/Cook/Dialogues/Intro/Text_Cook_Intro.asset#L15)

- The reveal, naming Tam and opening the teaching.
  [`Text_Cook_ThiefSide.asset:15`](../../Assets/_Game/Data/NPCs/Cook/Dialogues/ThiefSide/Text_Cook_ThiefSide.asset#L15)

- Tam's referral, the end of his stash-report topic.
  [`Text_BeatenWorker_StashReported_2.asset:15`](../../Assets/_Game/Data/NPCs/BeatenWorker/Dialogues/StashReported/Text_BeatenWorker_StashReported_2.asset#L15)

**Teaching and stock**

- New first row: +1 Dexterity, 50 g + 1 LP, cap 30, texts loop back.
  [`TeachChoice_Cook_Teach.asset:19`](../../Assets/_Game/Data/NPCs/Cook/Teachings/Teach/TeachChoice_Cook_Teach.asset#L19)

- Cook stock override: bread ×5 and salt pork ×5 beside the beer.
  [`StartingTown.unity:351811`](../../Assets/_Game/Scenes/StartingTown.unity#L351811)

**Docs**

- Aldric's sheet: intro, the two-memory question and how to add a road, teaching, shop.
  [`CLAUDE.md:64`](../../Assets/_Game/Data/NPCs/Cook/CLAUDE.md#L64)

- Tam's hidden side.
  [`CLAUDE.md:49`](../../Assets/_Game/Data/NPCs/BeatenWorker/CLAUDE.md#L49)
  [`npc-002-beaten-worker.md:27`](../../docs/World/NPCs/npc-002-beaten-worker.md#L27)

- Quest docs list the intro gate on Aldric's quest topics.
  [`TitheBarnShortfall.md:303`](../../docs/World/Quests/TitheBarnShortfall.md#L303)
