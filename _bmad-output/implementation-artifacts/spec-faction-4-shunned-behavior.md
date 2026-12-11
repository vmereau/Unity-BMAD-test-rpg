---
title: 'Faction 4 — shunned behavior'
type: 'feature'
created: '2026-12-11'
status: 'done'
baseline_commit: 'de9a03210bc472f05c63400caa91ea3d074390b9'
context:
  - '{project-root}/_bmad-output/specs/spec-player-faction-system/SPEC.md'
  - '{project-root}/_bmad-output/specs/spec-player-faction-system/faction-rules.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A Shunned standing (stories 1–3) changes nothing in play: NPCs of that faction still talk, trade and offer quests, and its restricted areas still open their legal windows.

**Approach:**
- While a faction of an NPC shuns the player, Talk gives a brush-off line, and every topic is hidden except the marked exceptions. Trade is refused.
- The areas that faction owns ignore their legal window.
- A toll racket can skip its toll on a fact.
- Story 4 of `spec-player-faction-system` (CAP-5).

## Boundaries & Constraints

**Always:**
- No faction, rank or relation identity in code. No reputation number. The player keeps `Faction_Player`. Shunned never makes an NPC hostile.
- **An NPC's factions** = its combat faction (`Entity.Faction`) + the optional new `NPCEntity._serviceFaction`, keeping only catalog factions. The NPC shuns the player when any of them has the effective standing Shunned. Earned and derived Shunned behave the same.
- Read live, never cached. A join, leave, load or fact flip shows on the next Talk or topic-list refresh. Lifting the Shunned standing needs no cleanup.
- **Topic mark** = `StartDialogueNode.shunnedAccess`:
  - `Hidden` (default): no topic shows unless marked.
  - `StoryCritical`: always shows.
  - `QuestInProgress` + `shunnedQuest`: shows while that quest is started, not completed and not failed, unless its `joinChainOf` is set and is not one of the NPC's factions.
  - `FineTopic`: shows only on the `AuthorityNpc` of a faction that shuns the player.
- **Brush-off line:** `NPCEntity._brushOffBarks`, else the shunning faction's `FactionSO._brushOffBarks`. If neither is set: one warning and a neutral fallback line. With no kept topic, the line closes the dialogue (a forced line). With kept topics, the line is followed by the topic list, holding only the kept topics and Farewell.
- NPC-initiated dialogue runs unchanged (toll gates, theft scolds, forced topics). The topic list a forced topic ends on is filtered.
- **Talk openers:** an opener whose topic is not kept stays pending and is not spent.
- **Restricted areas:** an area is the faction's when it lists the faction in `_ownerFactions`, or when an owner NPC has it as combat or service faction. While that faction shuns the player, the area ignores its legal window. The hours window still applies.

**Ask First:** Setting `_serviceFaction` or brush-off barks on existing NPCs, or marking existing topics. Changing `PlayerRelationship`, `Ownership` legal windows or the hours window. Changing a save field.

**Never:**
- The murder, the fine topic's content and the fine payment (story 5), UI (6), Company or gang content (7, 8), or the Friendly-tier deferred items.
- Any hostility from Shunned.
- A partial Shunned flag. Finer closures stay per-topic conditions.

## I/O & Edge-Case Matrix

