---
title: 'Dialogue: the NPC steps while it turns to the player'
type: 'feature'
created: '2026-12-16'
status: 'done'
baseline_commit: '0951ba1255a07fff4a2e6205877eb1512bd4eaf2'
context:
  - '{project-root}/Assets/_Game/Scripts/Core/Animations/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Characters/Humanoids/Controllers/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/World/DIALOGUE_SYSTEM.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** When the player talks to an NPC, the NPC turns by rotating its root at 200°/s while its idle plays, so its feet slide on the ground.

**Approach:** The NPC plays a Mixamo turn clip (left or right, 90° or 180°) on the Base layer, and its root turns at the rate of that clip, so planted feet stay planted. Other angles scale the clip.

## Boundaries & Constraints

**Always:**
- The clip leads: the root turns only as far as the playing clip has turned. No fixed degrees per second while a turn plays.
- The turn is polled, not evented: it lives only while the NPC is asked to face the player. When that stops, whatever the cause, it blends back to locomotion.
- Torch arm, hand poses and gestures keep playing on top of the turn.
- The player and monsters are unaffected: nothing in the controller enters a turn state by itself.
- Turn states are built by an editor tool, never by hand.

**Ask First:**
- **Pilot gate:** once 90° and 180° turns work on two outfits in StartingTown, HALT and show Valentin before tuning speed, thresholds and blends.
- Any other clip than the four downloaded ones.

