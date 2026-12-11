---
title: 'Faction 8 — join Brann''s Crew and migrate CompanyPaper'
type: 'feature'
created: '2026-12-11'
status: 'done'
baseline_commit: '96bf6fdd2c7f401e4209f62fac09cf3e2c64ec96'
context:
  - '{project-root}/_bmad-output/specs/spec-player-faction-system/SPEC.md'
  - '{project-root}/_bmad-output/specs/spec-player-faction-system/faction-rules.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-faction-7-join-the-company.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The gang has no faction, so the player can't join it, the Company / gang fork exists only as hand-written SmugglersTunnel facts, and a Company member still gets Brann's smuggling work.

**Approach:**
- **Data:** add `Faction_Gang` "Brann's Crew" (revealed in play, rank 1 "Carrier", authority Brann).
- **Pair:** make it exclusive with the Company in the catalog.
- **Binding act:** Brann's ledger, modelled on Voss's audience: quest `CrewLedger` tagged as the gang's join chain, with entry armor `Armor_GangLeathers`.
- **Pointer:** a one-shot pointer from Ketch.
- **Migration:** close the gang offers on Company membership.
- **Discovery:** a faction can be revealed by any of several facts, and an earned Shunned or act-set Hostile counts as discovered.
- Story 8 of `spec-player-faction-system` (CAP-11, gang half + migration).

## Boundaries & Constraints

**Always:**
- No faction, rank or relation identity in code. No reputation number. The player keeps `Faction_Player`. Shunned never makes an NPC hostile.
- **Gang data:** `factionId` `gang`, display "Brann's Crew"; not known from start; emblem empty.
  - Rank `carrier` "Carrier" (armor `Armor_GangLeathers`).
  - Lore: "Brann's Crew" and "The Gang House" (no fact), "Carriers" (`DialogueFact_StashOwner_Ledger_Joined`).
  - Authority Brann, fine 40 + 20; brush-off barks `Barks_Gang_BrushOff`.
- **Reveal facts (any one):** `DialogueFact_StashOwner_Paper_Accepted`, `QuestFact_SmugglersTunnel_Started`, `WorldFact_GangStash_TallyTaken`, `WorldFact_Smuggling_DockTallyTaken`.
- **Discovery rule (all factions):** known from start, any reveal fact, joined / Former member, earned-Shunned flag, or a base standing of Hostile that differs from the faction's initial standing.
- **Gang NPCs:** Brann and Ketch get `ServiceFaction` = gang, and keep `Faction_Neutral` as combat faction.
- **Pair:** Company ↔ gang, Exclusive on (no fact), Shuns off. Joining one closes the other's join chain. `CompanyAudience` then fails with its existing closed-chain entry, and Voss's audience and the Pell / Osgar pointers close through story 7's `_Failed` invalidation.
- **Ledger topic (Brann, repeatable):**
  - Gate: `CompanyPaper`, `GatePayment` and `GangNightRun` all completed.
  - Invalidated by `_Joined` and `QuestFact_CrewLedger_Failed`.
  - Not marked for shunned access.
  - Brann's warning, in his voice: Voss's door shuts for good; a murdered crewman means out, no buying back; Osgar's and Pell's work stays open.
  - "Not yet" → a dry line; the topic stays. "Write it." → `[Join gang]` (Carrier).
  - Both answers set `DialogueFact_StashOwner_Ledger_Heard`; the accept answer adds `_Joined` through `extraFacts`.
- **`Quest_CrewLedger`:**
  - start `_Heard`, completed `_Joined`;
  - failed on `KilledFact_StashOwner`, `Warden_Smuggling_Reported` / `_ReportedAll`, `StashOwner_Smuggling_Refused`;
  - `joinChainOf` gang, with a `joinChainClosedEntry`;
  - the completion reward gives `Armor_GangLeathers` (toast, never equipped by code).
- **Ketch pointer:** one-shot, unlocked by the same gate; invalidated by its own fact, `_Heard` or `QuestFact_CrewLedger_Failed`.
- **Migration:** add `FactionMemberFact_Company` beside the three betrayal facts:
  - in the invalidation of every Brann memory that lists them;
  - in the failed parts of `CompanyPaper`, `GatePayment` and `GangNightRun`.
  The betrayal facts stay, as a SmugglersTunnel story rule. Every existing route behaves as before.
- **Armor:** `Armor_GangLeathers` "Reinforced Work Clothes" (work clothes with sewn leather patches). It reuses `Armor_TestArmor`'s icon, visual and world prefab. Defense 8 / 8 / 8, Dexterity +1, value 50 / 25. In no shop stock.
- No change to `Core.unity` or any scene.

