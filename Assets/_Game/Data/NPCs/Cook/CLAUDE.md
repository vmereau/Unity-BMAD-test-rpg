# CLAUDE.md — Assets/_Game/Data/NPCs/Cook

> Loaded when Claude accesses this NPC's data. Character sheet for Aldo Serra (Camp Cook) — read it before writing any dialogue, memory or behaviour for this NPC.

---

## Core Identity

| Field | Value |
|-------|-------|
| **Name** | Aldo Serra |
| **Nickname / Known As** | "Old Aldo", "the Cook" |
| **Profession** | Camp cook on paper (Tonio does most of the cooking; Aldo pours and serves); discreet fence, thief and information broker (secret). Fabien (`BeatenWorker`) is his secret accomplice and scout |
| **Faction / Affiliation** | Unaffiliated (covert contacts among merchants and criminals) |
| **Location** | The canteen, Altenau Camp worker area |
| **Age** | Late 40s |
| **Fighting tier** | Untrained (`CombatStyle_Untrained`), combo up to 2 — `Data/NPCs/CLAUDE.md` → Fighting tier |

---

## Personality

| Field | Value |
|-------|-------|
| **Alignment** | Neutral self-serving — helps those who pay, harms those who threaten |
| **Traits** | Shrewd, amiable, patient, secretive, observant |
| **Fears / Flaws** | Old debts catching up; being exposed as more than a cook |
| **Desires / Goals** | Accumulate enough coin to disappear cleanly; keep his network intact |

---

## Speech Style

| Field | Value |
|-------|-------|
| **Speech level** | Trade |
| **Main trait** | Answers a question with a question |
| **Tone** | Warm and welcoming on the surface; careful and measured underneath |
| **Vocabulary** | Common folk speech with an innkeeper's hospitality, occasionally too precise for a simple cook |
| **Quirks** | Wipes the serving table even when it is already clean; answers questions with questions; turns the talk back to the guest; never volunteers information unprompted |
| **Taboo Topics** | His life before the camp; what he keeps under the pots; who he reports to |

**Sample line:**
> "You look like you've had a long road. Sit, eat, and tell me what's on your mind, and I'll forget the half you shouldn't have said."

---

## Background

Aldo Serra ran a modest inn in the capital before a failed deal left him owing debts to people who do not forgive. He signed on with the Company to disappear, took over the camp canteen, and quietly rebuilt — this time trading in information, lockpicks and discreet services rather than just ale. He leaves the pots to Tonio and keeps the beer and the till himself, which leaves him the time his other trade needs. Fabien, the beaten worker nobody looks at twice, is his eyes and hands in the camp: he finds the newcomers worth knowing, tests them, and sends the good ones to the canteen. Friendly by habit and dangerous by necessity, he has survived long enough to know that patience and a warm smile outlast most weapons.

---

## Dialogue Writing Rules (NPC-specific)

- Keep warmth on the surface even when discussing suspicious or dangerous topics
- Never directly accuse or threaten — Aldo deflects with hospitality
- Respond to personal questions about his past with a change of subject or a question back at the player
- He doesn't ramble about himself; he lets the guest talk and keeps his own lines easy and hospitable

---

## Asset Reference

