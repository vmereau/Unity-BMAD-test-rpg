---
title: 'Trespass owner keeps watch after the scold'
type: 'feature'
created: '2026-12-09'
status: 'done'
baseline_commit: 'c2eb0872'
context:
  - '{project-root}/_bmad-output/project-context.md'
  - '{project-root}/Assets/_Game/Scripts/AI/PERCEPTION.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** After a trespass scold closes, the owner goes straight back to its routine while the area's 15 s grace runs. When the grace ends, every owner has to detect the player from zero again, so a trespasser can simply wait the grace out somewhere inside.

**Approach:** The owner who scolded now keeps watch (a new non-combat brain state). It follows the player at a distance, facing them, until they leave the area (release), it loses them (give up), or the grace ends with them in sight. In that last case it reacts at once (`RespondToTrespasser`: brawl if the area has warned enough, else alert + chase + scold), with no meter refill. It says one optional "move along" bark when the watch starts.

## Boundaries & Constraints

**Always:** Only the catcher that scolded watches; the other owners keep today's grace behaviour. The watch is not combat: dialogue stays possible, and a theft seen, a hit, or a hostile spotted takes over exactly as during `Pursuing`. Routine / sleep requests are stored and applied on exit through `ResumeNonCombat`, and a time-skip snap drops the watch the way it drops `Watching`. Sight uses the owner's own LOS check, as the chase does, because perception is not in trespass mode during the grace. Null `TrespassWatchBarks` = silent.

**Ask First:** Changing grace duration, warning counts or `ShouldFightTrespasser` rules; making other owners join the watch.

