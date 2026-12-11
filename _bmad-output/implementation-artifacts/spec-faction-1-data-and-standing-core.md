---
title: 'Faction 1 — faction data and player standing core'
type: 'feature'
created: '2026-12-11'
status: 'done'
baseline_commit: 'e505faddd55db0400a0b4a2580d9bef09206a316'
context:
  - '{project-root}/_bmad-output/specs/spec-player-faction-system/SPEC.md'
  - '{project-root}/_bmad-output/specs/spec-player-faction-system/faction-rules.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The player can't belong to anything. `FactionSO` holds only static combat lists. Nothing stores the player's standing, memberships or ranks, and no story fact can change how two factions relate.

**Approach:** Extend `FactionSO` with ranks, lore, an authority NPC and an emblem. Add a `FactionCatalogSO` holding the pair relations, each switch fact-driven. Add a pure `PlayerFactionState`, owned by `WorldStateManager`, that applies the membership and standing rules and is saved and loaded with the game. Story 1 of `spec-player-faction-system` (CAP-1, CAP-2 data, CAP-3, CAP-8 data).

## Boundaries & Constraints

**Always:**
- Roster-agnostic: no faction, rank or relation identity in code, only data.
- No reputation number.
- The player keeps `Faction_Player`.
- Derived shunning is computed on every read and never stored.
- Effective standing = the worse of earned standing and derived shunning (Hostile < Shunned < everything else).
- Leaving touches no item or skill.
- Restoring raises no event.
- Dev saves from before this feature load with a fresh faction state; no migration and no version bump.

**Ask First:** Any change to `FactionMember`, `PlayerRelationship`, `TargetRegistry` or another AI reader. Any existing save field changing shape.

**Never:**
- Tier derivation (story 2).
- Computed standing / rank / member facts, dialogue actions, the join-chain tag or the validator (story 3).
- Shunned behaviour (story 4), murder or the fine (story 5), UI (story 6).
- Company or gang ranks, lore or relations content (stories 7 and 8).
- NPC combat reading the fact-driven hostility switch.

## I/O & Edge-Case Matrix

| Scenario | State / Input | Expected |
|---|---|---|
| Default | Faction never touched | Earned = the faction's `initialStanding` (Neutral unless authored Hostile / Friendly) |
| Join | `TryJoin(A)`, A has ranks | Member at A's first root rank (tier 1); event raised |
| Exclusive refusal | Member of A; A–B Exclusive on; `TryJoin(B)` | Refused with a reason; state unchanged |
| Runtime flip | A–B Exclusive switch's fact set true or false | The next `TryJoin` follows the new value; existing dual membership kept |
| Derived shunning | Member of A; B shuns A's members | B effective = Shunned (Hostile stays Hostile); after `Leave(A)`, B is back to its earned standing |
| Leave | `Leave(A)` while A's sub-faction S is held | A and S both Former member; earned-Shunned flag kept |
| Sub-faction | `TryJoin(S)`, parent A not held | Refused |
| Base on a member | `TrySetBaseStanding(A, Hostile)` while a member | Refused (leave first) |
| Earned Shunned | `SetEarnedShunned(A, true)` then `false` | Shunned, then the underlying standing back (Neutral / Member / Former) |
| Discovery | `knownFromStart`, or the reveal fact is true; lore entry fact true or none | Discovered / unlocked; computed from facts |
| Load | Save with an unknown faction id or rank id | Warn; unknown faction skipped; unknown rank → first root rank |
| Old save | `SaveData.factions` null | Fresh state |

</frozen-after-approval>

## Code Map

- `Assets/_Game/ScriptableObjects/Factions/FactionSO.cs` -- extended (existing combat lists untouched)
- `Assets/_Game/Scripts/Core/State/WorldStateManager.cs` -- owns the state; the fact reader is `GetFact`
- `Assets/_Game/Scripts/Core/Save/SaveData.cs`, `SaveSystem.cs` -- `BuildSaveData`, `BeginLoad`, `FailLoad` pattern (cf. `recipeCrafts`)
- `Assets/_Game/ScriptableObjects/Origins/OriginCatalogSO.cs` -- catalog / `Find` pattern
- `Assets/_Game/Scenes/Core.unity` -- `WorldStateManager` GO wiring

## Tasks & Acceptance

