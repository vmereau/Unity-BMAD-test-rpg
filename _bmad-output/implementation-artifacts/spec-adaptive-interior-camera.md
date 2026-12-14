---
title: 'Third-person camera that adapts to low ceilings and tight rooms'
type: 'feature'
created: '2026-12-14'
status: 'done'
baseline_commit: '4db3617f'
context:
  - '{project-root}/Assets/_Game/Scripts/Player/CAMERA.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** In low interiors the camera collapses onto the shoulder point and shows only wall (playtest note `docs/Playtest/2026-12-14/011-2-camera-too-close-to-walls-indoors.md`, recorded in the smuggling tunnel). The tunnel ceiling is 2.30 m above the floor, and the rig's shoulder point is at 2.10 m (CameraTarget 1.6 + ShoulderOffset.y 0.5) with a 0.2 m radius. Looking down, the orbit lifts the camera into the ceiling, and `AvoidObstacles` pulls it back along the arm: the arm is 0.06 / 0.03 / 0.02 m at pitch +10 / +20 / +35°. In 3 m rooms the arm stays at about 1.2 m, and a 40° lens then shows only the head.

**Approach:** `CameraController` adapts the rig to the space each frame, from measured geometry (not pitch):
- an upward probe lowers the shoulder height under low ceilings;
- the lens widens when Cinemachine forces the arm shorter than asked;
- the player's model stops rendering when the camera is inside the head.

The collision radius and near clip also get smaller. Measured with shoulder 0 and radius 0.15, the tunnel arm becomes 2.20 / 1.60 / 0.95 m at the same pitches.

## Boundaries & Constraints

**Always:**
- **Ceiling probe:** a sphere cast straight up from `CameraTarget`.
  - Radius = `AvoidObstacles.CameraRadius × 1.05`; layers = `AvoidObstacles.CollisionFilter`; triggers ignored; colliders tagged `AvoidObstacles.IgnoreTag` skipped.
  - The cast reaches the default shoulder height + headroom. No hit = no limit.
- **Shoulder cap** = clamp(clearance − `_ceilingHeadroom` 0.6, `_minShoulderHeight` 0, default shoulder y).
  - It eases asymmetrically: down fast (`_shoulderLowerSpeed`), back up slow (`_shoulderRaiseSpeed`), on unscaled time.
  - While `IsSwimming` its target is the default height. Water is not a collider, so a lowered camera under the quay deck or a pier would go underwater.
- **Final shoulder y** = min(cap, shoulder y after the bow-aim blend). Shoulder x/z, the zoom, the look-up shortening and `MinArmDistance` are unchanged.
- **Tight-space FOV:**
  - The achieved arm is |`CinemachineCamera.State.RawPosition` − hand|; hand from `CinemachineThirdPersonFollow.GetRigPositions`, last frame's value.
  - The widening weight is 0 when the achieved arm ≥ min(`_wideStartArm` 2.0, the requested `CameraDistance`), and 1 at `_wideFullArm` 0.8 or shorter.
  - The weight eases slowly (`_wideEaseSpeed`, unscaled), so it doesn't pulse past posts.
  - FOV = lerp(default, `_wideFieldOfView` 55, weight); then the bow aim lerps from that value to `aimFieldOfView` by `_aimBlend`.
  - One method writes the lens. It writes only when the value changes (at rest = default FOV, untouched).