| Scenario | State / Input | Expected |
|---|---|---|
| Brush-off | Company earned-Shunned; Talk to a Company guard, no kept topic | Brush-off forced line, then the dialogue closes |
| Derived | Member of B, Company shuns B's members | Same as earned |
| Lifted | Leave B, or the earned flag cleared | Next Talk: the normal topics |
| Service faction | Storekeeper (combat Neutral, service Company), Company Shunned | Brush-off; no trade |
| Story-critical | Kept topic present | Line → list = that topic + Farewell |
| Quest in progress | `QuestInProgress(Q)`: Q started / not started / completed / failed | Shown / hidden / hidden / hidden |
| Rival chain | Q tagged `joinChainOf` = a faction not the NPC's / the NPC's own | Hidden / shown |
| Fine hook | `FineTopic` on the shunning faction's authority NPC / another NPC | Shown / hidden |
| Shop in a kept chain | A kept chain reaches a `ShopDialogueNode` | Brush-off line, no trade window, then the topic list |
| Shunned mid-talk | A choice sets Shunned | The next topic list is filtered |
| Opener | Pending opener on a `Hidden` / `StoryCritical` topic | Skipped and kept / plays |
| Forced | Toll stop, theft scold, `RequestForcedTopic` | Unchanged |
| Area | Area owned by Company (list or owner NPC), legal window open, Company Shunned | Restricted (owners react); outside the hours window → free |
| Toll exemption | `TollRacketSO.exemptWhile` has a true fact | No intercept at any gate of that racket; empty slot → not exempt, warned |
| No barks | Neither bark set assigned | One warning, fallback line |
| No state | No `WorldStateManager` / no catalog | Nobody shuns the player: today's behaviour |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/Factions/PlayerFactionState.cs` -- `GetEffective`, `IsListed`
- `Assets/_Game/ScriptableObjects/Entities/NPC/NPCEntity.cs`, `ScriptableObjects/Factions/FactionSO.cs` -- new data fields
- `Assets/_Game/ScriptableObjects/Dialogue/StartDialogueNode.cs`, `NPCDialogueRequestData.cs`, `BarkSetSO.cs`
- `Assets/_Game/Scripts/World/DialogueSystem.cs:111` (`HandleDialogueRequested`), `:195` (`AdvanceToNode`, shop case), `:681` (`GetCurrentStartNodes`), `GetOpeningLineNode` (runtime line node)
- `Assets/_Game/Scripts/UI/Dialogue/DialogueUI.cs:201` (`Open`), `:226` (`OpenLine`), `:282` (`ShowTextNode`: next null → `RestoreTopics`)
- `Assets/_Game/Scripts/AI/NPC/NPCPresence.cs:209` (`TryPlayTalkOpener`), `:303` (`RaiseDialogueRequest`)
- `Assets/_Game/Scripts/World/RestrictedArea.cs:91` (`IsLegalWindowNow`)
- `Assets/_Game/Scripts/AI/NPC/TollGate.cs:138`, `TollGateRules.CanCollect`, `ScriptableObjects/Entities/NPC/TollRacketSO.cs`
- `Assets/_Game/Editor/QuestExplorer/QuestValidator.cs` (`ValidateAllMemories`), `QuestReport.cs:220` (`AppendMemoryBody`)

## Tasks & Acceptance

**Execution:**
- [x] `ScriptableObjects/Dialogue/StartDialogueNode.cs` (+ new `ShunnedAccess.cs` enum) -- `shunnedAccess`, `shunnedQuest` (`QuestSO`); `OnValidate` warns when the quest is missing on `QuestInProgress`.
- [x] `NPCEntity.cs`, `FactionSO.cs` -- `NPCEntity._serviceFaction` + `_brushOffBarks` (override), `FactionSO._brushOffBarks`; getters and tooltips.
- [x] `Scripts/Factions/ShunnedRules.cs` (static, pure) -- `ShunningFaction(npc, state)` (service faction checked first), `KeepsTopic(node, npc, state)`, `AnyShuns(factions, state)`, `BrushOffLine(npc, faction, ref lastIndex)`. Null state → nobody shuns.
- [x] `NPCDialogueRequestData.cs` + `NPCPresence.cs` -- the request carries `npcEntity`. `TryPlayTalkOpener` skips an opener whose topic isn't kept while the NPC shuns the player.
- [x] `DialogueSystem.cs`:
  - Talk path while shunned: no kept topic → `OpenLine`; otherwise `Open(kept)` and then the runtime line node (next null).
  - `GetCurrentStartNodes` filters live.
  - A shop node while shunned → the brush-off line instead of trade.
  - A null current start node at the line's end is safe.
- [x] `RestrictedArea.cs` -- `IsLegalWindowNow` returns false while `AnyShuns(area factions)`. The area's factions are built once (`Awake` or first need), and the standings are read live.
- [x] `TollRacketSO.cs`, `TollGateRules.cs`, `TollGate.cs` -- `exemptWhile` (`Fact[]`, any true → exempt). An empty slot is ignored and warned. `CanCollect` gains `exempt`.
- [x] `Data/NPCs/Barks/Barks_Company_BrushOff.asset` -- 3 placeholder lines, assigned to `Faction_Company`.
- [x] Quest Explorer:
  - **V30** (memory audit):
    - `QuestInProgress` with no quest → Error;
    - a `FineTopic` on an NPC that is no catalog faction's `AuthorityNpc` → Warning;
    - `_serviceFaction` outside the catalog → Warning.
  - `QuestReport` prints any mark other than `Hidden` in the memory body.
- [x] `Assets/Tests/EditMode/ShunnedBehaviorTests.cs` -- every matrix row reachable without a scene (rules, `KeepsTopic` with a `WorldStateManager` test object and quests, area legal window, `TollGateRules`). `QuestValidatorTests` -- V30.
- [x] Docs:
  - `Scripts/Factions/CLAUDE.md` (Shunned section);
  - `Scripts/World/DIALOGUE_SYSTEM.md`, `INTERACTION.md` (areas);
  - `Scripts/AI/NPC/CLAUDE.md` (openers, toll exemption);
  - `Data/NPCs/CLAUDE.md` (service faction, barks);
  - `Editor/QuestExplorer/CLAUDE.md`.

