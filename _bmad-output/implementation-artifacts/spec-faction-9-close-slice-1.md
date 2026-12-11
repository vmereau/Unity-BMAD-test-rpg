---
title: 'Faction 9 — close slice 1 (deferred faction fixes)'
type: 'bugfix'
created: '2026-12-11'
status: 'done'
baseline_commit: '7e203879a3c17d11a4575f3176774b6c2e26f135'
context:
  - '{project-root}/_bmad-output/specs/spec-player-faction-system/SPEC.md'
  - '{project-root}/_bmad-output/specs/spec-player-faction-system/faction-rules.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-faction-8-join-the-crew.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The SPEC success signal passes in Core (both runs, F5 / F9 at every state, checked 2026-12-11), but six faction gaps remain. (1) An ever-runner keeps legal access to the gang basement and crates. (2) Containers inside a shunned area stay legal. (3) A Carrier can betray the tunnel to Voss or Brann and stay a Carrier. (4) Gang offers and quests come back when a runner is expelled. (5) A failed gate quest shuts the Company with no word. (6) Brann's crew never treats a Carrier as Friendly (CAP-4).

**Approach:** Data fixes plus one small `Ownership` rule. Being a runner is latched through the stored `DialogueFact_Warden_Audience_Joined`. Gang membership hides the betrayal choices. The gate quests' failures fail `CompanyAudience`, and Voss says so once. Brann and Ketch fight as `Faction_Gang`.

## Boundaries & Constraints