- **Model hide:**
  - Hide when the final camera position is within `_hideBodyDistance` 0.5 m of `CameraTarget`; show again beyond `_showBodyDistance` 0.65 m (hysteresis).
  - Hide sets `Renderer.forceRenderingOff` on every renderer under a new serialized `_bodyRoot` (the prefab's `Character` child), re-collected each frame while hidden, so equipment spawned meanwhile is hidden too. Collect into a cached list (no allocation).
  - Show clears it on the same set.
- **Prefab:** `AvoidObstacles.CameraRadius` 0.2 → 0.15, lens `NearClipPlane` 0.1 → 0.05. Every other camera value stays.
- Pure rules (shoulder cap, asymmetric ease, widening weight, hide hysteresis) live in `CameraRigMath`, with EditMode tests.

**Ask First:**
- Changing the default `ShoulderOffset`, `CameraDistance`, default FOV, or any `AvoidObstacles` value other than the radius.
- Per-room camera volumes, or a near-first-person mode.

**Never:**
- No `CinemachineDeoccluder` / `CinemachineDecollider` / `CinemachineInputAxisController` / `CinemachinePanTilt`.
- No offset or distance change driven by pitch (the old `FollowOffset` fake).
- Never raise the camera above the default rig.
- The probe never reads character, Harvestable or Water layers.
- No `ShadowsOnly` or `enabled` writes on player renderers: `EquipmentVisuals` owns `enabled` and copies the body's `shadowCastingMode` onto armor.
- No shader work, and no change to impulse forces.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Open air | probe no hit | cap = default 0.5; FOV 40; model shown | N/A |
| Smuggling tunnel | clearance ≈ 0.54 | cap eases to 0 | clamp at min |
| Side room (2.85 m ceiling) | clearance ≈ 1.09 | cap ≈ 0.49 (≈ default) | N/A |
| Door lintel, one step | clearance dips then returns | cap dips fast, rises slowly | asymmetric ease |
| Swimming under the pier | `IsSwimming`, deck above | cap target = default | swim gate |
| Bow aim indoors | aim y 0.3, cap 0 | shoulder y 0; FOV goes to aim FOV | min / lerp |
| User zoom 1.5 m in the open | achieved = requested 1.5 | weight 0, FOV 40 | start arm = min(2.0, requested) |
| Arm forced to 1.0 m | requested 4.5, achieved 1.0 | weight ≈ 0.83 → FOV ≈ 52.5 (eased) | N/A |
| Camera in the head | distance 0.3 | model hidden; shown again at > 0.65 | hysteresis |
| Missing refs | `_bodyRoot` or `_cinemachineCamera` null | that feature skipped, warned once in `Awake` | `GameLog.Warn` |

</frozen-after-approval>

## Code Map

- `Assets/_Game/Scripts/Player/CameraController.cs` -- `ApplyRig` writes shoulder/distance each `LateUpdate`; `UpdateAimBlend` writes the lens only while aiming (to be merged into one lens writer)
- `Assets/_Game/Scripts/Player/CameraRigMath.cs` -- pure rig rules (`BlendRig`, `RigDistanceScale`, `EaseZoom`, `MinArmDistance`)
- `Assets/Tests/EditMode/CameraRigMathTests.cs` -- rig rule tests
- `Assets/_Game/Prefabs/Player/Player.prefab` -- `CinemachineThirdPersonFollow` (radius line ~2280), `CinemachineCamera` lens (`NearClipPlane` ~2214), `CameraController` refs (~609–625), `Character` child
- `Assets/_Game/Scripts/Inventory/EquipmentVisuals.cs:474,511` -- toggles body `enabled`, copies `shadowCastingMode` onto armor (why the hide uses `forceRenderingOff`)
- `Library/PackageCache/com.unity.cinemachine@*/Runtime/Components/CinemachineThirdPersonFollow.cs` -- `ResolveCollisions`: the camera is pulled back along the hand→camera arm (read only)
- `Assets/_Game/Scripts/Player/CAMERA.md`, `Assets/_Game/Prefabs/Player/CLAUDE.md` -- docs to update

## Tasks & Acceptance

**Execution:**
- [x] `Assets/_Game/Scripts/Player/CameraRigMath.cs` -- add `CeilingShoulderCap`, `EaseAsymmetric`, `TightSpaceWeight`, `NextBodyHidden` -- pure, testable rules
- [x] `Assets/Tests/EditMode/CameraRigMathTests.cs` -- cover every matrix row that is a pure rule (no hit, clamp, asymmetric ease without overshoot, zoom-start rule, weight bounds, hysteresis both ways)
- [x] `Assets/_Game/Scripts/Player/CameraController.cs` -- ceiling probe + cap (swim gate) in `ApplyRig`; single lens writer combining tight FOV and aim FOV; body hide with `_bodyRoot`; new serialized fields with tooltips and the defaults above
- [x] `Assets/_Game/Prefabs/Player/Player.prefab` -- radius 0.15, near clip 0.05, wire `_bodyRoot` = `Character` (through Unity, not raw YAML)
- [x] `Assets/_Game/Scripts/Player/CAMERA.md`, `Assets/_Game/Prefabs/Player/CLAUDE.md` -- document the adaptive rig, the swim gate, `forceRenderingOff` ownership and the measured interior table
- [x] `docs/Playtest/2026-12-14/011-2-camera-too-close-to-walls-indoors.md` -- `status: done` once shipped

**Acceptance Criteria:**
- Given the player in the smuggling tunnel at (34.9, −1.7, 54.3), when looking 20° down, then the camera stays ≥ 1 m behind the shoulder and the player is in frame.
- Given the open camp, when playing as before, then shoulder, arm and FOV equal today's values (no visible change outdoors).
- Given a compile, when EditMode tests run, then all `CameraRigMathTests` pass and the console has no `error CS`.

## Design Notes

The probe caps a height and never moves the camera itself. Cinemachine's own collision still places it, so the two past bugs stay closed: Decollider lifting the camera onto wall tops, and Deoccluder zooming on one-frame occluders.

The headroom (0.6 m) is the room left above the hand for the downward-look orbit. In the tunnel, a cap of exactly "hand touching the ceiling" (0.3) still gave 0.52 m at a 35° downward look; the cap of 0 gave 0.95 m.

`forceRenderingOff` also drops the model's shadow while hidden. That is accepted: the camera is inside the head at that point.

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode filter `CameraRigMathTests` -- expected: all pass; then `read_console` shows no `error CS`

**Manual checks (if no CLI):**
- Play (StartingTown), walk the smuggling tunnel, the cellar side room, the gang basement and Hut15: the player stays in frame, with no shoulder pop under the side room's tunnel lintel.
- Swim under the quay deck: the camera never goes underwater.
- Outdoors, the camera is unchanged.

## Suggested Review Order

**Low-ceiling shoulder cap**

- Entry point: per-frame order; cap before ApplyRig, tight-space measure from last frame's pose.
  [`CameraController.cs:186`](../../Assets/_Game/Scripts/Player/CameraController.cs#L186)

- Cap target: swim gate, never lowered mid-air, snap on warp, fast rise into water.
  [`CameraController.cs:270`](../../Assets/_Game/Scripts/Player/CameraController.cs#L270)

- Upward probe uses Cinemachine's own sphere cast, so overlaps resolve like the rig's.
  [`CameraController.cs:292`](../../Assets/_Game/Scripts/Player/CameraController.cs#L292)

- The cap only ever lowers: min with the aim-blended shoulder.
  [`CameraController.cs:418`](../../Assets/_Game/Scripts/Player/CameraController.cs#L418)

- Pure rule: clearance minus headroom, clamped, default when no ceiling.
  [`CameraRigMath.cs:71`](../../Assets/_Game/Scripts/Player/CameraRigMath.cs#L71)

**Tight-space lens**

- Widens only while the rig reports an obstacle; skips invalid / warped frames.
  [`CameraController.cs:307`](../../Assets/_Game/Scripts/Player/CameraController.cs#L307)

- Single lens writer: tight FOV, then bow aim FOV on top; writes only on change.
  [`CameraController.cs:329`](../../Assets/_Game/Scripts/Player/CameraController.cs#L329)

- Weight rule: 0 at the asked arm, 1 at 0.8 m or when a short asked arm is forced shorter.
  [`CameraRigMath.cs:91`](../../Assets/_Game/Scripts/Player/CameraRigMath.cs#L91)

**Player model hide**

- Decided after the Brain moved the camera (no one-frame peek); unhides when not live.
  [`CameraController.cs:345`](../../Assets/_Game/Scripts/Player/CameraController.cs#L345)

- forceRenderingOff only, re-collected each frame while hidden (equipment spawned meanwhile).
  [`CameraController.cs:359`](../../Assets/_Game/Scripts/Player/CameraController.cs#L359)

- Disable gives back the prefab shoulder height and FOV.
  [`CameraController.cs:369`](../../Assets/_Game/Scripts/Player/CameraController.cs#L369)

**Peripherals**

- Prefab: radius 0.15, near clip 0.05, body root wired to Character.
  [`Player.prefab:2278`](../../Assets/_Game/Prefabs/Player/Player.prefab#L2278)

- Tests for cap, asymmetric ease, widening weight, hysteresis.
  [`CameraRigMathTests.cs:152`](../../Assets/Tests/EditMode/CameraRigMathTests.cs#L152)

- Doc of the adaptive rig, its gates and the measured interiors.
  [`CAMERA.md:44`](../../Assets/_Game/Scripts/Player/CAMERA.md#L44)
