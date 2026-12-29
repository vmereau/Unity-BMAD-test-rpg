# Quest Spec — StrangeNote

> Template version: 1.1
> Status: `implemented`
> Spec path: `docs/World/Quests/StrangeNote.md`
> Design with `/quests:design`, build with `/quests:implement StrangeNote`, check with `/quests:audit StrangeNote`.

The general opening road to Aldo's thief side, open from the start of the game (the other road is Fabien's stash
report, spec-aldric-introduction-thief-reveal). Aldo leaves a note in the chest of the canteen store, bait for quick
hands: "If you read this, come see me. Aldo." The store is a restricted area (`RA_CookhouseStore`, owners Aldo and
Tonio, all hours), and its back door is now locked, so the player goes through the kitchen past Tonio, sneaks into the
store and opens the chest. Taking the note starts the quest; mentioning it to Aldo completes it and reveals his
thief side (`DialogueFact_Cook_ThiefSide_Revealed`): his teaching and the rest of the thieves' questline open. The
beers beside the note are a test of their own: Aldo calls them a gift of goodwill.

## Prerequisites (build these first, in `/quests:implement` or a `gds-quick-dev` spec)

| # | Need | Notes |
|---|---|---|
| P1 | **`Item_AldricsNote`** (new quest item) | `Data/Items/Quest/Item_AldricsNote.asset`, `ItemSO`, itemName "Folded Note", description: `A scrap of paper folded twice, in a neat, careful hand: "If you read this, come see me. Aldo."`, `isQuestItem` 1, `maxStacks` 1, buy / sell 0, no world prefab. Needs its **own icon** (`Art/UI/Items/`, `items:icon-prompt`): generate through Meshy only after the user approves the cost, never OpenRouter |
| P2 | **Note and beer facts on `Canteen/StoreChest`** | Add 1 × `Item_AldricsNote` to the chest (keeps its 3 × `Item_Beer`). Two `ContainerTakeFact` components on the scene instance, `_fact` set on the instance (not a prefab override, `FACT_OBJECTS.md`): allowlist `Item_AldricsNote` → `WorldFact_Cook_NoteTaken`; allowlist `Item_Beer` → `WorldFact_Cook_StoreBeerTaken`. Rocco's stash already carries two (`StashOwner/CLAUDE.md`) |
| P3 | **Locked back door of the store** (west delivery door, onto the alley, world z ≈ 22..23.6) | Remove the model's fixed open leaf from that doorway (`models/cookhouse/Source~/build_cookhouse.py`, then `Build Cookhouse Prefab`, `Place Area 1 Canteen`, terrain capture if levelled, NavMesh rebake). Place a `Door Base` instance in the doorway (hand-owned, outside the regenerated `Cookhouse` / `Dressing` roots so a rerun keeps it): `Lockable` locked, `_requiredSkill` = Expert Lockpicking, **no key**; `Ownership` = `NPC_Cook`; a `DoorLatch` on the store side (no `_unlatchedFact` needed), so the player can slip out after looting. Its +Z side must face into the store (`IsOnLatchSide`). No key → `DoorNavLink` area `LockedDoor`: no NPC paths through (none uses it today). Update `CookhousePrefabTests` (clear doorways) if the delivery doorway check changes, and `Prefabs/World/Cookhouse/CLAUDE.md` → Known limits ("store closed by the restricted area only") plus `Scenes/STARTING_TOWN.md` → Canteen |

Nothing is pocketable: the door has no key, and the note is in a chest, not on an NPC.

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `StrangeNote` (asset `Quest_StrangeNote`) |
| `title` | Strange Note |
| `description` | I found a note in a chest in the canteen store: "If you read this, come see me. Aldo." Do I mention the note to Aldo, the camp's cook? |

---

## Facts

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| `WorldFact_Cook_NoteTaken` | `WorldFact` | `ContainerTakeFact` on `StoreChest`, first take of `Item_AldricsNote` (P2). `Data/Facts/` |
| `WorldFact_Cook_StoreBeerTaken` | `WorldFact` | `ContainerTakeFact` on `StoreChest`, first take of `Item_Beer` (P2). `Data/Facts/` |
| `DialogueFact_Cook_Note_Mentioned` | `DialogueFact` | Both answers of `Choice_Cook_Note_Beers` (`dialogueFact`) |

### Already exists (reference only)

