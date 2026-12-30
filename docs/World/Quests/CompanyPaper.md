# Quest Spec — CompanyPaper

> Template version: 1.1
> Status: `implemented`
> Spec path: `docs/World/Quests/CompanyPaper.md`
> Design with `/quests:design`, build with `/quests:implement CompanyPaper`, check with `/quests:audit CompanyPaper`.

First of the gang trust quests (chain: `CompanyPaper` → `GatePayment` → `GangNightRun`), the gang side's answer to the
Company trust quests (`ManagersBottle` → `WarehouseInventory`). Rocco (npc-003) hands out nothing that matters to a
stranger, so he starts with a small errand that tests the newcomer's hands: steal a few blank bills of lading from
Basile Perrin's desk in the warehouse tally room. The gang's crates leave on the barge passing as Company cargo, and
Company paper is how. Available from the start of the game (Rocco's work topic needs no unlock), like Basile's
"Need a hand?". It plays against the Company side: the player robs the man whose trust the other chain earns.

**Side rule (whole chain, decided 2026-11-30, migrated by spec-faction-8-join-the-crew).** Two closers, both data:

- **Company membership** (faction rule): `FactionMemberFact_Company` closes every gang offer topic and fails the gang
  quest in progress; a completed one stays completed. **Latched** (spec-faction-9-close-slice-1): the stored
  `DialogueFact_Warden_Audience_Joined` (set with the membership, never unset) sits beside the member fact in every offer
  memory and replaces it in the quests' failed parts (one entry, true for a member and an expelled one alike), so a
  player who leaves or is expelled from the Company never gets the offers back, nor Rocco's ledger. The same fact closes the gang basement and run crate legal windows (`GangNightRun.md`).
- **Siding with the Company in `SmugglersTunnel`** (story rule, Rocco knows who betrayed him): `Reported` /
  `ReportedAll`, or "I'm with the Warden." to Rocco (`Refused`), close the same topics and fail the same quests, with or
  without membership.

The reverse is not true: siding with Rocco, or joining his crew, leaves Basile's Company quests (`ManagersBottle`,
`WarehouseInventory`) open, because Basile isn't in on the smuggling and knows nothing of it. Joining the gang closes only
Brossard's audience (`CompanyAudience`).

## Prerequisites (separate `gds-quick-dev` specs, before `/quests:implement`)

