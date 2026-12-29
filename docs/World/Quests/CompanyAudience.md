# Quest Spec — CompanyAudience

> Template version: 1.1
> Status: `implemented`
> Spec path: `docs/World/Quests/CompanyAudience.md`
> Built by `spec-faction-7-join-the-company` (player faction system, story 7). Check with `/quests:audit CompanyAudience`.

The Company's binding act (`faction-rules.md` → Slice-1 data). Once the player has earned Basile Perrin's trust chain
(`ManagersBottle` → `WarehouseInventory` → `WarehouseCellar`) and finished Reeve Tellier's `TitheBarnShortfall` (any ending of
each), Warden Brossard offers a place as a Company **Runner**. He warns what joining closes; the player can back out and come
back any time. Accepting makes the player a member (rank 1) and gives the entry armor. The quest is tagged as the
Company's join chain, so an exclusive rival join (the gang, story 8) closes it.

---

## Metadata

| Field | Value |
|---|---|
| `questId` | `CompanyAudience` (asset `Data/Quests/CompanyAudience/Quest_CompanyAudience`) |
| `title` | A Place in the Company |
| `description` | Warden Brossard asked Basile and Reeve Tellier about me, and now he wants me as a runner. If I join the Company, I can't work for Rocco or any other gang. |
| `joinChainOf` | `Faction_Company` |
| `joinChainClosedEntry` | I joined another crew, so the Company won't take me now. |

## Parts

| Part | Fact | Entry |
|---|---|---|
| Start | `DialogueFact_Warden_Audience_Heard` (both answers of `Choice_Warden_Audience`) | Brossard offered me a place as a Company runner. If I take it, I can't work for any gang in this camp. The offer stands, unless I join one of the gangs first. By day he's on the square, by the inner gate. |
| Completed | `DialogueFact_Warden_Audience_Joined` ("I'll serve.", `extraFacts`) | I took the Company's offer. I'm a runner now, and the armor that goes with it is mine. |
| Failed | `KilledFact_Warden` | Brossard is dead. Nobody is left to take me into the Company. |
| Failed | `QuestFact_ManagersBottle_Failed` / `_WarehouseInventory_Failed` / `_WarehouseCellar_Failed` / `_TitheBarnShortfall_Failed` (spec-faction-9) | One line per gate quest ("I can't finish Basile's errand any more, so he can't recommend me to Brossard.") |
| (tag) | Company join chain closed | the `joinChainClosedEntry` above |

No steps. `QuestFact_CompanyAudience_Started` / `_Completed` / `_Failed` in `Data/Facts/`.

## Gate

`QuestFact_ManagersBottle_Completed`, `QuestFact_WarehouseInventory_Completed`, `QuestFact_WarehouseCellar_Completed`,
`QuestFact_TitheBarnShortfall_Completed`, all true. Any completion outcome counts (the honest or the lying inventory
report, the cellar by key or by lockpick, Vogel or Pim blamed): Quest Explorer reports this as V21 Info, intended.

## NPCs

| NPC | Memory | Topic | Notes |
|---|---|---|---|
| Brossard | `Mem_Warden_Audience` (gate; invalidated by `_Joined`, `QuestFact_CompanyAudience_Failed`) | "I hear you asked after me." (repeatable; "Not yet." → "Your loss. The offer stands, but join one of the gangs and it is gone.") | Accept: `[Join Company]` (first rank, Runner). Not shown while the Company shuns the player |
| Tellier | `Mem_FarmReeve_AudiencePointer` (gate; invalidated by its fact, `_Heard`, `QuestFact_CompanyAudience_Failed`) | "Anything else, Reeve?" (one-shot) | Points to Brossard |
| Basile | `Mem_WarehouseManager_AudiencePointer` (same) | "How are the books, Basile?" (one-shot) | Points to Brossard. Brossard's, Basile's and Tellier's lines are all worded for both inventory endings, and the two pointers for any of the four quests being the last one finished |

## Known limits

- A failed gate quest (Basile, Tellier, the Barn Guard or Brossard killed first) keeps the audience shut for good: it fails
  `CompanyAudience` (never started, so not in the log), and Brossard says so once (`Mem_Warden_AudienceClosed`, "Is there
  still a place for me in the Company?", spec-faction-9). There is no second way in yet.
- Brossard killed before the offer keeps the quest out of the log (the Failed tab lists only started quests).

## Rewards

`PlayerReward_CompanyAudience_Completed` (Quest, IsCompleted): `Armor_CompanyGrunt` ×1, given, not equipped. No XP. The
join act is on the choice, not the reward, so a refused join disables the choice instead of being a warning.