| Asset name | Type | Where it lives |
|---|---|---|
| `DialogueFact_Cook_Intro_Done` | `DialogueFact` | `Data/Facts/` — gate of every Aldo topic but the intro |
| `DialogueFact_Cook_ThiefSide_Revealed` | `DialogueFact` | `Data/Facts/` — set today by `Start_Cook_ThiefSide` (Fabien's road); here also an `extraFacts` of both beer answers. Unlocks `Mem_Cook_Teach`; entry fact of the thieves' questline |
| `DialogueFact_HiddenStash_Reported` | `DialogueFact` | `Data/Quests/HiddenStash/` — Fabien's referral (read only through the reveal) |
| `KilledFact_Cook` | `KilledFact` | `Data/Enemies/StartingTown/Generic/` (`NPC_Cook._killedFact`) |

---

## Quest Conditions

```
startPart:
  fact:  WorldFact_Cook_NoteTaken
  entry: "I took a note from a chest in the canteen store. Aldo wants to see whoever reads it. By day he stands outside the canteen, the slate roof beside the stage."

completedParts:     # ANY true → completed
  - fact:  DialogueFact_Cook_Note_Mentioned
    entry: "I told Aldo about his note. He has a use for quick hands, and he's willing to teach me."

failedParts:        # the giver / hand-in NPC's death (validator V24)
  - fact:  KilledFact_Cook
    entry: "Aldo is dead. Whatever he wanted from me, I'll never know."

notes: []           # nothing pocketable (no key, note not on an NPC)
```

---

## Steps

None. Taking the note is the start, mentioning it is the end.

---

## Quest Dependencies

```
reads: []
read_by:
  - Mem_Cook_Teach: unlocks on DialogueFact_Cook_ThiefSide_Revealed, which this quest's answers set
  - Mem_Cook_ThiefSide: already invalidated by ThiefSide_Revealed (Fabien's reveal closes after the note road)
  - Mem_Cook_FreeTime: ADD DialogueFact_Cook_ThiefSide_Revealed to its invalidations (the brush-off goes once the
    note has revealed Aldo's trade; today it only closes on Fabien's referral)
  - thieves' questline (designed later): entry fact ThiefSide_Revealed
  - Mem_Cook_TamSent (added by the audit, 2026-12-02): "Fabien sent me." unlocks on DialogueFact_HiddenStash_Reported +
    DialogueFact_Cook_Note_Mentioned (note road revealed first, Fabien's referral after or unused), one-shot
    DialogueFact_Cook_TamSent_Done; closed by DialogueFact_Cook_NoteTrusted_Heard (set by Start_Cook_NoteTrusted:
    in the Fabien-first order the trusted note topic already names Fabien). Answers Fabien's "he'll hear about you from me"
```

---

## NPC Involvement

```
npcs:
  - npc: Cook (Aldo Serra)
    exists: true
    folder: Assets/_Game/Data/NPCs/Cook/

    memories:
      - asset: Mem_Cook_Note
        unlock:     [WorldFact_Cook_NoteTaken, DialogueFact_Cook_Intro_Done]
        invalidate: [DialogueFact_Cook_Note_Mentioned, DialogueFact_Cook_ThiefSide_Revealed]
        dialogue_topic: Note   # Dialogues/Note/
        # Start node sets NO fact: both facts come from the answers, so closing the dialogue at the beer choice
        # leaves the topic open and it can be played again.
        dialogue:
          - Player (topic label): "I found a note in your store chest. It says to come and see you."
          - NPC: "Did I write that? A chest that isn't yours, in a room that isn't yours, and here you stand telling me about it. Most folk would keep very quiet about a find like that. You didn't. Now why is that, I wonder?"
          - NPC: "I like people with quick hands, friend. I've work for somebody who can open a lock or empty a pocket, and I can teach you to do it better. Ask me what I can teach you. And what do you mean to do with it all, I wonder?"
          - → Choice_Cook_Note_Beers (below)

      - asset: Mem_Cook_NoteTrusted   # same label; the player already got the reveal through Fabien
        unlock:     [WorldFact_Cook_NoteTaken, DialogueFact_Cook_Intro_Done, DialogueFact_Cook_ThiefSide_Revealed]
        invalidate: [DialogueFact_Cook_Note_Mentioned]
        dialogue_topic: NoteTrusted   # Dialogues/NoteTrusted/, start node sets no fact
        dialogue:
          - Player (topic label): "I found a note in your store chest. It says to come and see you."
          - NPC: "My note? So you've been through my store as well. I left it there to find people with quick hands, and then Fabien sent you to me anyway. You can't blame an old cook for trying twice, can you?"
          - NPC: "You've no need of it now, friend. I already trust you, Fabien saw to that, and a little rummaging in my store won't change my mind. If anything, it tells me he judged you well."
          - → Choice_Cook_Note_Beers (shared node, lives in Dialogues/Note/)

      # Shared beer choice, reached from both chains
      - node: Choice_Cook_Note_Beers
        dialogue:
          - NPC: "And about the beers: if you took some, consider them a gift of goodwill."
          - Player: "I did not take the beers."  → Text_Cook_Note_NoBeers  [sets: DialogueFact_Cook_Note_Mentioned, extraFacts: DialogueFact_Cook_ThiefSide_Revealed]  [requires: Mem_Cook_BeersLeft]
          - Player: "I'll make good use of them."  → Text_Cook_Note_KeptBeers  [sets: DialogueFact_Cook_Note_Mentioned, extraFacts: DialogueFact_Cook_ThiefSide_Revealed]  [requires: Mem_Cook_BeersTaken]
          - Player: "I did not take the beers." (a lie)  → Text_Cook_Note_LiedBeers  [sets: the same two facts]  [requires: Mem_Cook_BeersTaken]
          - NPC (NoBeers): "That's the spirit! You took the note and left my beer alone. Can I count on you to be that honest with me next time?"
          - NPC (KeptBeers): "Good. And if anyone asks where you got them, tell them the canteen has more. Why waste a chance to bring me custom?"
          - NPC (LiedBeers): "Didn't you? I set three bottles beside that note, friend, and I count my beer. You took some, and you're welcome to them. But why tell me you didn't? Quick hands are no use to me if I can't believe a word you say, are they?"
          # The three texts end the chain (back to the topic list, where "What can you teach me?" now shows).

      - asset: Mem_Cook_BeersLeft    # gate memory, no start dialogue: the honest answer
        unlock:     []
        invalidate: [WorldFact_Cook_StoreBeerTaken]

      - asset: Mem_Cook_BeersTaken   # gate memory, no start dialogue
        unlock:     [WorldFact_Cook_StoreBeerTaken]
        invalidate: []
```

Writing rules held: at most 300 characters per node, no em-dashes, Aldo answers with questions and never threatens
(`Cook/CLAUDE.md`). The two "Note" memories are exclusive: `Mem_Cook_Note` closes on the reveal, `Mem_Cook_NoteTrusted`
needs it. The trusted lines name Fabien because his referral is the only other road to the reveal today. A later road that
sets `ThiefSide_Revealed` without Fabien must give `Mem_Cook_NoteTrusted` a Fabien condition (`DialogueFact_HiddenStash_Reported`)
and its own variant.

Docs to update at implementation: `Cook/CLAUDE.md` → Asset Reference (the note road, the two Note memories, the
FreeTime invalidation, the chest's facts), `docs/World/NPCs/npc-011-innkeeper.md`.

---

## Rewards

```
rewards:
  onStart: null
  onStepCompleted: []
  onCompleted:          # PlayerReward_StrangeNote_Completed
    xp: 50
    lp: 0
    gold: 0
    stats: []
  onFailed: null
```

---

## Flow and edge cases

1. **Main road:** through the kitchen past Tonio (07–21 behind the counter, 21–05 asleep in the kitchen, Aldo by the
   hearth at night) → store (restricted, owners Aldo and Tonio) → chest → take the note (`NoteTaken`, quest started),
   optionally the beers (`StoreBeerTaken`) → slip out through the back door's latch, or back through the kitchen →
   talk to Aldo ("Who are you?" first if not played) → Note topic → a beer answer (`Note_Mentioned` +
   `ThiefSide_Revealed`): quest completed, +50 XP, "What can you teach me?" shows, Fabien's reveal topic and the FreeTime
   brush-off close.
2. **Fabien's road first:** the reveal is already done; `Mem_Cook_NoteTrusted` plays instead ("I already trust you"),
   then the same beer choice; the extra `ThiefSide_Revealed` is a no-op.
3. **Note taken before the intro:** the topic waits for "Who are you?".
4. **Caught, and the note confiscated:** the quest and topic stay (they read the take, not the item in the bag).
5. **Dialogue closed at the beer choice:** nothing set, the topic stays.
6. **Beers taken without the note:** only the gate memory turns on, which does nothing alone.
7. **Aldo dead:** quest failed.
8. **From the alley:** the back door needs Expert Lockpicking (taught by Aldo only after the reveal), so in practice
   the first visit goes through the kitchen.

No dead end: every fact has a setter, every memory closes, and the topic is reachable after the intro.

---

## Implementation Checklist

- [x] P1 `Data/Items/Quest/Item_AldricsNote.asset` ("Folded Note", quest item, in `ItemCatalog`), icon
      `Art/UI/Items/Item_AldricsNote_Icon.png` (Meshy nano-banana, 3 credits)
- [x] P2 `Canteen/StoreChest` (`StartingTown.unity`): + 1 × `Item_AldricsNote`, two `ContainerTakeFact`s
- [x] P3 back door, built into the generated cookhouse:
  - `build_cookhouse.py`: doorway narrowed to z 2.23..3.37 (head 2.14, jamb posts 2.13 / 3.47), the two open leaves
    dropped, `backDoor` pose in `Cookhouse.json`; the old wall and leaves are still drawn into discarded meshes so every
    other piece keeps its look (triangle counts of Roof, Yard, Shelters, Hearth, Frame unchanged)
  - `Editor/World/CookhouseBuilder.cs`: `StoreBackDoor` (nested `Poor small door`, locked, `Skill_Expert_Lockpicking`,
    no key, `Ownership` = `NPC_Cook`, save id `area1-cookhouse-store-back-door`, out of the bake) and
    `StoreBackDoorLatch` (`DoorLatch`, trigger, wooden bar, +z into the store)
  - `Prefabs/World/Cookhouse/Cookhouse.prefab` rebuilt; the scene instance follows it. `Place Area 1 Canteen` was
    **not** rerun (it would rebuild the dressing and re-move the cooks); the alley props keep their old places
  - NavMesh rebaked (`NavMesh-Terrain_StartingArea.asset`): the doorway is cut, store and alley sides walkable
  - `Tests/EditMode/CookhousePrefabTests`: the back doorway may hold only its own door; new test for lock, owner, latch side
- [x] Facts — `Data/Facts/WorldFact_Cook_NoteTaken`, `WorldFact_Cook_StoreBeerTaken`, `DialogueFact_Cook_Note_Mentioned`,
      `QuestFact_StrangeNote_Completed`
- [x] QuestSO — `Data/Quests/StrangeNote/Quest_StrangeNote.asset` (QuestEventsManager synced, in `QuestLogUI`)
- [x] Dialogue chains — `Cook/Dialogues/Note/` (`Start_Cook_Note`, `Text_Cook_Note`, `_2`, `Choice_Cook_Note_Beers`,
      `Text_Cook_Note_NoBeers`, `Text_Cook_Note_KeptBeers`), `Cook/Dialogues/NoteTrusted/` (`Start_Cook_NoteTrusted`,
      `Text_Cook_NoteTrusted`, `_2`); every `_id` = its GUID, no em-dash, longest line 239 characters
- [x] Memories — `Cook/Memories/Mem_Cook_Note`, `Mem_Cook_NoteTrusted`, `Mem_Cook_BeersTaken`; `Mem_Cook_FreeTime` +
      invalidation `DialogueFact_Cook_ThiefSide_Revealed`; synced into `NPC_Cook.memories`
- [x] `Data/Rewards/PlayerReward_StrangeNote_Completed.asset` (50 XP)
- [x] `quest_report StrangeNote`: no issues. `quest_report audit`: the same 5 warnings as before (V20 × 4, V12), none new.
      EditMode: 2535 / 2535 passed
- [x] Docs — `Cook/CLAUDE.md`, `npc-011-innkeeper.md`, `Prefabs/World/Cookhouse/CLAUDE.md`, `Scenes/STARTING_TOWN.md`,
      `ScriptableObjects/Items/CLAUDE.md`, `Art/UI/Items/CLAUDE.md`

Known: the note icon came out a saturated yellow, thick as a block, with invented lettering (prompt in
`Art/UI/Items/CLAUDE.md`, with what to change on a retry). Lifting the latch leaves the back door unlocked for good
(saved), which opens the store from the alley afterwards. Not play-tested in game yet.
