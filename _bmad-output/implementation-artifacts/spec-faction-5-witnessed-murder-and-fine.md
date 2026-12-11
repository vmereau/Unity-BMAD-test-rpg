---
title: 'Faction 5 — witnessed murder and fine'
type: 'feature'
created: '2026-12-11'
status: 'done'
baseline_commit: 'd3ebb9926199f990d7053d5fbd66a01f1289ceb8'
context:
  - '{project-root}/_bmad-output/specs/spec-player-faction-system/SPEC.md'
  - '{project-root}/_bmad-output/specs/spec-player-faction-system/faction-rules.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Nothing sets earned Shunned in play, and nothing clears it. Killing a faction's NPC in front of its people has no faction consequence, and the `FineTopic` mark from story 4 has no payment behind it.

**Approach:**
- A witnessed **murder** sets earned Shunned with the victim's factions and adds one unpaid murder to each. A murder of a fellow member also expels the player.
- A new `PayFine` faction act, carried by the authority NPC's fine topic, charges a growing fine and clears the earned Shunned.
- Voss becomes the Company's authority and gets a fine topic.
- Story 5 of `spec-player-faction-system` (CAP-6).

## Boundaries & Constraints

**Always:**
- No faction, rank or relation identity in code. No reputation number. The player keeps `Faction_Player`. Shunned never makes an NPC hostile.
- **Murder** = the player executes an unconscious NPC (`EntityHealth.Execute`, executor is the player). Nothing else counts: no knockout, other killer, fall or unknown source.
- **Victim's factions** = its combat + service faction, catalog factions only (`ShunnedRules.AddNpcFactions`).
- **Witness**, checked at the moment of the execute:
  - any live brain other than the victim, awake, conscious, not incapacitated, with an active witness perception;
  - in any state, including combat with the player;
  - sees the player under the theft sight geometry (`EntityPerception.CanSeeTheft`).
- A victim faction is **witnessed** when a witness has it as combat or service faction.
- **Per witnessed faction F:**
  - a member of F → `Leave(F)` (cascades to sub-factions; the join chain is untouched);
  - then earned Shunned on F, and F's unpaid murders +1;
  - one change event per changed faction, after every record has changed.
- **There is no report step.** Killing the witness afterwards changes nothing. An unwitnessed murder changes nothing, and bodies found later are ignored.
- **Fine** = `FactionSO._fineGold + _fineGoldPerExtraMurder × (unpaid murders − 1)`, with a minimum of `_fineGold`.
- **`PayFine` act:**
  - It is refused when F isn't earned-Shunned, so derived-only Shunned can't be paid off.
  - It clears the earned flag and the unpaid count. It never restores membership.
  - In a choice, the current fine is added to the choice's gold cost everywhere the cost is checked, shown or paid.
  - In a reward, it is a pardon that charges no gold.
- **`FineTopic` topics** show only while the player is earned-Shunned with a faction whose `AuthorityNpc` is this NPC. That holds whether or not the NPC shuns the player. A derived-only shun doesn't show them.
- **Save:** a new optional field, `FactionRecordSaveData.unpaidMurders` (approved: the growing fine needs it). Older saves read 0.
- **Dead authority NPC:** there's no fallback, and the Shunned stays.

**Ask First:** Any witness reaction (bark, chase, hostility). Changing `PlayerRelationship`, `KillCredit`, knockout rules or an existing save field's shape. Any fallback authority.

**Never:**
- UI (story 6), Company join or gang content (7, 8), the Friendly-tier deferred items.
- The deferred "Hostile service faction still serves" item.
- Murder making a faction Hostile.
- A partial Shunned flag.

## I/O & Edge-Case Matrix

