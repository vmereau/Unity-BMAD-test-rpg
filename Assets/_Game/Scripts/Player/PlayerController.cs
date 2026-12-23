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
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        private const string TAG = "[Player]";
        private const float GRAVITY = -9.81f;
        private const float GROUNDED_VELOCITY = -2f;

        [SerializeField] private PlayerConfigSO _config;

        [SerializeField] private LockOnSystem _lockOnSystem;

        private CharacterController _characterController;
        private Camera _mainCamera;
        private InputSystem_Actions _input;
        private float _verticalVelocity;

        /// <summary>Teleports (save load) drop any fall speed accumulated while the region was gone.</summary>
        public void ResetVerticalVelocity()
        {
            _verticalVelocity = GROUNDED_VELOCITY;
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
                return;

            // Seated (PlayerSeating) or on a ladder (PlayerClimbing): that component places the body — no gravity, no move.
            if (_stateManager != null && (_stateManager.IsSeated || _stateManager.IsClimbing))
                return;

            if (IsSwimming)
            {
                ApplySwimHeight();
            }
            else
            {
                ApplyJump();
                ApplyGravity();
            }
            ApplyMovement(driven);
        }

        private void ApplyJump()
        {
            bool canJump = _stateManager != null ? _stateManager.CanJump() : _characterController.isGrounded;
            if (canJump && _input.Player.Jump.WasPressedThisFrame())
            {
                // Aggroed: the jump costs stamina, refused (nothing spent) when short.
                if (_movementStamina != null && !_movementStamina.TryPayJump()) return;
                _verticalVelocity = _config.jumpForce;
                _stateManager?.NotifyJumpStarted();
                GameLog.Info(TAG, $"Jump triggered. Vertical velocity set to {_verticalVelocity}");
            }
        }

        private void ApplyGravity()
        {
            if (_characterController.isGrounded && _verticalVelocity <= 0f)
            {
                _verticalVelocity = GROUNDED_VELOCITY;
            }
            else
            {
                _verticalVelocity += GRAVITY * Time.deltaTime;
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
            Vector3 velocity = moveDir * (currentSpeed * hitStopFactor) + Vector3.up * _verticalVelocity;
            _characterController.Move(velocity * Time.deltaTime);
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
