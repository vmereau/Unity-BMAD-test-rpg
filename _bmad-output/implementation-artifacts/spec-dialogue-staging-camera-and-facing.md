---
title: 'Dialogue staging: camera framing, NPC stops, both face each other'
type: 'feature'
created: '2026-12-16'
status: 'done'
baseline_commit: '03c35ea2035ba005eed37cd37b7fa0b9dc6f1c4a'
context:
  - '{project-root}/Assets/_Game/Scripts/Player/CAMERA.md'
  - '{project-root}/Assets/_Game/Scripts/AI/NPC/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/World/DIALOGUE_SYSTEM.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A conversation has no staging. The camera stays wherever it was, the NPC rarely turns to the player, and a patrolling NPC keeps walking its route while it talks (`HandlePatrol` never checks for a dialogue).

**Approach:** While a dialogue is open, a dialogue camera frames the NPC's face over the player's shoulder, the speaking NPC stops and turns to the player, and the player turns to the NPC. Everything reads one polled "who is talking" state, so ending the talk by any route releases all of it. Talking gestures are a second spec (`deferred-work.md`).

## Boundaries & Constraints

**Always:**
- **One state, polled:** static `DialogueStage` (speaker transform, staged or not), written only by `DialogueSystem` and re-evaluated every frame. Camera, NPC and player read it each frame; none waits for an "ended" event.
- **Staged** = dialogue open, or the trade window opened from it still open. It covers player Talk, forced topics and the forced theft scold (which must now record its speaker).
- **Interruptions close the dialogue (or that trade window)** through the existing `Close()`: the speaker is destroyed, inactive, down or in combat, or the player takes damage. Knockout, death and close requests keep working as today.
- **Camera:** one fixed framing from a second `CinemachineCamera` on the Player prefab; the Brain does the blending. NPC's face about 35 % from the top, clear of the dialogue band. Distant speakers get a narrower lens.
- **Framing choice:** right shoulder, then left shoulder, then a close shot from between the two. A framing is valid if its arm is long enough and it sees the NPC's head, tested on the third-person rig's collision layers. It is re-picked only if its view stays blocked.
- **No valid framing, or player swimming:** the third-person camera stays, easing its yaw to the NPC.
- **Third-person view:** `CameraController` holds its rotation while staged (the turning player must not drag `CameraTarget`), and faces the NPC when the view comes back.
- **NPC:** stops and turns smoothly in Idle, Patrolling and investigating, then resumes the same route or spot. It still detects hostiles. States that already face the player are unchanged.
- **Player:** turns to the speaker while staged, ahead of lock-on facing; not while incapacitated.
- Tunable values live in a new `DialogueStagingConfigSO`; framing and interruption rules are pure and EditMode-tested.

**Ask First:**
- Any change to the third-person rig's values, or to what toll, theft-return and arrival do when their dialogue closes early.

