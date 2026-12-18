---
title: 'Arena: Ebb asks the man who beat him for his fee back'
type: 'feature'
created: '2026-12-18'
status: 'done'
baseline_commit: 'fbae16cd'
context:
  - '{project-root}/Assets/_Game/Data/NPCs/Ebb/CLAUDE.md'
  - '{project-root}/Assets/_Game/Data/NPCs/DIALOGUE.md'
  - '{project-root}/Assets/_Game/Scripts/AI/NPC/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/AI/RELATIONS.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** After the player beats Ebb (arena rung 1), Ebb is only scenery: nothing comes of having taken a desperate man's money.

**Approach:** Once `WorldFact_Arena_Won_Ebb` is true and Ebb is back on his feet, the first time he notices the player he walks up and opens a topic on his own: his story (a Company contract that pays less than promised, a loan from the gang's lender) and one plea, the 10 g fee he paid for the fight. Give it (10 g) → he becomes a friend (Friendly override). Tell him to fuck off → he holds a grudge (cold greeting from then on). The walk-up is a small reusable component built on the toll gate's intercept. User decisions 2026-12-18: walks up; as soon as he is up after the fight; reveals contract + lender but never the amount he owes; refusal = grudge.

## Boundaries & Constraints

**Always:** Nothing Ebb-specific in code: the component takes the condition, topic, played fact and distances as data. The plea stays reachable from his topic list until answered (Escape or an interrupted walk-up never loses it). The gold goes into Ebb's inventory (`goldCost`, lootable back). No em-dashes in lines; lines unvoiced (`_voiced` off).

**Ask First:** Any change to `EntityBrain` intercept behaviour, `ArenaMatch`, or another NPC's data. Committing the StartingTown scene while another session has uncommitted edits in it.

**Never:** A third "not now" answer (the user asked for two); voicing the lines (later, `/NPC:voice`); a friendly greeting variant; touching Jean's files (another session is building him).

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Walk-up | Won fact true, played false, Ebb Idle/Patrolling and conscious, player within 8 m and in Ebb's sight, cursor locked, not hostile | Ebb intercepts, reaches the player, forced plea topic opens; played fact set | N/A |
| Busy player | Dialogue / loot / trade window open (cursor unlocked) | Ebb waits (does not start; a reached intercept waits, then times out and re-arms) | N/A |
| Not free | Ebb unconscious, asleep, fighting, staggered, or fight window still running | No walk-up | N/A |
| Interrupted | Intercept aborted (hit, timeout, hostile) before the topic opens | Encounter ends, re-arms once the player leaves the notice radius; played stays false | N/A |
| Escape on the plea | Player closes the forced topic unanswered | Played stays true (no second walk-up); "About the coins" stays in his topic list | N/A |
| Pay | "Here, your ten." with ≥ 10 g | 10 g to Ebb, `DialogueFact_Ebb_Repaid`, thanks line; tier Friendly; topic gone | Row red/disabled under 10 g (existing UI) |
| Refuse | "Fuck off, Ebb." | `DialogueFact_Ebb_ToldOff`, bitter line; normal greeting replaced by the grudge greeting; topic gone | N/A |
| Never won / Ebb dead | Won fact false or Ebb killed | Nothing | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/AI/NPC/TollGate.cs` -- pattern to follow: `BeginIntercept` → `Reached` → `RequestForcedTopic` → wait for cursor lock → `EndIntercept`; abort / re-arm handling
- `Assets/_Game/Scripts/AI/EntityBrain.cs` -- `BeginIntercept`, `Intercept`, `EndIntercept`, `ClearIntercept`, `IsInNonCombatRoutine`, `SeesTheftBy` (vision-cone sight), `SpeechSource`
- `Assets/_Game/Scripts/AI/NPC/NPCPresence.cs` -- `RequestForcedTopic`, `RequestDialogueClose`
- `Assets/_Game/Scripts/AI/NPC/NpcTalkOpener.cs` -- `TalkOpenerRules`: style for the new pure rules class
- `Assets/_Game/Data/NPCs/Ebb/` -- NPC data, dialogues, memories, facts; `NPC_Ebb.asset` `_playerRelationship` / `_relationshipConditions` (Tam precedent: `BeatenWorker/NPC_BeatenWorker.asset`)
- `Assets/_Game/Scenes/.../StartingTown` `NPCs/Workers/Ebb` -- scene instance that gets the component

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Scripts/AI/NPC/NpcApproachTalk.cs` -- new `Game.AI` MonoBehaviour on an NPC root (needs `EntityBrain` + `NPCPresence`, else error + disabled): `_condition` (Fact), `_played` (WorldFact), `_topic` (StartDialogueNode), `_noticeRadius` 8, `_talkDistance` 1.8, `_timeout` 20 s. Phases Watching → Approaching → Talking, as `TollGate` (no brawl). Sets `_played` only when the topic really opened; aborted → re-arm after the player leaves the radius; `OnDisable` closes its dialogue / ends the intercept -- reusable walk-up
- [x] `Assets/_Game/Scripts/AI/NPC/NpcApproachRules.cs` -- pure static `ShouldApproach(...)` (condition, played, armed, cursor locked, player up, player not fighting, NPC free, not hostile, in radius, seen) -- testable gate
- [x] `Assets/Tests/EditMode/NpcApproachRulesTests.cs` -- every gate of the matrix's first three rows
- [x] `Assets/_Game/Data/NPCs/Ebb/Facts/` -- `WorldFact_Ebb_CoinsAsked` (played), `DialogueFact_Ebb_Repaid`, `DialogueFact_Ebb_ToldOff`
- [x] `Assets/_Game/Data/NPCs/Ebb/Dialogues/Coins/` + `Memories/Mem_Ebb_Coins.asset` -- `Start_Ebb_Coins` ("About the coins") → 2 text nodes (story) → `Choice_Ebb_Coins` (pay 10 g / fuck off) → `Text_Ebb_Coins_Repaid` / `_ToldOff`; memory unlock = `WorldFact_Ebb_CoinsAsked` (the walk-up happened), invalidated by either answer fact
- [x] `Assets/_Game/Data/NPCs/Ebb/Dialogues/GreetingGrudge/` + `Mem_Ebb_GreetingGrudge` -- cold greeting unlocked by `ToldOff`; `Mem_Ebb_Greeting` invalidated by `ToldOff`
- [x] `Assets/_Game/Data/NPCs/Ebb/NPC_Ebb.asset` -- `_playerRelationship` Friendly, `_relationshipConditions` = [`DialogueFact_Ebb_Repaid`]; memories synced (`Game/Dev/Sync All NPC Memories`)
- [x] StartingTown scene, Ebb instance -- add `NpcApproachTalk` wired to the won fact, played fact and `Start_Ebb_Coins`
- [x] Docs -- `Scripts/AI/NPC/CLAUDE.md` (NpcApproachTalk section), `Scripts/AI/CLAUDE.md` NPC row, `Ebb/CLAUDE.md` (story told, friend / grudge, asset rows; taboo now "the amount he owes, home")

**Acceptance Criteria:**
- Given a fresh win over Ebb, when he gets up and sees the player nearby, then he walks to the player and the plea opens without the player pressing Talk.
- Given the player paid, when an enemy of the player is fought near Ebb, then Ebb reads Friendly (`PlayerRelationship.Of`), and his plea topic is gone.
- Given the player told him off, when the player talks to Ebb later, then only the grudge greeting is offered.
- Given a save after the plea opened, when loaded, then Ebb never walks up again.

## Spec Change Log

- **2026-12-18, review loop 1 (bad_spec).** Finding (all three reviewers): `Mem_Ebb_Coins` unlocked on the win, so the
  player could answer the plea through Talk before Ebb saw him; the walk-up then forced it again (pay twice, or Friendly
  and a grudge at once). Amended: the memory unlocks on `WorldFact_Ebb_CoinsAsked`, set only when the walk-up opens the
  topic, so the topic exists only after he asked and the walk-up happens once. Known-bad state avoided: both answer facts
  true. KEEP: the component, rules, tests, facts, nodes, grudge greeting, NPC override and scene wiring unchanged (only
  that memory's unlock is re-derived). Patches in the same pass: no walk-up while the player is fighting
  (`EntityBrain.IsAnyFighting`), give up when a menu stays open after he reached the player (`_timeout`), label "About
  the coins.", "tonight" dropped from the plea (it can come days later).

## Design Notes

Line drafts (Ebb: plain words, exact numbers, ashamed; Sad on the story, Warm on thanks, Angry on the told-off line):
- Story 1: "No, I'm not here to go again. I came on a Company contract, good money on paper. On the quay it pays a third less, and the passage out here still had to be paid back."
- Story 2: "So I borrowed from the gang's lender. His interest grows faster than my wage. Every fight I lose, it grows again."
- Choice prompt: "I won't beg. But the ten I put down with Silas, if you gave them back, I'd remember it."
- Repaid: "Ten. Exact. I won't forget it. Anyone in this camp comes at you while I'm near, he deals with me too."
- Told off: "Right. I'll remember that as well."
- Grudge greeting: "You had your coins and your laugh. Go stare at someone else."

## Verification

**Commands:**
- Unity EditMode tests `NpcApproachRulesTests`, `ArenaFightEbbDataTests`, `NpcFightingTierTests` -- expected: pass; console free of `error CS`
- `grep -rlE 'u2014|—' Assets/_Game/Data/NPCs/Ebb --include=*.asset` -- expected: no match
- `quest_report` (MCP) -- expected: no new issue for Ebb's facts / memories

**Manual checks:**
- Play: sign up, beat Ebb, stand near him: he walks up after getting up; pay → topic gone and tier Friendly; reload and refuse → grudge greeting.

## Suggested Review Order

**The walk-up (reusable component)**

- Entry point: every gate checked before the NPC starts walking, sight raycast last.
  [`NpcApproachTalk.cs:84`](../../Assets/_Game/Scripts/AI/NPC/NpcApproachTalk.cs#L84)

- Opens the forced topic; played fact set only once the dialogue really opened; menu wait capped.
  [`NpcApproachTalk.cs:128`](../../Assets/_Game/Scripts/AI/NPC/NpcApproachTalk.cs#L128)

- Disturbed mid-talk closes his dialogue; a normal close returns him to his routine.
  [`NpcApproachTalk.cs:155`](../../Assets/_Game/Scripts/AI/NPC/NpcApproachTalk.cs#L155)

- Unload / disable cleanup, guarded for the invalid-setup Awake disable.
  [`NpcApproachTalk.cs:62`](../../Assets/_Game/Scripts/AI/NPC/NpcApproachTalk.cs#L62)

- Pure gate, including the player-in-a-fight check added in review.
  [`NpcApproachRules.cs:12`](../../Assets/_Game/Scripts/AI/NPC/NpcApproachRules.cs#L12)

**Ebb's data**

- Plea topic unlocks on the walk-up's played fact, closed by either answer (review fix).
  [`Mem_Ebb_Coins.asset:14`](../../Assets/_Game/Data/NPCs/Ebb/Memories/Mem_Ebb_Coins.asset#L14)

- Two answers: 10 g into Ebb's inventory (Repaid) or "Fuck off" (ToldOff).
  [`Choice_Ebb_Coins.asset:21`](../../Assets/_Game/Data/NPCs/Ebb/Dialogues/Coins/Choice_Ebb_Coins.asset#L21)

- Friendly override, active only while Repaid is true.
  [`NPC_Ebb.asset:77`](../../Assets/_Game/Data/NPCs/Ebb/NPC_Ebb.asset#L77)

- Grudge: the normal greeting closes on ToldOff, the cold one takes over.
  [`Mem_Ebb_Greeting.asset:16`](../../Assets/_Game/Data/NPCs/Ebb/Memories/Mem_Ebb_Greeting.asset#L16)

- Scene wiring on Ebb's instance (won fact, played fact, topic).
  [`StartingTown.unity:204406`](../../Assets/_Game/Scenes/StartingTown.unity#L204406)

**Peripherals**

- Rules tests: each gate, radius bounds, menu-wait give-up.
  [`NpcApproachRulesTests.cs:1`](../../Assets/Tests/EditMode/NpcApproachRulesTests.cs#L1)

- How-to for the next walk-up NPC.
  [`NPC/CLAUDE.md:115`](../../Assets/_Game/Scripts/AI/NPC/CLAUDE.md#L115)
