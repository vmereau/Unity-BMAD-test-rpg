---
title: 'Faction 7 — join the Company'
type: 'feature'
created: '2026-12-11'
status: 'done'
baseline_commit: 'db11f541f819309f24e08ee114c293d9bd9d7911'
context:
  - '{project-root}/_bmad-output/specs/spec-player-faction-system/SPEC.md'
  - '{project-root}/_bmad-output/specs/spec-player-faction-system/faction-rules.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Stories 1–6 built the faction machinery, but the Company has no content. It shows as "? ? ?", it has no rank and no lore, and nothing in play can make the player a member. Membership would also make every Company NPC Friendly under two rules written for Tam alone: kill credit from any Friendly NPC anywhere, and Friendly NPCs letting pickpockets go.

**Approach:**
- **Data:** fill the Company data (known from the start, rank 1 Runner, three placeholder lore entries).
- **Audience:** add Voss's audience, a repeatable topic backed by a small tagged quest `CompanyAudience`. It opens once Osgar's chain and Pell's quest are done. Voss warns, the player backs out or accepts `[Join Company]`, and the quest's reward gives `Armor_CompanyGrunt`.
- **Pointers:** Pell and Osgar each get a one-shot line pointing to Voss.
- **Deferred items:** fix the two deferred Friendly rules above and the dead-authority fix line.
- Story 7 of `spec-player-faction-system` (CAP-11, Company half).

## Boundaries & Constraints

**Always:**
- No faction, rank or relation identity in code. No reputation number. The player keeps `Faction_Player`. Shunned never makes an NPC hostile.
- **Gate:** the IsCompleted `QuestFact`s of `ManagersBottle`, `WarehouseInventory`, `WarehouseCellar` and `TitheBarnShortfall`, all true. Any ending counts, so there is no new gate fact.
- **Audience topic:**
  - It's repeatable and lists what joining closes: no work for Brann's crew or any other gang, and a murdered Company man means expulsion with no way back through the fine.
  - "Not yet" → a contemptuous line; the topic stays.
  - "I'll serve." → `[Join Company]` (Runner).
  - Both choices set the start fact `DialogueFact_Warden_Audience_Heard`. The accept choice also sets `_Joined` through `extraFacts`, after the start fact.
- **Audience memory:** unlocked by the gate. Invalidated by `_Joined` and by `QuestFact_CompanyAudience_Failed` (the closed chain, V29). It isn't marked for shunned access, so a shunned player pays the fine first.
- **Armor:** `Armor_CompanyGrunt` is given (with the "Received" toast), never equipped by code. It's removed from the StartingTown Storekeeper's stock, so no normal shop sells faction armor.
- **Kill credit:** a Friendly killer earns the player credit only while it is within `CombatConfigSO.friendlyAssistRange` of the player. With no config there is no Friendly credit. Assist credit is unchanged.
- **Pickpocket:** only an NPC Friendly through its own active `NPCEntity` override lets a caught pickpocket go. Friendly from standing reacts like Neutral.
- **Fix line:** names the authority only while its `KilledFact` is false; otherwise "No one will take your fine."
- No change to `Core.unity`.

**Ask First:** Any change to the tier rules (`PlayerRelationship.Of` / `TierFor`), mutual defense or friendly assist. Any new art. Equipping the armor on join.

**Never:**
- Gang content, `CompanyPaper` migration, the Company/gang pair or smuggling-topic closing (story 8).
- Ranks above Runner, or rank stock / trainers / areas.
- The two brawl items (colleagues staying out of a brawl, assist in a player-started brawl): they stay deferred.
- Reopening the audience after `_Joined` (an expelled Former member stays out).

## I/O & Edge-Case Matrix