**Never:**
- No reverse shot, gestures, mood field, face or lip-sync work; no edit to dialogue assets or `Humanoid_Template`.
- No `CinemachineDeoccluder` / `CinemachineDecollider`, and no second `Camera` or `AudioListener`.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Talk to a patroller mid-walk | Patrolling | stops, faces player; on close continues to the same waypoint | N/A |
| Talk to an NPC at its spot | Idle at spot | turns to player; on close turns back to the spot's facing | N/A |
| Wall on the right | right arm blocked | left shoulder | close shot if left fails too |
| Smuggling tunnel | low, narrow | a valid framing under the ceiling | third-person camera stays |
| Behind a counter | face visible above it | shoulder framing | N/A |
| Just woken NPC | standing by its bed | framed standing, faces player | N/A |
| NPC comes from behind (toll, scold) | camera facing away | framed; view returns facing the NPC | N/A |
| Trade from dialogue | dialogue closes, trade opens | staging holds; released when trade closes | N/A |
| Player hit mid-talk | `DamageRevision` changes | dialogue closes, control returns | toll / theft treat it as today's Escape |
| Speaker hit or joins a fight | in combat | dialogue closes, NPC fights | N/A |
| Region unload | speaker destroyed | dialogue closes, camera returns | no exception on the dead reference |
| Death mid-talk | death screen unlocks cursor | staging ends at once (cut) | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/World/DialogueSystem.cs` -- opens / closes dialogue; forced-line branch drops the speaker; opens `_tradeUI`
- `Assets/_Game/Scripts/AI/EntityBrain.cs` -- `HandleIdle`, `HandlePatrol`, `HandleSearching`; `TickPickpocketGlare` is the stop-and-face pattern to follow; `SpeechSource` identifies the speaker
- `Assets/_Game/Scripts/Player/CameraController.cs` -- `LateUpdate` rotates only while the cursor is locked
- `Assets/_Game/Scripts/Player/PlayerController.cs` -- `ApplyMovement` facing branches
- `Assets/_Game/Scripts/Player/PlayerHealth.cs` -- `DamageRevision`
- `Assets/_Game/Scripts/UI/Inventory/NPCTradeUI.cs` -- trade window lifecycle
- `Assets/_Game/Prefabs/Player/Player.prefab` -- `Virtual Camera`, `CinemachineBrain` (default blend 2 s, unused so far)

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Scripts/Core/DialogueStage.cs` -- static state with a play-mode reset, plus pure `DialogueStageRules` (staged, interrupted) -- single source
- [x] `Assets/_Game/ScriptableObjects/Config/DialogueStagingConfigSO.cs`, `Assets/_Game/Data/Config/DialogueStagingConfig.asset` -- framing, lens, turn speeds
- [x] `Assets/_Game/Scripts/Player/DialogueFramingMath.cs` -- pure candidate poses, face placement, lens by distance, pick order
- [x] `Assets/Tests/EditMode/DialogueStageRulesTests.cs`, `Assets/Tests/EditMode/DialogueFramingMathTests.cs` -- cover the matrix rows that are pure rules
- [x] `Assets/_Game/Scripts/World/DialogueSystem.cs` -- record the speaker on every open, write the stage each frame, close on interruption, clear in `OnDisable`
- [x] `Assets/_Game/Scripts/AI/EntityBrain.cs` -- conversation tick: stop, face, release
- [x] `Assets/_Game/Scripts/Player/PlayerController.cs` -- face the speaker while staged
- [x] `Assets/_Game/Scripts/Player/CameraController.cs` -- hold rotation while staged, yaw to the NPC
- [x] `Assets/_Game/Scripts/Player/DialogueCamera.cs` -- pick and drive the framing, enable / disable the dialogue camera
- [x] `Assets/_Game/Prefabs/Player/Player.prefab` -- `Dialogue Camera` child, component wiring, Brain blend about 0.6 s (through Unity, not YAML)
- [x] `CAMERA.md`, `DIALOGUE_SYSTEM.md`, `Scripts/AI/NPC/CLAUDE.md`, `Prefabs/Player/CLAUDE.md`, root `CLAUDE.md` if an index line changes -- document the stage

**Acceptance Criteria:**
- Given any dialogue, when it ends by any route in the matrix, then within one second the third-person camera is live, the NPC is back on its routine and the player can move.
- Given a six-option choice list at 1080p, when the NPC is framed, then its face is not covered by the dialogue band.
- Given no dialogue, when playing, then camera and NPC behaviour are unchanged.

## Design Notes

Polling replaces start / stop events because the project has many ways out of a dialogue; a missed "end" is how a camera gets stuck. The cursor alone can't be the signal: the death screen unlocks it again in the same frame.

No turn-in-place clip exists, so feet slide slightly while an NPC turns. The gesture spec can address it.

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode, both new test classes, then the full EditMode run -- expected: all pass, and `read_console` shows no `error CS`

**Manual checks (if no CLI):**
- Play StartingTown: a patrolling guard, a counter NPC, Hobb after waking him, Harl's toll, a theft scold, the arrival speech and briefing, a shop, and a talk in the smuggling tunnel. Capture each framing.

