# Camera — CameraController + Cinemachine 3.x OTS rig

> Read when touching `CameraController`, `CameraRigMath`, `DialogueCamera` or the `CinemachineCamera` setup on the Player prefab.

---

## Cinemachine 3.x — Over-the-Shoulder Setup

The project uses `com.unity.cinemachine` **6.6.0** (`Packages/manifest.json`) — the Cinemachine 3.x API, namespace `Unity.Cinemachine`.
Assembly reference in `Game.asmdef`: `"Unity.Cinemachine"`.
Components are sibling MonoBehaviours on the `CinemachineCamera` GameObject — not nested pipeline stages.

Working OTS configuration (spec-third-person-camera-spring-arm):
- **Body:** `CinemachineThirdPersonFollow` — a real orbit + spring arm around `CameraTarget` (pitch+yaw):
  shoulder = target + yaw-heading × `ShoulderOffset (0.3, 0.5, 0)`, camera = shoulder − targetForward ×
  `CameraDistance 4.5`, `CameraSide 1`, `VerticalArmLength 0`, `Damping (0.1, 0.25, 0.15)`.
  - **Collision = its `AvoidObstacles` only:** `CollisionFilter` = **Default + Interactable** (257 — closed doors and
    containers have solid Interactable colliders), `IgnoreTag Player`, radius 0.15 (lens near clip 0.05, so the lens
    never shows the inside of a log), `DampingIntoCollision 0` (instant
    pull-in, never clips), `DampingFromCollision 0.5` (slow ease-out). Characters, Harvestable, Water never move the
    camera. Small props still block, but only when they sit on the pivot→camera arm (by design).
  - The orbit puts the camera metres behind the player, so anything that measures a distance along the camera ray
    must measure it from the player (`InteractionSystem._reachOrigin`, `Scripts/World/INTERACTION.md` → InteractionSystem).
  - **Never add `CinemachineDeoccluder` / `CinemachineDecollider`.** The Deoccluder zoomed in on any one-frame
    occluder (NPCs, pickups); the Decollider's Terrain Resolution casts *down from 10 m above the camera* and lifts it
    onto any Default collider (wall tops, roofs) — the old "camera slides upward near walls" bug.
  - Don't fake an orbit with pitch-driven `FollowOffset` changes (the old `CinemachineFollow` +
    `LockToTargetWithWorldUp` setup did, with `_lookDownHeightRise` / `_lookDownZoomIn`) — it felt like the camera
    sliding away from the player indoors.
