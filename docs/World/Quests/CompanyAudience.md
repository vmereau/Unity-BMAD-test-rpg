# Quest Spec — CompanyAudience

> Template version: 1.1
> Status: `implemented`
> Spec path: `docs/World/Quests/CompanyAudience.md`
> Built by `spec-faction-7-join-the-company` (player faction system, story 7). Check with `/quests:audit CompanyAudience`.

The Company's binding act (`faction-rules.md` → Slice-1 data). Once the player has earned Osgar Pruitt's trust chain
(`ManagersBottle` → `WarehouseInventory` → `WarehouseCellar`) and finished Reeve Pell's `TitheBarnShortfall` (any ending of
each), Warden Voss offers a place as a Company **Runner**. He warns what joining closes; the player can back out and come
back any time. Accepting makes the player a member (rank 1) and gives the entry armor. The quest is tagged as the
Company's join chain, so an exclusive rival join (the gang, story 8) closes it.

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `CompanyAudience` (asset `Data/Quests/CompanyAudience/Quest_CompanyAudience`) |
| `title` | A Place in the Company |
| `description` | Warden Voss asked Osgar and Reeve Pell about me, and now he wants me as a runner. If I join the Company, I can't work for Brann or any other gang. |
| `joinChainOf` | `Faction_Company` |
| `joinChainClosedEntry` | I gave my word to another crew. The Company's door is shut to me now. |

## Parts

| Part | Fact | Entry |
|---|---|---|
| Start | `DialogueFact_Warden_Audience_Heard` (both answers of `Choice_Warden_Audience`) | Voss offered me a place as a Company runner. If I take it, I can't work for any gang in this camp. The offer stands until he changes his mind. |
| Completed | `DialogueFact_Warden_Audience_Joined` ("I'll serve.", `extraFacts`) | I took the Company's offer. I'm a runner now, and the armor that goes with it is mine. |
| Failed | `KilledFact_Warden` | Voss is dead. Nobody is left to take me into the Company. |
| Failed | `QuestFact_ManagersBottle_Failed` / `_WarehouseInventory_Failed` / `_WarehouseCellar_Failed` / `_TitheBarnShortfall_Failed` (spec-faction-9) | One line per gate quest ("I can't finish Osgar's errand any more, so he can't recommend me to Voss.") |
| (tag) | Company join chain closed | the `joinChainClosedEntry` above |

No steps. `QuestFact_CompanyAudience_Started` / `_Completed` / `_Failed` in `Data/Facts/`.

## Gate

`QuestFact_ManagersBottle_Completed`, `QuestFact_WarehouseInventory_Completed`, `QuestFact_WarehouseCellar_Completed`,
`QuestFact_TitheBarnShortfall_Completed`, all true. Any completion outcome counts (the honest or the lying inventory
report, the cellar by key or by lockpick, Venn or Pim blamed): Quest Explorer reports this as V21 Info, intended.

## NPCs

| NPC | Memory | Topic | Notes |
|---|---|---|---|
| Voss | `Mem_Warden_Audience` (gate; invalidated by `_Joined`, `QuestFact_CompanyAudience_Failed`) | "I hear you asked after me." (repeatable) | Accept: `[Join Company]` (first rank, Runner). Not shown while the Company shuns the player |
| Pell | `Mem_FarmReeve_AudiencePointer` (gate; invalidated by its fact, `_Heard`, `QuestFact_CompanyAudience_Failed`) | "Anything else, Reeve?" (one-shot) | Points to Voss |
| Osgar | `Mem_WarehouseManager_AudiencePointer` (same) | "How are the books, Osgar?" (one-shot) | Points to Voss. Voss's, Osgar's and Pell's lines are all worded for both inventory endings |

## Known limits

- A failed gate quest (Osgar, Pell, the Barn Guard or Voss killed first) keeps the audience shut for good: it fails
  `CompanyAudience` (never started, so not in the log), and Voss says so once (`Mem_Warden_AudienceClosed`, "Is there
  still a place for me in the Company?", spec-faction-9). There is no second way in yet.
- Voss killed before the offer keeps the quest out of the log (the Failed tab lists only started quests).

## Rewards

`PlayerReward_CompanyAudience_Completed` (Quest, IsCompleted): `Armor_CompanyGrunt` ×1, given, not equipped. No XP. The
join act is on the choice, not the reward, so a refused join disables the choice instead of being a warning.
