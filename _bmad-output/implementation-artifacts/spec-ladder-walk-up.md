---
title: 'Walk up to a ladder before getting on'
type: 'feature'
created: '2026-12-23'
status: 'done'
baseline_commit: 'a85fceb8'
context:
  - '{project-root}/Assets/_Game/Scripts/World/Ladders/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/Player/PLAYER_STATES.md'
  - '{project-root}/_bmad-output/project-context.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Using a ladder from a step or two away slides the player onto it with the climb pose already playing: it looks like a teleport (playtest 2026-12-23, note 1).

**Approach:** On use, the player first walks (normal locomotion, real collisions) to the ladder's end and turns to face it. Only then does the climb start. Any action cancels the walk and acts as usual.

## Boundaries & Constraints

**Always:** The walk moves through the CharacterController, so walls, gravity and footsteps stay real. The player keeps full control during it: it is not part of `IsBusy`. Both ends work (foot, and deck down). The refusals of today (busy, fighting, airborne, taken ladder) apply at the press and again on arrival. NPC climbing is unchanged.

**Ask First:** Changing the climb clips, `LadderConfig`'s clip block, or how letting go works on the rungs.

**Never:** Walking off a deck or through its hatch to reach the ladder. A ladder that worked before must not become unusable: where no short walk exists, fall back to today's slide. No new input action, no saved state.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Foot, 2 m to the side | E on the ladder | Walks to the rungs, turns to face them, then gets on | N/A |
| Already in place | E, facing the rungs | Climb starts at once | N/A |
| On the deck, hatch in between | E ("Climb down") | Walks round the hatch, not across it | No short path: today's slide |
| Move held at the press | W still held | The held direction doesn't cancel; releasing it, then moving does | N/A |
| Any action | Move, jump, attack, block, dodge, crouch, draw, kick, execute, action bar | Walk stops, that action happens the same frame | N/A |
| Interact again | E on the same ladder | Walk stops, doesn't restart | N/A |
| Interrupted | Hit, knockout, death, story hold, dialogue, menu, airborne, moved elsewhere, ladder off | Walk stops, player stays where he is | N/A |
| Blocked | No progress, or over time | On open floor within the slide's reach of the end: gets on; else stops | Info log |
| Taken on the way | An NPC gets on first | Walk stops at the ladder | Info log |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/Player/PlayerClimbing.cs` -- receives `OnLadderRequested`, owns the climb; starts and ends the walk
- `Assets/_Game/Scripts/Player/PlayerController.cs` -- `ApplyMovement`, the only mover; needs a driven direction and facing
- `Assets/_Game/Scripts/World/Ladders/LadderClimb.cs` -- `GettingOn` slide; unchanged, only covers the last centimetres now
- `Assets/_Game/Scripts/World/Ladders/Ladder.cs` -- `PointAt` (where the climb starts), `ClimbRotation`, `CanGetOn`
- `Assets/_Game/ScriptableObjects/Config/LadderConfigSO.cs` -- tuning fields
- `Assets/_Game/Scripts/Player/PlayerSeating.cs` -- `AnyActionPressed`, the pattern to follow
- `Assets/_Game/Scripts/Player/PlayerSaveAdapter.cs` -- calls `LetGo(false)` before a load
- `Assets/Tests/EditMode/LadderRulesTests.cs` -- ladder tests

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Scripts/World/Ladders/LadderApproach.cs` -- new plain class: the corners to walk, then `Tick(position, forward, dt)` → walking (direction) / turning / arrived / blocked -- testable without a scene
- [x] `Assets/_Game/ScriptableObjects/Config/LadderConfigSO.cs` -- add arrive distance, facing angle, longest walk, blocked time -- tuning stays in the config
- [x] `Assets/_Game/Scripts/Player/PlayerController.cs` -- a drive (direction + facing) that replaces input for the frame -- one mover, so animation and collisions follow
- [x] `Assets/_Game/Scripts/Player/PlayerClimbing.cs` -- plan the walk with `NavMesh.CalculatePath` (no ladder, jump or door links), run it, cancel it, then start the climb as today; `LetGo` also ends a walk -- the behavior itself
- [x] `Assets/Tests/EditMode/LadderRulesTests.cs` -- cover arrive, turn, corners, blocked, already in place -- the matrix's pure part
- [x] `Assets/_Game/Scripts/Player/PLAYER_STATES.md`, `Assets/_Game/Scripts/World/Ladders/CLAUDE.md` -- document the walk -- next agents
- [x] `docs/Playtest/2026-12-23/001-walk-to-ladder-before-climbing.md` + its README -- `done`, `spec:` -- note lifecycle

**Acceptance Criteria:**
- Given the garrison tower's ladder, when E is pressed from 1.5–2 m at the foot and on the deck, then the body never moves faster than the walk speed before the climb pose starts.
- Given the walk is running, when the player moves the stick, then he walks that way on the same frame and no climb starts.

## Spec Change Log

## Design Notes

The path only matters round obstacles: sampled ends on the NavMesh, last corner replaced by the exact climb start (0.42 m from the rungs, inside the agent's 0.3 m margin is not guaranteed). A partial path, no NavMesh, or one longer than the longest walk → slide as today.

Request and cancel can fall on the same frame in either script order: a request for the ladder being walked to, or cancelled this frame, is ignored.

## Verification

**Commands:**
- Unity EditMode tests `Tests.EditMode.LadderRulesTests` and the full EditMode assembly -- expected: all pass, no `error CS`

**Manual checks (if no CLI):**
- Play in `StartingTown`: garrison tower and an arrival tower, foot and deck, sampling position per frame; cancel with move, jump and E

## Suggested Review Order

**The request**

- Entry point: plan a walk, or get on as before
  [`PlayerClimbing.cs:99`](../../Assets/_Game/Scripts/Player/PlayerClimbing.cs#L99)

- Walkable floor only, no links; too long falls back
  [`PlayerClimbing.cs:145`](../../Assets/_Game/Scripts/Player/PlayerClimbing.cs#L145)

**The walk**

- Pure steps: walk the corners, turn, arrive or give up
  [`LadderApproach.cs:44`](../../Assets/_Game/Scripts/World/Ladders/LadderApproach.cs#L44)

- Each frame: stop, drive, or get on
  [`PlayerClimbing.cs:177`](../../Assets/_Game/Scripts/Player/PlayerClimbing.cs#L177)

- One-frame drive replaces input, at walk speed
  [`PlayerController.cs:49`](../../Assets/_Game/Scripts/Player/PlayerController.cs#L49)

**Cancelling**

- What ends it: hit, moved, busy, any action
  [`PlayerClimbing.cs:215`](../../Assets/_Game/Scripts/Player/PlayerClimbing.cs#L215)

- A key already held doesn't cancel, an added one does
  [`PlayerClimbing.cs:240`](../../Assets/_Game/Scripts/Player/PlayerClimbing.cs#L240)

**Side effects**

- Sprint held during the walk costs no stamina
  [`PlayerMovementStamina.cs:101`](../../Assets/_Game/Scripts/Player/PlayerMovementStamina.cs#L101)

- Letting go with Jump isn't also a jump
  [`PlayerStateManager.cs:652`](../../Assets/_Game/Scripts/Player/PlayerStateManager.cs#L652)

**Tuning and tests**

- Distances and times of the walk
  [`LadderConfigSO.cs:31`](../../Assets/_Game/ScriptableObjects/Config/LadderConfigSO.cs#L31)

- Arrive, turn, corners, blocked, held stick
  [`LadderRulesTests.cs:274`](../../Assets/Tests/EditMode/LadderRulesTests.cs#L274)
