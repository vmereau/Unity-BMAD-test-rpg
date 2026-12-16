---
title: 'NPCs step while they turn outside dialogue'
type: 'feature'
created: '2026-12-16'
status: 'done'
baseline_commit: '2150bf4c97afe346010f90490ed831ea120c9bad'
context:
  - '{project-root}/Assets/_Game/Scripts/Core/Animations/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/AI/PERCEPTION.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-dialogue-turn-in-place.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A standing NPC steps round with a turn clip only when the player talks to it. Every other turn on the spot (back to its post, toll, scold, suspicion, watching) still rotates the root over the idle, so the feet slide.

**Approach:** Those turns use the same four clips. NPCs that face something fixed turn as in dialogue. NPCs that track a moving player stand still until the player is about 30° off their facing, then step round (decided by Valentin 2026-12-16).

## Boundaries & Constraints

**Always:**
- The clip leads the root, as in dialogue: no fixed degrees per second while a turn plays.
- **Fixed goal, steps from 10°:** back to the post's facing, toll reached, theft / trespass scold, and any of the states below while the player talks to that NPC.
- **Tracking, steps from 30°:** suspicious, watching a sneaking player, keeping watch, the glare after a caught pickpocket, a woken sleeper standing by its bed.
- A new goal drops the running turn at once (talk closed mid-turn → it doesn't finish turning to the player first).
- A fight, stagger, knockdown, knockout, death or the start of a walk cuts the turn as today.
- Monsters, and NPCs without the turn states, keep today's rotation and speeds.

**Ask First:**
- Changing the approved clips, their speed or their blends.
- Any change to detection values (view angle, awareness) to make up for slower turns.

**Never:** turns in combat (warning, fight, combat search), facing the body while looting, the slow look-around of a search, turns while walking, player turns, head look-at.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Talk closed | NPC at its post, 90° or 180° off | Steps back to the post's facing | N/A |
| Arrives at its post | Walk ends off the facing | Stops, then steps round | N/A |
| Nearly right | Under 10° off a fixed goal | Stays as it stands | N/A |
| Toll | Collector reaches the player, not facing them | Steps round while the dialogue opens | N/A |
| Scold | Caught player to the side or behind | Steps round to the player | N/A |
| Tracking, small move | Player moves within 30° | Feet and root still | N/A |
| Tracking, large move | Player goes past 30° | One turn to where they were at its start; another if still past 30° | N/A |
| Talk closed mid-turn | Turn to the player running | Blends out, then turns back | N/A |
| Suspicious mid-talk | Turn running | The same turn goes on | N/A |
| Walk starts mid-turn | Routine change, keeping watch follows | Blends out and walks | N/A |
| Hit, knockout, fight mid-turn | Any of these states | Reaction or combat wins at once | Destroyed or unloaded: no error |
| Region played without a dialogue yet | Any turn | Clips available | Set missing: plain rotation |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/AI/EntityBrain.cs` -- `FaceConversationPartner` (clip first, plain fallback); plain turns in `HandleRoutineArrival`, `HandleIntercepting` (Reached), `HandleConfronting`, `HandleSuspicious`, `HandleWatching`, `HandleKeepingWatch` (two calls), `TickPickpocketGlare`, `HandleBedArrival`. Plain on purpose: `FaceTarget`, `HandleLooting` (pick-up clip on Base: a turn request would never rotate), `HandleSearching`
- `Assets/_Game/Scripts/Core/Animations/AIAnimationDriver.cs` → `HumanoidAIAnimationDriver.cs` → `TurnInPlacePlayer.cs` -- `TryTurnInPlace`; the player reads its set from `DialogueStage.Config`, null before the first dialogue
- `Assets/_Game/ScriptableObjects/Dialogue/TurnInPlaceSetSO.cs`, `Data/Config/TurnInPlaceSet.asset` -- clips and tuning
- `Assets/_Game/ScriptableObjects/Config/DialogueStagingConfigSO.cs` -- `turns`, the current owner of the set
- `Assets/_Game/Prefabs/Entities/Humanoids/NPC_base Variant.prefab` -- the only `HumanoidAIAnimationDriver`
- `Assets/_Game/Editor/Characters/TurnInPlaceBuilder.cs`, `Assets/Tests/EditMode/TurnInPlaceTests.cs` -- assign and read the set through the staging config

## Tasks & Acceptance

**Execution:**
- [x] `TurnInPlaceSetSO.cs` -- add `trackAngle` (30°)
- [x] `HumanoidAIAnimationDriver.cs`, `NPC_base Variant.prefab`, `DialogueStagingConfigSO.cs`, `TurnInPlaceBuilder.cs` -- the driver owns a serialized reference to the set; remove it from the staging config; the builder assigns it on the prefab -- one source, available without a dialogue
- [x] `AIAnimationDriver.cs`, `HumanoidAIAnimationDriver.cs`, `TurnInPlacePlayer.cs` -- `TryTurnInPlace` takes "tracking" (starts at `trackAngle`); `EndTurn` blends a running turn out
- [x] `EntityBrain.cs` -- one helper for clip-or-plain turns, remembering what it faces (post or target) and ending the turn when that changes; used by the dialogue and the eight calls above
- [x] `TurnInPlaceTests.cs` -- tracking threshold, end and restart on a new goal, set assigned on the prefab
- [x] **In game** -- show Valentin a post return, a toll and a tracking NPC in StartingTown
- [x] Docs (`Core/Animations/CLAUDE.md`, `PERCEPTION.md`, `AI/NPC/CLAUDE.md`, `DIALOGUE_SYSTEM.md`), `deferred-work.md` -- update, close the entry

**Acceptance Criteria:**
- Given an NPC at its post in StartingTown, when a talk from the side or behind closes, then it steps back to within 10° of its post facing and a planted foot moves less than 4 cm
- Given Harl at a toll post, when he reaches the player without facing them, then he steps round without sliding
- Given a witness watching the player circle it, when the player stays within 30° of its facing, then its root doesn't rotate, and its view cone still holds the player
- Given a monster or the player, when they turn, then nothing changed

## Design Notes

- 30° leaves the player well inside the default 110° view cone (55° each side), so a suspicious NPC doesn't lose sight of them because it waits.
- What identifies a goal is the thing faced (the spot, or the target's transform), not the brain state: Suspicious → Watching → talk keeps one turn going, post ↔ player ends it.
- A stopped NavMeshAgent coasts for about 0.15 s and turns the root along that drift: added to a clip measured at its start, the NPC ended up to 11° past its goal (found in play). The brain zeroes a velocity under 0.2 m/s while it turns.
- A finished turn can leave up to 10° to the post's facing; before, it was exact.

## Verification

**Commands:**
- `run_tests` (EditMode) -- expected: all pass but the known failures in `deferred-work.md`; console free of `error CS`

**Manual checks:**
- StartingTown play mode, per-frame root and foot log: post return 90° / 180°, toll, scold, watching while the player circles; hit, knockout and fight mid-turn; a spider turning

**Checked in play (StartingTown, 2026-12-16):** post returns at 45 / ±90 / 180° on Tam, an arrival guard and the Warden (exact facing, root in place); scold and intercept, then back; Harl's real toll from behind; suspicious → watching: still at 25°, one turn at 50°, separate steps while the player circles at 45°/s; pickpocket glare; woken guard; talk closed mid-turn; stagger (within 30 ms, the turn back then resumes); brawl mid-turn; a spider (unchanged). Stance-foot travel over a 90° turn: 5–8 cm against 21–26 cm with the plain rotation. Keeping watch: still at 25°, one turn at 70°. A knockout mid-turn ends the turn at once.

**Not seen in play:** a turn held back on a door crossing; keeping watch while setting off after the player; an NPC unloaded mid-turn. **EditMode:** 3689 / 3692, the 3 failures are the known ones in `deferred-work.md`.

**Read the 4 cm criterion as the planted phase only**, as in the parent spec: over the whole turn the stance foot travels 5–8 cm (weight roll), which is what the clips themselves do.

**Side effect on stealth:** a suspicious NPC no longer re-centres on the player inside 30°. By the visibility formula its awareness by sight fills up to about 27% slower at 30° (calculated, not measured); a player circling very close and fast can leave its view cone for a moment. No detection value was changed.

**Review fixes:** residual velocity is cleared only while a clip plays (a standing NPC must still be pushed aside); no turn on a door link; keeping watch doesn't start a turn while setting off; a turn ended in the frame it started never plays.

## Suggested Review Order

**One way to turn on the spot**

- Every standing turn out of combat goes through here; a new goal ends the running turn.
  [`EntityBrain.cs:804`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L804)

- Clears the stopped agent's drift, only while a clip plays.
  [`EntityBrain.cs:824`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L824)

**Call sites**

- Back to the post facing: fixed goal, from 10°.
  [`EntityBrain.cs:680`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L680)

- Suspicious: tracking, from 30°.
  [`EntityBrain.cs:739`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L739)

- Watching.
  [`EntityBrain.cs:1135`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L1135)

- Scold.
  [`EntityBrain.cs:1708`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L1708)

- Keeping watch, not while setting off.
  [`EntityBrain.cs:1795`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L1795)

- Toll stop.
  [`EntityBrain.cs:2561`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L2561)

**The turn player**

- Takes `tracking` and owns the running turn.
  [`TurnInPlacePlayer.cs:49`](../../Assets/_Game/Scripts/Core/Animations/TurnInPlacePlayer.cs#L49)

- Ends a turn, also in the frame it started.
  [`TurnInPlacePlayer.cs:88`](../../Assets/_Game/Scripts/Core/Animations/TurnInPlacePlayer.cs#L88)

- Cancels a crossfade the Animator hasn't evaluated yet.
  [`HumanoidAnimationBridge.cs:248`](../../Assets/_Game/Scripts/Core/Animations/HumanoidAnimationBridge.cs#L248)

- Picks the start angle: 10° fixed, 30° tracking.
  [`TurnInPlaceRules.cs:38`](../../Assets/_Game/Scripts/Core/Animations/TurnInPlaceRules.cs#L38)

**Data and tests**

- The 30° setting.
  [`TurnInPlaceSetSO.cs:39`](../../Assets/_Game/ScriptableObjects/Dialogue/TurnInPlaceSetSO.cs#L39)

- Puts the clip set on the NPC prefab.
  [`TurnInPlaceBuilder.cs:76`](../../Assets/_Game/Editor/Characters/TurnInPlaceBuilder.cs#L76)

- A tracked player is followed past 30° only.
  [`TurnInPlaceTests.cs:276`](../../Assets/Tests/EditMode/TurnInPlaceTests.cs#L276)
