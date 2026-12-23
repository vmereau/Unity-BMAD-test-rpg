using Game.Core;
using Game.Inventory;
using Game.World;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// The player opens a door with his hand (spec-door-and-seat-walk-up): <c>DoorSystem</c> hands him the door once its lock is
    /// settled, he walks up to the free edge of the leaf (<see cref="PlayerWalkUp"/>), pushes, and the leaf swings away from
    /// him when the hand gets there. Any action lets go: before the push the door stays shut, after it he just walks on.
    /// Where no short walk leads there the door opens at once.
    /// </summary>
    [DefaultExecutionOrder(-10)] // after PlayerWalkUp: the clip starts the frame the walk ends
    public class PlayerDoorOpening : MonoBehaviour, IDoorOpener, IWalkUpUser
    {
        private const string TAG = "[Door]";
        private static readonly int RightHash = Animator.StringToHash("Activity_open door");
        private static readonly int LeftHash = Animator.StringToHash("Activity_open door left");

        [SerializeField] private WalkUpConfigSO _config;
        [SerializeField] private PlayerWalkUp _walkUp;
        [SerializeField] private PlayerStateManager _stateManager;
        [SerializeField] private PlayerAnimationDriver _animationDriver;
        [SerializeField] private EquipmentSystem _equipment;

        private DoorInteractable _door; // walked to or being pushed
        private Vector3 _facing;
        private bool _isPushing;
        private bool _hasPushed;
        private float _time; // seconds into the clip
        private int _clip;
        private bool _warnedClip;

        private void Awake()
        {
            if (_walkUp == null) _walkUp = GetComponent<PlayerWalkUp>();
            if (_stateManager == null) _stateManager = GetComponent<PlayerStateManager>();
            if (_animationDriver == null) _animationDriver = GetComponent<PlayerAnimationDriver>();
            if (_equipment == null) _equipment = GetComponent<EquipmentSystem>();
            if (_config != null && _walkUp != null && _stateManager != null && _animationDriver != null) return;
            GameLog.Error(TAG, "WalkUpConfig, PlayerWalkUp, PlayerStateManager or PlayerAnimationDriver missing — doors open by themselves");
            enabled = false;
        }

        public bool TryOpen(DoorInteractable door)
        {
            if (!isActiveAndEnabled || door == null) return false;
            if (_walkUp.Ignores(door)) return true; // the press that stops the walk, or the push, does nothing else
            if (!door.TryGetSwing(out DoorSwing swing)) return false;

            Vector3 side = swing.SideOf(transform.position);
            Vector3 hand = swing.HandPoint(transform.position, _config.doorHandleInset);
            Vector3 right = Vector3.Cross(Vector3.up, -side); // of someone facing the leaf
            bool leftHand = Vector3.Dot(hand - swing.MiddleAt(0f), right) < 0f && !IsOffhandTaken();
            Vector3 stand = StandPoint(hand, side, leftHand, _config.doorStandDistance, _config.doorHandSide);
            stand.y = door.transform.position.y;
            if (!_walkUp.TryStart(this, door, stand, -side, _config.walk)) return false;
            _door = door;
            _facing = -side;
            _clip = leftHand ? LeftHash : RightHash;
            _isPushing = false;
            _hasPushed = false;
            return true;
        }

        /// <summary>
        /// Pure (tested): where the body stands so that its hand reaches <paramref name="hand"/> on a leaf whose face looks
        /// along <paramref name="side"/>.
        /// </summary>
        public static Vector3 StandPoint(Vector3 hand, Vector3 side, bool leftHand, float distance, float handSide)
        {
            Vector3 right = Vector3.Cross(Vector3.up, -side);
            return hand + side * distance + right * (leftHand ? handSide : -handSide);
        }

        private bool IsOffhandTaken() => _equipment != null && _equipment.GetEquipped(EquipmentSlot.Offhand) != null;

        string IWalkUpUser.WalkUpRefusal
        {
            get
            {
                if (_door == null || !_door.isActiveAndEnabled) return "the door is gone";
                if (_hasPushed) return null;
                if (_door.IsOpen) return "it is open already";
                return _door.Lockable != null && _door.Lockable.IsLocked ? "it was locked again" : null;
            }
        }

        void IWalkUpUser.WalkUpArrived(bool blocked)
        {
            if (blocked || _stateManager.IsSneaking) // held up, or crouching along: no clip
            {
                Push();
                _door = null;
                return;
            }
            _isPushing = true;
            _time = 0f;
            _walkUp.Hold(this, _door, _facing);
        }

        void IWalkUpUser.WalkUpStopped()
        {
            // An NPC opened it for himself meanwhile: it stays open for the player, not shut behind the NPC.
            if (_door != null && !_hasPushed && _door.IsOpen) _door.CancelNpcRestore();
            _door = null;
            if (!_isPushing) return;
            _isPushing = false;
            _animationDriver.StopActivity(true);
        }

        private void Update()
        {
            if (!_isPushing) return;
            if (!_animationDriver.PlayActivity(_clip, _config.doorBlend) && !_warnedClip)
            {
                _warnedClip = true;
                GameLog.Warn(TAG, "Door clip missing on the controller — run Tools/Characters/Build Activity Clips");
            }
            _time += Time.deltaTime;
            if (!_hasPushed && _time >= _config.doorPushTime) Push();
            if (_time < _config.doorClipTime) return;
            _isPushing = false;
            _door = null;
            _walkUp.Release();
            _animationDriver.StopActivity(false);
        }

        private void Push()
        {
            _hasPushed = true;
            if (_door == null) return;
            _door.CancelNpcRestore(); // an NPC may have come through during the walk: what the player does stands
            if (!_door.IsOpen) _door.ToggleOpen(transform.position);
        }
    }
}
