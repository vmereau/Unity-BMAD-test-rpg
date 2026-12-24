using Game.Core;
using Game.World;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// The player sits on a free <see cref="Seat"/> (spec-npc-activities-seats): <c>Seat.Interact</c> raises
    /// <c>OnSeatRequested</c>, he walks to the seat's approach point and turns his back to it (<see cref="PlayerWalkUp"/>;
    /// spec-door-and-seat-walk-up), sits down (the sit-down clip while the body slides onto the anchor), then plays the
    /// seat's clip (<c>PlayerAnimationDriver</c> through <see cref="PlayerStateManager.SetSeated"/>). With no short walk to it
    /// he sits down from where he stands. Any move, jump, attack, dodge, interact, block, crouch, draw,
    /// kick, execute or action-bar key stands him up at the seat's approach point; so does a hit, a fight, a knockdown, death
    /// or a story hold. Camera stays free; the inventory and tabs stay open. Not saved: a save while seated records the
    /// approach point and a load stands him up.
    /// </summary>
    [DefaultExecutionOrder(-10)] // after PlayerWalkUp: he sits down the frame the walk ends
    public class PlayerSeating : MonoBehaviour, IWalkUpUser
    {
        private const string TAG = "[Seat]";
        private static readonly int SitDownHash = Animator.StringToHash("Activity_stand to sit");

        [SerializeField] private GameEventSO_SeatRequest _onSeatRequested;
        [SerializeField] private PlayerStateManager _stateManager;
        [SerializeField] private CharacterController _characterController;
        [SerializeField] private PlayerController _controller;
        [SerializeField] private PlayerWalkUp _walkUp;
        [SerializeField] private WalkUpConfigSO _config;

        private InputSystem_Actions _input;
        private Seat _seat;
        private Seat _wanted; // walked to, still free
        private Vector2 _heldMove; // the move keys down as he sits: held on from the walk, they don't stand him up
        // Sitting down: where the body came from, and since when.
        private bool _isSittingDown;
        private float _sitTime, _slideTime;
        private Vector3 _fromPosition;
        private Quaternion _fromRotation;
        private int _sitFrame = -1;
        private int _lockedFrames; // frames in a row with the cursor locked: the click that relocks it is no stand-up

        /// <summary>The seat sat on, or null.</summary>
        public Seat CurrentSeat => _seat;

        /// <summary>Where a save made now should put the player: the seat's approach point while seated.</summary>
        public bool TryGetStandPose(out Vector3 position, out Quaternion rotation)
        {
            position = default;
            rotation = default;
            if (_seat == null || _seat.Approach == null) return false;
            position = _seat.Approach.position;
            rotation = Quaternion.Euler(0f, _seat.Approach.eulerAngles.y, 0f);
            return true;
        }

        private void Awake()
        {
            if (_stateManager == null) _stateManager = GetComponent<PlayerStateManager>();
            if (_characterController == null) _characterController = GetComponent<CharacterController>();
            if (_controller == null) _controller = GetComponent<PlayerController>();
            if (_walkUp == null) _walkUp = GetComponent<PlayerWalkUp>();
            if (_config == null) GameLog.Warn(TAG, "No WalkUpConfig — the player snaps onto seats");
            if (_onSeatRequested == null) GameLog.Warn(TAG, "No OnSeatRequested event — the player can't sit");
        }

        private void OnEnable()
        {
            _input = new InputSystem_Actions();
            _input.Player.Enable();
            if (_onSeatRequested != null) _onSeatRequested.AddListener(HandleSeatRequested);
        }

        private void OnDisable()
        {
            if (_onSeatRequested != null) _onSeatRequested.RemoveListener(HandleSeatRequested);
            StandUp(false);
            if (_input == null) return; // Guard: Awake may disable before OnEnable runs
            _input.Player.Disable();
            _input.Dispose();
            _input = null;
        }

        private void HandleSeatRequested(SeatRequestData data)
        {
            Seat seat = data.seat;
            if (seat == null || _seat != null || _stateManager == null) return;
            if (_walkUp != null && _walkUp.Ignores(seat)) return; // the press that stops the walk to it
            if (!CanSit())
            {
                GameLog.Info(TAG, $"Can't sit on {seat.name} now (busy, fighting, weapon drawn, airborne or swimming)");
                return;
            }
            _wanted = seat;
            if (_walkUp == null || _config == null || !seat.IsUsable
                || !_walkUp.TryStart(this, seat, seat.Approach.position, seat.Approach.forward, _config.walk)) SitDown(seat);
        }

        private bool CanSit() => !(_stateManager.IsBusy || _stateManager.IsInCombat || _stateManager.IsAggroed
                                   || _stateManager.IsAirborne || _stateManager.IsSwimming || _stateManager.IsDrinking
                                   || _stateManager.IsDodging);

        string IWalkUpUser.WalkUpRefusal
        {
            get
            {
                if (_wanted == null || !_wanted.isActiveAndEnabled) return "the seat is gone";
                if (_wanted.Occupant != null) return "someone sits there";
                return CanSit() ? null : "fighting";
            }
        }

        void IWalkUpUser.WalkUpArrived(bool blocked) => SitDown(_wanted);

        void IWalkUpUser.WalkUpStopped() => _wanted = null;

        private void SitDown(Seat seat)
        {
            _wanted = null;
            if (seat == null || !seat.TryOccupy(gameObject)) return;
            _seat = seat;
            _heldMove = Vector2.zero;
            PlayerWalkUp.IsNewMove(MoveInput(), ref _heldMove);
            _sitFrame = Time.frameCount;
            _lockedFrames = 0;
            _fromPosition = transform.position;
            _fromRotation = transform.rotation;
            _sitTime = 0f;
            _isSittingDown = _config != null;
            if (_isSittingDown)
            {
                float distance = Vector3.Distance(_fromPosition, seat.SitAnchor.position);
                _slideTime = SlideTime(distance, _config.sitDownTime - _config.sitMoveStart, _config.sitMoveSpeed);
            }
            else Place(seat.SitAnchor.position, AnchorRotation());
            _stateManager.SetSeated(true, _isSittingDown ? SitDownHash : seat.SitStateHash);
            GameLog.Info(TAG, $"Player sits on {seat.name}");
        }

        private Quaternion AnchorRotation() => Quaternion.Euler(0f, _seat.SitAnchor.eulerAngles.y, 0f);

        /// <summary>
        /// Pure (tested): seconds the body slides over <paramref name="distance"/>, <paramref name="least"/> or longer, so that
        /// it never passes <paramref name="speed"/>: a smooth step moves at 1.5 times its mean speed halfway.
        /// </summary>
        public static float SlideTime(float distance, float least, float speed) =>
            Mathf.Max(0.05f, least, speed > 0f ? 1.5f * distance / speed : 0f);

        // PlayerController leaves a seated body alone, so nothing moves the CharacterController meanwhile.
        private void TickSitDown()
        {
            _sitTime += Time.deltaTime;
            float t = Mathf.Clamp01((_sitTime - _config.sitMoveStart) / _slideTime);
            float eased = t * t * (3f - 2f * t);
            Quaternion facing = AnchorRotation();
            if (t < 1f)
            {
                transform.SetPositionAndRotation(Vector3.Lerp(_fromPosition, _seat.SitAnchor.position, eased),
                    Quaternion.Slerp(_fromRotation, facing, eased));
                return;
            }
            if (_sitTime < _config.sitDownTime) return;
            _isSittingDown = false;
            Place(_seat.SitAnchor.position, facing);
            _stateManager.SetSeated(true, _seat.SitStateHash);
        }

        private void Update()
        {
            if (ReferenceEquals(_seat, null)) return;
            _lockedFrames = CursorManager.IsLocked ? _lockedFrames + 1 : 0;
            // _seat == null here = destroyed with its region (unload, load): stand up, else IsSeated stays on for good.
            if (_seat == null || _stateManager == null || _stateManager.IsDead || _stateManager.IsIncapacitated || _stateManager.IsScriptedHold
                || _stateManager.IsAggroed || _seat.Occupant != gameObject || !_seat.isActiveAndEnabled)
            {
                StandUp(true);
                return;
            }
            if (Time.frameCount > _sitFrame && _lockedFrames >= 2 && AnyActionPressed())
            {
                StandUp(true);
                return;
            }
            if (_isSittingDown) TickSitDown();
        }

        private Vector2 MoveInput() => _input != null ? _input.Player.Move.ReadValue<Vector2>() : Vector2.zero;

        private bool AnyActionPressed()
        {
            if (_input == null) return false;
            var p = _input.Player;
            if (PlayerWalkUp.IsNewMove(MoveInput(), ref _heldMove)) return true;
            return p.Jump.WasPressedThisFrame() || p.Attack.WasPressedThisFrame() || p.Dodge.WasPressedThisFrame()
                   || p.Interact.WasPressedThisFrame() || p.Block.WasPressedThisFrame() || p.Crouch.WasPressedThisFrame()
                   || p.DrawWeapon.WasPressedThisFrame() || p.Kick.WasPressedThisFrame() || p.Execute.WasPressedThisFrame()
                   || p.Torch.WasPressedThisFrame()
                   || p.ActionBar1.WasPressedThisFrame() || p.ActionBar2.WasPressedThisFrame()
                   || p.ActionBar3.WasPressedThisFrame() || p.ActionBar4.WasPressedThisFrame()
                   || p.ActionBar5.WasPressedThisFrame() || p.ActionBar6.WasPressedThisFrame();
        }

        /// <summary>
        /// Stands up off the seat. <paramref name="moveToApproach"/>: set the body on the seat's approach point (false for a
        /// load, which places the player itself).
        /// </summary>
        public void StandUp(bool moveToApproach)
        {
            // ReferenceEquals: a seat destroyed with its region (a load reloads it before the player restore) is Unity-null
            // but still held — the seated state must be cleared all the same.
            if (ReferenceEquals(_seat, null)) return;
            Seat seat = _seat;
            _seat = null;
            _isSittingDown = false;
            bool seatAlive = seat != null;
            if (moveToApproach && seatAlive && seat.Approach != null)
                Place(seat.Approach.position, Quaternion.Euler(0f, seat.Approach.eulerAngles.y, 0f));
            if (_controller != null) _controller.ResetVerticalVelocity();
            if (_stateManager != null) _stateManager.SetSeated(false);
            if (seatAlive) seat.Release(gameObject);
            GameLog.Info(TAG, $"Player stands up from {(seatAlive ? seat.name : "a removed seat")}");
        }

        // A CharacterController overrides a direct transform write: off, place, on.
        private void Place(Vector3 position, Quaternion rotation)
        {
            bool cc = _characterController != null && _characterController.enabled;
            if (cc) _characterController.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            if (cc) _characterController.enabled = true;
        }
    }
}