**Ask First:** Any change to tier rules, mutual defense, friendly assist, or the join-chain closing code. New art. Equipping the armor on join. Touching SmugglersTunnel choices.

**Never:**
- Ranks above Carrier, or rank stock / trainers / areas.
- Reopening a closed join chain: a Former member of either side can't join the other.
- A gang member reporting the tunnel to Voss (deferred).
- The brawl / Friendly-tier deferred items, or the other story-7 deferred entries.
- Sub-faction rules.

## I/O & Edge-Case Matrix

| Scenario | State / Input | Expected |
|---|---|---|
| Hidden | New game | Faction tab: gang "? ? ?" |
| Reveal | Any one of the four reveal facts true | Gang card named, two lore entries, Neutral |
| Shunned unrevealed | Ketch murdered, Brann witnesses, no reveal fact | Card named, Shunned + "Pay the fine (40g) to Brann" |
| Gate partial | `GangNightRun` not completed | No ledger topic, no Ketch pointer |
| Back out | "Not yet" | `CrewLedger` started; topic stays; not a member |
| Accept | "Write it." | Member, Carrier; armor + toast; topic gone; tab "Member — Carrier", stats "Brann's Crew — Carrier"; `CompanyAudience` failed with its closed-chain entry, Voss's audience + pointers gone |
| Company joined | Company member | Ledger topic hidden, `CrewLedger` not in log; Work / Gate / Run / Tunnel topics hidden; a gang quest in progress fails |
| Former Company | Company member expelled | Gang offers back (live member fact); ledger stays closed |
| Betrayal, no join | `Reported` / `Refused` without membership | Same closings as today |
| Save | F5 after joining, F9 | Member, Carrier, quests and armor kept |

</frozen-after-approval>

## Code Map

- `Assets/_Game/ScriptableObjects/Factions/FactionSO.cs:32,67,177` -- single `_revealFact`, test init
- `Assets/_Game/Scripts/Factions/PlayerFactionState.cs:157` -- `IsDiscovered`
- `Assets/_Game/Data/Factions/FactionCatalog.asset` -- `_factions` (Company only), `_relations: []`
- `Assets/_Game/Data/Factions/Faction_Company.asset` -- model for ranks / lore / authority / barks
- `Assets/_Game/Data/NPCs/Warden/` -- `Dialogues/Audience/`, `Dialogues/Fine/` + `Mem_Warden_Fine` (`shunnedAccess` FineTopic): patterns to copy
- `Assets/_Game/Data/Quests/CompanyAudience/`, `Data/Rewards/PlayerReward_CompanyAudience_Completed.asset` -- quest + reward model
- `Assets/_Game/Data/NPCs/StashOwner/Memories/` -- the 11 memories carrying the betrayal facts
- `Assets/_Game/Data/Quests/{CompanyPaper,GatePayment,GangNightRun}/` -- failed parts
- `Assets/Tests/EditMode/CompanyJoinDataTests.cs`, `FactionScreenTests.cs`, `PlayerFactionStateTests.cs:324` -- test models

## Tasks & Acceptance

