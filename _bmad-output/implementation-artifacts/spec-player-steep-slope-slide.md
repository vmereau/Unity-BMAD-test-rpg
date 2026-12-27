---
title: 'Player slides off slopes too steep to walk'
type: 'feature'
created: '2026-12-26'
status: 'done'
baseline_commit: '1ce25d4a57d7bb7caec1712e865d1c9044084c90'
context:
  - '{project-root}/_bmad-output/project-context.md'
  - '{project-root}/Assets/_Game/Scripts/Player/CLAUDE.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A `CharacterController` counts any terrain contact as ground and `CanJump` passes on it, so a player who keeps
jumping climbs every cliff of the valley. The Halt, a camp closed by a barred door, could be entered over the rocks.

**Approach:** On ground steeper than the controller's slope limit (45° on `Player.prefab`) the player slides down and can't jump
from it. Only the player's movement changes; the world stays as it is.

## Boundaries & Constraints

**Always:** Walking, jumping, stairs, steps, ledges, ladders, swimming, fall damage and dodging on walkable ground behave as
before. The limit is read from the `CharacterController`; the other tuning values live in `PlayerConfigSO`. The jump gate stays
in `PlayerStateManager.CanJump()`. The player can always leave a place by himself: no pocket holds him without a jump.

**Ask First:** Changing terrain, a site or a route that turns out to depend on climbing a steep slope.