| Scenario | State / Input | Expected |
|---|---|---|
| Witnessed | Execute a Company guard; a Company guard sees it | Company earned-Shunned, unpaid 1 |
| Unwitnessed | No witness, or none of the victim's factions | No change |
| Witness killed after | Then execute the witness unseen | Still Shunned, unpaid 1 |
| Witness fighting | Witness in combat with the player, sees it | Counts |
| Asleep / unconscious / no sight | Witness asleep, knocked out, or no LOS | Doesn't count |
| Service faction | Victim: Neutral combat, Company service; a Company witness | Company Shunned |
| Knockout only | Player knocks out a guard | No change |
| Fellow member | Member of Company (+ sub S); witnessed | Company and S Former member, Company Shunned |
| Growing fine | Base 50, +25; 3 unpaid | Fine 100 |
| Pay | Earned-Shunned, enough gold, "Pay" chosen | Gold −fine, Shunned cleared, unpaid 0; a Former member stays Former |
| No gold | Gold < fine | Choice refused (red cost) |
| Derived only | Shunned only through a held membership | Fine topic hidden; `PayFine` refused |
| Reward pardon | Reward with `[PayFine F]` | Cleared, no gold |
| Load | Save with unpaid 2 / an older save | 2 / 0 |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/AI/EntityHealth.cs:292` (`Execute`) -- murder entry point
- `Assets/_Game/Scripts/AI/EntityBrain.cs:313` (`_active`), `:1220` (`WouldWitnessTheft`, `PolicesTheftNow`) -- witness scan pattern
- `Assets/_Game/Scripts/AI/EntityPerception.cs:385` (`CanSeeTheft`)
- `Assets/_Game/Scripts/Factions/PlayerFactionState.cs` -- `Record`, `Leave`, `SetEarnedShunned`, `ApplyOne`, `Capture` / `Restore`
- `Assets/_Game/Scripts/Factions/ShunnedRules.cs:69` (`KeepsTopic`), `:97`
- `Assets/_Game/ScriptableObjects/Factions/FactionAct.cs`, `FactionSO.cs`; `Scripts/Core/Save/SaveData.cs:114`
- `Assets/_Game/Scripts/World/DialogueSystem.cs:444,469,488,707,773` (gold checks, topic list); `Scripts/UI/Dialogue/DialogueUI.cs:551`, `DialogueOptionFormat.cs:111`
- `Assets/_Game/Editor/QuestExplorer/QuestValidator.cs` (V30), `QuestReport.cs`
- `Assets/_Game/Data/Factions/Faction_Company.asset`, `Data/NPCs/Warden/`

## Tasks & Acceptance

**Execution:**
- [x] `FactionSO.cs` -- `_fineGold`, `_fineGoldPerExtraMurder`, `FineFor(unpaid)`; `OnValidate` warns on a negative value.
- [x] `FactionAct.cs` -- `PayFine` kind (appended to the enum, so serialized values keep), plus its `ToString`.
- [x] `PlayerFactionState.cs` + `SaveData.cs`:
  - `unpaidMurders` on the record, with `GetUnpaidMurders` and `GetFine`;
  - `RecordWitnessedMurder(IReadOnlyList<FactionSO>)`, following the order and events of the Always rules;
  - `PayFine` in `ApplyOne`;
  - the count captured and restored.
- [x] `Scripts/Factions/MurderRules.cs` (pure) -- `WitnessedFactions(victimFactions, witnessFactionSets)`; `FineCost(acts, state)`, the sum of `PayFine` fines.
- [x] `EntityBrain.cs` -- `WouldWitnessMurder(player)` + static `CollectMurderWitnessFactions(victim, player, into)`.
- [x] `EntityHealth.cs` -- `Execute` by the player: before `Die`, collect the witnesses (`CollectWitnessedMurder`); after `Die`, apply `RecordWitnessedMurder` (`RecordMurder`, review fix: listeners see a dead victim). Log Info, also for an unwitnessed murder and for a dead authority NPC.
- [x] `ShunnedRules.cs` -- `OwesFineTo(npc, state)` (earned-Shunned and authority). `FineTopic` → `OwesFineTo`; `IsAuthorityOfShunningFaction` is replaced.
- [x] `DialogueSystem.cs` -- `EffectiveGoldCost(choice)` = `goldCost + FineCost`, used in every gold check, payment and UI read. `GetCurrentStartNodes` hides `FineTopic` topics when `!OwesFineTo`, in the non-shunned path too.
- [x] `DialogueUI.cs` -- reads `EffectiveGoldCost`. (`DialogueOptionFormat.cs:111` is the teach-only cost label: teaching choices ignore faction acts, so it is unchanged.)
- [x] Quest Explorer:
  - **V31 (Warning):**
    - a `PayFine` choice act on an NPC that isn't that faction's authority;
    - an authority NPC with no `FineTopic` topic;
    - an authority whose faction has `_fineGold` 0.
  - **V30:** follows the new `FineTopic` rule.
  - The report prints `PayFine` acts with the fine formula.
- [x] Data:
  - `Faction_Company`: `_authorityNpc` = `NPC_Warden`, `_fineGold` 50, `_fineGoldPerExtraMurder` 25 (placeholders).
  - Warden: a fine memory and topic (`FineTopic`) in his voice, per `Data/NPCs/CLAUDE.md` / `MEMORIES.md`. It has a "Pay" choice (`[PayFine Company]`) and a "Not now" choice.
- [x] `Assets/Tests/EditMode/MurderFineTests.cs` -- every matrix row reachable without a scene (state, rules, `FineCost`, `OwesFineTo`, save round trip). V31 cases go in `QuestValidatorTests`.
- [x] Docs:
  - `Scripts/Factions/CLAUDE.md` (Murder and fine);
  - `Scripts/AI/KNOCKOUT.md` (Execute), `PERCEPTION.md` (murder witness);
  - `Scripts/World/DIALOGUE_SYSTEM.md` (fine cost);
  - `Data/Facts/CLAUDE.md` if a fact reader changes, `Data/NPCs/Warden/CLAUDE.md`, `Editor/QuestExplorer/CLAUDE.md`.

**Acceptance Criteria:**
- Given the project, when EditMode tests run, then `MurderFineTests` and V31 pass, nothing regresses, and the console has no `error CS`.
- Given play mode, when the player knocks out and executes a Company guard in front of another, then Company NPCs brush the player off, and Voss shows only the fine topic, priced at 50.
- Given that state, when the player pays Voss, then the Company serves again, and the state holds through F5 / F9.
- Given `quest_report audit`, then no new issue on existing content.

## Design Notes

```
Execute(executor=player): fs = AddNpcFactions(victim)
  seen = ∪ factions of brains where WouldWitnessMurder(player)
  state.RecordWitnessedMurder(fs ∩ seen)   // Leave if member, flag, unpaid++, notify each