**Execution:**
- [x] `ScriptableObjects/Factions/FactionSO.cs` -- `_revealFact` → `List<Fact> _revealFacts` (any true); test init keeps a single-fact overload -- several reveal beats; all assets hold none today
- [x] `Scripts/Factions/PlayerFactionState.cs` -- `IsDiscovered` reads the list, plus the earned-Shunned / act-set Hostile rule -- closes the faction-6 deferred item
- [x] `Data/Items/Armor_GangLeathers.asset` -- new `ArmorSO` (new itemId), added to `ItemCatalog`
- [x] `Data/Factions/Faction_Gang.asset` + `FactionCatalog.asset` -- gang data; listed; Company ↔ gang Exclusive relation
- [x] `Data/NPCs/Barks/Barks_Gang_BrushOff.asset` -- three short lines in Brann's crew voice
- [x] `Data/NPCs/{StashOwner,GangDoorman}/NPC_*.asset` -- `_serviceFaction` gang
- [x] `Data/NPCs/StashOwner/` -- facts `_Ledger_Heard` / `_Joined`; `Dialogues/Ledger/` + `Mem_StashOwner_Ledger`; `Dialogues/Fine/` + `Mem_StashOwner_Fine` (PayFine, as Voss's); memories synced; node ids saved
- [x] `Data/NPCs/GangDoorman/` -- pointer topic + fact, Ketch's voice
- [x] `Data/Quests/CrewLedger/` -- quest, `QuestFact`s, `PlayerReward_CrewLedger_Completed`; registered in `QuestEventsManager` / `QuestLogUI`, rewards synced
- [x] `Data/Facts/Factions/FactionMemberFact_Company.asset` -- new; added to the Brann memories and the three quests' failed parts (with entries)
- [x] Tests:
  - `PlayerFactionStateTests` / `FactionScreenTests`: reveal-list and discovery-rule rows.
  - New `GangJoinDataTests` (asset-level): gang data, catalog pair, service factions, ledger gate / invalidation, accept act + facts, quest tag / fails / reward, pointer, migration (member fact on every memory and quest that carries `Refused`), armor not in any shop asset.
- [x] Docs:
  - `docs/World/Quests/CrewLedger.md`;
  - `CompanyPaper.md` side rule (membership rule + SmugglersTunnel betrayal), `GatePayment.md`, `GangNightRun.md` notes;
  - `Data/NPCs/{StashOwner,GangDoorman}/CLAUDE.md`;
  - `Scripts/Factions/CLAUDE.md` (gang content, discovery, reveal list);
  - `deferred-work.md`: undiscovered-shun done; story-7 "unoffered join quest shows Failed" and "join after authority dies" also apply to `CrewLedger`; gang member reporting to Voss deferred.

**Acceptance Criteria:**
- Given the project, when EditMode tests run, then all pass, and the console has no `error CS`.
- Given `quest_report audit`, then `CrewLedger`, the touched memories and the three gang quests show no Error or Warning, and nothing new appears elsewhere.
- Given a play check in Core:
  - **Gang route:** reveal by accepting Brann's errand; the chain finished with dev facts; ledger: back out, then accept. Armor in the inventory. O shows "Member — Carrier", P shows "Brann's Crew — Carrier". Voss shows no audience, and `CompanyAudience` sits in Failed with its closed-chain entry. F5 / F9 keeps it all.
  - **Reverse:** a Company member sees no gang offer from Brann.

## Spec Change Log

- 2026-12-11 (implementation): discovery by standing is a **latched** record flag `discoveredByStanding` (set by an earned
  Shunned or an act-set Hostile, saved in `FactionRecordSaveData`, older saves = false) instead of a live read of the
  earned-Shunned flag and of "Hostile ≠ initial": read live, paying the fine would turn the card back into "? ? ?". Same
  player-facing rule; a faction that starts Hostile still reveals nothing. `FactionSO.InitRevealFactsForTest` added for
  the reveal-list tests.
- 2026-12-11 (review, patches): older saves derive the latch from a saved earned Shunned or a Hostile base that differs
  from the initial one; an act returning a born-Hostile faction to Hostile doesn't latch; the ledger and Ketch's pointer
  also close on `FactionMemberFact_Company` (saves holding a Company membership from before the pair); Brann's and
  Ketch's quest hand-ins are marked `QuestInProgress` (Brann serves the gang now, so a gang shun would have hidden them,
  against CAP-5); the "Brann's Crew" lore no longer hints at the bribed guards; tests strengthened (fine asserted, older
  saves, rank stock). Deferred: the gang basement / run crate legal windows (scene), quests un-failing on leaving the
  Company. AC1 exception: `LakeShoreTests` (2) fail in the full run with no lake-shore code or test changed since
  `8569a7a3`, so they come from outside this story (deferred-work).
- 2026-12-11 (review, open decision): joining the Company lists never-started gang quests in the log's Failed tab
  (`QuestListPanelUI.IsInTab` ignores `IsStarted` for untagged quests; the story-7 deferred entry, ruled out of scope).
  No toast fires (quest events require a start).

## Design Notes

Same shapes as story 7: the join on the choice, the armor on the quest reward, and lore keyed on a stored dialogue fact (never a faction fact).

The live member fact means expulsion from the Company reopens Brann's work but not his ledger: the join chain closed at the Company join and never reopens.

"Hostile differs from initial" keeps a faction that starts Hostile from revealing itself at load.

## Verification

**Commands:**
- `mcp__UnityMCP__run_tests` (EditMode: touched classes, then full suite) -- expected: all pass; then reopen the scene
- `mcp__UnityMCP__read_console` (Error) -- expected: no `error CS`
- `mcp__UnityMCP__quest_report` (`CrewLedger`, `CompanyPaper`, `GatePayment`, `GangNightRun`, then `audit`) -- expected: clean for the touched assets

**Manual checks:**
- `git status`: no scene in the diff; `Core.unity` and the cave `.lighting` stay out of every commit.

