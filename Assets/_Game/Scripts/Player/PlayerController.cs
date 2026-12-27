using Game.Combat;
using Game.Core;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Handles player movement relative to the main camera using CharacterController.
    /// Supports walk speed (default), run speed (Sprint held) and sneak speed (PlayerStateManager.IsSneaking),
    /// configurable via PlayerConfigSO.
    /// Uses the new Input System via the generated InputSystem_Actions wrapper.
    /// Manual gravity is applied each frame — CharacterController does not apply it automatically.
    /// Ground steeper than the controller's slope limit is slid down (SlopeSlide), never jumped from.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        private const string TAG = "[Player]";
        private const float GRAVITY = -9.81f;
        private const float GROUNDED_VELOCITY = -2f;
        private const int MAX_OVERLAPS = 64; // one NPC alone brings a dozen bone colliders
        private const float HELD_REACH = 0.15f; // metres: the recovery shakes him about, less than this is not getting anywhere
        private const float CLEAR_SPOT_REACH = 3f; // farther than this he was placed elsewhere since (a load, a story)
        private const float WEDGED_SECONDS = 0.25f; // held this long: the recovery had its chance to push him out
        private const float PUT_BACK_SECONDS = 1f; // held this long, the last part of it walking back out: he is put back

        [SerializeField] private PlayerConfigSO _config;

        [SerializeField] private LockOnSystem _lockOnSystem;

        private CharacterController _characterController;
        private Camera _mainCamera;
        private InputSystem_Actions _input;
        private float _verticalVelocity;
        private readonly SlopeSlide _slope = new();

        /// <summary>Teleports (save load) drop any fall speed accumulated while the region was gone.</summary>
        public void ResetVerticalVelocity()
        {
            _verticalVelocity = GROUNDED_VELOCITY;
            EndSlide();
            if (_fallDamage != null) _fallDamage.ResetFall(); // a teleport is never a fall
        }

        private bool _driven;
        private Vector3 _driveDirection, _driveFacing;
        private float _driveStep;

        /// <summary>A <see cref="Drive"/> waits for this frame's Update: he will walk, whatever Sprint says.</summary>
        public bool IsDriven => _driven;

        /// <summary>
        /// This frame the body walks along <paramref name="direction"/> (unit or zero, horizontal) at most
        /// <paramref name="step"/> metres and turns to <paramref name="facing"/>, whatever the input. Walk speed, same
        /// collisions, gravity and animation. For one frame: call it again every frame, before this component's Update.
        /// </summary>
        public void Drive(Vector3 direction, float step, Vector3 facing)
        {
            _driven = true;
            _driveDirection = direction;
            _driveStep = step;
            _driveFacing = facing;
        }

        private PlayerStateManager _stateManager;
        private PlayerSwimming _swimming;
        private PlayerMovementStamina _movementStamina;
        private PlayerFallDamage _fallDamage;
        private HitStopBody _hitStop; // optional: a hit-stop pauses the walk with the frozen pose

        private readonly Collider[] _overlaps = new Collider[MAX_OVERLAPS];
        private Vector3 _heldAt;
        private float _heldFor; // seconds of walking without leaving _heldAt
        private Vector3? _clearSpot; // where he last stood clear of every hollow collider

        private bool IsSwimming => _swimming != null && _stateManager != null && _stateManager.IsSwimming;

        private void Awake()
        {
            _characterController = GetComponent<CharacterController>();
            if (_characterController == null)
            {
                GameLog.Error(TAG, "CharacterController component not found. PlayerController cannot function.");
                return;
            }

            if (_config == null)
            {
                GameLog.Error(TAG, "PlayerConfigSO not assigned. PlayerController cannot function.");
                return;
            }

            _mainCamera = Camera.main;
            if (_mainCamera == null)
            {
                GameLog.Warn(TAG, "Camera.main not found in Awake. Movement will use world-space axes until a camera is available.");
            }

            _stateManager = GetComponent<PlayerStateManager>();
            if (_stateManager == null)
                GameLog.Warn(TAG, "PlayerStateManager not found on Player — dodge gating unavailable");

            _swimming = GetComponent<PlayerSwimming>();
            if (_swimming == null)
                GameLog.Warn(TAG, "PlayerSwimming not found on Player — no swimming");

            _movementStamina = GetComponent<PlayerMovementStamina>();
            if (_movementStamina == null)
                GameLog.Warn(TAG, "PlayerMovementStamina not found on Player — running / jumping free while aggroed");

            _fallDamage = GetComponent<PlayerFallDamage>();
            if (_fallDamage == null)
                GameLog.Warn(TAG, "PlayerFallDamage not found on Player — no fall damage");

            _hitStop = GetComponent<HitStopBody>();

            if (_lockOnSystem == null) _lockOnSystem = GetComponent<LockOnSystem>();
            if (_lockOnSystem == null)
                GameLog.Warn(TAG, "LockOnSystem not found on Player — lock-on movement unavailable");
        }

        private void OnEnable()
        {
            _input = new InputSystem_Actions();
            _input.Player.Enable();
            GameLog.Info(TAG, "Input actions enabled.");
        }

        private void OnDisable()
        {
            EndSlide();
            if (_input == null) return;  // Guard: OnDisable may fire before OnEnable
            _input.Player.Disable();
            _input.Dispose();
            GameLog.Info(TAG, "Input actions disabled.");
        }

        private void Update()
        {
            bool driven = _driven;
            _driven = false; // for this frame only, even when nothing below moves the body
            if (_characterController == null || _config == null)
                return;

            // Yield control to DodgeController during dodge
            if (_stateManager != null && _stateManager.IsDodging)
            {
                _slope.AddTimeOffFeet(Time.deltaTime); // or rolls chained across a cliff would never slide
                return;
            }

            // Seated (PlayerSeating) or on a ladder (PlayerClimbing): that component places the body — no gravity, no move.
            if (_stateManager != null && (_stateManager.IsSeated || _stateManager.IsClimbing))
            {
                EndSlide();
                return;
            }

            if (IsSwimming)
            {
                _slope.Reset();
                ApplySwimHeight();
            }
            else
            {
                ApplyJump();
                ApplyGravity(Time.deltaTime);
            }
            ApplyMovement(driven);
            _stateManager?.SetSliding(_slope.IsSliding);
        }

        private void EndSlide()
        {
            _slope.Reset();
            _stateManager?.SetSliding(false);
        }

        private void ApplyJump()
        {
            bool canJump = _stateManager != null ? _stateManager.CanJump() : _characterController.isGrounded && !_slope.IsSliding;
            if (canJump && _input.Player.Jump.WasPressedThisFrame())
            {
                // Aggroed: the jump costs stamina, refused (nothing spent) when short.
                if (_movementStamina != null && !_movementStamina.TryPayJump()) return;
                _verticalVelocity = _config.jumpForce;
                _slope.NotifyJump();
                _stateManager?.NotifyJumpStarted();
                GameLog.Info(TAG, $"Jump triggered. Vertical velocity set to {_verticalVelocity}");
            }
        }

        private void ApplyGravity(float deltaTime)
        {
            if (_characterController.isGrounded && _verticalVelocity <= 0f)
            {
                _verticalVelocity = GROUNDED_VELOCITY;
            }
            else
            {
                _verticalVelocity += GRAVITY * deltaTime;
            }
        }

        private void ApplySwimHeight()
        {
            _verticalVelocity = SwimRules.VerticalSpeed(transform.position.y, _swimming.TargetFeetY,
                _config.swimRiseSpeed, Time.deltaTime);
        }

        private void ApplyMovement(bool driven)
        {
            Vector2 rawInput = _input.Player.Move.ReadValue<Vector2>();
            Vector2 moveInput = rawInput;

            if(_stateManager != null && !_stateManager.CanMove()) {
                moveInput = new Vector2(0f, 0f);
                driven = false;
            }

            // Attack wind-up: no movement (PlayerAttackStep moves the swing), but the raw input still turns the player
            // until the step's HitboxEnable commits it.
            bool steering = _stateManager != null && _stateManager.CanSteerAttack();
            // Hit-stop: the frozen body neither walks nor turns (gravity keeps running).
            float hitStopFactor = _hitStop != null ? _hitStop.TimeFactor : 1f;
            float turnDelta = Time.deltaTime * hitStopFactor;

            Vector3 moveDir = Vector3.zero;

            // --- Conversation: turn to the speaking NPC (ahead of lock-on; movement is already gated by CanMove) ---
            if (DialogueStage.IsStaged)
            {
                FaceSpeaker(turnDelta);
            }
            // --- Driven (PlayerWalkUp: to a ladder, a door, a seat): ahead of lock-on, or he would walk there sideways ---
            else if (driven)
            {
                moveDir = _driveDirection;
                if (_driveFacing.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(_driveFacing),
                        _config.rotationSpeed * turnDelta);
            }
            // --- Lock-on movement branch ---
            else if (_lockOnSystem != null && _lockOnSystem.IsLockedOn)
            {
                Vector3 toTarget = _lockOnSystem.LockedTarget.position - transform.position;
                toTarget.y = 0f;

                // Staggered / knocked down / executing: no turning toward the target (the clip owns the body).
                bool incapacitated = _stateManager != null && (_stateManager.IsIncapacitated || _stateManager.IsExecuting
                                                               || _stateManager.IsSeated);
                if (toTarget.sqrMagnitude > 0.0001f && !incapacitated)
                {
                    Vector3 lockForward = toTarget.normalized;
                    Vector3 lockRight   = Vector3.Cross(Vector3.up, lockForward).normalized;
                    moveDir = lockForward * moveInput.y + lockRight * moveInput.x;
                    if (moveDir.sqrMagnitude > 0.01f) moveDir = moveDir.normalized;

                    // Always face the target (even when stationary)
                    Quaternion targetRot = Quaternion.LookRotation(lockForward);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot,
                        _config.rotationSpeed * turnDelta);
                }
                // else: coincident with target — keep moveDir = zero, skip rotation to avoid NaN
            }
            // --- Free movement branch ---
            else
            {
                Vector3 inputDir;
                if (_mainCamera != null)
                {
                    Vector3 camForward = Vector3.Scale(_mainCamera.transform.forward, new Vector3(1f, 0f, 1f)).normalized;
                    Vector3 camRight   = Vector3.Scale(_mainCamera.transform.right,   new Vector3(1f, 0f, 1f)).normalized;
                    inputDir = (camForward * rawInput.y + camRight * rawInput.x).normalized;
                }
                else
                {
                    // Fallback: world-space axes when no camera is present
                    inputDir = new Vector3(rawInput.x, 0f, rawInput.y).normalized;
                }
                moveDir = moveInput.sqrMagnitude > 0f ? inputDir : Vector3.zero;

                // Bow aim: always face the camera yaw (strafe), like lock-on faces its target
                bool isAiming = _stateManager != null && _stateManager.IsAiming;
                if (isAiming && _mainCamera != null)
                {
                    Quaternion targetRot = Quaternion.Euler(0f,
                        _mainCamera.transform.eulerAngles.y + _config.aimStanceYaw, 0f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot,
                        _config.rotationSpeed * turnDelta);
                }
                // Attack wind-up: turn toward the input, slower than free movement
                else if (steering)
                {
                    if (inputDir.sqrMagnitude > 0.01f)
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(inputDir),
                            _config.attackSteerSpeed * turnDelta);
                }
                // Rotate body to face movement direction
                else if (moveDir.sqrMagnitude > 0.01f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(moveDir);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot,
                        _config.rotationSpeed * turnDelta);
                }
            }

            // No sprint while aiming the bow or drinking a potion (walk speed max; sneak speed still applies), nor once the
            // aggro run stamina ran out (PlayerMovementStamina, until Sprint is pressed again)
            bool isSprinting = _input.Player.Sprint.IsPressed()
                               && (_stateManager == null || (!_stateManager.IsAiming && !_stateManager.IsDrinking))
                               && (_movementStamina == null || !_movementStamina.IsRunExhausted);
            // Sneak overrides both; PlayerSneak ends sneak as soon as Sprint is held while moving.
            float currentSpeed;
            if (IsSwimming)
                currentSpeed = _swimming.IsSwimSprinting ? _config.swimSprintSpeed : _config.swimSpeed;
            else if (_stateManager != null && _stateManager.IsSneaking)
                currentSpeed = _config.sneakSpeed;
            else
                currentSpeed = isSprinting && !driven ? _config.runSpeed : _config.walkSpeed;
            if (driven && Time.deltaTime > 0f) currentSpeed = Mathf.Min(currentSpeed, _driveStep / Time.deltaTime); // no overshoot
            MoveBody(moveDir * (currentSpeed * hitStopFactor), Time.deltaTime);
            ReleaseWhenWedged(moveDir, currentSpeed * hitStopFactor > 0f, Time.deltaTime);
        }

        /// <summary>The frame's Move: his walk plus gravity, or the slide down ground too steep to stand on.</summary>
        private void MoveBody(Vector3 walk, float deltaTime)
        {
            Vector3 velocity = walk + Vector3.up * _verticalVelocity;
            if (_slope.IsSliding)
            {
                if (_characterController.isGrounded && _verticalVelocity <= 0f)
                {
                    velocity = _slope.Velocity(walk, _config);
                    _verticalVelocity = velocity.y; // where the slope ends he falls on at that speed
                }
                else velocity = _slope.AirVelocity(walk, _config) + Vector3.up * _verticalVelocity;
            }
            _slope.BeginMove(_characterController.slopeLimit);
            _characterController.Move(velocity * deltaTime);
            _slope.EndMove(!IsSwimming && _characterController.isGrounded, velocity, transform.position, deltaTime, _config);
        }

        private void OnControllerColliderHit(ControllerColliderHit hit) => _slope.AddContact(hit.normal, hit.point, hit.collider);

        /// <summary>
        /// A mesh collider that isn't convex is a hollow shell (the pack props' hulls, rocks): once pushed into it, the
        /// controller's overlap recovery holds the body still whichever way he walks. Held for <see cref="WEDGED_SECONDS"/>,
        /// the recovery is off while he walks back towards where he last stood clear, never deeper in; if that fails too, he is
        /// put back there. With no such spot (a save made in there) any way out will do. Solid colliders push him out by themselves.
        /// </summary>
        private void ReleaseWhenWedged(Vector3 direction, bool moves, float deltaTime)
        {
            bool walks = moves && direction != Vector3.zero;
            Vector3 from = transform.position;
            if ((from - _heldAt).sqrMagnitude > HELD_REACH * HELD_REACH)
            {
                _heldAt = from;
                _heldFor = 0f;
                // On ground that holds him only: a spot in the air, or on a cliff, would drop him back in.
                if (_characterController.isGrounded && !_slope.IsSliding && !IsInsideShell(_characterController.skinWidth)) _clearSpot = from;
            }
            else if (walks) _heldFor += deltaTime;
            if (_characterController.enableOverlapRecovery && _heldFor < WEDGED_SECONDS) return;
            if (!IsInsideShell(0f))
            {
                _characterController.enableOverlapRecovery = true;
                return;
            }
            Vector3 back = _clearSpot.HasValue ? _clearSpot.Value - from : Vector3.zero;
            bool knowsTheWay = _clearSpot.HasValue && back.sqrMagnitude < CLEAR_SPOT_REACH * CLEAR_SPOT_REACH;
            bool walksOut = walks && (!knowsTheWay || Vector3.Dot(direction, back) > 0f);
            if (walksOut && knowsTheWay && _heldFor >= PUT_BACK_SECONDS)
            {
                _heldFor = 0f;
                _characterController.enabled = false; // else the controller keeps its own position
                transform.position = _clearSpot.Value;
                _characterController.enabled = true;
                _characterController.enableOverlapRecovery = true;
                _slope.Reset();
                GameLog.Info(TAG, $"Wedged in a hollow collider at {from}: put back at {_clearSpot.Value}, where he last stood clear.");
                return;
            }
            if (!walksOut) _heldFor = Mathf.Min(_heldFor, WEDGED_SECONDS); // leaning on it from inside is no reason to be put back
            _characterController.enableOverlapRecovery = !walksOut;
        }

        // From the step height up: the ground and what he can step onto never hold him.
        private bool IsInsideShell(float margin)
        {
            float radius = _characterController.radius;
            Vector3 centre = transform.position + _characterController.center;
            float half = _characterController.height * 0.5f;
            Vector3 top = centre + Vector3.up * (half - radius);
            Vector3 bottom = centre + Vector3.up * Mathf.Min(_characterController.stepOffset + radius - half, half - radius);
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius + margin, _overlaps, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (_overlaps[i] is MeshCollider { convex: false } shell && !shell.transform.IsChildOf(transform)
                    && !Physics.GetIgnoreLayerCollision(gameObject.layer, shell.gameObject.layer)) return true;
            return false;
        }

        private void FaceSpeaker(float turnDelta)
        {
            // Staggered / knocked down / out: the clip owns the body.
            // Seated: talks from the seat.
            if (_stateManager != null && (_stateManager.IsIncapacitated || _stateManager.IsExecuting || _stateManager.IsSeated)) return;
            DialogueStagingConfigSO staging = DialogueStage.Config;
            if (staging == null) return;
            Vector3 toSpeaker = DialogueStage.Speaker.position - transform.position;
            toSpeaker.y = 0f;
            if (toSpeaker.sqrMagnitude <= 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(toSpeaker),
                staging.playerTurnSpeed * turnDelta);
        }
    }
}
