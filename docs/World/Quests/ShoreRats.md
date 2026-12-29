# Quest Spec — ShoreRats

> Template version: 1.1
> Status: `implemented`
> Spec path: `docs/World/Quests/ShoreRats.md`
> Check with `/quests:audit ShoreRats`. Tech specs: `spec-company-hunting-camp`, `spec-giant-rat-monster`.

Second side quest for Esteban Ibarra, offered once The Snare Line is done. Five giant rats live on the lake's north shore, below the
ruins, and eat what his snares there catch.

## Story beats

1. **The offer.** "Anything else that needs doing?" Where they are, how many, and one piece of advice: don't let them get round you.
2. **The shore.** Five rats between x 68 and 116, z about 84, among three chewed snares.
3. **The report.** Only once all five are dead. A day later (24 game hours) he can say how the shore's snares do.

## Decisions

| Question | Decision |
|---|---|
| Rats killed before the offer | "They're already dead, all five." starts and completes the quest at once, for the same pay |
| Level | 1, as `_bmad-output/balance.md` has it: 20 HP, 6 damage |
| Esteban dies | The quest fails |

## Quest

| Field | Value |
|---|---|
| Title / giver | Rats on the Shore / Esteban Ibarra |
| Start | `DialogueFact_LeadHunter_Rats_Accepted` |
| Step 0 "The rats on the shore" | `KilledFact_Monster_GiantRat_Shore_A`–`E` ("Rats killed"); every entry reads "I killed one of the rats.", since they can die in any order |
| Step 1 "Tell Esteban" | `DialogueFact_LeadHunter_Rats_Reported` (empty entry: the completion says it). "Tell Esteban the rats are dead. He's by the fire in the hunting camp from seven in the morning until ten at night: out by the wilderness gate near the lake, over the bridge and north." |
| Completed | `DialogueFact_LeadHunter_Rats_Reported` |
| Failed | `KilledFact_LeadHunter` |
| Reward | `PlayerReward_ShoreRats_Completed`: 25 gold, 75 XP |
| Quest facts | `QuestFact_ShoreRats_Started`, `_Completed`, `_Failed`, `_Step0` |

## Dialogue (`Data/NPCs/LeadHunter/Dialogues/`)

| Topic | Open |
|---|---|
| `Rats` | The Snare Line completed, until accepted; answers gated by `GateRatsAlive` / `GateRatsDead` |
| `RatsReport` | while the quest runs (also to a shunned player) |
| `RatsAfter` | 24 game hours after the report (`ElapsedFact_LeadHunter_Rats_Reported_24h`): "Two hares since then" needs a night |

## Scene

`/Enemies/ShoreRats` (the rats) and `/Quests/ShoreRats` (three chewed snares, dressing only).