**Execution:**
- [x] `ScriptableObjects/Factions/FactionStanding.cs`, `FactSwitch.cs`, `FactionRank.cs`, `FactionLoreEntry.cs`, `FactionPairRelation.cs` -- plain types:
  - enum `Hostile, Shunned, Neutral, Friendly, Member, FormerMember`;
  - `FactSwitch`: base value, optional `Fact`, value while the fact is true, `Evaluate(Func<Fact,bool>)`;
  - rank: `rankId`, `title`, `previousRankId` (empty = root), bundle lists (armor `ItemSO`, stock `ItemSO`, quests `QuestSO`, trainers `NPCEntity`, area id strings);
  - lore: title, text, optional unlock `Fact`;
  - pair: A, B, `exclusive`, `aShunsBMembers`, `bShunsAMembers`, `hostile` (each a `FactSwitch`).
- [x] `FactionSO.cs` -- add:
  - fields: `factionId`, `emblem`, `knownFromStart`, `revealFact`, `initialStanding`, `parentFaction`, ranks, lore, `authorityNpc`;
  - helpers: `FindRank`, `FirstRootRank`, `RankTier` (chain depth), `RanksHeld` (chain path);
  - `OnValidate` warnings: duplicate or unknown rank ids, a rank cycle, `initialStanding` other than Hostile / Neutral / Friendly;
  - `InitForTest` overloads.
- [x] `ScriptableObjects/Factions/FactionCatalogSO.cs` -- factions and relations, `FindById`, and `IsExclusive(a,b,read)`, `Shuns(shunner, memberOf, read)` and `AreHostile(a,b,read)`. A missing pair means every switch is off.
- [x] `Scripts/Factions/PlayerFactionState.cs` -- pure class built from the catalog, the fact reader and a changed callback. It holds one record per faction: base standing, earned-Shunned flag, and rank id (null = not a member). API:
  - `GetEarned`, `GetEffective`, `IsDerivedShunned`, `IsMember`, `GetRankId`, `GetRankTier`, `Memberships`;
  - `TryJoin(f, rankId=null, out reason)`, `Leave`, `TrySetRank`, `TrySetBaseStanding`, `SetEarnedShunned`;
  - `IsDiscovered`, `IsLoreUnlocked`;
  - `Capture`, `Restore`, `Reset`.
- [x] `ScriptableObjects/Events/GameEventSO_Faction.cs` (own file) + `Data/Events/OnPlayerFactionChanged.asset` -- raised by the changed callback on every mutation, never by `Restore`.
- [x] `WorldStateManager.cs` -- `_factionCatalog`, `_onPlayerFactionChanged`, a `Factions` property (state created in `Awake`), `CaptureFactions` / `RestoreFactions` (null → reset).
- [x] `SaveData.cs` + `SaveSystem.cs` -- add optional `factions` (`FactionStateSaveData`: records of faction id, base standing by name, shunned, rank id). Capture it in `BuildSaveData`, restore it in `BeginLoad`, reset it in `FailLoad`.
- [x] `Data/Factions/` -- create `FactionCatalog.asset` holding Company only (no ranks, lore or relations). Set `factionId` on the 5 existing assets; set Bandits and Monsters `initialStanding` to Hostile. Wire the catalog and the event on Core's `WorldStateManager`. Commit only that hunk of `Core.unity`, leaving the pre-existing TMP override noise and the untracked cave `.lighting` out.
- [x] `Assets/Tests/EditMode/PlayerFactionStateTests.cs` -- every matrix row, the `FactSwitch` cases, rank tier and path on a branched ladder, and a capture → restore round-trip.
- [x] `Scripts/Factions/CLAUDE.md` + root `CLAUDE.md` folder index -- the rules above, the API, where the state lives.

**Acceptance Criteria:**
- Given a save made while a member of A at a branch rank, Former in B and earned-Shunned in C, when it is loaded, then every standing, rank and flag is identical and no change event fires.
- Given any faction, when `GetEffective` is read, then it returns exactly one standing.
- Given the project, when EditMode tests run, then `PlayerFactionStateTests` pass, no `error CS` appears in the console, and no existing test regresses.

## Design Notes

```
earned    = base==Hostile ? Hostile : shunnedFlag ? Shunned : member ? Member : base
effective = earned==Hostile ? Hostile : derivedShunned ? Shunned : earned
derivedShunned(B) = any held A != B with catalog.Shuns(B, A) on now
```

