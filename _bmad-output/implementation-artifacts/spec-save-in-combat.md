---
title: 'Save in combat: a small fight record, re-engaged on load'
type: 'feature'
created: '2026-12-19'
status: 'done'
baseline_commit: 'c316d065'
context: ['{project-root}/_bmad-output/forge/witnessed-murder-fight/forged-idea.md', '{project-root}/Assets/_Game/Scripts/Core/Save/CLAUDE.md', '{project-root}/Assets/_Game/Scripts/World/Arena/CLAUDE.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Saving mid-fight already works outside the arena, but a load forgets every fight (NPCs come back at their routine spots, full health, calm), and `ArenaMatch` blocks saving from the sign-up to the end of the fight. Story 1 of the witnessed-murder forge: the player can save during any fight or chase, the arena included.

**Approach:** Every save writes a small **fight record** (`SaveData.fight`): the NPCs engaging / attacking the player (key, position, health, fists, solo) and the arena match (fight, phase). Scene components fill and restore it through a static participant registry, so story 3's pending murder adds its own field and participant without reshaping it. On load, after the player is placed, each NPC goes back to its saved spot and health and brawls the player again; the arena match resumes its phase.

## Boundaries & Constraints

**Always:** Record, not snapshot: no brain state, attack phase, stance, path or perception is saved. The record is built only by a save and applied only by a load (never by a region transition). Restore raises no reward / kill events. Older saves (no `fight`) load as today. `ArenaMatch` no longer calls `BlockSaving`; `BlockSaving` stays for story sequences.

**Ask First:** Restoring anything beyond fights with the player (NPC-vs-NPC fights, theft pursuits, tolls, knocked-out NPCs).

**Never:** Nothing of stories 2–4 (no pending murder, witnesses, brawl response). No `SAVE_FORMAT_VERSION` bump. No new save blocker.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Brawl / hostile fight | F5 while a worker brawls the player, a bandit attacks him | Load: both at their saved spots and health, fighting the player again (worker with fists if he used them) | NPC dead / not loaded → skipped |
| Arena, signed up / challenged | Save after paying or after "Ready." | Load: same phase, fighter warped to the wait spot, crowd gathering, signed-up facts true | Saved fight is no longer the next one, or fighter missing → facts cleared, warning |
| Arena, fighting | Save mid-fight | Load: Fighting, fighter in the ring at saved health in a solo fist brawl, crowd watching; endings work as before | Fighter can't brawl → released like a broken-off fight |
| Load while a fight runs | F9 during an arena fight | The unloading match does not clear the signed-up facts the save restored | — |
| Player knocked out | F5 while down | Refused: "Can't save while knocked out" | — |
| Older save | No `fight` field | Nothing re-engages; a stale signed-up fact with no arena record is cleared | — |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/Core/Save/SaveData.cs` -- save model; gains `FightSaveData`, `FighterSaveData`, `ArenaMatchSaveData`
- `Assets/_Game/Scripts/Core/Save/SaveSystem.cs` -- `BuildSaveData` / `FinishLoad` / `CanSave`
- `Assets/_Game/Scripts/AI/EntityBrain.cs` -- `_active`, `IsInCombat`, `_currentTarget`, `_soloFightTarget`, `StartBrawl`, `HandleHealthChanged` (reacts to a health drop via `_previousHealth`)
- `Assets/_Game/Scripts/AI/EntityHealth.cs` -- `CurrentHealth`, `Heal`, `RestoreAsCorpse` (restore pattern)
- `Assets/_Game/Scripts/AI/NpcArmament.cs` -- `FistsRequested`
- `Assets/_Game/Scripts/World/Arena/ArenaMatch.cs` -- phases, `SignUp`, `Release`, `BlockSaving`
- `Assets/_Game/Scripts/World/Arena/ArenaRules.cs` -- pure arena rules (`ArenaRulesTests`)
- `Assets/_Game/Scripts/Core/SceneLoader.cs` -- `RegionLoaded` one frame after load: every `Start` (routine snap) ran before `FinishLoad`

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Scripts/Core/Save/SaveData.cs` -- add `FightSaveData { List<FighterSaveData> fighters; ArenaMatchSaveData arena; }` (doc: the extension point, story 3 adds its murder field), `FighterSaveData { key, position, rotation, health, fists, solo }`, `ArenaMatchSaveData { fight, phase }`, optional `SaveData.fight` -- the record
- [x] `Assets/_Game/Scripts/Core/Save/FightRecord.cs` (new) -- `IFightRecordParticipant { CaptureFight(FightSaveData); RestoreFight(FightSaveData) }` + static `FightRecord` (Register / Unregister, reset on `SubsystemRegistration`, `Capture()` always returns a record, `Restore(record)` hands every participant the record or an empty one; each call guarded so a throw logs and never strands a load) -- participant registry, like the save blockers
- [x] `Assets/_Game/Scripts/Core/Save/SaveSystem.cs` -- `fight = FightRecord.Capture()` in `BuildSaveData`; `FightRecord.Restore(data.fight)` in `FinishLoad` after `_player.Restore`, before `ReseedState`; `CanSave` refuses while `_playerState.IsUnconscious` -- wiring
- [x] `Assets/_Game/Scripts/AI/EntityHealth.cs` -- `RestoreHealth(float)`: alive and conscious only, clamped to (0, Max], raises `HealthChanged` only -- load restore
- [x] `Assets/_Game/Scripts/AI/EntityBrain.cs` (+ partial `EntityBrain.FightRecord.cs`) -- participant registered in `OnEnable` / `OnDisable`. Capture when Engaging / Attacking the player (key = KilledFact GUID; none → warning, skipped). Restore its entry: warp (agent), `_previousHealth` then `RestoreHealth` (no damage reaction), `StartBrawl(player, fists, solo)` unless already fighting him -- re-engage
- [x] `Assets/_Game/Scripts/World/Arena/ArenaRules.cs` -- pure `CanResume(savedFightIndex, nextFightIndex)` -- the saved rung must still be the next one
- [x] `Assets/_Game/Scripts/World/Arena/ArenaMatch.cs` -- participant; drop `BlockSaving` / `UnblockSaving`; capture fight name + phase when not Idle; restore: resolve the fight in the ladder, `CanResume`, take the fighter like `SignUp` (shared code, facts not re-set), crowd gathers, SignedUp / Challenged warp him to the wait spot, Fighting starts the solo fist brawl if not already and tells the crowd; failure clears the signed-up facts; empty record clears stale ones. `Release` leaves the facts alone while `SaveSystem` is loading -- arena resume
- [x] `Assets/Tests/EditMode/FightRecordTests.cs` (new), `SaveDataSerializationTests.cs`, `ArenaRulesTests.cs` -- registry capture / restore / null record / throwing participant; `fight` round trip and older save → null; `CanResume` cases -- tests
- [x] `Scripts/Core/Save/CLAUDE.md`, `Scripts/World/Arena/CLAUDE.md`, `Scripts/AI/CLAUDE.md`, `_bmad-output/specs/spec-arena-fights/fight-rules.md` -- the fight record, saving in the arena, brains as participants -- docs

**Acceptance Criteria:**
- Given the EditMode suite, when run, then every test passes and the console shows no `error CS`.
- Given StartingTown in play mode, when the player saves in a brawl and loads, then the NPC stands where it was at its saved health and fights him again.
- Given an arena fight in progress, when the player presses F5, then "Quicksave" shows (no refusal) and F9 resumes the fight.

## Design Notes

Why a top-level record and not `ObjectSaveData`: object states are also captured on region exit and re-applied on region entry, so a fight stored there would restart the next time the player walks in. `SaveData.fight` is written only by `BuildSaveData` and read only by `FinishLoad`.

Order on load: facts (signed-up facts come back true) → region reload (old `ArenaMatch.Release` skips the facts) → `Start`s (routines snap NPCs home) → player placed → `FightRecord.Restore` (fighters warped back, brawls restarted, arena phase). Participants may run in any order: the arena starts the brawl only when the fighter isn't already fighting the player, and the brain does the same.

"Chase" = an NPC engaging the player (running after him). Searching (he lost the player), theft pursuit and toll intercepts are not recorded.

## Verification

**Commands:**
- Unity MCP `run_tests` (EditMode) -- expected: all pass; then `read_console` for `error CS`

**Manual checks (if no CLI):**
- Play mode via MCP `execute_code`: brawl a worker, damage him, `SaveSystem.Instance.Save("quick")`, `Load("quick")`, then read his position, `CurrentHealth`, `IsFighting(player)`. Same for an arena fight started through its sign-up and challenge signals.

**Results (2026-12-19):** EditMode 3963 / 3963 pass, no `error CS`. Play (StartingTown, After Arrival): a worker brawl
saved and loaded comes back at its saved health, fighting with fists; the arena saved signed up comes back signed up with
the fighter warped to the wait spot; saved mid-fight it comes back Fighting, fighter at his saved health in the ring, facts
kept; F5 while knocked out is refused. Review: 9 patches applied, 2 deferred (`deferred-work.md`).

## Suggested Review Order

**The record and its registry**

- The extension point: one field per fight feature, null = nothing of that kind.
  [`SaveData.cs:151`](../../Assets/_Game/Scripts/Core/Save/SaveData.cs#L151)

- Participants register like save blockers; each call guarded so a load never strands.
  [`FightRecord.cs:26`](../../Assets/_Game/Scripts/Core/Save/FightRecord.cs#L26)

- Built only by a save, never by region captures.
  [`SaveSystem.cs:280`](../../Assets/_Game/Scripts/Core/Save/SaveSystem.cs#L280)

- Applied once per load, after the player is placed and every Start ran.
  [`SaveSystem.cs:557`](../../Assets/_Game/Scripts/Core/Save/SaveSystem.cs#L557)

- Approved addition: no save while knocked out.
  [`SaveSystem.cs:206`](../../Assets/_Game/Scripts/Core/Save/SaveSystem.cs#L206)

**NPCs fighting the player**

- Only Engaging / Attacking counts as a fight to record.
  [`EntityBrain.FightRecord.cs:11`](../../Assets/_Game/Scripts/AI/EntityBrain.FightRecord.cs#L11)

- Brawl first (wakes a sleeper), then warp, then health without a hit reaction.
  [`EntityBrain.FightRecord.cs:45`](../../Assets/_Game/Scripts/AI/EntityBrain.FightRecord.cs#L45)

- NavMesh sample fallback; an unreachable spot warns instead of silently snapping back.
  [`EntityBrain.FightRecord.cs:71`](../../Assets/_Game/Scripts/AI/EntityBrain.FightRecord.cs#L71)

- Event-free health restore (value-changed only).
  [`EntityHealth.cs:249`](../../Assets/_Game/Scripts/AI/EntityHealth.cs#L249)

**Arena match**

- Resume only the rung that is still next; same fighter take-over as the sign-up.
  [`ArenaMatch.cs:259`](../../Assets/_Game/Scripts/World/Arena/ArenaMatch.cs#L259)

- A load restores facts before unloading the region: Release must not clear them then.
  [`ArenaMatch.cs:336`](../../Assets/_Game/Scripts/World/Arena/ArenaMatch.cs#L336)

- Stale or unbacked signed-up facts are cleared.
  [`ArenaMatch.cs:315`](../../Assets/_Game/Scripts/World/Arena/ArenaMatch.cs#L315)

- Pure resume rules; exact phase names only.
  [`ArenaRules.cs:30`](../../Assets/_Game/Scripts/World/Arena/ArenaRules.cs#L30)

**Tests**

- Registry: capture, null record, throwing participant.
  [`FightRecordTests.cs:1`](../../Assets/Tests/EditMode/FightRecordTests.cs#L1)

- Round trip and older saves without `fight`.
  [`SaveDataSerializationTests.cs:1`](../../Assets/Tests/EditMode/SaveDataSerializationTests.cs#L1)