**Results (2026-12-16):**
- EditMode 3613 / 3616; the 3 failures are the known ones (`GoldLootTests` x1, `LakeShoreTests` x2).
- Play mode, driven by script: every matrix row seen, except Hobb after waking him (GateGuard used instead). Swimming was a forced
  state on land; the arrival escort was shortened by a teleport. 24 awake NPCs probed from reachable spots within 2.5 m that see
  the face: 1064 of 1065 have a valid framing.
- Six options with a two-line prompt at 1080p: face centre y 378, band top y 616.

**Fixed in review (three reviewers):** the view swung with the player after a talk (blend hint Freeze When Blending Out); a second
speaker mid-blend made the picture jump (the blend finishes first); an NPC noticing a trespass mid-talk ran around its own dialogue
(the chase holds until the talk closes; beyond the states listed above); the blend froze under "Pause while menus are open".

**Known limits:**
- With no valid framing only the yaw turns: a player looking steeply down may not see the NPC.
- A talk closed during its 0.6 s blend in returns to the old view, not to the NPC.
- An NPC met in a doorway finishes crossing before it stops.
- A speaker hit during a theft return closes the dialogue, so the goods can no longer be given back there (matrix row "Speaker hit";
  confirmed by Valentin, 2026-12-16).

## Suggested Review Order

**One polled state**

- Entry point: the one state everything polls; no "ended" event to miss.
  [`DialogueStage.cs:10`](../../Assets/_Game/Scripts/Core/DialogueStage.cs#L10)

- Pure rules: what ends a conversation.
  [`DialogueStage.cs:49`](../../Assets/_Game/Scripts/Core/DialogueStage.cs#L49)

- Re-evaluated every frame, closes through the existing paths.
  [`DialogueSystem.cs:146`](../../Assets/_Game/Scripts/World/DialogueSystem.cs#L146)

- Staging handed from the dialogue to the trade in one frame.
  [`DialogueSystem.cs:364`](../../Assets/_Game/Scripts/World/DialogueSystem.cs#L364)

**Camera**

- Frame loop: hold, re-pick when blocked, release.
  [`DialogueCamera.cs:78`](../../Assets/_Game/Scripts/Player/DialogueCamera.cs#L78)

- Validity test on the third-person rig's own collision settings.
  [`DialogueCamera.cs:169`](../../Assets/_Game/Scripts/Player/DialogueCamera.cs#L169)

- A running blend ends before another speaker is framed.
  [`DialogueCamera.cs:102`](../../Assets/_Game/Scripts/Player/DialogueCamera.cs#L102)

- Third-person rotation held, so the turning player cannot drag it.
  [`CameraController.cs:268`](../../Assets/_Game/Scripts/Player/CameraController.cs#L268)

- Freeze When Blending Out: the view stays put as the player leaves.
  [`Player.prefab:304`](../../Assets/_Game/Prefabs/Player/Player.prefab#L304)

**Facing**

- Releases the agent first, then detects, then stops and faces.
  [`EntityBrain.cs:1443`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L1443)

- A chase started mid-talk is held until the talk closes.
  [`EntityBrain.cs:1535`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L1535)

- Player turns to the speaker, ahead of lock-on.
  [`PlayerController.cs:259`](../../Assets/_Game/Scripts/Player/PlayerController.cs#L259)

**Supporting**

- Pure framing math: pick order, places, aim, lens.
  [`DialogueFramingMath.cs:17`](../../Assets/_Game/Scripts/Player/DialogueFramingMath.cs#L17)

- Every tunable value.
  [`DialogueStagingConfigSO.cs:12`](../../Assets/_Game/ScriptableObjects/Config/DialogueStagingConfigSO.cs#L12)

- Tests of the rules and the math.
  [`DialogueStageRulesTests.cs:8`](../../Assets/Tests/EditMode/DialogueStageRulesTests.cs#L8)
  [`DialogueFramingMathTests.cs:8`](../../Assets/Tests/EditMode/DialogueFramingMathTests.cs#L8)