**Never:** No change to `Watching` (the witness state) or to the chase / scold flow before the scold closes. No grace pause or extension by the watcher, except holding it while a dialogue / menu is open (the full grace restarts when it closes — Valentin, 2026-12-09). No save data.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior |
|----------|--------------|---------------------------|
| Watch starts | Trespass scold closes, player still inside the scolded area, area restricted apart from the grace | New watch state; `TrespassWatchBarks` bubble; follows at `trespassWatchFollowDistance` (3.5 m), walks (`BaseSpeed`), runs (`EngageSpeed`) beyond `trespassWatchRunDistance` (8 m), faces the player when stopped |
| Player already out | Scold closes with the player outside the area | `EndPursuit` as today, no watch |
| Player leaves | Player outside every box of the area | Watch ends silently → routine |
| Hours / legal window end | Area not restricted apart from the grace | Watch ends → routine |
| Lost | No LOS (or beyond `theftChaseMaxDistance`) for `theftChaseLoseSightTime` | Walks to the last seen spot meanwhile; then gives up → routine; perception reset |
| Grace ends, in sight | `IsRestrictedNow` true, LOS, cursor locked | `RespondToTrespasser(area)` with the watched player |
| Grace ends, unseen | `IsRestrictedNow` true, no LOS | Watch ends → routine (normal perception takes over) |
| Dialogue open | Cursor unlocked during the watch | Stands facing the player; timers and grace-end reaction wait, and the grace is held (`HoldGrace`), until the cursor locks: the full grace starts at the close |
| Interruptions | Theft seen / hit / hostile in radius / player unconscious or gone | Theft → `Pursuing`; hit / hostile → normal reaction; downed or gone → routine |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/AI/EntityBrain.cs` -- states; `HandleConfronting` end (→ watch), `HandlePursuing` (sight / hostile takeover pattern), `PolicesTheftNow`, hit-reaction state list (~l.2364), `ApplyRoutineRequest` snap drop, `RespondToTrespasser`
- `Assets/_Game/Scripts/World/RestrictedArea.cs` -- `IsRestrictedNow` (grace + hours + legal window)
- `Assets/_Game/Scripts/Stealth/TheftDetection.cs` -- pure chase rules (EditMode tested)
- `Assets/_Game/ScriptableObjects/Config/StealthConfigSO.cs` + `Data/Config/StealthConfig.asset` -- trespass tuning
- `Assets/_Game/ScriptableObjects/Entities/NPC/WitnessProfileSO.cs` + `Data/Entities/WitnessProfile_Humanoid.asset` (only profile) -- trespass bark sets
- `Assets/_Game/Data/NPCs/Barks/` -- `BarkSetSO` assets (`Barks_TrespassFled` as model)
- `Assets/Tests/EditMode/TheftDetectionTests.cs` -- rule tests

## Tasks & Acceptance

**Execution:**
- [x] `Scripts/World/RestrictedArea.cs` -- split `IsRestrictedNow` into `IsInGrace` + `IsRestrictedIgnoringGrace` (`IsRestrictedNow` = both, unchanged behaviour) -- the watch must tell grace from hours / legal window
- [x] `Scripts/Stealth/TheftDetection.cs` -- add `TrespassWatchOutcome` enum (Continue, Release, Lost, Respond, GraceOverUnseen) and a pure `TrespassWatchStep(inside, restrictedIgnoringGrace, inGrace, sensed, noSightTime, loseSightTime, dialogueOpen)` in matrix priority order; plus `ShouldWatchRun(distance, runDistance)` -- testable decisions
- [x] `ScriptableObjects/Config/StealthConfigSO.cs` + `StealthConfig.asset` -- `trespassWatchFollowDistance` 3.5, `trespassWatchRunDistance` 8, `trespassWatchResumeMargin` 1 (tooltips, OnValidate clamps, run ≥ follow)
- [x] `ScriptableObjects/Entities/NPC/WitnessProfileSO.cs` -- `_trespassWatchBarks` + `TrespassWatchBarks` (null = silent)
- [x] `Data/NPCs/Barks/Barks_TrespassWatch.asset` (+ `.meta`) -- 4–5 short "keep walking, I'm watching you" lines; wire into `WitnessProfile_Humanoid.asset`
- [x] `Scripts/AI/EntityBrain.cs` -- new state (e.g. `TrespassWatching`) with transition / handler / end; start it from `HandleConfronting` instead of `EndPursuit` when the matrix says so; keep `_pursuitArea` as the watched area; add the state to `PolicesTheftNow`, the hit-reaction list and the snap drop; own no-repeat bark index; class summary + logs
- [x] `Assets/Tests/EditMode/TheftDetectionTests.cs` -- cover every `TrespassWatchStep` row and the speed rule
- [x] `Scripts/AI/PERCEPTION.md` -- Trespass bullet: the watch; `deferred-work.md` -- mark the 2026-12-05 note resolved

**Acceptance Criteria:**
- Given two owners of one area, when one scolds the player, then only that one watches, and the other keeps its routine until the grace ends.
- Given the area has `_warningsBeforeFight` 1 and the player waits inside in the watcher's sight, when the grace ends, then the watcher attacks at once (punish bark), with no detection-meter fill.
- Given the watcher stands at its follow distance, then it faces the player and does not crowd them (stops at about 3.5 m).

## Spec Change Log

- 2026-12-09 (after ship, Valentin): "fix the grace period, it starts when the dialogue ends". Review had deferred "grace runs
  during a dialogue opened mid-watch" (long talk → other owners chase mid-conversation, watcher reacts the frame it closes).
  Amended Never + the Dialogue open row: the watcher calls `area.HoldGrace(trespassGraceDuration)` while the cursor is
  unlocked and the grace still runs. KEEP: no grace extension otherwise; a grace that already ran out is never re-granted.

## Design Notes

The watch reuses `_currentTarget`, `_pursuitArea`, the pursuit LOS timer and `_pursuitLastSeen`, the way `HandlePursuing` does, and resets the perception on start. `RespondToTrespasser` already reads `_currentTarget`, so the grace-end reaction calls it directly. Leaving into another area this owner owns ends the watch; that area isn't in grace, so the owner's perception picks the player up there normally.

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode, filter `TheftDetectionTests` -- all pass; console has no `error CS`

**Manual checks:**
- Play StartingTown: trespass in an owned area, get scolded, stay inside → the owner follows and barks; leave → it returns to its routine; stay in sight until the grace ends → it fights (or chases if the warnings expired).

## Suggested Review Order

**Entering the watch**

- The scold close now starts the watch when the player is still inside and the grace runs.
  [`EntityBrain.cs:1596`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L1596)

- Start condition: trespass chase, in grace, area restricted otherwise, player inside and conscious.
  [`EntityBrain.cs:1630`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L1630)

- Entry: reuses the pursuit sight fields, resets perception, one optional watch bark.
  [`EntityBrain.cs:1636`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L1636)

**Watch tick and its decisions**

- Per-frame handler: hostile takeover, own LOS check, decision, then follow / hold / face.
  [`EntityBrain.cs:1661`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L1661)

- Pure decision in matrix priority order; the brain only switches on its outcome.
  [`TheftDetection.cs:47`](../../Assets/_Game/Scripts/Stealth/TheftDetection.cs#L47)

- Grace ends in sight: straight into the existing trespass response (brawl or chase).
  [`EntityBrain.cs:1720`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L1720)

- Grace split from hours / legal window so the watch can tell them apart.
  [`RestrictedArea.cs:68`](../../Assets/_Game/Scripts/World/RestrictedArea.cs#L68)

**Exits and interruptions**

- Common exit: clears target and area, resumes the stored routine.
  [`EntityBrain.cs:1752`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L1752)

- Thefts seen while watching start a theft chase, like Pursuing.
  [`EntityBrain.cs:1239`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L1239)

- Hits while watching get the normal damage reaction.
  [`EntityBrain.cs:2517`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L2517)

- Time-skip snap drops the watch and warps, like Watching.
  [`EntityBrain.cs:2824`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L2824)

- Disabled mid-watch (fact-hidden, unload): dropped so OnEnable resumes the routine.
  [`EntityBrain.cs:448`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L448)

**Data, config and tests**

- Follow / run / resume-margin tunables with clamps.
  [`StealthConfigSO.cs:120`](../../Assets/_Game/ScriptableObjects/Config/StealthConfigSO.cs#L120)

- Optional watch bark set on the shared witness profile (wired to `Barks_TrespassWatch`).
  [`WitnessProfileSO.cs:70`](../../Assets/_Game/ScriptableObjects/Entities/NPC/WitnessProfileSO.cs#L70)

- Every decision row, priority order and the run rule.
  [`TheftDetectionTests.cs:234`](../../Assets/Tests/EditMode/TheftDetectionTests.cs#L234)
