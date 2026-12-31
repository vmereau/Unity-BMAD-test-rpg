using System.Collections.Generic;
using Unity.Cinemachine;
using Game.Combat;
using Game.Core;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Reads mouse Look input and drives the CameraTarget pivot rotation (yaw + pitch).
    /// Cinemachine (CinemachineThirdPersonFollow) orbits the camera around CameraTarget and owns
    /// obstacle collision. This script does NOT move the camera directly: it only sets the rig
    /// shoulder offset and arm distance (mouse-wheel zoom, look-up shortening, bow aim, low-ceiling shoulder cap),
    /// the lens FOV (bow aim, tight-space widening) and hides the player model when the camera is in the head.
    /// Cursor is locked on start; Escape unlocks, left-click re-locks.
    /// </summary>
    public class CameraController : MonoBehaviour
    {
        private const string TAG = "[Camera]";

        [SerializeField] private Transform _cameraTarget;
        [SerializeField] private float _mouseSensitivity = 1f;
        [SerializeField] private float _pitchMin = -70f;
        [SerializeField] private float _pitchMax = 70f;
        [Tooltip("Arm distance multiplier at full look-up (pitch = Pitch Min). 1 = constant distance.")]
        [SerializeField, Range(0.1f, 1f)] private float _lookUpDistanceScale = 0.5f;
        [Tooltip("Most upward pitch allowed while swimming, so the camera stays above the water surface " +
                 "(-5° keeps a 4.5 m arm ≈ 0.25 m above it at swimFloatDepth 1.45, the 6 m zoom max ≈ 0.13 m).")]
        [SerializeField, Range(-70f, 0f)] private float _swimPitchMin = -5f;
        [Tooltip("Degrees per second the pitch limit eases to / from the swim limit (no snap on entering water).")]
        [SerializeField, Min(1f)] private float _swimPitchEaseSpeed = 180f;
        [Tooltip("A CameraTarget jump longer than this in one frame (teleport, load, spawn) warps the camera " +
                 "instead of letting the rig damping sweep it across the distance.")]
        [SerializeField, Min(0.5f)] private float _warpDistance = 3f;
        [Header("Mouse-wheel zoom")]
        [Tooltip("Closest arm the wheel can reach (close over the shoulder). Floored at CameraRigMath.MinArmDistance.")]
        [SerializeField, Min(0.5f)] private float _zoomMinDistance = 1.5f;
        [Tooltip("Farthest arm the wheel can reach.")]
        [SerializeField, Min(0.5f)] private float _zoomMaxDistance = 6f;
        [Tooltip("Arm change per wheel notch, in metres.")]
        [SerializeField, Min(0.05f)] private float _zoomStep = 0.5f;
        [Tooltip("Exponential ease sharpness of the arm towards the zoom target (higher = faster).")]
        [SerializeField, Min(0.1f)] private float _zoomEaseSpeed = 10f;
        [Header("Tight interiors")]
        [Tooltip("Room kept above the rig's hand under a low ceiling, so looking down can still orbit the camera up " +
                 "(the shoulder height is capped at ceiling clearance minus this).")]
        [SerializeField, Min(0f)] private float _ceilingHeadroom = 0.6f;
        [Tooltip("Lowest shoulder height (ShoulderOffset.y) the ceiling cap may reach. 0 = hand at CameraTarget height.")]
        [SerializeField, Min(0f)] private float _minShoulderHeight = 0f;
        [Tooltip("Ease sharpness of the shoulder going down under a low ceiling (fast: the camera must not hit it).")]
        [SerializeField, Min(0.1f)] private float _shoulderLowerSpeed = 12f;
        [Tooltip("Ease sharpness of the shoulder going back up once the ceiling is gone (slow: no pop under a lintel).")]
        [SerializeField, Min(0.1f)] private float _shoulderRaiseSpeed = 3f;
        [Tooltip("Lowest the pivot (CameraTarget) goes over the feet under a roof only a crouched player fits under.")]
        [SerializeField, Min(0.3f)] private float _minPivotHeight = 0.8f;
        [Tooltip("Room kept between the pivot's camera-sized sphere and a low roof.")]
        [SerializeField, Min(0f)] private float _pivotRoofGap = 0.05f;
        [Tooltip("How far around the player a low roof is looked for, so the pivot is down before it reaches the edge.")]
        [SerializeField, Min(0.05f)] private float _pivotProbeRadius = 0.35f;
        [Tooltip("Vertical FOV when obstacles hold the arm at Wide Full Arm or shorter.")]
        [SerializeField, Range(20f, 90f)] private float _wideFieldOfView = 55f;
        [Tooltip("Achieved arm under which the lens starts to widen (or the requested arm, if shorter).")]
        [SerializeField, Min(0.1f)] private float _wideStartArm = 2f;
        [Tooltip("Achieved arm at which the lens is fully widened.")]
        [SerializeField, Min(0.05f)] private float _wideFullArm = 0.8f;
        [Tooltip("Ease sharpness of the tight-space widening (slow, so passing posts doesn't make the lens breathe).")]
        [SerializeField, Min(0.1f)] private float _wideEaseSpeed = 2f;
        [Tooltip("The player model stops rendering when the camera comes nearer than this to CameraTarget.")]
        [SerializeField, Min(0f)] private float _hideBodyDistance = 0.5f;
        [Tooltip("The hidden player model renders again only once the camera is farther than this from CameraTarget.")]
        [SerializeField, Min(0f)] private float _showBodyDistance = 0.65f;
        [Header("References")]
        [SerializeField] private CinemachineThirdPersonFollow _thirdPersonFollow;
        [SerializeField] private LockOnSystem _lockOnSystem;
        [SerializeField] private CombatConfigSO _combatConfig;
        [Tooltip("Bow aim zoom + swimming: reads IsAiming / IsSwimming. Optional — no aim camera or swim limit without it.")]
        [SerializeField] private PlayerStateManager _stateManager;
        [Tooltip("Crouched body: lowers the pivot under a crouch-only roof. Optional — the pivot stays at head height without it.")]
        [SerializeField] private PlayerCrouchBody _crouchBody;
        [Tooltip("Lens owner for the bow aim FOV. Optional — no FOV change without it.")]
        [SerializeField] private CinemachineCamera _cinemachineCamera;
        [Tooltip("Root of the player model (the prefab's Character child): its renderers are hidden while the camera " +
                 "is in the head. Optional — no hide without it.")]
        [SerializeField] private Transform _bodyRoot;
        [Tooltip("Frames the NPC during a dialogue; this rig holds its rotation meanwhile. Optional — without it the " +
                 "third-person view turns to the NPC instead.")]
        [SerializeField] private DialogueCamera _dialogueCamera;

        private InputSystem_Actions _input;
        private float _yaw;
        private float _pitch;
        private float _dialogueYawVelocity;
        private float _pitchFloor; // current most-upward pitch (eases between _pitchMin and the swim limit)
        private Vector3 _defaultShoulderOffset;
        private float _defaultCameraDistance;
        private float _defaultFieldOfView;
        private float _zoomTarget;   // arm the wheel asks for (base distance before aim / look-up)
        private float _zoomDistance; // eased towards _zoomTarget
        private float _aimBlend; // 0 = normal camera, 1 = full bow aim (blended at CombatConfigSO.aimBlendSpeed)
        private Vector3 _lastTargetPosition;
        private float _defaultPivotHeight; // CameraTarget's prefab height over the feet
        private float _pivotHeight;        // eased, lowered under a crouch-only roof
        private float _shoulderCap;       // eased highest shoulder height the ceiling allows
        private float _tightWeight;       // eased tight-space lens widening, 0..1
        private float _lastLensFieldOfView; // last FOV this script wrote (no write while unchanged)
        private bool _bodyHidden;
        private bool _snapTightWeight = true; // first valid frame / after a warp: take the weight without easing
        private bool _rigInitialized;         // Awake completed: OnDisable may write the defaults back
        private readonly List<Renderer> _bodyRenderers = new List<Renderer>();

        private void Awake()
        {
            if (_cameraTarget == null)
            {
                GameLog.Error(TAG, "CameraTarget not assigned — CameraController disabled");
                enabled = false;
                return;
            }

            if (_lockOnSystem == null)
                GameLog.Warn(TAG, "CameraController: _lockOnSystem not assigned — lock-on tracking unavailable (free-look still works)");
            if (_combatConfig == null)
                GameLog.Warn(TAG, "CameraController: _combatConfig not assigned — lockOnLerpSpeed will use fallback value");
            if (_thirdPersonFollow == null)
                GameLog.Warn(TAG, "CameraController: _thirdPersonFollow not assigned — no look-up shortening or aim offset");

            CursorManager.Lock();

            // Initialize yaw/pitch from current target rotation to avoid snap on first frame.
            // Use DeltaAngle to convert eulerAngles [0, 360] → signed [-180, 180] for pitch,
            // so an initial downward tilt (e.g. 350°) is read as -10° instead of clamping to +70°.
            _yaw   = _cameraTarget.eulerAngles.y;
            _pitch = Mathf.DeltaAngle(0f, _cameraTarget.eulerAngles.x);
            _pitchFloor = _pitchMin;
            _defaultPivotHeight = _pivotHeight = _cameraTarget.localPosition.y;
            _lastTargetPosition = _cameraTarget.position;

            if (_thirdPersonFollow != null)
            {
                _defaultShoulderOffset = _thirdPersonFollow.ShoulderOffset;
                _defaultCameraDistance = _thirdPersonFollow.CameraDistance;
            }
            _shoulderCap = _defaultShoulderOffset.y;
            InitZoom();
            if (_cinemachineCamera != null)
                _defaultFieldOfView = _cinemachineCamera.Lens.FieldOfView;
            else
                GameLog.Warn(TAG, "CameraController: _cinemachineCamera not assigned — no aim / tight-space FOV, no model hide");
            _lastLensFieldOfView = _defaultFieldOfView;
            if (_stateManager == null)
                GameLog.Warn(TAG, "CameraController: _stateManager not assigned — no bow aim zoom or swim pitch limit");
            if (_bodyRoot == null)
                GameLog.Warn(TAG, "CameraController: _bodyRoot not assigned — the player model is not hidden when the camera is in the head");
            if (_wideFullArm >= _wideStartArm)
            {
                GameLog.Warn(TAG, $"CameraController: wide full arm {_wideFullArm} >= wide start arm {_wideStartArm} — swapped");
                (_wideFullArm, _wideStartArm) = (_wideStartArm, _wideFullArm);
            }
            if (_showBodyDistance < _hideBodyDistance)
                GameLog.Warn(TAG, $"CameraController: show body distance {_showBodyDistance} < hide distance {_hideBodyDistance} — the hide distance is used for both");
            _rigInitialized = true;
        }

        private void OnEnable()
        {
            // The model hide is decided after the Brain has placed the camera this frame (no one-frame peek
            // inside the head when the arm snaps in).
            CinemachineCore.CameraUpdatedEvent.AddListener(HandleCameraUpdated);
            _input = new InputSystem_Actions();
            _input.Player.Enable();
            _input.UI.Enable();
        }

        private void OnDisable()
        {
            CinemachineCore.CameraUpdatedEvent.RemoveListener(HandleCameraUpdated);
            if (_bodyHidden) SetBodyHidden(false); // never leave the model invisible behind a disabled camera
            RestoreRigDefaults();
            if (_input == null) return; // Guard: Awake may disable component before OnEnable runs
            _input.UI.Disable();
            _input.Player.Disable();
            _input.Dispose();
        }

        private void LateUpdate()
        {
            bool warped = DetectWarp();
            UpdatePivotHeight(warped);
            UpdateAimBlend();
            UpdatePitchFloor();

            if (DialogueStage.IsStaged)
            {
                HoldForDialogue();
            }
            // Only rotate camera when cursor is locked (the rig still eases back from aim while a menu is open)
            else if (CursorManager.IsLocked)
            {
                _dialogueYawVelocity = 0f;
                if (_lockOnSystem != null && _lockOnSystem.IsLockedOn)
                    TrackLockedTarget();
                else
                    RotateCamera();
            }

            UpdateZoom();
            UpdateCeilingCap(warped);
            UpdateTightSpace(warped); // before ApplyRig: compares last frame's achieved arm with the arm it asked for
            ApplyRig();
            UpdateLens();
        }

        // Validates the zoom limits and starts the zoom at the prefab arm (clamped into the limits).
        private void InitZoom()
        {
            if (_zoomMinDistance > _zoomMaxDistance)
            {
                GameLog.Warn(TAG, $"CameraController: zoom min {_zoomMinDistance} > max {_zoomMaxDistance} — swapped");
                (_zoomMinDistance, _zoomMaxDistance) = (_zoomMaxDistance, _zoomMinDistance);
            }
            _zoomMinDistance = Mathf.Max(_zoomMinDistance, CameraRigMath.MinArmDistance);
            _zoomMaxDistance = Mathf.Max(_zoomMaxDistance, _zoomMinDistance);
            _zoomTarget = Mathf.Clamp(_defaultCameraDistance, _zoomMinDistance, _zoomMaxDistance);
            _zoomDistance = _zoomTarget;
        }

        // Mouse wheel moves the zoom target (only in free gameplay, not while aiming); the arm eases to it.
        private void UpdateZoom()
        {
            if (CursorManager.IsLocked && _aimBlend <= 0f)
            {
                float wheelY = _input.UI.ScrollWheel.ReadValue<Vector2>().y;
                if (!Mathf.Approximately(wheelY, 0f))
                    _zoomTarget = CameraRigMath.StepZoomTarget(_zoomTarget, wheelY, _zoomStep,
                        _zoomMinDistance, _zoomMaxDistance);
            }
            _zoomDistance = CameraRigMath.EaseZoom(_zoomDistance, _zoomTarget, _zoomEaseSpeed, Time.unscaledDeltaTime);
        }

        private void RotateCamera()
        {
            Vector2 lookDelta = _input.Player.Look.ReadValue<Vector2>();
            float aimMultiplier = _combatConfig != null ? _combatConfig.aimSensitivityMultiplier : 1f;
            // Options → Game: mouse sensitivity (25–200 %) and invert Y (CameraSettings caches both).
            float sensitivity = _mouseSensitivity * CameraSettings.Sensitivity * Mathf.Lerp(1f, aimMultiplier, _aimBlend);
            if (CameraSettings.InvertY) lookDelta.y = -lookDelta.y;

            _yaw   += lookDelta.x * sensitivity;
            _yaw   %= 360f; // Prevent float precision loss over extended play sessions
            _pitch -= lookDelta.y * sensitivity; // inverted: mouse up = look up
            _pitch  = Mathf.Clamp(_pitch, _pitchFloor, _pitchMax);

            _cameraTarget.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        }

        private void TrackLockedTarget()
        {
            float heightOffset = _combatConfig != null ? _combatConfig.lockOnTargetHeightOffset : 1.0f;
            Vector3 dir = (_lockOnSystem.LockedTarget.position + Vector3.up * heightOffset) - _cameraTarget.position;
            if (dir.sqrMagnitude < 0.0001f) return; // Avoid NaN when coincident

            dir.Normalize();

            float desiredYaw   = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            float desiredPitch = -Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) * Mathf.Rad2Deg;
            desiredPitch = Mathf.Clamp(desiredPitch, _pitchFloor, _pitchMax);

            float lerpSpeed = _combatConfig != null ? _combatConfig.lockOnLerpSpeed : 5f;

            _yaw   = Mathf.LerpAngle(_yaw,   desiredYaw,   lerpSpeed * Time.deltaTime);
            _pitch = Mathf.Lerp(_pitch,       desiredPitch, lerpSpeed * Time.deltaTime);

            _cameraTarget.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        }

        // Dialogue (DialogueStage): the rotation is rewritten every frame, or the turning player would drag CameraTarget
        // along. While the dialogue camera alone has the view, the yaw turns to the NPC unseen, so the view comes back
        // facing it; with no dialogue framing (too tight, swimming) this view eases round to the NPC instead. The yaw
        // stays put during the blend in: turning the blend's source too makes the picture jolt.
        private void HoldForDialogue()
        {
            float yawToSpeaker = DialogueFramingMath.YawTo(_cameraTarget.position, DialogueStage.Speaker.position, _yaw);
            if (_dialogueCamera == null || !_dialogueCamera.IsFraming)
            {
                DialogueStagingConfigSO config = DialogueStage.Config;
                if (config != null)
                    _yaw = DialogueFramingMath.EaseYaw(_yaw, yawToSpeaker, ref _dialogueYawVelocity,
                        config.thirdPersonYawTime, Time.unscaledDeltaTime);
            }
            else if (_dialogueCamera.IsFullyLive)
            {
                _yaw = yawToSpeaker;
            }
            _cameraTarget.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        }

        /// <summary>Turns the view at once (a story sequence that places the player).</summary>
        public void Face(float yaw, float pitch)
        {
            _yaw = yaw;
            _pitch = Mathf.Clamp(pitch, _pitchMin, _pitchMax);
        }

        // Teleports (load, spawn, story sequences) move the player in one frame: tell Cinemachine, so the rig
        // damping doesn't sweep the camera across the whole distance (and through the geometry on the way).
        private bool DetectWarp()
        {
            Vector3 position = _cameraTarget.position;
            Vector3 delta = position - _lastTargetPosition;
            _lastTargetPosition = position;
            if (delta.sqrMagnitude <= _warpDistance * _warpDistance) return false;
            CinemachineCore.OnTargetObjectWarped(_cameraTarget, delta);
            return true;
        }

        // Crouched under a roof too low to stand: the pivot at standing head height would be inside the rock, so it goes
        // down with the player, and only as far as the roof asks. Anywhere else it stays at its prefab height.
        private void UpdatePivotHeight(bool warped)
        {
            if (_thirdPersonFollow == null) return;
            // Not while swimming: under a deck the pivot would go below the surface.
            bool crouched = _crouchBody != null && _crouchBody.IsShort && (_stateManager == null || !_stateManager.IsSwimming);
            float target = crouched
                ? CameraRigMath.PivotHeight(ProbeRoofRoom(), _minPivotHeight, _defaultPivotHeight)
                : _defaultPivotHeight;
            _pivotHeight = warped
                ? target
                : CameraRigMath.EaseAsymmetric(_pivotHeight, target, _shoulderLowerSpeed, _shoulderRaiseSpeed,
                    Time.unscaledDeltaTime);
            Vector3 local = _cameraTarget.localPosition;
            if (Mathf.Approximately(local.y, _pivotHeight)) return;
            local.y = _pivotHeight;
            _cameraTarget.localPosition = local;
        }

        // How high over the feet the pivot may stand so that a camera-sized sphere there clears the roof. Infinity = no roof.
        private float ProbeRoofRoom()
        {
            float keep = _thirdPersonFollow.AvoidObstacles.CameraRadius * 1.05f + _pivotRoofGap;
            return _crouchBody.RoofHeight(_pivotProbeRadius, _defaultPivotHeight + keep) - keep;
        }

        // Low ceilings: caps the shoulder height so the hand keeps headroom for the downward-look orbit (the tunnel
        // case: a 2.3 m ceiling over a 2.1 m hand collapsed the arm onto the hand). Only ever lowers the rig.
        // Off while swimming: Water is not a collider, a lowered camera under a deck would go underwater.
        private void UpdateCeilingCap(bool warped)
        {
            if (_thirdPersonFollow == null) return;
            float defaultHeight = _defaultShoulderOffset.y;
            bool swimming = _stateManager != null && _stateManager.IsSwimming;
            float target = swimming
                ? Mathf.Max(_minShoulderHeight, defaultHeight)
                : CameraRigMath.CeilingShoulderCap(ProbeCeilingClearance(defaultHeight), _ceilingHeadroom,
                    _minShoulderHeight, defaultHeight);
            // A jump lifts CameraTarget towards the ceiling of an ordinary room: never lower the rig mid-air.
            if (!warped && !swimming && _stateManager != null && _stateManager.IsAirborne)
                target = Mathf.Max(target, _shoulderCap);
            // Entering water under a low deck: rise at the fast speed, the camera must clear the surface.
            float raiseSpeed = swimming ? _shoulderLowerSpeed : _shoulderRaiseSpeed;
            _shoulderCap = warped
                ? target // a teleport lands in a new space: no easing across it
                : CameraRigMath.EaseAsymmetric(_shoulderCap, target, _shoulderLowerSpeed, raiseSpeed,
                    Time.unscaledDeltaTime);
        }

        // Clearance straight above CameraTarget for a sphere the size of the rig's hand probe, on the rig's own
        // collision layers (same query as CinemachineThirdPersonFollow). Infinity = nothing within reach.
        private float ProbeCeilingClearance(float defaultHeight)
        {
            var avoid = _thirdPersonFollow.AvoidObstacles;
            if (!avoid.Enabled || avoid.CollisionFilter.value == 0) return float.PositiveInfinity;
            float reach = defaultHeight + _ceilingHeadroom;
            if (reach <= 0f) return float.PositiveInfinity;
            if (RuntimeUtility.SphereCastIgnoreTag(new Ray(_cameraTarget.position, Vector3.up),
                    avoid.CameraRadius * 1.05f, out RaycastHit hit, reach, avoid.CollisionFilter,
                    avoid.IgnoreTag ?? string.Empty))
                return Mathf.Max(0f, hit.distance);
            return float.PositiveInfinity;
        }

        // Widening weight from how much shorter than asked the obstacles held the arm last frame. Only while
        // the rig reports an obstacle: its own position damping and collision ease-out also shorten the arm.
        private void UpdateTightSpace(bool warped)
        {
            if (warped) _snapTightWeight = true; // the state is from before the cut: measure next frame, no easing
            if (_thirdPersonFollow == null || _cinemachineCamera == null) return;
            if (warped || !_cinemachineCamera.PreviousStateIsValid) return; // no Brain update yet: State is not real

            float target = 0f;
            if (_thirdPersonFollow.CurrentObstacle != null)
            {
                _thirdPersonFollow.GetRigPositions(out _, out _, out Vector3 hand);
                float achieved = Vector3.Distance(_cinemachineCamera.State.RawPosition, hand);
                target = CameraRigMath.TightSpaceWeight(achieved, _thirdPersonFollow.CameraDistance,
                    _wideStartArm, _wideFullArm);
            }
            _tightWeight = _snapTightWeight
                ? target
                : CameraRigMath.EaseZoom(_tightWeight, target, _wideEaseSpeed, Time.unscaledDeltaTime);
            _snapTightWeight = false;
        }

        // The single lens writer: tight-space widening, then the bow aim FOV on top. Writes only on change, so at
        // rest (default FOV) the lens is left alone.
        private void UpdateLens()
        {
            if (_cinemachineCamera == null) return;
            float fov = Mathf.Lerp(_defaultFieldOfView, _wideFieldOfView, _tightWeight);
            if (_combatConfig != null)
                fov = Mathf.Lerp(fov, _combatConfig.aimFieldOfView, _aimBlend);
            if (Mathf.Approximately(fov, _lastLensFieldOfView)) return;
            LensSettings lens = _cinemachineCamera.Lens;
            lens.FieldOfView = fov;
            _cinemachineCamera.Lens = lens;
            _lastLensFieldOfView = fov;
        }

        // After the Brain placed the camera this frame: stops rendering the player model while the camera is in the
        // head (hysteresis in CameraRigMath). forceRenderingOff only: EquipmentVisuals owns Renderer.enabled and
        // copies the body's shadow mode onto armor.
        private void HandleCameraUpdated(CinemachineBrain brain)
        {
            if (_bodyRoot == null || _cinemachineCamera == null || _cameraTarget == null) return;
            if (!CinemachineCore.IsLive(_cinemachineCamera))
            {
                if (_bodyHidden) SetBodyHidden(false); // another camera shows the player: never leave it hidden
                return;
            }
            float toHead = Vector3.Distance(_cinemachineCamera.State.GetFinalPosition(), _cameraTarget.position);
            bool hide = CameraRigMath.NextBodyHidden(_bodyHidden, toHead, _hideBodyDistance, _showBodyDistance);
            if (hide) SetBodyHidden(true); // every frame while hidden: equipment spawned meanwhile is hidden too
            else if (_bodyHidden) SetBodyHidden(false);
        }

        private void SetBodyHidden(bool hidden)
        {
            _bodyHidden = hidden;
            if (_bodyRoot == null) return;
            _bodyRoot.GetComponentsInChildren(true, _bodyRenderers);
            for (int i = 0; i < _bodyRenderers.Count; i++)
                _bodyRenderers[i].forceRenderingOff = hidden;
        }

        // Disabled mid-adaptation: give the rig back its prefab shoulder height and lens (re-adapted on enable).
        private void RestoreRigDefaults()
        {
            if (!_rigInitialized) return;
            if (_cameraTarget != null)
            {
                Vector3 pivot = _cameraTarget.localPosition;
                pivot.y = _pivotHeight = _defaultPivotHeight;
                _cameraTarget.localPosition = pivot;
            }
            if (_thirdPersonFollow != null)
            {
                Vector3 shoulder = _thirdPersonFollow.ShoulderOffset;
                shoulder.y = _defaultShoulderOffset.y;
                _thirdPersonFollow.ShoulderOffset = shoulder;
                _shoulderCap = _defaultShoulderOffset.y;
            }
            if (_cinemachineCamera != null && !Mathf.Approximately(_lastLensFieldOfView, _defaultFieldOfView))
            {
                LensSettings lens = _cinemachineCamera.Lens;
                lens.FieldOfView = _defaultFieldOfView;
                _cinemachineCamera.Lens = lens;
                _lastLensFieldOfView = _defaultFieldOfView;
            }
            _tightWeight = 0f;
            _snapTightWeight = true;
        }

        // Eases the upward pitch limit to the swim limit (and back) and keeps the pitch above it — also while a
        // menu is open — so entering water never snaps the view.
        private void UpdatePitchFloor()
        {
            bool swimming = _stateManager != null && _stateManager.IsSwimming;
            float target = CameraRigMath.EffectivePitchMin(_pitchMin, swimming, _swimPitchMin);
            float before = _pitch;
            CameraRigMath.StepPitchFloor(ref _pitchFloor, ref _pitch, target, _swimPitchEaseSpeed * Time.deltaTime);
            if (!Mathf.Approximately(before, _pitch))
                _cameraTarget.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        }

        // Sets the ThirdPersonFollow shoulder / distance: from the eased wheel zoom, the bow aim blend, then the
        // look-up shortening (floored at MinArmDistance so a close zoom looking up never enters the head), and the
        // shoulder height capped by a low ceiling.
        private void ApplyRig()
        {
            if (_thirdPersonFollow == null) return;

            Vector3 shoulder = _defaultShoulderOffset;
            float distance = _zoomDistance; // wheel zoom is the base arm for aim and look-up
            if (_aimBlend > 0f && _combatConfig != null)
                CameraRigMath.BlendRig(_defaultShoulderOffset, _zoomDistance,
                    _combatConfig.aimFollowOffset, _aimBlend, out shoulder, out distance);

            distance = Mathf.Max(CameraRigMath.MinArmDistance,
                distance * CameraRigMath.RigDistanceScale(_pitch, _pitchMin, _lookUpDistanceScale, _aimBlend));

            shoulder.y = Mathf.Min(shoulder.y, _shoulderCap);
            _thirdPersonFollow.ShoulderOffset = shoulder;
            _thirdPersonFollow.CameraDistance = distance;
        }

        // Eases _aimBlend towards IsAiming (the aim FOV is applied by UpdateLens).
        private void UpdateAimBlend()
        {
            bool aiming = _stateManager != null && _stateManager.IsAiming;
            float speed = _combatConfig != null ? _combatConfig.aimBlendSpeed : 8f;
            // Unscaled: the game menu / death screen set timeScale = 0 and the zoom must still ease out behind them.
            _aimBlend = Mathf.MoveTowards(_aimBlend, aiming ? 1f : 0f, speed * Time.unscaledDeltaTime);
        }
    }
}