**Never:** turns outside conversation (warning, theft, suspicion, pickpocket glare keep today's rotation), player turns, head or eye look-at, foot IK solvers, Meshy motion, dialogue camera changes.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Quarter turn | Player 90° to a side | 90 clip on that side; ends facing the player | N/A |
| Half turn | Player behind | 180 clip on the shorter side | N/A |
| In-between angle | 10° to 180° | Nearest clip scaled to the angle, smaller steps | N/A |
| Already facing | Under ~10° | No turn, no rotation | N/A |
| NPC was walking | Talk opens mid-walk | Stops, then turns | N/A |
| Talk closes mid-turn | Escape, farewell | Turn blends out; the routine resumes | N/A |
| Hit, knockout, fight mid-turn | Reaction or combat | The reaction or combat stance wins at once | Destroyed or unloaded: no error |
| Line starts mid-turn | Gesture due | Gesture plays over the turning legs, after at most ~0.5 s plus the blend | N/A |
| Torch or shield held | Any turn | Item stays held | N/A |
| Behind a counter or by a wall | Any turn | The NPC stays on its spot | N/A |
| Asleep, getting up, seated | Base not in locomotion | No rotation until it is back in locomotion | N/A |
| Monster, or turn states missing | Any | Today's rotation at `npcTurnSpeed` | One warning if the states are missing |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/AI/EntityBrain.cs` -- `FaceConversationPartner` (called by `TickConversation`, the search and the pursuit) rotates through `FacePoint`
- `Assets/_Game/Scripts/Core/Animations/AIAnimationDriver.cs` → `HumanoidAIAnimationDriver.cs` → `HumanoidAnimationBridge.cs` -- the path from brain to Animator; `IsBaseLocomotion`, `IsBaseInTransition`
- `Assets/_Game/Scripts/Core/Animations/DialogueGesturePlayer.cs` -- pattern for a polled player; waits while Base blends
- `Assets/_Game/Editor/Characters/DialogueGestureBuilder.cs` -- pattern for an idempotent builder (import settings, states, data asset)
- `Assets/_Game/ScriptableObjects/Config/DialogueStagingConfigSO.cs` + `Data/Config/DialogueStagingConfig.asset` -- `npcTurnSpeed`; gains the turn set
- `Assets/_Game/Art/Characters/Humanoids/Animations/Turning/` -- the four clips, already imported

## Tasks & Acceptance

**Execution:**
- [x] `ScriptableObjects/Dialogue/TurnInPlaceSetSO.cs` + `Data/Config/TurnInPlaceSet.asset` -- per clip: side, native angle, share of the turn done over time; tuning: smallest angle, angle where the 180 clip takes over, playback speed, blend time
- [x] `Scripts/Core/Animations/TurnInPlaceRules.cs` -- pure: which clip, how much of it, root yaw step between two clip times -- testable
- [x] `Editor/Characters/TurnInPlaceBuilder.cs` -- import settings, a copy of each clip that steps on the spot, four Base states (1D tree on the spot → clip on `TurnAmount`, speed × `TurnSpeed`, Foot IK on, no entry transition, exits at clip end and on `IsInCombat`), measured curves into the set
- [x] `HumanoidAnimationBridge.cs`, `TurnInPlacePlayer.cs`, `AIAnimationDriver.cs`, `HumanoidAIAnimationDriver.cs` -- start, advance, stop; monsters return "not handled"
- [x] `EntityBrain.cs` -- `FaceConversationPartner` asks the driver first, else rotates as today
- [x] **PILOT GATE** -- 90° and 180°, both sides, two outfits in StartingTown; HALT (approved by Valentin 2026-12-16)
- [x] Tuning -- speed, thresholds, blends; every matrix row checked in play
- [x] `Assets/Tests/EditMode/TurnInPlaceTests.cs` -- rules per matrix row; controller has the four states with no incoming transition and unchanged layer indices
- [x] Docs (Animations / Controllers / Humanoids `CLAUDE.md`, `DIALOGUE_SYSTEM.md`, root index if needed), `deferred-work.md` -- record the system, close the entry

**Acceptance Criteria:**
- Given two NPCs in different outfits, when the player talks to them from 90° and from behind, then a planted foot moves less than 4 cm during the turn (today: the feet sweep the whole angle)
- Given a finished turn, when the NPC stands still, then it faces the player within 10° and its root has not moved
- Given the player, when they walk, fight and talk as before, then their Animator never enters a turn state

## Design Notes

Measured on the NPC body, root following the clip:

| Clip | Turns | Length | Planted foot drift, full | Scaled to 25–75 % |
|---|---|---|---|---|
| left 90 / right 90 | 90° / 104° | 0.93 s | 0.3 / 1.1 cm | up to 1.6 cm |
| left 180 / right 180 | 176° / 175° | 1.63 s | 1.5 / 0.5 cm | up to 3.4 cm |

- The 90 and 180 clips start on opposite feet, so they are never blended together: each blends only with its own copy. The 180 clip takes over a little above 100°.
- The NPC idle is within 3 cm of the clips' first and last frames, so a short crossfade hides it.
- A turn is slower than today: 0.93 s for 90° and 1.63 s for 180° at native speed, against 0.45 s and 0.9 s. Start at 1.2×; Valentin judges at the pilot.
- The angle is fixed when the turn starts. If something is left at the end, another turn starts from there.

**Tuned after the pilot (2026-12-16):**

- The clips were turned up to 7° from the idle in their root (import "Original" orientation), so both feet crept up to 4.4 cm in the
  blend back. Based upon the body instead, as `Idle.fbx` is: 2.2 cm at most.
- Scaling a clip with its still first frame flattened the steps too (45°: one foot skimmed the ground). The copy now holds
  the first frame but keeps 80 % of the foot lift (`smallTurnLift`).
- In play, a planted foot holds to a few millimetres; counting the roll while the weight moves from one foot to the other
  it slips 1–5 cm (up to 6 cm at 105–135° to the left, and 5.8–6.6 cm from behind with a coarser measure). The 4 cm of the
  first criterion therefore holds for the planted phase only, not for the roll.

**Changed by the review (2026-12-16):**

- The root stops at the clip's own angle: it used to add up to 10° that the feet didn't do (seen: 3° short at 180°, 8° at 98° / 112°).
- A reaction cuts the turn's blend: a stagger shows within 13–31 ms of the hit, against up to 202 ms.
- Missing states, a fight, or an NPC pushed around for over 1 s fall back to a rotation instead of waiting for ever.
- The 180° takeover is not a setting of its own: it is the 90° clip's angle + `minAngle`.

**Checked in play (StartingTown):** 20–178° both sides on Tam and a gate guard; gesture over the turn; close and reopen;
walking NPC; Tob behind his counter; torch at night; stagger, plain hit (the turn goes on: GetHit has no clip), brawl,
knockout, NPC destroyed. Asleep / getting up and monsters: by the Base gate and a test, not seen in play.

## Verification

**Commands:**
- `run_tests` (EditMode) -- expected: all pass but the known failures in `deferred-work.md`; console free of `error CS`

**Manual checks:**
- StartingTown play mode: captures and a per-frame foot log for 45 / 90 / 135 / 180°, both sides, two outfits; torch at night; Tob's counter; close, hit and fight mid-turn

## Suggested Review Order

**The clip leads the root**

- Entry point: asks the driver first, keeps the old rotation as fallback
  [`EntityBrain.cs:1484`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L1484)

- When a turn may start, and who turns the NPC otherwise
  [`TurnInPlacePlayer.cs:47`](../../Assets/_Game/Scripts/Core/Animations/TurnInPlacePlayer.cs#L47)

- Root follows the share of the turn the clip shows
  [`TurnInPlacePlayer.cs:112`](../../Assets/_Game/Scripts/Core/Animations/TurnInPlacePlayer.cs#L112)

- Root never turns further than the feet
  [`TurnInPlaceRules.cs:42`](../../Assets/_Game/Scripts/Core/Animations/TurnInPlaceRules.cs#L42)

**Ending a turn early**

- Nobody asks any more: blend out, one missed frame allowed
  [`TurnInPlacePlayer.cs:76`](../../Assets/_Game/Scripts/Core/Animations/TurnInPlacePlayer.cs#L76)

- Reactions drop the code-driven blend, which AnyState can't interrupt
  [`HumanoidAnimationBridge.cs:255`](../../Assets/_Game/Scripts/Core/Animations/HumanoidAnimationBridge.cs#L255)

**Generated Animator states**

- States, transitions, and on-the-spot copies for small angles
  [`TurnInPlaceBuilder.cs:75`](../../Assets/_Game/Editor/Characters/TurnInPlaceBuilder.cs#L75)

- Keeps the foot lift, so a 45° turn still steps
  [`TurnInPlaceBuilder.cs:154`](../../Assets/_Game/Editor/Characters/TurnInPlaceBuilder.cs#L154)

**Data and tests**

- Tuning values
  [`TurnInPlaceSetSO.cs:12`](../../Assets/_Game/ScriptableObjects/Dialogue/TurnInPlaceSetSO.cs#L12)

- Plays whole turns on the real controller
  [`TurnInPlaceTests.cs:239`](../../Assets/Tests/EditMode/TurnInPlaceTests.cs#L239)
