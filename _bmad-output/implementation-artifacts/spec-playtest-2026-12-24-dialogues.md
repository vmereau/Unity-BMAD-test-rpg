---
title: 'Dialogue rework from the 2026-12-24 playtest'
type: 'feature'
created: '2026-12-24'
status: 'done'
baseline_commit: '6426a8a5'
context: []
---

## Intent

**Problem:** nine notes of the 2026-12-24 playtest (1, 2, 4, 6, 12, 15, 16, 19, 20): lines that push the player, give a quest away, or don't
fit who is speaking or what is happening.

**Approach:** the lines approved by the user on 2026-12-24, no recording. Quest wording and specs follow.

| Note | Change |
|---|---|
| 1 Ansel | He complains; the player offers. His later lines and the quest entry say "you offered" |
| 2 Wilf | "The sergeant's coming" is gone. A member of the Company can threaten him with the Warden (`Mem_NightGuard_GateRunner`). Anyone on Pell's barn quest can hold the robberies over him (`Mem_NightGuard_GateBarnThief`; idea picked by the user). His round is the fields (user, 2026-12-24): he skips it until he is made to leave |
| 4 Pell | No more "he doesn't ask twice" |
| 6 Gerrit | He has no time to carry the grain; nothing about being taken for a thief |
| 12 Voss, Osgar | Voss sends the player to the docks and Osgar only. Osgar names the cellar. New topic `CellarRefused` for a player he doesn't trust. The quest is "Down at the Docks", with a first step "Osgar's books" (`CountFact_OsgarOnTheMissingGoods_1`) |
| 15 Harl | The Warden knows about the toll and puts up with it |
| 16 Ebb, Gorm | While they spar, Talk gives a training answer only (`NPCPresence.BusyTopic`, `ArenaSparSO.firstTraining` / `secondTraining`) |
| 19 Hobb | Lighter work, a place came free. The quest is "Lighter Work"; the list and Bren's line follow |
| 20 Hobb | He doesn't know where the names are; he advises earning a place with the Company |

## Code Map

- `Assets/_Game/Scripts/AI/NPC/NPCPresence.cs` -- `BusyTopic`
- `Assets/_Game/Scripts/World/Arena/ArenaSparring.cs` -- sets it when the men are gathered, clears it when the spar ends
- `Assets/_Game/ScriptableObjects/World/ArenaSparSO.cs` -- the two topics
- `Assets/Tests/EditMode/CampDialogueDataTests.cs` -- the data checks

## Design Notes

- During a bout there is no Talk (in combat), so the training answer is heard once the player steps into the ring and the bout stops, or between
  bouts.
- `questId`s, folders and asset names keep their old words (`WarehouseCellar`, `BetterWorkBetterFood`): saves and references depend on them.

## Verification

- `quest_report` on the five quests: no new issue.
- `CampDialogueDataTests` and the arena tests pass, and the full EditMode suite (4,700) on the final code.
- Play, through the real dialogue system: Ansel, Gerrit, both of Osgar's answers (the first ends the quest's first step, the second gives the key),
  Hobb as a worker and as a member, Wilf as a member, Ebb and Gorm while sparring (one click closes the talk) and after it (usual topics back).
- Play, Wilf's round: the barn line is hidden without Pell's quest and offered with it; he strolls through the camp at 20, sleeps at 22, walks to the
  fields once blackmailed and goes round them; at 00:30 Venn stands at the barn door undisturbed, Wilf 25 m off or more; Ansel thanks the player (50 XP).
- Not played: Pell, Harl, Voss, the Jory variants, the list in the ledger room (text changes only).
