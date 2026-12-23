---
title: 'Walk up to doors and seats, doors open away from the player'
type: 'feature'
created: '2026-12-23'
status: 'done'
baseline_commit: 'cedbf5e7'
context:
  - '{project-root}/Assets/_Game/Scripts/World/INTERACTION.md'
  - '{project-root}/Assets/_Game/Scripts/Player/PLAYER_STATES.md'
  - '{project-root}/Assets/_Game/Art/Characters/Humanoids/Controllers/CLAUDE.md'
  - '{project-root}/_bmad-output/project-context.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A door always swings the same way, often into the player's face, and opens by itself from two metres away. Sitting down teleports the player onto the seat (playtest 2026-12-23, notes 6, 7, 9).

**Approach:** As with ladders: on use, the player walks to the spot, turns, and then a clip plays. He pushes the door and it swings away from him; he lowers himself onto the seat. One shared walk-up serves ladders, doors and seats.

## Boundaries & Constraints

**Always:** Any action cancels the walk and happens the same frame. Doors swing away from whoever opens them, NPCs included. A door whose other side is built shut (nets, a wall, a tunnel) keeps its one way. Where no short walk exists, the door still opens and the seat still works, as today. The lock is checked at the press: a refused door causes no walk.

**Ask First:** A walk-up for containers, beds or pickups.

**Never:** New input action. Root motion. Changing how NPCs path through doors. A clip for closing a door or for standing up.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Open from either side | E on a closed door | Walks in front of it, reaches, leaf swings away from him | N/A |
| Close | E on an open door | Closes at once, no walk | N/A |
| Locked, no key or pick | E | Toast at once, no walk | N/A |
| Locked, key or pick | E | Unlocks as today, then the walk and the push | N/A |
| Latch | Lift the latch from inside | Opens away from him | N/A |
| Someone opens it first | NPC during the walk | Walk stops, door stays open | N/A |
| Hit during the reach | Damage, knockout | Clip stops; the door opens only if the hand had reached it | N/A |
| Sit | E, 2 m from a stool | Walks to its approach, turns his back, sits | N/A |
| Seat taken on the way | NPC sits first | Walk stops | Info log |
| Save with a door swung the other way | Load | Same side as saved; an old save opens the authored way | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/World/DoorInteractable.cs` -- `ToggleOpen`, `PoseFor`; `DoorSystem.cs` -- player-side resolver
- `Assets/_Game/Scripts/World/NpcDoorUser.cs`, `DoorLatch.cs`, `SaveableObject.cs`, `Scripts/Core/Save/SaveData.cs`
- `Assets/_Game/Scripts/World/Ladders/LadderApproach.cs`, `Scripts/Player/PlayerClimbing.cs` -- the walk to generalise
- `Assets/_Game/Scripts/Player/PlayerSeating.cs`, `Scripts/World/Seat.cs` (`Approach` faces away from the seat)
- `Assets/_Game/Scripts/Core/Animations/HumanoidAnimationBridge.cs` -- `PlayActivity`
- `Assets/_Game/Editor/Characters/ActivityClipBuilder.cs`; clip `Activities/Transitions/sit stand to sit.fbx`

## Tasks & Acceptance

**Execution:**
- [x] `DoorInteractable.cs`, `SaveData.cs`, `SaveableObject.cs` -- swing side from the opener's position, `_swingsBothWays`, saved side
- [x] `NpcDoorUser.cs`, `DoorLatch.cs`, `DoorSystem.cs` -- pass who opens
- [x] `Scripts/World/WalkUp.cs`, `Scripts/Player/PlayerWalkUp.cs`, `WalkUpConfigSO` -- the ladder's walk made general; `PlayerClimbing` moves onto it
- [x] `Scripts/Player/PlayerDoorOpening.cs` -- walk, clip, push at the contact time
- [x] `PlayerSeating.cs` -- walk, sit-down clip with the body eased onto the anchor
- [x] Door clip (Mixamo, trimmed and fitted in Blender) + builder states `Activity_open door`, `Activity_stand to sit`, both one-shot
- [x] One-way doors in `StartingTown` and their builders: the fort's two, the cellar end of the tunnel, the hidden door
- [x] `Assets/Tests/EditMode/` -- swing side, saved side, walk steps, contact time
- [x] Docs and playtest notes 6, 7, 9 -- `done`

**Acceptance Criteria:**
- Given each of the 16 doors of `StartingTown`, when it is opened from each side, then the leaf ends away from the opener, except the one-way ones.
- Given the reach, when the hand is at its furthest, then it is within 10 cm of the leaf and the leaf starts to move.
- Given a stool, a bench and a table bench, when the player sits, then the body never moves faster than the walk speed.

## Spec Change Log

- 2026-12-23, measured in Play: he stops 0.45-0.55 m from the leaf (his capsule), the hand 6 and 9 cm from its surface at the push.
- 2026-12-23: four of 156 seats have no floor within 0.5 m of their approach: there he slides onto the seat, as before.
- 2026-12-23, review: six findings, all fixed. The E that stops the walk to an owned door raised a second theft; the key that stood
  him up from a seat also jumped or used something; a door an NPC opened during the walk shut again; E at the end of the push
  closed the door; a move key held from the walk stood him up at once; one frame without a drive before the push.

## Design Notes

Side test: `sign(dot(cross(up, leaf), opener − leaf middle))`, with the leaf in its closed pose, so mirrored and rotated doors need no data. The walk ends about 0.55 m in front of the leaf, toward the handle side.

## Verification

**Commands:**
- Unity EditMode tests -- expected: all pass, ladder tests included

**Manual checks (if no CLI):**
- Play: boss's house door from both sides, a tavern room, the smoke den, a locked door with a key; sit on a stool, a log, a bench; cancel with move, jump and E

## Suggested Review Order

- The shared walk, and everything that ends it
  [`PlayerWalkUp.cs`](../../Assets/_Game/Scripts/Player/PlayerWalkUp.cs)
- Walk, clip, push
  [`PlayerDoorOpening.cs`](../../Assets/_Game/Scripts/Player/PlayerDoorOpening.cs)
- Which way a leaf turns
  [`DoorSwing.cs`](../../Assets/_Game/Scripts/World/DoorSwing.cs)
- Swing side in the door and its save
  [`DoorInteractable.cs`](../../Assets/_Game/Scripts/World/DoorInteractable.cs)
- Sitting down
  [`PlayerSeating.cs`](../../Assets/_Game/Scripts/Player/PlayerSeating.cs)
- A press that only stops the walk is no theft
  [`InteractionSystem.cs`](../../Assets/_Game/Scripts/World/InteractionSystem.cs)