**Always:**
- No faction, rank or relation identity in code. No reputation number. The player keeps `Faction_Player`. Shunned never makes an NPC hostile.
- **V (latch):** add `DialogueFact_Warden_Audience_Joined` beside `FactionMemberFact_Company` on every memory and quest failed part that holds it: 13 memories (Brann's 12 + Ketch's pointer) and `CompanyPaper` / `GatePayment` / `GangNightRun` (failed part with an entry). The member fact stays.
- **W (StartingTown):** add `DialogueFact_Warden_Audience_Joined` to `_legalUntil` of `RA_GangBasement` and of the `RunCrate` / `DropCrate` `Ownership`s. Save StartingTown only.
- **E (Ownership):** the legal window is closed while the owner NPC's combat or service faction shuns the player (`ShunnedRules`, live, allocation-free). The same rule `RestrictedArea` already applies.
- **T:**
  - Create `Data/Facts/Factions/FactionMemberFact_Gang`.
  - Add it to the invalidation of `Mem_Warden_GateAllNamed` and `Mem_Warden_GateRoute` (Voss's two report choices). Cover story and "Not yet." are unchanged.
  - New `Mem_StashOwner_WardenSide` = `Mem_StashOwner_GateUndecided`'s conditions + `FactionMemberFact_Gang`. It gates only RunSide's "I'm with the Warden." ("I'm with you." keeps `GateUndecided`).
- **O:**
  - New `QuestFact_ManagersBottle_Failed` and `QuestFact_WarehouseCellar_Failed`.
  - `Quest_CompanyAudience` failed parts += the four gate quests' `_Failed` QuestFacts, each with an entry.
  - New one-shot Voss topic `Dialogues/AudienceClosed` + `Mem_Warden_AudienceClosed`:
    - unlock `QuestFact_CompanyAudience_Failed`;
    - invalidated by its own played fact and `DialogueFact_StashOwner_Ledger_Joined`.
  - Player: "Is there still a place for me in the Company?" Voss, one line in his ledger voice: the line with your name was never finished, the men who'd have finished it can't, the Company doesn't hire on half a line.
- **Y:**
  - `NPC_StashOwner` / `NPC_GangDoorman` `_faction` → `Faction_Gang`; the service faction stays.
  - `Faction_Gang` hostile = Monsters + Bandits (as `Faction_Neutral`). Bandits' and Monsters' hostile lists += `Faction_Gang`.
  - Company ↔ gang lists untouched.
- No change to `Core.unity`. Memories registered on their NPC, node ids saved (`Data/NPCs/CLAUDE.md`).

**Ask First:** Any other scene change. A change to tier, mutual defense, friendly assist or join-chain code. Touching SmugglersTunnel outcomes beyond the choice gates above.

**Never:** Ranks above 1, re-admission, sub-factions, a second Company way in, new art, the other deferred items (triage 2026-12-11).

## I/O & Edge-Case Matrix

| Scenario | State / Input | Expected |
|---|---|---|
| Expelled runner | Runner murders a guard, seen | Brann: greeting only; gang quests stay Failed |
| Ever-runner in basement | `Audience_Joined`, mid-run | Basement trespass; crate = theft |
| Shunned owner | Gang shuns; crate's window open | Taking = theft |
| Carrier at Voss | Gang member, report topic | No report choices; cover story only after "I'm with you." |
| Carrier at Brann | RunSide topic | Only "I'm with you." |
| Non-member | Same two topics | All choices as today |
| Gate failed | `ManagersBottle` failed first | `CompanyAudience` failed, not in log; Voss line once; Osgar / Pell pointers closed |
| Carrier tier | Gang member | Brann / Ketch Friendly; they assist |
| Runner tier | Company member | Brann / Ketch Neutral, never Hostile |
| Save | F5 / F9 in each row | Same |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/World/Ownership.cs:62` -- `IsLegalWindowNow` (E); model: `RestrictedArea.cs:94`
- `Assets/_Game/Scripts/Factions/ShunnedRules.cs:44` -- `ShunningFaction(npc, state)`
- `Assets/_Game/Data/NPCs/StashOwner/Memories/` -- 12 memories with `FactionMemberFact_Company`; `Mem_StashOwner_GateUndecided`
- `Assets/_Game/Data/NPCs/StashOwner/Dialogues/RunSide/Choice_StashOwner_RunSide.asset:29` -- Warden choice gate
- `Assets/_Game/Data/NPCs/Warden/Memories/Mem_Warden_GateAllNamed.asset`, `Mem_Warden_GateRoute.asset` -- report choice gates
- `Assets/_Game/Data/Quests/{CompanyPaper,GatePayment,GangNightRun,CompanyAudience}/` -- failed parts
- `Assets/_Game/Data/Factions/Faction_{Gang,Bandits,Monsters}.asset`, `Data/NPCs/{StashOwner,GangDoorman}/NPC_*.asset` -- Y
- `Assets/_Game/Scenes/StartingTown.unity` -- `RA_GangBasement` (~118123), RunCrate / DropCrate `Ownership`
- `Assets/Tests/EditMode/GangJoinDataTests.cs:109,201`, `CompanyJoinDataTests.cs`, `OwnershipTests.cs` -- tests

## Tasks & Acceptance

**Execution:**
- [x] `Scripts/World/Ownership.cs` -- E; `OwnershipTests` row for a shunning owner faction
- [x] `Data/NPCs/StashOwner/`, `GangDoorman/`, `Data/Quests/{CompanyPaper,GatePayment,GangNightRun}` -- V
- [x] `Scenes/StartingTown.unity` -- W, via the editor (StartingTown opened additively, saved alone)
- [x] `Data/Facts/Factions/FactionMemberFact_Gang`, Warden gate memories, `Mem_StashOwner_WardenSide` + RunSide choice -- T
- [x] `Data/Facts/QuestFact_*_Failed`, `Quest_CompanyAudience`, `Data/NPCs/Warden/Dialogues/AudienceClosed/` + memory -- O
- [x] `Data/Factions/*`, NPC assets -- Y
- [x] Tests:
  - `GangJoinDataTests`: combat faction = gang; latch on the 13 memories and 3 quests; Warden gates; WardenSide.
  - `CompanyJoinDataTests`: audience failed parts, AudienceClosed topic.
  - A scene-asset check of the three `_legalUntil` lists.
- [x] Docs:
  - `Scripts/Factions/CLAUDE.md` (gang combat faction, latch);
  - `Scripts/World/INTERACTION.md` (Ownership shun);
  - `Data/NPCs/{StashOwner,Warden,GangDoorman}/CLAUDE.md`;
  - `docs/World/Quests/{CompanyPaper,CompanyAudience,CrewLedger,SmugglersTunnel}.md`;
  - `Scenes/STARTING_TOWN.md` (basement window);
  - `deferred-work.md` (six items done, "friendly credit" dropped);
  - SPEC Open Questions answered (story 8).

**Acceptance Criteria:**
- Given EditMode tests, then all pass (known `LakeShoreTests` excepted) and no `error CS`.
- Given `quest_report audit`, then nothing new at Error / Warning.
- Given a play check in Core, then the matrix rows hold, and success-signal steps 3–5 still pass (an expelled runner gets no gang work back).

## Design Notes

The latch uses Voss's stored accept fact, not a faction fact, because membership is live and leaving clears it. The member fact stays beside it for saves without the fact.

Hiding a betrayal choice rather than expelling: a `Leave` act in a choice refuses for non-members and would disable the choice for everyone.

## Verification

**Commands:**
- `mcp__UnityMCP__run_tests` (EditMode, touched classes then full) -- expected: pass; reopen Core after
- `mcp__UnityMCP__quest_report` (`CompanyAudience`, `CrewLedger`, `SmugglersTunnel`, `audit`) -- expected: clean

**Manual checks:**
- `git status`: `Core.unity` and the cave `.lighting` stay out of every commit; only StartingTown among scenes.

## Spec Change Log

- **Review patch (2026-12-11), V in the quests.** Finding (edge-case review): "I'll serve." sets `FactionMemberFact_Company`
  and `DialogueFact_Warden_Audience_Joined` together, so a gang quest in progress listed two Failed entries at once
  (`QuestInfoPanelUI` shows every true failed part). Amended: in `CompanyPaper` / `GatePayment` / `GangNightRun` the
  member failed part moved onto the latch fact with the story-8 entry ("I joined the Company. …"); the memories keep both
  facts, as V says. Deviates from V's "the member fact stays" for the three quests only (flagged at presentation). KEEP:
  everything else in V, W, E, T, O, Y.

## Suggested Review Order

**Latch: once a Company runner, the gang stays shut (V, W)**

- Quest failed part now reads Voss's accept fact, never unset; one entry, member or expelled.
  [`Quest_CompanyPaper.asset:31`](../../Assets/_Game/Data/Quests/CompanyPaper/Quest_CompanyPaper.asset#L31)

- Offer memories keep the live member fact and add the stored one beside it.
  [`Mem_StashOwner_Work.asset:22`](../../Assets/_Game/Data/NPCs/StashOwner/Memories/Mem_StashOwner_Work.asset#L22)

- The gang basement window closes on the same fact (two crate windows alike).
  [`StartingTown.unity:118173`](../../Assets/_Game/Scenes/StartingTown.unity#L118173)

**Shunned owner grants no permission (E)**

- The only code change: the owner's faction shun closes the legal window, as a restricted area's.
  [`Ownership.cs:69`](../../Assets/_Game/Scripts/World/Ownership.cs#L69)

**A Carrier can't betray the tunnel (T)**

- Brann's "I'm with the Warden." gated by a memory that closes for gang members.
  [`Choice_StashOwner_RunSide.asset:32`](../../Assets/_Game/Data/NPCs/StashOwner/Dialogues/RunSide/Choice_StashOwner_RunSide.asset#L32)

- Voss's report choices close on `FactionMemberFact_Gang`.
  [`Mem_Warden_GateAllNamed.asset:21`](../../Assets/_Game/Data/NPCs/Warden/Memories/Mem_Warden_GateAllNamed.asset#L21)

**A failed gate quest shuts the audience, and Voss says so (O)**

- Audience fails on any of the four gate quests' `_Failed` facts.
  [`Quest_CompanyAudience.asset:24`](../../Assets/_Game/Data/Quests/CompanyAudience/Quest_CompanyAudience.asset#L24)

- One-shot topic: unlocks on the failed audience, never for a Carrier.
  [`Mem_Warden_AudienceClosed.asset:15`](../../Assets/_Game/Data/NPCs/Warden/Memories/Mem_Warden_AudienceClosed.asset#L15)

- Voss's line.
  [`Text_Warden_AudienceClosed.asset:15`](../../Assets/_Game/Data/NPCs/Warden/Dialogues/AudienceClosed/Text_Warden_AudienceClosed.asset#L15)

**Gang NPCs fight for the gang (Y)**

- Combat lists mirror the workers': hostile to monsters and bandits only.
  [`Faction_Gang.asset:16`](../../Assets/_Game/Data/Factions/Faction_Gang.asset#L16)

**Tests**

- Latch over every memory in Data and the three quests.
  [`GangJoinDataTests.cs:243`](../../Assets/Tests/EditMode/GangJoinDataTests.cs#L243)

- Scene windows parsed from StartingTown.
  [`GangJoinDataTests.cs:289`](../../Assets/Tests/EditMode/GangJoinDataTests.cs#L289)

- Ownership shun, service and combat faction.
  [`ShunnedBehaviorTests.cs:316`](../../Assets/Tests/EditMode/ShunnedBehaviorTests.cs#L316)

- Audience failure and Voss's one-shot.
  [`CompanyJoinDataTests.cs:105`](../../Assets/Tests/EditMode/CompanyJoinDataTests.cs#L105)

