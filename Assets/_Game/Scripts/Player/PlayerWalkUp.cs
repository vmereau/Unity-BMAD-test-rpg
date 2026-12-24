using Game.Core;
using Game.World;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Player
{
    /// <summary>What the player walks up to something for (<see cref="PlayerWalkUp"/>).</summary>
    public interface IWalkUpUser
    {
        /// <summary>Why the walk (or the hold after it) has to stop now, or null. Asked every frame.</summary>
        string WalkUpRefusal { get; }

        /// <summary>He is there, turned. <paramref name="blocked"/>: something held him up on the way.</summary>
        void WalkUpArrived(bool blocked);

        /// <summary>The walk, or the hold, was cut short (another action, a hit, <see cref="WalkUpRefusal"/>…).</summary>
        void WalkUpStopped();
    }

    /// <summary>
    /// Walks the player to a ladder, a door or a seat before he uses it (spec-ladder-walk-up, spec-door-and-seat-walk-up): a
    /// short path over plain NavMesh floor, then a turn, moved by <c>PlayerController.Drive</c>. Not part of
    /// <c>IsBusy</c>: any action cancels it and happens the same frame. <see cref="Hold"/> keeps him in place with the same
    /// ways out, for a clip played on arrival.
    /// </summary>
    [DefaultExecutionOrder(-11)] // before its users, and before PlayerController: a step, or an input that cancels it, counts this frame
    public class PlayerWalkUp : MonoBehaviour
    {
        private const string TAG = "[WalkUp]";
        private const float INPUT_DEADZONE = 0.2f;
        private const float MOVED_SQR = 0.25f; // further than this from where he should be: placed elsewhere
        private const int WALKABLE = 1 << 0; // NavMesh area 0, Unity's built-in "Walkable"
        private const float SAMPLE_RADIUS = 0.5f; // the end may be nearer the target than the NavMesh reaches

        [SerializeField] private PlayerStateManager _stateManager;
        [SerializeField] private CharacterController _characterController;
        [SerializeField] private PlayerController _controller;
        [SerializeField] private PlayerHealth _health;

        private InputSystem_Actions _input;
        private NavMeshPath _path;
        private IWalkUpUser _user;
        private Object _target;
        private string _targetName;
        private WalkUp _walk; // null while holding
        private Vector3 _holdFacing;
        private Vector2 _heldMove; // the move keys down at the press, -1 / 0 / 1 per axis: held on, they don't cancel
        private Vector3 _lastPosition; // last frame, with how long that frame was: tells a teleport from a step
        private float _lastDelta;
        private uint _damage;
        private int _startFrame;
        private int _lockedFrames; // frames in a row with the cursor locked: the click that relocks it cancels nothing
        private Object _cancelledTarget; // E on the thing being walked to only stops: its request comes after the cancel
        private int _cancelFrame = -1;

        /// <summary>Walking somewhere, or held there.</summary>
        public bool IsActive => _user != null;

        private void Awake()
        {
            if (_stateManager == null) _stateManager = GetComponent<PlayerStateManager>();
            if (_characterController == null) _characterController = GetComponent<CharacterController>();
            if (_controller == null) _controller = GetComponent<PlayerController>();
            if (_health == null) _health = GetComponent<PlayerHealth>();
            _path = new NavMeshPath();
            if (_stateManager != null && _characterController != null && _controller != null) return;
            GameLog.Error(TAG, "PlayerStateManager, CharacterController or PlayerController missing — no walking up to things");
            enabled = false;
        }

        private void OnEnable()
        {
            _input = new InputSystem_Actions();
            _input.Player.Enable();
        }

        private void OnDisable()
        {
            Cancel();
            if (_input == null) return; // Guard: Awake may disable before OnEnable runs
            _input.Player.Disable();
            _input.Dispose();
            _input = null;
        }

        /// <summary>A request for <paramref name="target"/> made now is the press that stops the walk to it: leave it alone.</summary>
        public bool Ignores(Object target) =>
            _user != null && _target == target || _cancelFrame == Time.frameCount && _cancelledTarget == target;

        /// <summary>Why he can't use anything now, or null.</summary>
        public string UnableReason()
        {
            if (_stateManager == null) return "not set up";
            if (_stateManager.IsBusy) return "busy";
            if (_stateManager.IsAttacking || _stateManager.IsBlocking || _stateManager.IsAiming) return "fighting";
            if (_stateManager.IsAirborne || _stateManager.IsSwimming || _stateManager.IsDodging) return "airborne, swimming or dodging";
            return _stateManager.IsDrinking ? "drinking" : null;
        }

        /// <summary>
        /// Starts walking to <paramref name="end"/>, to face <paramref name="facing"/> there. False when he can't, or when there
        /// is no short way over plain floor (a door, a burrow or a ladder in between): do without the walk.
        /// </summary>
        public bool TryStart(IWalkUpUser user, Object target, Vector3 end, Vector3 facing, WalkUpSettings settings)
        {
            if (!isActiveAndEnabled || user == null || target == null || UnableReason() != null) return false;
            if (!TryPlan(end, settings.longest, out Vector3[] corners)) return false;
            Cancel();
            _user = user;
            _target = target;
            _targetName = target.name;
            _walk = new WalkUp(corners, facing, settings);
            Watch();
            return true;
        }

        /// <summary>
        /// Called from <see cref="IWalkUpUser.WalkUpArrived"/>: he stays there, turned to <paramref name="facing"/>, until
        /// <see cref="Release"/> or until something cancels it.
        /// </summary>
        public void Hold(IWalkUpUser user, Object target, Vector3 facing)
        {
            _user = user;
            _target = target;
            _targetName = target != null ? target.name : "";
            _walk = null;
            _holdFacing = facing;
        }

        /// <summary>Ends a hold: its user is done, and isn't told.</summary>
        public void Release()
        {
            _user = null;
            _target = null;
            _walk = null;
        }

        /// <summary>Stops a walk or a hold from outside (a load, another component taking the body).</summary>
        public void Cancel()
        {
            if (_user == null) return;
            IWalkUpUser user = _user;
            Release();
            user.WalkUpStopped();
        }

        private void Watch()
        {
            _heldMove = Keys(MoveInput());
            _lockedFrames = 0;
            _startFrame = Time.frameCount;
            _damage = _health != null ? _health.DamageRevision : 0;
            _lastPosition = transform.position;
            _lastDelta = 0f; // nothing to compare with yet
        }

        private void Update()
        {
            if (_user == null) return;
            string stop = StopReason();
            if (stop != null)
            {
                GameLog.Info(TAG, $"Player stops at {_targetName}: {stop}");
                _cancelledTarget = _target;
                _cancelFrame = Time.frameCount;
                Cancel();
                return;
            }
            if (_walk == null)
            {
                Drive(Vector3.zero, 0f, _holdFacing);
                return;
            }
            WalkUp.State state = _walk.Tick(transform.position, transform.forward, Time.deltaTime);
            if (state == WalkUp.State.Walking || state == WalkUp.State.Turning)
            {
                Drive(_walk.Direction, _walk.StepLimit, _walk.Facing);
                return;
            }
            IWalkUpUser user = _user;
            Release(); // the user may start a hold, or another walk
            user.WalkUpArrived(state == WalkUp.State.Blocked);
            // Held from this frame on: without a drive a move key still down would walk him off the spot for a frame.
            if (_user != null && _walk == null) Drive(Vector3.zero, 0f, _holdFacing);
        }

        private void Drive(Vector3 direction, float step, Vector3 facing)
        {
            _controller.Drive(direction, step, facing);
            _lastPosition = transform.position;
            _lastDelta = Time.deltaTime;
        }

        private string StopReason()
        {
            if (_target == null) return "it is gone";
            if (_stateManager.IsInDialogue) return "in a dialogue";
            string reason = UnableReason() ?? _user.WalkUpRefusal;
            if (reason != null) return reason;
            if (_health != null && _health.DamageRevision != _damage) return "hit";
            Vector3 expected = _lastPosition + _characterController.velocity * _lastDelta;
            if (_lastDelta > 0f && (transform.position - expected).sqrMagnitude > MOVED_SQR) return "placed elsewhere";
            _lockedFrames = CursorManager.IsLocked ? _lockedFrames + 1 : 0;
            return Time.frameCount > _startFrame && _lockedFrames >= 2 && AnyActionPressed() ? "another action" : null;
        }

        private bool TryPlan(Vector3 end, float longest, out Vector3[] corners)
        {
            corners = null;
            if (!TrySample(transform.position, out Vector3 from) || !TrySample(end, out Vector3 to)) return false;
            if (!NavMesh.CalculatePath(from, to, WALKABLE, _path) || _path.status != NavMeshPathStatus.PathComplete) return false;
            Vector3[] path = _path.corners;
            // The first corner is where he stands. A path that is a single point still ends at the target.
            corners = new Vector3[Mathf.Max(1, path.Length - 1)];
            for (int i = 0; i < corners.Length - 1; i++) corners[i] = path[i + 1];
            corners[corners.Length - 1] = end;
            return WalkUp.Length(transform.position, corners) <= longest;
        }

        private static bool TrySample(Vector3 point, out Vector3 onMesh)
        {
            bool found = NavMesh.SamplePosition(point, out NavMeshHit hit, SAMPLE_RADIUS, WALKABLE);
            onMesh = hit.position;
            return found;
        }

        /// <summary>Nothing but floor in a straight line from where he stands to <paramref name="end"/>.</summary>
        public bool IsClearTo(Vector3 end) =>
            TrySample(transform.position, out Vector3 from) && TrySample(end, out Vector3 to)
            && !NavMesh.Raycast(from, to, out _, WALKABLE);

        /// <summary>
        /// Whether a move key went down since the press (tested in LadderRulesTests). The keys <paramref name="held"/> then
        /// don't count until they are let go, one by one: a diagonal is never released in one frame.
        /// </summary>
        internal static bool IsNewMove(Vector2 move, ref Vector2 held)
        {
            Vector2 keys = Keys(move);
            bool added = keys.x != 0f && keys.x != held.x || keys.y != 0f && keys.y != held.y;
            held = keys;
            return added;
        }

        private static Vector2 Keys(Vector2 move) => new Vector2(
            Mathf.Abs(move.x) > INPUT_DEADZONE ? Mathf.Sign(move.x) : 0f, Mathf.Abs(move.y) > INPUT_DEADZONE ? Mathf.Sign(move.y) : 0f);

        private Vector2 MoveInput() => _input != null ? _input.Player.Move.ReadValue<Vector2>() : Vector2.zero;

        private bool AnyActionPressed()
        {
            if (_input == null) return false;
            if (IsNewMove(MoveInput(), ref _heldMove)) return true;
            var p = _input.Player;
            return p.Jump.WasPressedThisFrame() || p.Attack.WasPressedThisFrame() || p.Dodge.WasPressedThisFrame()
                   || p.Interact.WasPressedThisFrame() || p.Block.WasPressedThisFrame() || p.Crouch.WasPressedThisFrame()
                   || p.DrawWeapon.WasPressedThisFrame() || p.Kick.WasPressedThisFrame() || p.Execute.WasPressedThisFrame()
                   || p.Torch.WasPressedThisFrame()
                   || p.ActionBar1.WasPressedThisFrame() || p.ActionBar2.WasPressedThisFrame()
                   || p.ActionBar3.WasPressedThisFrame() || p.ActionBar4.WasPressedThisFrame()
                   || p.ActionBar5.WasPressedThisFrame() || p.ActionBar6.WasPressedThisFrame();
        }
    }
}