- **`CameraController` rig writes** (every `LateUpdate`, pure rules in `CameraRigMath` + `CameraRigMathTests`):
  the **mouse-wheel zoom** sets the base arm first — `_input.UI.ScrollWheel` (forward = closer) steps a target by
  `_zoomStep` 0.5 m between `_zoomMinDistance` 1.5 and `_zoomMaxDistance` 6 (starts at the prefab `CameraDistance`),
  the wheel clamped to one notch per frame (±1 and ±120 per notch give the same step), and the arm eases to it
  (`_zoomEaseSpeed`, unscaled). The wheel is ignored while the cursor is unlocked (menus scroll) and while
  `_aimBlend > 0`; the zoom is not saved. Then bow aim lerps shoulder / zoomed distance to
  `CombatConfigSO.aimFollowOffset` (x, y = shoulder, −z = distance, floored at `MinArmDistance`); then the distance
  × `RigDistanceScale` (look-up shortening: 1 at level / looking down → `_lookUpDistanceScale` 0.5 at `_pitchMin`,
  faded out by the aim blend so the short aim arm isn't halved again), floored again at `MinArmDistance`.
  While swimming the upward pitch limit eases to `_swimPitchMin` (−5° ≈ 0.25 m above the surface at the 4.5 m arm,
  ≈ 0.13 m at the 6 m zoom max; Water isn't a collider, so this limit is the only thing keeping the camera dry) at
  `_swimPitchEaseSpeed`, pushing `_pitch` up with it every frame (menus open too). Base shoulder / distance are read
  from the component in `Awake` (the prefab `CameraDistance` is only the zoom's starting arm) — tune them on the
  prefab; play-mode edits on the component are overwritten each frame.
- **Tight interiors (spec-adaptive-interior-camera)** — `CameraController` adapts to measured geometry, never to pitch:
  - **Why:** `AvoidObstacles` pulls the camera back *along the hand→camera arm*. Under a ceiling just above the hand
    (smuggling tunnel: 2.30 m over a 2.10 m hand), any look-down orbit hits it and the arm collapses onto the hand
    (0.02 m, player out of frame).
  - **Ceiling cap:** a sphere cast up from `CameraTarget` (radius `CameraRadius × 1.05`, the rig's own filter and
    `IgnoreTag`, via `RuntimeUtility.SphereCastIgnoreTag`, reach default shoulder + `_ceilingHeadroom` 0.6) caps the
    shoulder height at clearance − headroom, clamped [`_minShoulderHeight` 0, default] (`CameraRigMath.CeilingShoulderCap`),
    eased down fast / up slow (`EaseAsymmetric` 12 / 3) and snapped on a warp. Applied as `min(cap, shoulder y)` after
    the bow aim blend. **Off while swimming** (Water isn't a collider: a lowered camera under a deck would go underwater),
    rising at the fast speed then. **Never lowered while `IsAirborne`** (a jump lifts `CameraTarget` towards an ordinary
    ceiling). Known limit: the probe only looks above the head, not along the arm (`deferred-work.md`).
  - **Pivot under a low roof (spec-wolf-den-interior):** the hand `CameraTarget` stands above a crouched player's roof, inside
    the rock. `UpdatePivotHeight` probes up from the player (`_pivotProbeRadius` 0.35) while `PlayerCrouchBody.IsShort` and
    lowers the target to the roof − `_pivotRoofGap` 0.05, never under `_minPivotHeight` 0.8 (`CameraRigMath.PivotHeight`),
    before the ceiling cap reads it. In the open the height is the prefab's.
  - **Tight-space FOV:** achieved arm = last frame's `CinemachineCamera.State.RawPosition` to the collided hand
    (`GetRigPositions`) vs the `CameraDistance` asked; `TightSpaceWeight` (0 at ≥ min(2.0, asked), 1 at ≤ 0.8; a close
    arm the player asked for and got never widens) eases (2) the lens 40° → `_wideFieldOfView` 55°. Measured **only while
    `CurrentObstacle != null`** (the rig's own damping and collision ease-out also shorten the arm: the lens breathed
    without it) and only once `PreviousStateIsValid` (first frame's State is the default); a warp skips a frame and then
    takes the weight without easing. `UpdateLens` is the **single lens writer** (tight FOV, then the aim FOV on top by
    `_aimBlend`) and writes only on change. `OnDisable` gives back the prefab shoulder height and FOV.
  - **Model hide** (decided in `CinemachineCore.CameraUpdatedEvent`, after the Brain placed the camera this frame — from
    `LateUpdate` it read last frame's pose and the head showed for a frame when the arm snapped in; shown again while
    the rig camera is not live): camera within 0.5 m of `CameraTarget` → every renderer under `_bodyRoot` (`Character`) gets
    `forceRenderingOff` (re-applied each frame while hidden, so equipment spawned meanwhile hides too); shown again
    beyond 0.65 m, and on `OnDisable`. Only `forceRenderingOff`: `EquipmentVisuals` owns `Renderer.enabled` and copies
    the body's `shadowCastingMode` onto armor.
  - Measured (head height walls / ceiling above the floor / arm): tunnel 1.5 m wide / 2.30 / 1.6 m at a 20° look-down
    (was 0.03); side room 1.95 × 3.45 m / 2.85; gang basement / 2.45; Hut15 3 × 3 m / 3.33 / 1.2 (lens ≈ 50°);
    cookhouse kitchen / 4.07; main cellar / 4.25. Recorded spots: `docs/Playtest/2026-12-14/011-2-*.md`.
- **Teleports:** `CameraController.DetectWarp` calls `CinemachineCore.OnTargetObjectWarped` when `CameraTarget` jumps
  more than `_warpDistance` (3 m) in a frame — otherwise the rig damping sweeps the camera across the map after a
  load / spawn / story teleport. Teleport code doesn't need to notify the camera.
- **Hit impulse:** `CinemachineImpulseListener` on the `Virtual Camera` (ApplyAfter Noise, channel 1, gain 1,
  **`UseCameraSpace` off** — the kick direction is world space, attacker → victim; no secondary reaction). The source is a
  `CinemachineImpulseSource` on the Player root (Uniform, Bump; duration and force set per hit by `CombatImpactFeedback`
  from `HitStopConfigSO`, `Scripts/Combat/CLAUDE.md` → Hit-stop). It runs after the rig and `AvoidObstacles`, so a big
  force can push the camera into a wall for a frame — keep forces small.
- **Aim:** `CinemachineRotateWithFollowTarget` — inherits `CameraTarget` world rotation directly
  (`CinemachineSameAsFollowTarget` is **deprecated** in the 3.x API — do not use it)
- **Do NOT use** `CinemachineRotationComposer` for OTS — it aim-corrects toward a world point
  and cancels the vertical pitch driven by `CameraController`
- **Do NOT add** `CinemachineInputAxisController` or `CinemachinePanTilt` — dual input causes
  rotation fighting with `CameraController`

`CameraController.cs` owns all mouse input and writes to `CameraTarget.rotation`.
Cinemachine reads `CameraTarget` passively — it never takes direct input.
Player settings (Options → Game, `CameraSettings`): `RotateCamera` multiplies its `_mouseSensitivity` by
`CameraSettings.Sensitivity` (0.25–2, default 1) and flips the look Y when `InvertY` is on. Tune feel on the serialized
field; the setting stays a multiplier around 1.

---

## Dialogue camera (spec-dialogue-staging-camera-and-facing)

While `DialogueStage.IsStaged` (`Scripts/World/DIALOGUE_SYSTEM.md` → Staging), `DialogueCamera` (Player root) frames the
speaker with a second `CinemachineCamera`, the `Dialogue Camera` child: no Follow, LookAt or procedural component, its
transform **is** the pose. It is only enabled while framing (priority 10) and the Brain blends (default blend 0.6 s).

- **Framing:** right shoulder → left shoulder → close shot between the two (`DialogueFramingMath.PickOrder`). Valid = the arm
  from `CameraTarget` is long enough and the lens sees the Head bone, tested with **this rig's** `CollisionFilter`, radius and
  `IgnoreTag` (the speaker's own colliders never block the line of sight, though they can shorten the arm). Re-picked only after the view stayed blocked for `blockedRepickTime`.
  The rotation puts the face at (`faceScreenX`, `faceScreenFromTop`); the lens keeps `visibleHeight` metres at the face, clamped
  to the FOV limits (a speaker across the arrival square, 13 m off, sits at the 18° minimum and shows full length).
- **No valid framing, or swimming:** the third-person camera stays and only its **yaw** eases to the NPC. The pitch is left alone.
- **Update order:** `DialogueCamera` (−10) → `CameraController` (0) → `CinemachineBrain` (100), all in `LateUpdate`, so the
  pose is never a frame late.
- `CameraController.HoldForDialogue` rewrites the held rotation every frame while staged (the turning player would drag
  `CameraTarget`), and takes the NPC's yaw once the dialogue camera is fully live: the view comes back facing the NPC. A talk
  closed during the 0.6 s blend in returns to the old view: easing the yaw during that blend made the picture jolt (tried).
- **Blend hint Freeze When Blending Out** on the Dialogue Camera is required: it is a child of the Player and Cinemachine keeps
  reading a disabled outgoing camera, so without it the view swings with the player who runs off after a talk.
- A conversation opened while the view still blends back from the last one is framed once that blend is over (no jump).
- The Brain ignores the time scale while staged: a trade opened mid-blend with "Pause while menus are open" on would freeze it.
- **Death cuts:** `DialogueStage.EndedWithCut` sets the Brain's default blend to Cut for one update, then puts it back.
- Tuning: `Data/Config/DialogueStagingConfig.asset` (live in play mode). Rules: `DialogueFramingMathTests`.
- Measured at 1920×1080, face centre at y 378: band top at y 648 with six options and a one-line prompt, 616 with a
  two-line prompt.

---

## Angle math (CameraController)

- Normalize accumulated yaw with `_yaw %= 360f`; read pitch from `eulerAngles.x` through `Mathf.DeltaAngle(0f, x)` before clamping (both already in `CameraController`).

---

## Cursor Lock in CameraController

Escape unlocks via `_input.UI.Cancel.WasPressedThisFrame()`, left-click re-locks via
`_input.UI.Click.WasPressedThisFrame()` — the Player map has no Cancel action, so `CameraController` enables /
disables the **UI** map alongside the Player map. Full action list: `Assets/_Game/CLAUDE.md`.