| Asset | Path |
|-------|------|
| Intro | `Dialogues/Intro/` ("Who are you?", `Mem_Cook_Intro`): the only topic on the first visit. It plays once and sets `DialogueFact_Cook_Intro_Done`. Every other topic needs that fact (Shop, Beer, BarnTip and Tally have it in their `unlockConditions`, the two "What else do you do?" topics too). spec-aldric-introduction-thief-reveal |
| What else do you do? | Two memories share the label "What else do you do? If your hand manages all of the cooking, you seem to have a lot of free time.": `Dialogues/FreeTime/` (`Mem_Cook_FreeTime`, repeatable brush-off, invalidated by the referral) and `Dialogues/ThiefSide/` (`Mem_Cook_ThiefSide`, one-shot reveal, sets `DialogueFact_Cook_ThiefSide_Revealed`). **Referral** = Fabien's stash report (`DialogueFact_HiddenStash_Reported`; Fabien's last line sends the player here). `Mem_Cook_FreeTime` is also invalidated by `ThiefSide_Revealed` itself, so any road that sets the reveal closes the brush-off. The second road is the note (StrangeNote, below). `ThiefSide_Revealed` is the entry fact of the lockpicking / pickpocket introduction quest and the thieves' questline (designed later) |
| StrangeNote (the note road) | Aldo leaves `Item_AldricsNote` ("If you read this, come see me. Aldo.") in `Canteen/StoreChest`, bait for quick hands; the store's back door is locked (Expert lock, latch inside), so the way in is past Tonio. Taking it sets `WorldFact_Cook_NoteTaken` (quest start); taking a beer there sets `WorldFact_Cook_StoreBeerTaken`. Two memories share the label "I found a note in your store chest. It says to come and see you." (both need the take + `Intro_Done`): `Dialogues/Note/` (`Mem_Cook_Note`, invalidated by `Note_Mentioned` and by `ThiefSide_Revealed`: the reveal itself) and `Dialogues/NoteTrusted/` (`Mem_Cook_NoteTrusted`, needs `ThiefSide_Revealed`: "I already trust you, Fabien saw to that"). Both end on the shared `Choice_Cook_Note_Beers` ("if you took some, consider them a gift of goodwill"): "I did not take the beers." (gate `Mem_Cook_BeersLeft`), "I'll make good use of them." (gate `Mem_Cook_BeersTaken`) and the lie, "I did not take the beers." again with the beers taken (same gate, `Text_Cook_Note_LiedBeers`: Aldo says he counts his beer and that the player took some; same reward); each sets `DialogueFact_Cook_Note_Mentioned` (quest completed, 50 XP) plus `extraFacts` `DialogueFact_Cook_ThiefSide_Revealed`. The start nodes set no fact, so the topic stays until an answer is picked. The trusted lines name Fabien: a later road that reveals without Fabien must gate `Mem_Cook_NoteTrusted` on `DialogueFact_HiddenStash_Reported` and add its own variant. `Start_Cook_NoteTrusted` sets `DialogueFact_Cook_NoteTrusted_Heard` when its chain ends (read by TamSent below) |
| Fabien sent me | `Dialogues/TamSent/` ("Fabien sent me. He said you'd hear about me from him.", `Mem_Cook_TamSent`, one-shot `DialogueFact_Cook_TamSent_Done`): Fabien's referral (`DialogueFact_HiddenStash_Reported`) when the note road already revealed Aldo's trade (`DialogueFact_Cook_Note_Mentioned`), so Fabien's promise that Aldo "will hear about you" is answered. Closed by `DialogueFact_Cook_NoteTrusted_Heard`: in the Fabien-first order the trusted note topic already names Fabien |
| Teaching | `Teachings/Teach/` ("What can you teach me?", `Mem_Cook_Teach`, unlocked by `DialogueFact_Cook_ThiefSide_Revealed`): one `TeachChoice_Cook_Teach` with +1 Dexterity (default training curve, cap 30, `Text_Cook_Dexterity_Confirm` / `_AtCap`), Beginner / Expert Lockpicking (50 / 120 g) and Beginner / Expert Pickpocketing (50 / 120 g, spec-pickpocket-teaching-and-marks). Each skill row shows through a gate memory on a `SkillFact` (`Mem_Cook_Lockpicking_*`, `Mem_Cook_Pickpocket_*`: hidden once learned, Expert needs Beginner); each confirm text loops back to the list. Topic-level assets are named `*_Cook_Teach`; the per-row texts keep their skill / stat names (`Text_Cook_Lockpicking_Confirm*`, `Text_Cook_Pickpocket_Confirm*`, `Text_Cook_Dexterity_*`). The thieves' quests are expected to move the skill rows' gate from the reveal onto their own outcomes |
| Shop | `Dialogues/Shop/` ("What do you sell?") + `Mem_Cook_Shop`, shown after the intro; starting stock `Item_Beer` ×10, `Item_Bread` ×5, `Item_SaltPork` ×5 (no meals: soup and sandwich are Tonio's quest payoffs) on the `Cook` instance in `StartingTown.unity`. `Item_Lockpick` ×10 join it once `SkillFact_BeginnerLockpicking_Learned` is true (root `Cook_LockpickStock`, `FactStock`, done fact `WorldFact_Cook_LockpickStock_Added`); his beginner-lockpicking confirm line sends the player to the shop |
| TitheBarnShortfall | `Dialogues/BarnTip/` (5 gold, quest started, until Vogel is caught) and `Dialogues/Tally/` (5 gold, unlocked by `DialogueFact_FarmReeve_Shortfall_NeedProof`: Rocco keeps tally slips in his stash) |
| ManagersBottle | Beer at 10 gold is in the shop. `Dialogues/Beer/` ("Basile sent me for a beer.", `Mem_Cook_Beer`): unlocked by `DialogueFact_WarehouseManager_Bottle_Money`, one beer for 5 gold (`PlayerReward_ManagersBottle_BeerOsgarSent`), then gone (`DialogueFact_Cook_Beer_OsgarSent`), and also hidden once the quest is over (`QuestFact_ManagersBottle_Completed`, or Basile dead: `KilledFact_WarehouseManager`) |
| Champion | `Dialogues/Champion/` (`Mem_Cook_Champion`): one-shot line about the new champion, unlocked by `Data/Arena/WorldFact_Arena_Won_Cassius` + `DialogueFact_Cook_Intro_Done`, gone once heard (`DialogueFact_Cook_Champion`; spec-arena-fights-8-champion-lines) |
| TheSweepings | `Dialogues/Sweepings/` (`Mem_Cook_Sweepings`): he buys the grain sack Gerrit meant for the Wretches' Corner. Doesn't count as a favour (`docs/World/Quests/TheSweepings.md`) |
