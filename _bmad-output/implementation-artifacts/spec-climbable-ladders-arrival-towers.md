---
title: 'Climbable ladders and enterable arrival towers'
type: 'feature'
created: '2026-12-21'
status: 'done'
baseline_commit: 'a67da46c7eccdf968e8b9865a1b0b0033d9f7b68'
context:
  - '{project-root}/_bmad-output/project-context.md'
  - '{project-root}/Assets/_Game/Prefabs/World/CampGates/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/Player/PLAYER_STATES.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The game has no ladders, and the arrival gate's towers are solid blocks. Their decks (6.0 m) sit below the palisade tips beside them (8.1–9.0 m), and the first palisade panel of each line runs through the tower.

**Approach:** Add a reusable `Ladder` the player climbs by hand and NPCs path over (routines, chases). Rebuild both arrival towers hollow, wider and taller, with a doorway, a ladder inside and a hatch onto the deck; the gangway links the two decks. Climb clips come from Mixamo.

## Boundaries & Constraints

**Always:**
- Player: E mounts from the foot or the top; W/S climbs; the top steps off onto the deck and the foot onto the floor by itself; Jump or Dodge lets go. The camera stays free. The weapon is put away and a torch hidden while climbing. A stagger, knockout, death or story hold lets go.
- NPCs: a ladder is an ordinary path link for humanoid NPCs, so any routine spot, chase, theft pursuit or search can cross one. Monsters never use ladders.
- Climbers share a ladder in one direction with a gap between them and never pass each other. An NPC does not step on against a climber coming the other way, and one blocked by the player goes back.
- An NPC neither attacks, blocks, drinks nor turns to talk on a ladder; a climbing target is chased to the ladder end it is heading for.
- The 5.4 m opening, both leaves, the gangway and the guards' foot posts stay usable. Towers stay generated (Blender script → prefab); every visible wall has its collider and no collider is unseen.
- Ladder numbers live in config assets; decisions in a pure `LadderRules`, tested.

**Ask First:** any other gate or site gaining a ladder; a clip needing payment; moving a hut, the notice post by more than 2 m, or an escort lane.

**Never:** fighting or shooting from a ladder; ladder stamina cost; monster climbing; saving a mid-climb pose (a save records a ladder end).

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Climb up | E at foot, hold W | Mount, climb in step with the rungs, step onto deck | N/A |
| Climb down | E at hatch, hold S | Turn, mount from the top, step off at the foot | N/A |
| Let go | Jump mid-ladder | Falls by normal gravity and fall damage | N/A |
| Refused | Fighting, busy, airborne, or ladder blocked near that end | No mount; prompt disabled when blocked | Logged reason |
| Chased up | Hostile NPC, player climbs | NPC paths to the foot, follows with a gap, fights on the deck | Link missing: NPC waits below, one warning |
| Head-on | NPC climbing, player mounts opposite end | NPC goes back to where it started | N/A |
| NPC hit | NPC staggered, knocked out or killed on ladder | Drops to the foot, then its reaction or ragdoll | Agent warped to nearest end if off the mesh |
| Region unload / load | Ladder destroyed under the player | Released, gravity back, state cleared | Never stuck in climb state |

</frozen-after-approval>

## Code Map

- `Scripts/World/Seat.cs`, `Scripts/Player/PlayerSeating.cs`, `GameEventSO_SeatRequest.cs` -- request-event pattern to copy
- `Scripts/World/DoorNavLink.cs`, `NpcDoorUser.cs`, `DoorNavAreas.cs`, `ProjectSettings/NavMeshAreas.asset` -- link pattern; `NpcDoorUser` crosses every link today and owns the area mask; area 13 is free
- `Scripts/Player/PlayerStateManager.cs`, `PlayerController.cs`, `PlayerAnimationDriver.cs`, `PlayerSaveAdapter.cs`, `Combat/DodgeController.cs`, `Inventory/ActionBarSystem.cs`, `World/InteractionSystem.cs`, `UI/.../UIScreenManager.cs` -- every gate that reads `IsSeated`
- `Scripts/AI/EntityBrain.cs` (chase `SetDestination` calls, rest hold), `EntityCombatTactics.cs`, `Core/Animations/*` -- chase target and hold on the link
- `Editor/Characters/ActivityClipBuilder.cs`, `Humanoid_Template.controller` -- builder pattern for the climb states
- `Art/Environment/Camp/models/camp gates/Source~/build_camp_gates.py` `arrival()`, `Editor/World/CampGatesBuilder.cs`, `GuardPostBuilder.BuildPiece` -- towers, parts file, prefab
- `Editor/World/Area1BlockoutBuilder.cs` `BuildPalisade` -- clips panels at the warehouse; clip at the towers the same way
- `Tests/EditMode/CampGatesPrefabTests.cs` -- "every gate mesh is Not Walkable" and guard-spot contract

## Tasks & Acceptance