## Suggested Review Order

**The join: Brann's ledger**

- Entry point: "Write it." carries the Join act; both answers start the quest.
  [`Choice_StashOwner_Ledger.asset:19`](../../Assets/_Game/Data/NPCs/StashOwner/Dialogues/Ledger/Choice_StashOwner_Ledger.asset#L19)

- Gate: the three gang quests completed; closed on join, failed chain or Company membership.
  [`Mem_StashOwner_Ledger.asset:15`](../../Assets/_Game/Data/NPCs/StashOwner/Memories/Mem_StashOwner_Ledger.asset#L15)

- Tagged as the gang's join chain; fails on Brann's death or a Company betrayal.
  [`Quest_CrewLedger.asset:24`](../../Assets/_Game/Data/Quests/CrewLedger/Quest_CrewLedger.asset#L24)

- The armor comes from the completion reward, not the choice.
  [`PlayerReward_CrewLedger_Completed.asset:23`](../../Assets/_Game/Data/Rewards/PlayerReward_CrewLedger_Completed.asset#L23)

- Ketch's one-shot pointer, same gate.
  [`Mem_GangDoorman_LedgerPointer.asset:15`](../../Assets/_Game/Data/NPCs/GangDoorman/Memories/Mem_GangDoorman_LedgerPointer.asset#L15)

**Gang data and the exclusive pair**

- Four reveal beats, Carrier rank, Brann as authority, 40 + 20 fine.
  [`Faction_Gang.asset:22`](../../Assets/_Game/Data/Factions/Faction_Gang.asset#L22)

- Company ↔ gang: Exclusive on, no shunning, not hostile.
  [`FactionCatalog.asset:18`](../../Assets/_Game/Data/Factions/FactionCatalog.asset#L18)

- Brann's fine topic, a copy of Voss's.
  [`Start_StashOwner_Fine.asset:19`](../../Assets/_Game/Data/NPCs/StashOwner/Dialogues/Fine/Start_StashOwner_Fine.asset#L19)

- Hand-ins survive a gang shun while their quest runs (CAP-5).
  [`Start_StashOwner_RunReport.asset:19`](../../Assets/_Game/Data/NPCs/StashOwner/Dialogues/RunReport/Start_StashOwner_RunReport.asset#L19)

**Discovery (code, every faction)**

- Any reveal fact, membership, or the standing latch.
  [`PlayerFactionState.cs:164`](../../Assets/_Game/Scripts/Factions/PlayerFactionState.cs#L164)

- Latch on an earned Shunned; never cleared by the fine.
  [`PlayerFactionState.cs:297`](../../Assets/_Game/Scripts/Factions/PlayerFactionState.cs#L297)

- Act-set Hostile latches only against the faction's nature.
  [`PlayerFactionState.cs:283`](../../Assets/_Game/Scripts/Factions/PlayerFactionState.cs#L283)

- Older saves derive the latch on restore.
  [`PlayerFactionState.cs:487`](../../Assets/_Game/Scripts/Factions/PlayerFactionState.cs#L487)

- Reveal fact became a list; saved latch field.
  [`FactionSO.cs:33`](../../Assets/_Game/ScriptableObjects/Factions/FactionSO.cs#L33)
  [`SaveData.cs:128`](../../Assets/_Game/Scripts/Core/Save/SaveData.cs#L128)

**CompanyPaper migration**

- Two closers: Company membership (faction rule) and the SmugglersTunnel betrayal (story rule).
  [`CompanyPaper.md:15`](../../docs/World/Quests/CompanyPaper.md#L15)

- Member fact beside the betrayal facts on every offer memory…
  [`Mem_StashOwner_Work.asset:21`](../../Assets/_Game/Data/NPCs/StashOwner/Memories/Mem_StashOwner_Work.asset#L21)

- …and in the gang quests' failed parts.
  [`Quest_GangNightRun.asset:31`](../../Assets/_Game/Data/Quests/GangNightRun/Quest_GangNightRun.asset#L31)

**Tests**

- Asset-level: data, pair, ledger, quest, pointer, fine, migration, hand-ins, armor.
  [`GangJoinDataTests.cs:201`](../../Assets/Tests/EditMode/GangJoinDataTests.cs#L201)

- Discovery rules, latch, older saves.
  [`PlayerFactionStateTests.cs:349`](../../Assets/Tests/EditMode/PlayerFactionStateTests.cs#L349)

- Shunned before reveal names the card.
  [`FactionScreenTests.cs:137`](../../Assets/Tests/EditMode/FactionScreenTests.cs#L137)