**Acceptance Criteria:**
- Given the project, when EditMode tests run, then `ShunnedBehaviorTests` and V30 pass, nothing regresses, and the console shows no `error CS`.
- Given play mode with Company earned-Shunned through `execute_code`, when the player talks to the Warden, then the brush-off line shows and closes. Clearing it brings his topics back without a reload.
- Given `quest_report audit`, when it runs, then it lists no new issue on existing content.

## Design Notes

```
Talk: f = ShunningFaction(npc)  // null → today's flow
  kept = topics.Where(KeepsTopic)
  kept.empty ? OpenLine(BrushOff) : Open(kept) + line(next = null → RestoreTopics → filtered again)
```

"No new quest offers" needs no flag: every unmarked topic is hidden. The toll exemption stays outside the Quest Explorer, like the rest of `TollRacketSO`.

## Verification

**Commands:**
- `mcp__UnityMCP__run_tests` (EditMode: `ShunnedBehaviorTests`, `QuestValidatorTests`, then the full suite) -- expected: all pass. Then reopen the scene.
- `mcp__UnityMCP__read_console` (Error) -- expected: no `error CS`.
- `mcp__UnityMCP__quest_report` (`audit`) -- expected: no new issue.

## Suggested Review Order

**Who shuns and what stays reachable**

- Entry point: service faction first, then combat faction, effective Shunned only.
  [`ShunnedRules.cs:44`](../../Assets/_Game/Scripts/Factions/ShunnedRules.cs#L44)

- Per-topic marks; in-progress quests exclude a rival faction's join chain.
  [`ShunnedRules.cs:76`](../../Assets/_Game/Scripts/Factions/ShunnedRules.cs#L76)

- Brush-off line: NPC override, faction barks, fallback warned per NPC.
  [`ShunnedRules.cs:132`](../../Assets/_Game/Scripts/Factions/ShunnedRules.cs#L132)

- Topic marks live on the start node; default Hidden.
  [`StartDialogueNode.cs:18`](../../Assets/_Game/ScriptableObjects/Dialogue/StartDialogueNode.cs#L18)

**Dialogue flow**

- Talk while shunned branches to the brush-off.
  [`DialogueSystem.cs:190`](../../Assets/_Game/Scripts/World/DialogueSystem.cs#L190)

- No kept topic closes on the line; else line then kept list.
  [`DialogueSystem.cs:731`](../../Assets/_Game/Scripts/World/DialogueSystem.cs#L731)

- Topic list filtered live, so a mid-talk shun applies at once.
  [`DialogueSystem.cs:707`](../../Assets/_Game/Scripts/World/DialogueSystem.cs#L707)

- Shop refused with the line; the topic still completes and records its fact.
  [`DialogueSystem.cs:221`](../../Assets/_Game/Scripts/World/DialogueSystem.cs#L221)

- Openers on hidden topics stay pending instead of being spent.
  [`NPCPresence.cs:216`](../../Assets/_Game/Scripts/AI/NPC/NPCPresence.cs#L216)

**Areas and tolls**

- Legal window closes while an area faction shuns; hours untouched.
  [`RestrictedArea.cs:92`](../../Assets/_Game/Scripts/World/RestrictedArea.cs#L92)

- Area factions: owner factions plus owner NPCs' combat / service factions.
  [`RestrictedArea.cs:107`](../../Assets/_Game/Scripts/World/RestrictedArea.cs#L107)

- Allocation-free listed check, read on the perception path.
  [`PlayerFactionState.cs:57`](../../Assets/_Game/Scripts/Factions/PlayerFactionState.cs#L57)

- Toll exemption: any true fact skips the intercept.
  [`TollGateRules.cs:32`](../../Assets/_Game/Scripts/AI/NPC/TollGateRules.cs#L32)

**Data and tooling**

- Optional service faction, separate from the combat faction.
  [`NPCEntity.cs:61`](../../Assets/_Game/ScriptableObjects/Entities/NPC/NPCEntity.cs#L61)

- Racket exemption list.
  [`TollRacketSO.cs:22`](../../Assets/_Game/ScriptableObjects/Entities/NPC/TollRacketSO.cs#L22)

- V30: missing quest, rival chain, FineTopic off an authority NPC.
  [`QuestValidator.cs:339`](../../Assets/_Game/Editor/QuestExplorer/QuestValidator.cs#L339)

- Report prints non-Hidden marks.
  [`QuestReport.cs:229`](../../Assets/_Game/Editor/QuestExplorer/QuestReport.cs#L229)

**Tests**

- Rules, area, toll and listed checks.
  [`ShunnedBehaviorTests.cs`](../../Assets/Tests/EditMode/ShunnedBehaviorTests.cs)

- V30 cases.
  [`QuestValidatorTests.cs`](../../Assets/Tests/EditMode/QuestValidatorTests.cs)