- Exclusive is checked against every held membership except the joiner's own parent chain.
- Rank N = `RankTier`; sub-faction tiers count within the sub-faction.
- Joining is allowed while earned-Shunned; the flag stays.
- Re-joining after Former is allowed: re-admission is authored per transition.
- Joining is refused while the earned standing is Hostile: the story first sets a peaceful standing. This is the counterpart of "no Hostile base on a member" (added in review).
- A joined faction counts as discovered, and stays discovered as Former member (added in review).
- `FactSwitch` stores "fact turns off" (default false), so a zero-filled Inspector entry with only a fact turns its switch on (review fix).

## Verification

**Commands:**
- `mcp__UnityMCP__run_tests` (EditMode, filter `PlayerFactionStateTests`, then the full EditMode suite) -- expected: all pass; then reopen the scene (the run leaves an untitled one open).
- `mcp__UnityMCP__read_console` (Error) -- expected: no `error CS`.

**Manual checks:**
- Core's `WorldStateManager` shows the catalog and the event assigned. F5 then F9 in play logs no faction warning.

## Suggested Review Order

**Standing rules (the core)**

- Entry point: effective = worse of earned and derived; derived is computed on every read.
  [`PlayerFactionState.cs:91`](../../Assets/_Game/Scripts/Factions/PlayerFactionState.cs#L91)

- Derived shunning: any held membership another faction shuns now (live fact read).
  [`PlayerFactionState.cs:81`](../../Assets/_Game/Scripts/Factions/PlayerFactionState.cs#L81)

- Join refusals: parent, Hostile, rank, exclusive pairs outside the parent chain.
  [`PlayerFactionState.cs:122`](../../Assets/_Game/Scripts/Factions/PlayerFactionState.cs#L122)

- Leave cascades to sub-factions; every record changes before any event fires.
  [`PlayerFactionState.cs:153`](../../Assets/_Game/Scripts/Factions/PlayerFactionState.cs#L153)

- Discovery: known from start, reveal fact, or joined (Former included).
  [`PlayerFactionState.cs:99`](../../Assets/_Game/Scripts/Factions/PlayerFactionState.cs#L99)

**Fact-driven pair relations**

- Switch value read live; stored as "fact turns off" so zero-filled entries work.
  [`FactSwitch.cs:40`](../../Assets/_Game/ScriptableObjects/Factions/FactSwitch.cs#L40)

- Directional shunning: the A/B side picks which switch applies.
  [`FactionCatalogSO.cs:51`](../../Assets/_Game/ScriptableObjects/Factions/FactionCatalogSO.cs#L51)

- Four independent switches per pair; hostility is data only.
  [`FactionPairRelation.cs:17`](../../Assets/_Game/ScriptableObjects/Factions/FactionPairRelation.cs#L17)

**Faction data**

- New player-faction fields; the combat lists are untouched.
  [`FactionSO.cs:26`](../../Assets/_Game/ScriptableObjects/Factions/FactionSO.cs#L26)

- Branchable ranks: tier and ranks held come from the previous-rank chain.
  [`FactionSO.cs:94`](../../Assets/_Game/ScriptableObjects/Factions/FactionSO.cs#L94)

- Validation: duplicate ids, broken chains vs cycles, parent loops.
  [`FactionSO.cs:176`](../../Assets/_Game/ScriptableObjects/Factions/FactionSO.cs#L176)

**Ownership and save**

- State owned by WorldStateManager, created on first use with GetFact.
  [`WorldStateManager.cs:45`](../../Assets/_Game/Scripts/Core/State/WorldStateManager.cs#L45)

- Restore: no events, defensive against unknown ids, Hostile members, orphan subs.
  [`PlayerFactionState.cs:236`](../../Assets/_Game/Scripts/Factions/PlayerFactionState.cs#L236)

- Optional save field; null in older saves = fresh state.
  [`SaveData.cs:150`](../../Assets/_Game/Scripts/Core/Save/SaveData.cs#L150)

- Captured with the facts, restored in BeginLoad, reset in FailLoad.
  [`SaveSystem.cs:454`](../../Assets/_Game/Scripts/Core/Save/SaveSystem.cs#L454)

**Tests**

- Derived shunning lifted on leave; earned never changes.
  [`PlayerFactionStateTests.cs:178`](../../Assets/Tests/EditMode/PlayerFactionStateTests.cs#L178)

- Parent loop: no recursion, events after all records changed.
  [`PlayerFactionStateTests.cs:288`](../../Assets/Tests/EditMode/PlayerFactionStateTests.cs#L288)

- Save round-trip identical, zero events.
  [`PlayerFactionStateTests.cs:351`](../../Assets/Tests/EditMode/PlayerFactionStateTests.cs#L351)