| # | Need | Notes |
|---|---|---|
| P1 | **`Item_LadingSlips`** (new quest item) (done, `spec-company-paper-lading-slips-desk`) | `ItemSO` in `Data/Items/Quest/`, "Blank Bills of Lading": "Blank bills of lading, the Company's mark at the head." Quest item (can't be sold, dropped or put in a container), no world prefab, as `Item_DockTally`. Icon through `items:icon-prompt` |
| P2 | **Basile's desk container** (scene) (done, same spec) | `CompanyTrust/OsgarsDesk` at the tally desk (`Base_Container`, no chest model, sits on / in the desk of `TallyFurniture`), `PersistentID` + `SaveableObject`, `Ownership` owner `NPC_WarehouseManager` (Basile), unlocked. Holds `Item_LadingSlips` ×1. Taking it is ordinary theft (witnesses, stolen mark). Windows: Basile on the ramp 10–11 / 16–17, or asleep in the room 21–06 (`RA_Warehouse` restricted then). Keep clear of the strongbox and the bed (`Scenes/STARTING_TOWN.md` → Company trust) |

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `CompanyPaper` (asset `Quest_CompanyPaper`) |
| `title` | Company Paper |
| `description` | Before Rocco gives me real work, he wants a few blank bills of lading from Basile Perrin's desk in the warehouse tally room: the Company's mark at the top, and nothing written under it. Nobody must know that I took them. |

---

## Facts

### To create

| Asset name | Type | Key / trigger |
|---|---|---|
| `DialogueFact_StashOwner_Paper_Accepted` | `DialogueFact` | "I'll get them." in `Choice_StashOwner_Work` |
| `DialogueFact_StashOwner_Paper_Given` | `DialogueFact` | "Here's Basile's paper." (hands over `Item_LadingSlips`) in `Choice_StashOwner_Paper` |
| `HasItemFact_LadingSlips` | `HasItemFact` | the player carries `Item_LadingSlips`, or once `DialogueFact_StashOwner_Paper_Given` is true (added 2026-12-22, spec-carried-quest-item-fact) |
| `QuestFact_CompanyPaper_Started` | `QuestFact` | IsStarted |
| `QuestFact_CompanyPaper_Completed` | `QuestFact` | IsCompleted (unlocks `GatePayment`) |

### Already exists (reference only)

| Asset name | Type | Where it lives |
|---|---|---|
| `DialogueFact_Warden_Smuggling_Reported` / `_ReportedAll` | `DialogueFact` | `Data/Facts/` (SmugglersTunnel, Company ending) |
| `DialogueFact_StashOwner_Smuggling_Refused` | `DialogueFact` | `Data/Facts/` (SmugglersTunnel, "I'm with the Warden.") |

---

## Quest Conditions

```
startPart:
  fact:  DialogueFact_StashOwner_Paper_Accepted
  entry: "Rocco wants a few blank bills of lading from Basile's desk in the tally room. Quietly."

completedParts:
  - fact:  DialogueFact_StashOwner_Paper_Given
    entry: "I brought Rocco the paper from Basile's desk. He knows my name now."

failedParts:        # completed wins once it is true (QuestSO.IsFailed returns false when completed)
  - fact:  DialogueFact_Warden_Smuggling_Reported
    entry: "I showed Brossard the tunnel. Rocco won't take anything from my hands now."
  - fact:  DialogueFact_Warden_Smuggling_ReportedAll
    entry: "I showed Brossard the tunnel. Rocco won't take anything from my hands now."
  - fact:  DialogueFact_StashOwner_Smuggling_Refused
    entry: "I told Rocco I'm with the Warden. The errand is off."
  - fact:  DialogueFact_Warden_Audience_Joined   # spec-faction-8 membership rule, latched by spec-faction-9
    entry: "I joined the Company. Rocco won't take paper from a Company man's hands."
  - fact:  KilledFact_StashOwner
    entry: "Rocco is dead. Nobody wants Basile's paper now."
```

**Caught with the slips.** A witness who catches the thief takes stolen goods back (theft return or a knockout,
`Scripts/AI/PERCEPTION.md`). Quest items go back where they were: the slips are in Basile's desk again, the step opens
again, and the player can try once more.

**Slips taken before the offer.** The desk is open from the start, so the player may hold the slips before asking
Rocco for work. The offer then shows "I've already got them." (hidden otherwise): it hands them over and records the
start and completion facts together, so the quest starts and completes at once with the same 15 gold + 100 XP.

One step, "Paper from Basile's desk" (part `HasItemFact_LadingSlips`), so taking the slips shows a toast and writes a
journal line (playtest 2026-12-16, note 4). It has no reward and must not get one: the player can lose the slips and
take them again after a reload. The hand-in choice shows red while the player has none (as `ManagersBottle`).

```
steps:
  - title: Paper from Basile's desk
    description: "Basile keeps the Company's blank paper in his desk in the tally room: up the long ramp beside the Washing Yard to the warehouse, then the small room on the right. He goes out to watch the barge at ten and at four, an hour each time, and at night he sleeps like a drunk."
    parts:
      - fact:  HasItemFact_LadingSlips
        entry: "I have the paper from Basile's desk: a handful of blank bills, the Company's mark at the top. Now to put them in Rocco's hands. By day he stands in front of the gang house on the lake shore, and from six in the evening he's at the gang's fire in Pitside."
```

---

## Quest Dependencies

```
reads:
  - DialogueFact_Warden_Smuggling_Reported / _ReportedAll, DialogueFact_StashOwner_Smuggling_Refused: fail parts and
    memory invalidations (Rocco deals with nobody who sided with the Warden)
read_by:
  - GatePayment: Mem_StashOwner_Gate unlocks on QuestFact_CompanyPaper_Completed
```

---

## NPC Involvement

```
npcs:
  - npc: StashOwner (Rocco, npc-003)
    exists: true
    folder: Assets/_Game/Data/NPCs/StashOwner/

    memories:
      - asset: Mem_StashOwner_Work
        unlock:     []
        invalidate: [DialogueFact_StashOwner_Paper_Accepted, DialogueFact_Warden_Smuggling_Reported, DialogueFact_Warden_Smuggling_ReportedAll, DialogueFact_StashOwner_Smuggling_Refused, FactionMemberFact_Company, DialogueFact_Warden_Audience_Joined, DialogueFact_StashOwner_Paper_Given]
        # Paper_Given closes it too, so both setters of the 15-gold fact sit in topics that fact closes
        dialogue_topic: Work   # "Got any work for me?"
        dialogue:
          - NPC: "Everybody in this camp wants work from me, newcomer, and I don't trust most of them. So you get something small first, and then we'll see."
          - NPC (choice prompt): "Basile Perrin keeps the Company's paper in his desk in the tally room. Bills of lading, blank, the Company's mark at the top. I want a few. He stands on the ramp twice a day watching the barge, and he sleeps like a drunk, because he is one. Will you get them?"
          - Player: "I'll get them."  → Text_StashOwner_Work_Yes  [sets: DialogueFact_StashOwner_Paper_Accepted]
          - Player: "I've already got them."  → Text_StashOwner_Work_AlreadyGot  [sets: DialogueFact_StashOwner_Paper_Accepted + extraFacts DialogueFact_StashOwner_Paper_Given]  [requiredItem: Item_LadingSlips (consumed), hideWhenMissing]
          - Player: "Not my business."  → END
          - NPC (Yes): "Good. Paper, a handful, and nobody shouting about it. Don't bring me his ink-pot as well."
          - NPC (AlreadyGot): "You had them on you already? Either you're quick, or you had plans of your own for my paper. I'll find out which. Fifteen coin, and I'll remember your name. Come back when you want more."

      - asset: Mem_StashOwner_Paper
        unlock:     [DialogueFact_StashOwner_Paper_Accepted]
        invalidate: [DialogueFact_StashOwner_Paper_Given, DialogueFact_Warden_Smuggling_Reported, DialogueFact_Warden_Smuggling_ReportedAll, DialogueFact_StashOwner_Smuggling_Refused, FactionMemberFact_Company, DialogueFact_Warden_Audience_Joined]
        dialogue_topic: Paper   # "About the Company paper."
        dialogue:
          - NPC (choice prompt): "Well? Paper, or excuses?"
          - Player: "Here's Basile's paper."  → Text_StashOwner_Paper_Given  [sets: DialogueFact_StashOwner_Paper_Given]  [requiredItem: Item_LadingSlips (consumed)]
          - Player: "Not yet."  → END
          - NPC (Given): "Blank, stamped, and nobody shouting about it. That's how it's done. Fifteen coin, and I'll remember your name. Come back when you want more."
```

---

## Rewards

```
rewards:
  onStart: null
  onStepCompleted: []
  onCompleted:
    xp: 100
  onDialogue:   # PlayerRewardSO with RewardFactType = Dialogue
    - fact: DialogueFact_StashOwner_Paper_Given
      gold: 15
  onFailed: null
```

---

## Implementation Checklist

- [x] Prerequisites P1–P2 shipped (`spec-company-paper-lading-slips-desk`)
- [x] Fact assets created — `Data/Facts/`: `DialogueFact_StashOwner_Paper_Accepted` / `_Given`,
  `QuestFact_CompanyPaper_Started` / `_Completed`
- [x] QuestSO created — `Assets/_Game/Data/Quests/CompanyPaper/Quest_CompanyPaper.asset` (1 step, 1 completed part,
  5 failed parts)
- [x] Dialogue chains + memories created
  - `Data/NPCs/StashOwner/Dialogues/Work/` (`Start_StashOwner_Work`, `Text_StashOwner_Work`, `Choice_StashOwner_Work`,
    `Text_StashOwner_Work_Yes`)
  - `Data/NPCs/StashOwner/Dialogues/Paper/` (`Start_StashOwner_Paper`, `Choice_StashOwner_Paper`,
    `Text_StashOwner_Paper_Given`; the hand-in row consumes `Item_LadingSlips`)
  - `Data/NPCs/StashOwner/Memories/Mem_StashOwner_Work`, `_Paper` (synced into `NPC_StashOwner.memories`)
- [x] PlayerRewardSO assets created — `Data/Rewards/PlayerReward_CompanyPaper_Completed` (100 XP, on
  `QuestFact_CompanyPaper_Completed`), `_PaperGiven` (15 gold, on `DialogueFact_StashOwner_Paper_Given`); synced to
  `Player.prefab`
- [x] Registered — `QuestEventsManager` (synced) and `QuestLogUI._allQuests`
- [x] Rocco's `CLAUDE.md` Asset Reference updated (gang trust quests)
- [x] `quest_report CompanyPaper` shows no Error / Warning (only Info V24: killing Rocco leaves it open, as on most
  quests); `quest_report audit`: no new issue, all 112 memories clean
