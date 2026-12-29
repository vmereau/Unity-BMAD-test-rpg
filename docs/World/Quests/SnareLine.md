# Quest Spec — SnareLine

> Template version: 1.1
> Status: `implemented`
> Spec path: `docs/World/Quests/SnareLine.md`
> Check with `/quests:audit SnareLine`. Tech spec: `spec-company-hunting-camp`.

Side quest for Esteban Ibarra (npc-010), the Company's lead hunter. His two men are busy with the storekeeper's count and nobody
has walked the snare line since yesterday. The player walks it and brings back what hangs there.

## Story beats

1. **The offer.** "Do you need a hand with anything?" Six snares, on both sides of the path west of the camp. He names the pay if asked.
2. **The line.** The three nearest snares each hold a hare; the three farther ones are down and empty. Before the quest a snare shows "Not your snare".
3. **Past the sixth** (optional). Where the line used to go on, only stake holes are left. Seeing them opens one more topic after the quest.
4. **The report.** Only once all six are checked and with the three hares in the bag. Esteban takes the hares and pays.

## Decisions

| Question | Decision |
|---|---|
| Who takes the snares past the sixth? | Not answered. Esteban says plainly what he found and that he doesn't know. It stays the hook for the valley's elite |
| A hare lost or stored away | The report needs three hares: the answer stays hidden until the player has them again. Quest items can't be sold |
| Esteban dies | The quest fails |

## Quest

| Field | Value |
|---|---|
| Title / giver | The Snare Line / Esteban Ibarra |
| Start | `DialogueFact_LeadHunter_Snares_Accepted` |
| Step 0 "Walk the snare line" | `WorldFact_SnareLine_Checked_0`–`5` ("Snares checked") |
| Step 1 "Bring Esteban the hares" | `DialogueFact_LeadHunter_Snares_Reported` (empty entry: the completion says it). "Bring Esteban the three hares. He's by the fire in the hunting camp from seven in the morning until ten at night: out by the wilderness gate near the lake, over the bridge and north." |
| Completed | `DialogueFact_LeadHunter_Snares_Reported` |
| Failed | `KilledFact_LeadHunter` |
| Reward | `PlayerReward_SnareLine_Completed`: 15 gold, 50 XP, 2 `Item_SaltPork` |
| Quest facts | `QuestFact_SnareLine_Started`, `_Completed`, `_Failed`, `_Step0` |
| Other | `WorldFact_SnareLine_HolesSeen` (opens the `StakeHoles` topic) |

## Dialogue (`Data/NPCs/LeadHunter/Dialogues/`)

| Topic | Open |
|---|---|
| `Snares` | after the arrival and once `Work` ("What's the work here?") was heard (`DialogueFact_LeadHunter_Work_Heard`), until accepted |
| `SnaresReport` | while the quest runs (also to a shunned player); the hand-over needs `GateSnaresWalked` and three `Item_Hare` |
| `StakeHoles` | quest completed and the holes seen |

## Scene

`/Quests/SnareLine`: `Snare_Set_0`–`2`, `Snare_Empty_0`–`2` (`SnareCheck`) and `StakeHoles_Trigger` (`WorldFactTrigger`).