```

The fine is read before the acts run: `SelectChoice` pays the gold, then `ApplyChoice` runs `PayFine`, which resets the count.

## Verification

**Commands:**
- `mcp__UnityMCP__run_tests` (EditMode: `MurderFineTests`, `QuestValidatorTests`, then the full suite) -- expected: all pass. Then reopen the scene.
- `mcp__UnityMCP__read_console` (Error) -- expected: no `error CS`.
- `mcp__UnityMCP__quest_report` (`audit`) -- expected: no new issue.

## Suggested Review Order

**Murder and witnesses**

- Entry point: witnesses read at the execute, murder recorded after the death.
  [`EntityHealth.cs:300`](../../Assets/_Game/Scripts/AI/EntityHealth.cs#L300)

- Victim's catalog factions, witness pooling, unwitnessed → nothing.
  [`EntityHealth.cs:313`](../../Assets/_Game/Scripts/AI/EntityHealth.cs#L313)

- Witness: any state, combat included; theft sight geometry; asleep / down excluded.
  [`EntityBrain.cs:1263`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L1263)

- Witness factions pooled (combat + service) over the enabled brains.
  [`EntityBrain.cs:1276`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L1276)

- Pure match: victim factions a witness belongs to.
  [`MurderRules.cs:17`](../../Assets/_Game/Scripts/Factions/MurderRules.cs#L17)

**Faction state**

- Expel a member first, then earned Shunned and unpaid + 1; events after all records.
  [`PlayerFactionState.cs:270`](../../Assets/_Game/Scripts/Factions/PlayerFactionState.cs#L270)

- PayFine: refused without an earned Shunned; never restores membership.
  [`PlayerFactionState.cs:299`](../../Assets/_Game/Scripts/Factions/PlayerFactionState.cs#L299)

- Growing fine formula, faction data only.
  [`FactionSO.cs:80`](../../Assets/_Game/ScriptableObjects/Factions/FactionSO.cs#L80)

- Unpaid count restored only with the earned flag; older saves read 0.
  [`PlayerFactionState.cs:444`](../../Assets/_Game/Scripts/Factions/PlayerFactionState.cs#L444)

**Dialogue and the fine topic**

- Choice cost = goldCost + current fines, read before the act resets the count.
  [`DialogueSystem.cs:635`](../../Assets/_Game/Scripts/World/DialogueSystem.cs#L635)

- Fine topic shows only while a fine is owed to this NPC.
  [`ShunnedRules.cs:101`](../../Assets/_Game/Scripts/Factions/ShunnedRules.cs#L101)

- Unshunned topic list drops unowed fine topics too.
  [`DialogueSystem.cs:728`](../../Assets/_Game/Scripts/World/DialogueSystem.cs#L728)

- Shown cost and red label follow the effective cost.
  [`DialogueUI.cs:552`](../../Assets/_Game/Scripts/UI/Dialogue/DialogueUI.cs#L552)

- Talk openers on an unowed fine topic wait.
  [`NPCPresence.cs:234`](../../Assets/_Game/Scripts/AI/NPC/NPCPresence.cs#L234)

**Tooling and data**

- V31: pay choice per faction on its authority, fine topic, non-zero fine, no-authority Info.
  [`QuestValidator.cs:619`](../../Assets/_Game/Editor/QuestExplorer/QuestValidator.cs#L619)

- Audit prints each authority's fine formula and PayFine acts.
  [`QuestReport.cs:105`](../../Assets/_Game/Editor/QuestExplorer/QuestReport.cs#L105)

- Voss's fine choice (PayFine Company); Company authority + 50 / 25 on `Faction_Company.asset`.
  [`Choice_Warden_Fine.asset`](../../Assets/_Game/Data/NPCs/Warden/Dialogues/Fine/Choice_Warden_Fine.asset)

**Tests**

- Expulsion with sub-faction cascade.
  [`MurderFineTests.cs:145`](../../Assets/Tests/EditMode/MurderFineTests.cs#L145)

- Derived-only Shunned can't be paid off.
  [`MurderFineTests.cs:220`](../../Assets/Tests/EditMode/MurderFineTests.cs#L220)

- Save round trip of the unpaid count.
  [`MurderFineTests.cs:317`](../../Assets/Tests/EditMode/MurderFineTests.cs#L317)

- V31: a pay choice for another faction.
  [`QuestValidatorTests.cs:1307`](../../Assets/Tests/EditMode/QuestValidatorTests.cs#L1307)