| Scenario | State / Input | Expected |
|---|---|---|
| Gate open | All four quests completed (any ending) | Voss shows the audience topic; Pell and Osgar show their pointer once |
| Gate partial | One of the four not completed | No audience topic, no pointer |
| Back out | "Not yet" | `CompanyAudience` started ("the offer stands"); topic stays; not a member |
| Accept | "I'll serve." | Member, Runner; quest completed; armor in inventory + toast; topic gone; Faction tab "Member — Runner", stats line "Company — Runner" |
| Shunned | Company earned-Shunned, gate open | Only the fine topic; after paying, the audience is back |
| Expelled | Member murders a Company man, witnessed | Former member; audience never returns; armor kept |
| Chain closed | Company join chain closed (no rival exists yet: tested on the pure quest rule) | Audience hidden; quest not in the log |
| Kill credit | Friendly killer at 5 m / 30 m from the player, no assist | Friendly / None |
| Kill credit | Player assisted, killer out of range | Assist |
| Pickpocket | Caught by a Company guard while a member / by Tam (override) | Scold + catch counted / let off |
| Dead authority | Company earned-Shunned, `KilledFact_Warden` true | "… No one will take your fine." |
| Save | F5 after joining, F9 | Member, Runner, quest completed, armor kept |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Data/Factions/Faction_Company.asset` -- ranks / lore / `_knownFromStart` empty; authority Voss and fine 50 + 25 kept
- `Assets/_Game/Data/NPCs/Warden/` -- new `Dialogues/Audience/` + `Memories/Mem_Warden_Audience`; existing `Fine/` pattern
- `Assets/_Game/Data/NPCs/FarmReeve/`, `WarehouseManager/` -- pointer topics
- `Assets/_Game/Data/Items/Armor_CompanyGrunt.asset` -- entry armor; sold by the Storekeeper in `Scenes/StartingTown.unity` (`_startingItems[6]`)
- `Assets/_Game/ScriptableObjects/Rewards/PlayerRewardSO.cs` -- Quest-type reward with `_itemRewards`
- `Assets/_Game/Scripts/AI/KillCredit.cs`, `EntityHealth.cs:285,375` -- credit rule and callers
- `Assets/_Game/Scripts/AI/EntityBrain.cs:1394` (`HandlePickpocketCaught`), `PlayerRelationship.cs` (override read)
- `Assets/_Game/Scripts/UI/Factions/FactionScreenModel.cs:138` (`EarnedBlock`), `Scripts/Factions/PlayerFactionState.cs` (private fact reader)

## Tasks & Acceptance

**Execution:**
- [x] `Data/Factions/Faction_Company.asset` -- `_knownFromStart` 1; rank `runner` "Runner" (root, armor `Armor_CompanyGrunt`); lore "The Company" and "Alderath Camp" (no fact), "Runners" (fact `DialogueFact_Warden_Audience_Joined`).
- [x] `Data/Quests/CompanyAudience/` -- `Quest_CompanyAudience`:
  - start = `_Heard`, completed = `_Joined`, failed = `KilledFact_Warden`;
  - `joinChainOf` Company, with a `joinChainClosedEntry`;
  - its `QuestFact`s (Started / Completed / Failed);
  - `PlayerReward_CompanyAudience_Completed` (armor);
  - registered in `QuestEventsManager` and `QuestLogUI`, rewards synced.
- [x] `Data/NPCs/Warden/` -- facts `_Heard` / `_Joined`; `Mem_Warden_Audience`; `Dialogues/Audience/` (Start → Text warning chain → Choice, two answers + end lines), in Voss's voice per his `CLAUDE.md`. Node ids saved.
- [x] `Data/NPCs/FarmReeve/`, `WarehouseManager/` -- one-shot pointer topic each (gate unlock; invalidated by its own fact or `_Heard`), in each NPC's voice.
- [x] `Scenes/StartingTown.unity` -- remove `Armor_CompanyGrunt` from the Storekeeper's stock with `NpcShopEditor`; commit only that hunk.
- [x] `Scripts/AI/KillCredit.cs` + `EntityHealth.cs` -- `Resolve` takes the range and measures killer → `TargetRegistry.Player` through a new pure `FriendlyInRange(sqrDist, range)`; `Evaluate` keeps its signature.
- [x] `Scripts/AI/PlayerRelationship.cs` + `EntityBrain.cs` -- `IsFriendlyByOverride(npc)` (+ a pure overload); the pickpocket let-off reads it.
- [x] `Scripts/Factions/PlayerFactionState.cs` + `Scripts/UI/Factions/FactionScreenModel.cs` -- read-only `IsAuthorityDead(f)`; `EarnedBlock` falls back to `FIX_NO_AUTHORITY`.
- [x] Tests:
  - `KillCreditTests`: range rows;
  - `PlayerRelationshipTests`: override vs standing;
  - `FactionScreenTests`: dead authority;
  - new `CompanyJoinDataTests` (asset-level): Company data, gate conditions on the audience memory, join act + facts on the accept choice, quest tag, reward armor. The Storekeeper stock is a scene override: checked in the play pass.
- [x] Docs:
  - `docs/World/Quests/CompanyAudience.md`;
  - `Data/NPCs/{Warden,FarmReeve,WarehouseManager}/CLAUDE.md`;
  - `Scripts/Factions/CLAUDE.md` (Company content);
  - `Scripts/AI/KNOCKOUT.md` (credit), `RELATIONS.md` + `PERCEPTION.md` (pickpocket);
  - `Scripts/UI/Factions/CLAUDE.md` (fix line);
  - `deferred-work.md`: mark kill credit, pickpocket and dead authority done; undiscovered-shun resolved for the Company only; brawl items kept deferred by story 7.

**Acceptance Criteria:**
- Given the project, when EditMode tests run, then the new and touched tests pass, nothing regresses, and the console has no `error CS`.
- Given `quest_report audit`, then `CompanyAudience` and the touched memories show no Error or Warning, and nothing new appears elsewhere.
- Given a play check in Core:
  - the gate facts are set through dev facts; the player talks to Voss, backs out, reopens the topic and accepts;
  - the armor is in the inventory;
  - O shows "Member — Runner" and the three lore entries;
  - P shows "Company — Runner";
  - F5 / F9 keeps it all.

## Design Notes

Join on the choice (it is disabled if refused) and armor on the quest reward: the choice can't give an item, and `PlayerRewards` already toasts it. The rank's armor list is reference data; nothing reads it.

`_Heard` goes on `dialogueFact` and `_Joined` in `extraFacts`, so the quest starts before it completes in the same pick. Lore keys on a stored dialogue fact, never a faction fact, to stay clear of nested faction reads.

## Verification

**Commands:**
- `mcp__UnityMCP__run_tests` (EditMode: the four test classes, then the full suite) -- expected: all pass. Then reopen the scene.
- `mcp__UnityMCP__read_console` (Error) -- expected: no `error CS`.
- `mcp__UnityMCP__quest_report` (`CompanyAudience`, then `audit`) -- expected: clean for the touched assets.

**Manual checks:**
- `git diff Scenes/StartingTown.unity` holds only the stock removal. `Core.unity` and the cave `.lighting` are left out of every commit.

## Spec Change Log

- 2026-12-11 (implementation): the kill-credit range is a separate pure rule `KillCredit.FriendlyInRange` called by `Resolve`, instead of a new `Evaluate` parameter (same behavior, `Evaluate`'s callers and tests unchanged). Task line updated.
- 2026-12-11 (review, patches): the pointer memories are also invalidated by `QuestFact_CompanyAudience_Failed` (Voss dead / chain closed; test added); Voss's, Osgar's and Pell's lines and the quest description reworded for voice and for the lying-inventory ending, and Voss's warning no longer says gang doors close "for good" (story 8 decides). Side change kept: the rewards auto-sync also registered the existing `PlayerReward_StrangeNote_Completed` (50 XP), missing from `Player.prefab` since it was made. Deferred: see `deferred-work.md` → spec-faction-7.

## Suggested Review Order

**The join: Voss's audience**

- Entry point: "I'll serve." carries the Join act; both answers start the quest.
  [`Choice_Warden_Audience.asset:31`](../../Assets/_Game/Data/NPCs/Warden/Dialogues/Audience/Choice_Warden_Audience.asset#L31)

- Gate: four completed quests, any ending; closed on join or a failed/closed chain.
  [`Mem_Warden_Audience.asset:15`](../../Assets/_Game/Data/NPCs/Warden/Memories/Mem_Warden_Audience.asset#L15)

- Quest tagged as the Company join chain; Voss's death fails it.
  [`Quest_CompanyAudience.asset:27`](../../Assets/_Game/Data/Quests/CompanyAudience/Quest_CompanyAudience.asset#L27)

- The armor comes from the completion reward, not the choice.
  [`PlayerReward_CompanyAudience_Completed.asset:23`](../../Assets/_Game/Data/Rewards/PlayerReward_CompanyAudience_Completed.asset#L23)

- Pointers close on their own fact, the audience heard, or the quest failed.
  [`Mem_FarmReeve_AudiencePointer.asset:20`](../../Assets/_Game/Data/NPCs/FarmReeve/Memories/Mem_FarmReeve_AudiencePointer.asset#L20)

**Company data**

- Known from start, Runner rank with armor, three lore entries.
  [`Faction_Company.asset:23`](../../Assets/_Game/Data/Factions/Faction_Company.asset#L23)

**Friendly rules settled for membership**

- Friendly kill credit only near the player.
  [`KillCredit.cs:20`](../../Assets/_Game/Scripts/AI/KillCredit.cs#L20)

- Range read from the combat config; no config means no Friendly credit.
  [`EntityHealth.cs:63`](../../Assets/_Game/Scripts/AI/EntityHealth.cs#L63)

- Personal override, not standing, decides the pickpocket let-off.
  [`PlayerRelationship.cs:44`](../../Assets/_Game/Scripts/AI/PlayerRelationship.cs#L44)

- Call site of the let-off.
  [`EntityBrain.cs:1397`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L1397)

**Dead authority on the Faction screen**

- Read-only check of the authority's killed fact.
  [`PlayerFactionState.cs:142`](../../Assets/_Game/Scripts/Factions/PlayerFactionState.cs#L142)

- Fix line falls back to "No one will take your fine."
  [`FactionScreenModel.cs:143`](../../Assets/_Game/Scripts/UI/Factions/FactionScreenModel.cs#L143)

**Tests**

- Asset-level checks of the Company data, gate, choice, quest, pointers.
  [`CompanyJoinDataTests.cs:41`](../../Assets/Tests/EditMode/CompanyJoinDataTests.cs#L41)

- Range rule rows.
  [`KillCreditTests.cs:82`](../../Assets/Tests/EditMode/KillCreditTests.cs#L82)

- Override vs standing matrix.
  [`PlayerRelationshipTests.cs:33`](../../Assets/Tests/EditMode/PlayerRelationshipTests.cs#L33)

- Dead authority fix line.
  [`FactionScreenTests.cs:219`](../../Assets/Tests/EditMode/FactionScreenTests.cs#L219)
