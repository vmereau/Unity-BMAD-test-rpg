# The Warden's Errand

- ID: `WardensErrand` (no quest number; an access task from the area-001 doc).
- Location: Company Encampment and its four work sites.
- Giver: Warden Brossard (npc-006). Managers: Overseer Krantz (quarry), Ulrich Holtz (wood camp), Esteban Ibarra (npc-010, hunting camp), Reeve Tellier (farm).
- Status: implemented (`spec-area-1-wardens-errand`; report-only ending: `spec-wardens-errand-no-work-choice`).

It starts on its own when event-001 ends (`WorldFact_Arrival_Done`), and Hobb's arrival briefing ends by pointing the player to Brossard. Brossard's "I'm here for work." topic gives four quest-item notices (`Item_Notice_Quarry` / `_Timber` / `_Hunting` / `_Farm`, granted by `PlayerReward_WardensErrand_Assigned`). Each manager has a one-time "I have a notice from the Warden." topic. Its choice "Hand over the Warden's notice." needs and uses up that site's notice, sets the delivered fact, then the manager plants the hook for their later quest. Every manager also has a repeatable "What's the work here?" topic, available before the errand too. When all four are delivered, Brossard's "The notices are delivered." topic closes the errand: finishing it sets `DialogueFact_Warden_Errand_Reported` and completes the quest (100 XP, `PlayerReward_WardensErrand_Completed`). There is no work-site choice: every site stays open, and the player can go to any manager and take their quests (decided 2026-11-16, `spec-wardens-errand-no-work-choice`). The errand is optional: no timer. It fails if Brossard, or any of the four managers, dies before the report (even one who already had their notice): only the 100 XP is lost, and Brossard's assign and report topics close. Notices can't be sold, dropped, stored or bound to the action bar.

## Steps

| Step | Parts | NEXT / label |
|---|---|---|
| 1 "Report to Brossard" | `DialogueFact_Warden_Errand_Assigned` | "Ask Brossard for work. From six in the morning to nine at night he stands on the square, by the inner gate." |
| 2 "Deliver the Warden's notices" | the four `_NoticeDelivered` facts | The four routes (`docs/World/Areas/area-001/quest-directions.md`); toast "Notices delivered: k/4" |
| 3 "Report back to Brossard" | `QuestFact_WardensErrand_Step1`, `DialogueFact_Warden_Errand_Reported` | Where and when to find Brossard |

Completed entry: "The managers know me now. Every work site is open to me. Tellier's barn comes up short and something takes Esteban's snares. Either of them might have work."

## Authored data

| Fact | Setter | Purpose |
|---|---|---|
| `WorldFact_Arrival_Done` | `ArrivalSequence` (end of event-001, or dev skip) | Start; unlocks Brossard's assign topic |
| `DialogueFact_Warden_Errand_Assigned` | `Start_Warden_ErrandAssign` | Step 1; unlocks the managers' notice topics; grants the notices |
| `DialogueFact_{QuarryOverseer\|TimberBoss\|LeadHunter\|FarmReeve}_NoticeDelivered` | the "Hand over" choice in each `Choice_<Manager>_Notice` | Step 2 parts; hides that notice topic |
| `QuestFact_WardensErrand_Step1` | computed (step index 1, the deliveries, complete) | Step 3 part 1; unlocks Brossard's report topic. Named `_Step0` before 2026-12-29 |
| `DialogueFact_Warden_Errand_Reported` | `Start_Warden_ErrandReport` (one-time topic, set at its end) | Step 3 part 2; completed part |
| `QuestFact_WardensErrand_Completed` | computed | Hides the report topic; XP reward |
| `KilledFact_Warden` | Brossard's death | Failed part: "Brossard is dead. There's no one to report to." |
| `KilledFact_QuarryOverseer` / `_TimberBoss` / `_LeadHunter` / `_FarmReeve` | that manager's death | Failed parts: "Krantz is dead. Brossard won't care about his notices now." (same line for Ulrich, Esteban and Tellier) |
| `QuestFact_WardensErrand_Failed` | computed | Closes Brossard's assign and report topics, so a failed errand can't be given or completed |

Assets: `Data/Quests/WardensErrand/Quest_WardensErrand`, facts in `Data/Facts/`, notices in `Data/Items/Quest/`, rewards in `Data/Rewards/`, dialogues in `Warden/Dialogues/Errand/` and `<Manager>/Dialogues/{Notice,Work}/`. Managers stand under the hand-owned scene root `WorkSiteManagers`.

## Verification route

New game (or Dev: Skip Arrival) → quest log shows "report to Brossard", NEXT names only Brossard → Brossard assigns → NEXT lists the four managers → four notices in the Misc tab with "Quest Item" category, no sell / drop / put → deliver in any order, saving and loading in between → report back → quest completes with 100 XP, the report and notice topics are gone, the work topics remain.