**Execution:**
- [x] `Art/Characters/Humanoids/Animations/Climbing/`, `Editor/Characters/ClimbClipBuilder.cs`, controller, bridge -- Mixamo climb loop (+ top exit), `Climb` Base states driven by a signed climb speed measured from the clip's travel
- [x] `Scripts/World/LadderRules.cs`, `Ladder.cs`, request event, `LadderConfigSO` -- geometry, climber list, prompts, NavMesh link in area `Ladder` (13)
- [x] `Scripts/Player/PlayerClimbing.cs` + the gates above -- `IsClimbing` state
- [x] `Scripts/World/NpcLadderUser.cs`, `NpcDoorUser.cs`, `Entity_base` / `NPC_base Variant` prefabs -- NPC crossing; monsters lose the area
- [x] `Scripts/AI/EntityBrain*.cs`, `EntityCombatTactics.cs`, drivers -- hold on the ladder, chase point of a climbing target
- [x] `build_camp_gates.py`, `CampGatesBuilder.cs`, `Area1BlockoutBuilder.cs`, `StartingTown.unity` -- levelled ground, new towers, clipped panels, rebake, repaint, moved spots
- [x] `StartingTown.unity` -- the two arrival guards take turns on a tower at night (Left 20–02, Right 02–08), at the foot otherwise
- [x] `Tests/EditMode/LadderRulesTests.cs`, `CampGatesPrefabTests.cs`, a climb-state test -- matrix rules, hollow towers, ladder clear of solids
- [x] Folder `CLAUDE.md` files, `STARTING_TOWN.md`, `GATES_CONCEPTS.md`, `spatial.json` -- record the system and the new heights

**Acceptance Criteria:**
- Given StartingTown in Play, when the player enters either tower and climbs, then he reaches the deck, crosses the gangway and climbs down the other tower without a jump or a stuck camera.
- Given the clock passes 20:00, when the Left guard's block changes, then he walks in, climbs, stands watch on the deck, and comes back down at 02:00.
- Given the new towers seen from the road and the camp, then no palisade log crosses a tower and the deck rail stands above the tips beside it.
- Given an NPC and the player on one ladder, then neither overlaps the other nor hangs in the air when interrupted.

## Design Notes

- Tower: half side 1.25 → 1.7 m, inner face kept at z ±2.715 so the road stays as wide; deck 6.0 → 8.2 m (breastwork top 9.35 over 9.0 m tips); climbs of about 7.8 m (south) and 8.8 m (north). Doorway on the camp face.
- The ground falls 1.5–3 m across a footprint, and one terrain cell is 0.98 m: level the cells under each tower to the doorway's height; the log walls retain the bank.

## Verification

**Commands:**
- Unity console after compile -- expected: 0 `error CS`
- EditMode tests: `LadderRulesTests`, `CampGatesPrefabTests`, `PalisadeMeshTests`, controller tests, then the whole EditMode suite -- expected: all pass
- `python3 Tools/World/area_views.py check` -- expected: no new failure

**Manual checks (if no CLI):**
- Play StartingTown: matrix rows by script and screenshots of both towers, the climb pose, the night watch and a chase up the ladder

## Suggested Review Order

**One ladder, any climber**

- A ladder is a component; it builds its own NavMesh link
  [`Ladder.cs:125`](../../Assets/_Game/Scripts/World/Ladders/Ladder.cs#L125)

- Pure rules: spacing, who may get on, who backs down
  [`LadderRules.cs:104`](../../Assets/_Game/Scripts/World/Ladders/LadderRules.cs#L104)

- One climb from end to end, shared by player and NPCs
  [`LadderClimb.cs:72`](../../Assets/_Game/Scripts/World/Ladders/LadderClimb.cs#L72)

**The player**

- Getting on: refusals, controller off, hands free
  [`PlayerClimbing.cs:99`](../../Assets/_Game/Scripts/Player/PlayerClimbing.cs#L99)

- Letting go: refreshes the grounded flag, pushes off a climber below
  [`PlayerClimbing.cs:173`](../../Assets/_Game/Scripts/Player/PlayerClimbing.cs#L173)

**NPCs**

- Queue, climb, give way, fall
  [`NpcLadderUser.cs:126`](../../Assets/_Game/Scripts/World/Ladders/NpcLadderUser.cs#L126)

- Every chase goes through this, or it runs outside the fence
  [`Ladder.cs:213`](../../Assets/_Game/Scripts/World/Ladders/Ladder.cs#L213)

- Standing aside, for states that set their goal once
  [`EntityBrain.cs:770`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L770)

**The towers**

- Hollow tower: walls with loopholes, hatch, ladder, roof
  [`build_camp_gates.py:449`](../../Assets/_Game/Art/Environment/Camp/models/camp%20gates/Source~/build_camp_gates.py#L449)

- Puts the ladders in the prefab
  [`CampGatesBuilder.cs:44`](../../Assets/_Game/Editor/World/CampGatesBuilder.cs#L44)

- Levels the ground under both towers
  [`Area1TerrainMath.cs:47`](../../Assets/_Game/Editor/World/Area1TerrainMath.cs#L47)

**Peripherals**

- Every tunable
  [`LadderConfigSO.cs:11`](../../Assets/_Game/ScriptableObjects/Config/LadderConfigSO.cs#L11)

- Climb clips and Animator states
  [`ClimbClipBuilder.cs:22`](../../Assets/_Game/Editor/Characters/ClimbClipBuilder.cs#L22)

- Rules, climbs, chasing, letting go
  [`LadderRulesTests.cs:17`](../../Assets/Tests/EditMode/LadderRulesTests.cs#L17)

- Tower size, interior and ladders in the prefab
  [`CampGatesPrefabTests.cs:105`](../../Assets/Tests/EditMode/CampGatesPrefabTests.cs#L105)
