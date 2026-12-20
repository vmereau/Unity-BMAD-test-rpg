using Game.Core;
using Game.World;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// The player sits on a free <see cref="Seat"/> (spec-npc-activities-seats): <c>Seat.Interact</c> raises
    /// <c>OnSeatRequested</c>, the body goes onto the seat's anchor and plays the seat's clip (<c>PlayerAnimationDriver</c>
    /// through <see cref="PlayerStateManager.SetSeated"/>). Any move, jump, attack, dodge, interact, block, crouch, draw,
    /// kick, execute or action-bar key stands him up at the seat's approach point; so does a hit, a fight, a knockdown, death
    /// or a story hold. Camera stays free; the inventory and tabs stay open. Not saved: a save while seated records the
    /// approach point and a load stands him up.
    /// </summary>
    public class PlayerSeating : MonoBehaviour
    {
        private const string TAG = "[Seat]";
        private const float MOVE_THRESHOLD_SQR = 0.2f * 0.2f;

        [SerializeField] private GameEventSO_SeatRequest _onSeatRequested;
        [SerializeField] private PlayerStateManager _stateManager;
        [SerializeField] private CharacterController _characterController;
        [SerializeField] private PlayerController _controller;

        private InputSystem_Actions _input;
        private Seat _seat;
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
            if (_stateManager.IsBusy || _stateManager.IsInCombat || _stateManager.IsAggroed || _stateManager.IsAirborne
                || _stateManager.IsSwimming || _stateManager.IsDrinking || _stateManager.IsDodging)
            {
                GameLog.Info(TAG, $"Can't sit on {seat.name} now (busy, fighting, weapon drawn, airborne or swimming)");
                return;
            }
            if (!seat.TryOccupy(gameObject)) return;
            _seat = seat;
            _sitFrame = Time.frameCount;
            Transform anchor = seat.SitAnchor;
            Place(anchor.position, Quaternion.Euler(0f, anchor.eulerAngles.y, 0f));
            _stateManager.SetSeated(true, seat.SitStateHash);
            GameLog.Info(TAG, $"Player sits on {seat.name}");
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
            if (Time.frameCount > _sitFrame && _lockedFrames >= 2 && AnyActionPressed()) StandUp(true);
        }

        private bool AnyActionPressed()
        {
            if (_input == null) return false;
            var p = _input.Player;
            return p.Move.ReadValue<Vector2>().sqrMagnitude > MOVE_THRESHOLD_SQR
                   || p.Jump.WasPressedThisFrame() || p.Attack.WasPressedThisFrame() || p.Dodge.WasPressedThisFrame()
                   || p.Interact.WasPressedThisFrame() || p.Block.WasPressedThisFrame() || p.Crouch.WasPressedThisFrame()
                   || p.DrawWeapon.WasPressedThisFrame() || p.Kick.WasPressedThisFrame() || p.Execute.WasPressedThisFrame()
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