**Never:** Invisible colliders. Rebuilding terrain or sites. Changing the slope limit, `jumpForce` or NPC movement. New
animation clips.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Cliff, jump held | Lands on ground over the limit | Slides down at once, no jump | N/A |
| Edge of a step, a ledge or a crest | Steep contact, walkable ground just beyond the edge | Stands, can jump | N/A |
| Foot of a cliff | Touches flat ground and the face | Stands, can jump | N/A |
| Between two steep faces | Contacts that hold him together | Stands, can jump | N/A |
| Held still while sliding | No progress for a short time | Counts as standing, can jump out | N/A |
| Short steep bump while walking | Steep ground for less than the delay | Walks on, no slide | N/A |
| Input during the slide | Any direction | Sideways steering only, never uphill | N/A |
| Swim, ladder, seat, teleport | Slide in progress | Slide ends | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/Player/PlayerController.cs` -- gravity, jump and the frame's `Move`; receives the contacts
- `Assets/_Game/Scripts/Player/PlayerStateManager.cs` -- `CanJump`, `CanDodge`, `IsAirborne` (coyote time renewed by any ground contact)
- `Assets/_Game/ScriptableObjects/Config/PlayerConfigSO.cs`, `Assets/_Game/Data/Config/PlayerConfig.asset` -- tuning
- `Assets/_Game/Scripts/Player/PlayerAnimationDriver.cs` -- locomotion from the controller's velocity
- `Assets/_Game/Scripts/Player/PlayerFallDamage.cs` -- any grounded frame ends a fall (must stay true while sliding)
- `Assets/Tests/EditMode/PlayerWedgeTests.cs` -- pattern for driving a real controller in EditMode

## Tasks & Acceptance

**Execution:**
- [x] `Scripts/Player/SlopeRules.cs` -- pure rules: walkable normal, slide direction, acceleration, steering -- testable
- [x] `Scripts/Player/SlopeSlide.cs` -- plain class: gathers a move's contacts, looks past edges, keeps the slide state -- keeps `PlayerController` small
- [x] `Scripts/Player/PlayerController.cs` -- feed contacts, slide instead of the ground stick, report to the state manager
- [x] `Scripts/Player/PlayerStateManager.cs` -- `IsSliding` closes `CanJump`, `CanDodge` and `CanExecute`, mutes footsteps
- [x] `PlayerConfigSO` + `PlayerConfig.asset` -- `[Header("Steep slopes")]` values
- [x] `Scripts/Player/PlayerAnimationDriver.cs` -- no running legs during a slide
- [x] `Assets/Tests/EditMode/SlopeRulesTests.cs`, `SlopeSlideTests.cs` -- the matrix above
- [x] Docs: `Editor/World/CLAUDE.md` (Climbability), `Scripts/Player/CLAUDE.md`, `PLAYER_STATES.md`, `Scenes/STARTING_TOWN.md`, `deferred-work.md`

**Acceptance Criteria:**
- Given a player who jumps whenever he can, straight, in zig-zags and sprinting, when he starts at the foot of the southern
  mountain wall near (-50, -350), the east mountain wall, the quarry scarp near z -100 or the goat-track pit face, then he does not get up it.
- Given the fir path, the goat track with its drop, the nine ledges of the Tooth, the cave's slot and chimney ramp, the fort
  ramp, the lake and river banks, and the camp's stairs and roofs, when the player takes them, then they work as before.
- Given any place found where the player gets stuck, or a route that needed a steep climb, when the work ends, then it is listed.

## Spec Change Log

## Design Notes

- **Contact normals lie at edges.** The capsule's round foot on a stair nose gives a steep normal. So a steep contact is checked
  again with a short ray down just past the contact point: walkable ground there means he stands on an edge.
- **Contacts are added up.** Two faces that lean against each other give an upright sum, a corner in a cliff doesn't.
- **Friction comes from the limit:** acceleration = g·(sin a − cos a·tan limit), so just over 45° he creeps and a cliff is nearly a fall.
- The slide stays on until he stands on walkable ground: a bounce off the face gives no jump back through the coyote time.

## Verification

**Manual checks:**
- Held-jump climbs and route walks in StartingTown with a real `CharacterController`, before and after the change.
- Whole EditMode suite passes (4,851 of 4,851 on 2026-12-26); `StartingTown` reopened afterwards.

## Results

- **Climbs:** every standing spot reachable by walking and jumping was searched with the real body. Highest: south wall 7.7 m,
  east wall 9.0 m, pit 34.4 m (the drop's own berm), scarp face near z -100 9.2 m. The same climbs reached y 28 to 68 before.
  The real Player in Play mode (sprint, tapped jump, tapped dodge) gained no standing height on any of them.
- **Routes:** fir path, fort ramp, cave, Tooth, stairs, shores (180 of 180 swim-outs), 986 random NavMesh walks: as before.
  Roofs: 793 of the 796 cells reached before.
- **Goat-track drop:** works (120 of 120 runs reach the pit floor), with one difference: he can no longer stand on the steep
  crest of the berm under it, so he more often slides into the hollow behind it and walks round by its south end.
  The pit's face can't be climbed back any more, so the drop is one-way: he leaves by the cleft door's `InsideLatch` (no key needed).
- **Stuck places:** none in 2,046 drops, 1,245 of them on steep ground.
- **Footholds still work:** boulders are walkable tops. The cave mouth's lead jumps to y 17 (scarp top is walkable anyway); the
  boss's garden is still jumped into from the pit's bank; the north-east corner (320, 270) is a natural 40-44° slope to y 57.

## Suggested Review Order

**The rule**

- Decides standing or sliding after each Move; the heart of the change
  [`SlopeSlide.cs:83`](../../Assets/_Game/Scripts/Player/SlopeSlide.cs#L83)

- Stair noses and ledges give steep normals; a short ray tells them apart
  [`SlopeSlide.cs:73`](../../Assets/_Game/Scripts/Player/SlopeSlide.cs#L73)

- Pure maths: walkable, downhill, friction taken from the limit, sideways steering
  [`SlopeRules.cs:12`](../../Assets/_Game/Scripts/Player/SlopeRules.cs#L12)

**The player's Move**

- The slide replaces walk and ground stick; never leans into the face
  [`PlayerController.cs:327`](../../Assets/_Game/Scripts/Player/PlayerController.cs#L327)

- Rolls count as time off his feet, so chained rolls get no grace
  [`PlayerController.cs:148`](../../Assets/_Game/Scripts/Player/PlayerController.cs#L148)

**The gates**

- Jump, dodge and execution close while sliding
  [`PlayerStateManager.cs:659`](../../Assets/_Game/Scripts/Player/PlayerStateManager.cs#L659)

- The dodge key does nothing in a slide
  [`DodgeController.cs`](../../Assets/_Game/Scripts/Combat/DodgeController.cs)

**Peripherals**

- Five tuning values, validated together
  [`PlayerConfigSO.cs:30`](../../Assets/_Game/ScriptableObjects/Config/PlayerConfigSO.cs#L30)

- Real-body climbs at three frame rates, stairs, ledges, pockets, gates
  [`SlopeSlideTests.cs:114`](../../Assets/Tests/EditMode/SlopeSlideTests.cs#L114)
