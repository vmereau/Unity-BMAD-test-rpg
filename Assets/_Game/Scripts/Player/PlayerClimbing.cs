using Game.Core;
using Game.Inventory;
using Game.World;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Player
{
    /// <summary>
    /// The player climbs a <see cref="Ladder"/> (spec-climbable-ladders-arrival-towers): <c>Ladder.Interact</c> raises
    /// <c>OnLadderRequested</c> from either end. He first walks to that end and turns to the rungs (<see cref="LadderApproach"/>,
    /// moved by <c>PlayerController.Drive</c>, not part of <c>IsBusy</c>; any action cancels it), then the climb starts. Forward / back climb up / down, the camera stays free, the top and the foot
    /// step off by themselves, Jump or Dodge lets go (normal fall and fall damage). A stagger, a knockout, death, a story
    /// hold or the ladder going away lets go too. The weapon goes back in its sheath (<c>PlayerCombat</c>) and the torch is
    /// hidden meanwhile. The CharacterController is off during the climb: this component places the body. Not saved: a save
    /// records the nearest end, a load lets go.
    /// </summary>
    [DefaultExecutionOrder(-10)] // before PlayerController: the walk's direction, or an input that cancels it, counts this frame
    public class PlayerClimbing : MonoBehaviour
    {
        private const string TAG = "[Ladder]";
        private const float INPUT_DEADZONE = 0.2f;
        private const float MOVED_SQR = 0.25f; // further than this from where the climb put him: placed elsewhere
        private const int WALKABLE = 1 << 0; // NavMesh area 0, Unity's built-in "Walkable"
        private const float SAMPLE_RADIUS = 0.5f; // the climb starts nearer the rungs than the NavMesh may reach

        [SerializeField] private GameEventSO_LadderRequest _onLadderRequested;
        [SerializeField] private PlayerStateManager _stateManager;
        [SerializeField] private CharacterController _characterController;
        [SerializeField] private PlayerController _controller;
        [SerializeField] private PlayerAnimationDriver _animationDriver;
        [SerializeField] private EquipmentVisuals _equipmentVisuals;
        [SerializeField] private PlayerHealth _health;

        private InputSystem_Actions _input;
        private LadderClimb _climb;
        private int _heldInput; // the way the stick was held when getting on, ignored until released (no climbing straight back off)
        private int _lockedFrames; // frames in a row with the cursor locked: the click that relocks it lets nothing go
        private bool _warnedClips;
        private Vector3 _placed; // where the climb put him last frame

        // The walk to the ladder, before the climb.
        private LadderApproach _walk;
        private NavMeshPath _path;
        private Vector2 _heldMove; // the move keys down at the press, -1 / 0 / 1 per axis: held on, they don't cancel
        private Vector3 _walkPosition; // last frame, with how long that frame was: tells a teleport from a step
        private float _walkDelta;
        private uint _walkDamage;
        private int _walkFrame;
        private Ladder _cancelledLadder; // E on the ladder being walked to only stops: its request may come after the cancel
        private int _cancelFrame = -1;

        /// <summary>The ladder climbed, or null.</summary>
        public Ladder CurrentLadder => _climb != null ? _climb.Ladder : null;

        /// <summary>Where a save made now should put the player: the nearest end of the ladder while on one.</summary>
        public bool TryGetStandPose(out Vector3 position, out Quaternion rotation)
        {
            position = default;
            rotation = default;
            if (_climb == null || _climb.Ladder == null) return false;
            position = _climb.Ladder.StandAt(_climb.Ladder.EndNearest(_climb.Position));
            rotation = _climb.Ladder.ClimbRotation;
            return true;
        }

        private void Awake()
        {
            if (_stateManager == null) _stateManager = GetComponent<PlayerStateManager>();
            if (_characterController == null) _characterController = GetComponent<CharacterController>();
            if (_controller == null) _controller = GetComponent<PlayerController>();
            if (_animationDriver == null) _animationDriver = GetComponent<PlayerAnimationDriver>();
            if (_equipmentVisuals == null) _equipmentVisuals = GetComponent<EquipmentVisuals>();
            if (_health == null) _health = GetComponent<PlayerHealth>();
            _path = new NavMeshPath();
            if (_onLadderRequested == null) GameLog.Warn(TAG, "No OnLadderRequested event — the player can't climb");
            if (_stateManager != null && _characterController != null) return;
            GameLog.Error(TAG, "PlayerStateManager or CharacterController missing — PlayerClimbing disabled");
            enabled = false;
        }

        private void OnEnable()
        {
            _input = new InputSystem_Actions();
            _input.Player.Enable();
            if (_onLadderRequested != null) _onLadderRequested.AddListener(HandleLadderRequested);
        }

        private void OnDisable()
        {
            if (_onLadderRequested != null) _onLadderRequested.RemoveListener(HandleLadderRequested);
            LetGo(true);
            if (_input == null) return; // Guard: Awake may disable before OnEnable runs
            _input.Player.Disable();
            _input.Dispose();
            _input = null;
        }

        private void HandleLadderRequested(LadderRequestData data)
        {
            if (data.ladder == null || data.ladder.Config == null || _climb != null) return;
            if (_walk != null && _walk.Ladder == data.ladder) return; // the same press cancels it in Update
            if (_cancelFrame == Time.frameCount && _cancelledLadder == data.ladder) return;
            string reason = RefusalReason(data);
            if (reason != null)
            {
                GameLog.Info(TAG, $"Can't climb {data.ladder.name} now: {reason}");
                return;
            }
            if (TryPlanWalk(data, out Vector3[] corners)) StartWalk(data, corners);
            else GetOn(data);
        }

        private void GetOn(LadderRequestData data)
        {
            _walk = null;
            _climb = new LadderClimb(data.ladder, transform, true, data.end);
            _placed = transform.position;
            _heldInput = InputDirection();
            _lockedFrames = 0;
            _characterController.enabled = false;
            if (_equipmentVisuals != null) _equipmentVisuals.SetHandsFree(true);
            _stateManager.SetClimbing(true);
            GameLog.Info(TAG, $"Player gets on {data.ladder.name} at the {data.end}");
        }

        private string RefusalReason(LadderRequestData data) =>
            UnableReason() ?? (data.ladder.CanGetOn(data.end, true) ? null : "someone is on it");

        private string UnableReason()
        {
            if (_stateManager.IsBusy) return "busy";
            if (_stateManager.IsAttacking || _stateManager.IsBlocking || _stateManager.IsAiming) return "fighting";
            if (_stateManager.IsAirborne || _stateManager.IsSwimming || _stateManager.IsDodging) return "airborne, swimming or dodging";
            return _stateManager.IsDrinking ? "drinking" : null;
        }

        // --- The walk to the ladder ---

        // Where the climb starts at an end.
        private static Vector3 StartPoint(Ladder ladder, LadderEnd end) =>
            end == LadderEnd.Top ? ladder.TopStand : ladder.PointAt(0f, 0f);

        // Over plain floor only: a door, a burrow or another ladder on the way is no short walk.
        private bool TryPlanWalk(LadderRequestData data, out Vector3[] corners)
        {
            corners = null;
            Vector3 start = StartPoint(data.ladder, data.end);
            if (_controller == null || !TrySample(transform.position, out Vector3 from) || !TrySample(start, out Vector3 to)) return false;
            if (!NavMesh.CalculatePath(from, to, WALKABLE, _path) || _path.status != NavMeshPathStatus.PathComplete) return false;
            Vector3[] path = _path.corners;
            // The first corner is where he stands. A path that is a single point still ends at the ladder.
            corners = new Vector3[Mathf.Max(1, path.Length - 1)];
            for (int i = 0; i < corners.Length - 1; i++) corners[i] = path[i + 1];
            corners[corners.Length - 1] = start;
            return LadderApproach.Length(transform.position, corners) <= data.ladder.Config.walkUpLongest;
        }

        private static bool TrySample(Vector3 point, out Vector3 onMesh)
        {
            bool found = NavMesh.SamplePosition(point, out NavMeshHit hit, SAMPLE_RADIUS, WALKABLE);
            onMesh = hit.position;
            return found;
        }

        private void StartWalk(LadderRequestData data, Vector3[] corners)
        {
            _walk = new LadderApproach(data.ladder, data.end, corners);
            _heldMove = Keys(MoveInput());
            _lockedFrames = 0;
            _walkFrame = Time.frameCount;
            _walkDamage = _health != null ? _health.DamageRevision : 0;
            _walkPosition = transform.position;
            _walkDelta = 0f; // nothing to compare with yet
        }

        private void TickWalk()
        {
            LadderApproach walk = _walk;
            string stop = WalkStopReason();
            if (stop != null)
            {
                StopWalk(stop);
                return;
            }
            LadderApproach.State state = walk.Tick(transform.position, transform.forward, Time.deltaTime);
            if (state == LadderApproach.State.Walking || state == LadderApproach.State.Turning)
            {
                _controller.Drive(walk.Direction, walk.StepLimit, walk.Facing);
                _walkPosition = transform.position;
                _walkDelta = Time.deltaTime;
                return;
            }
            var data = new LadderRequestData { ladder = walk.Ladder, end = walk.End };
            string reason = RefusalReason(data);
            if (reason == null && state == LadderApproach.State.Blocked && !CanSlideOn(walk)) reason = "the way is blocked";
            if (reason != null)
            {
                StopWalk(reason);
                return;
            }
            GetOn(data);
        }

        // Held up close to the end, with nothing but floor in between: getting on covers the rest.
        private bool CanSlideOn(LadderApproach walk)
        {
            Vector3 start = StartPoint(walk.Ladder, walk.End);
            LadderConfigSO config = walk.Ladder.Config;
            return Vector3.Distance(transform.position, start) <= config.mountTime * config.mountSpeed
                   && TrySample(transform.position, out Vector3 from) && TrySample(start, out Vector3 to)
                   && !NavMesh.Raycast(from, to, out _, WALKABLE);
        }

        private string WalkStopReason()
        {
            if (_walk.Ladder == null || !_walk.Ladder.isActiveAndEnabled) return "the ladder is gone";
            if (_stateManager.IsInDialogue) return "in a dialogue";
            string unable = UnableReason();
            if (unable != null) return unable;
            if (_health != null && _health.DamageRevision != _walkDamage) return "hit";
            Vector3 expected = _walkPosition + _characterController.velocity * _walkDelta;
            if (_walkDelta > 0f && (transform.position - expected).sqrMagnitude > MOVED_SQR) return "placed elsewhere";
            _lockedFrames = CursorManager.IsLocked ? _lockedFrames + 1 : 0;
            return Time.frameCount > _walkFrame && _lockedFrames >= 2 && AnyActionPressed() ? "another action" : null;
        }

        private void StopWalk(string reason)
        {
            GameLog.Info(TAG, $"Player stops walking to {(_walk.Ladder != null ? _walk.Ladder.name : "the ladder")}: {reason}");
            _cancelledLadder = _walk.Ladder;
            _cancelFrame = Time.frameCount;
            _walk = null;
        }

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
                   || p.ActionBar1.WasPressedThisFrame() || p.ActionBar2.WasPressedThisFrame()
                   || p.ActionBar3.WasPressedThisFrame() || p.ActionBar4.WasPressedThisFrame()
                   || p.ActionBar5.WasPressedThisFrame() || p.ActionBar6.WasPressedThisFrame();
        }

        // --- The climb ---

        private void Update()
        {
            if (_walk != null) TickWalk();
            if (_climb == null) return;
            Ladder ladder = _climb.Ladder;
            if ((transform.position - _placed).sqrMagnitude > MOVED_SQR)
            {
                GameLog.Info(TAG, "Player was placed elsewhere: off the ladder");
                Release(false);
                return;
            }
            if (ladder == null || !ladder.isActiveAndEnabled || _stateManager.IsDead || _stateManager.IsIncapacitated
                || _stateManager.IsScriptedHold)
            {
                LetGo(true);
                return;
            }
            _lockedFrames = CursorManager.IsLocked ? _lockedFrames + 1 : 0;
            if (_lockedFrames >= 2 && !_stateManager.IsInDialogue && _climb.CanLetGo
                && (_input.Player.Jump.WasPressedThisFrame() || _input.Player.Dodge.WasPressedThisFrame()))
            {
                GameLog.Info(TAG, "Player lets go");
                LetGo(true);
                return;
            }

            int input = InputDirection();
            if (input != _heldInput) _heldInput = 0;
            _climb.Tick(_heldInput == 0 ? input : 0, Time.deltaTime);
            _placed = _climb.Position;
            transform.SetPositionAndRotation(_placed, _climb.Rotation);
            if (_climb.IsFinished)
            {
                GameLog.Info(TAG, $"Player steps off {ladder.name} at the {_climb.FinishedAt}");
                Release(false);
                return;
            }
            if (_animationDriver != null && !_animationDriver.PlayClimb(_climb.Pose) && !_warnedClips)
            {
                _warnedClips = true;
                GameLog.Warn(TAG, "Climb states missing on the controller — run Tools/Characters/Build Climb Clips");
            }
        }

        // -1 / 0 / +1; 0 with a menu or a dialogue open: he hangs on.
        private int InputDirection()
        {
            if (_input == null || !CursorManager.IsLocked || _stateManager.IsInDialogue) return 0;
            float y = _input.Player.Move.ReadValue<Vector2>().y;
            return y > INPUT_DEADZONE ? 1 : y < -INPUT_DEADZONE ? -1 : 0;
        }

        /// <summary>
        /// Ends a walk to a ladder. Off the ladder at once: he falls, or stands on the deck if he was already over it.
        /// <paramref name="place"/> false for a load, which places the player itself.
        /// </summary>
        public void LetGo(bool place)
        {
            _walk = null;
            if (_climb == null) return;
            bool falling = !_climb.IsOverDeck;
            bool pushOff = place && falling && _climb.Ladder != null && _climb.IsAboveAnother();
            Vector3 back = pushOff ? _climb.Ladder.ClimbRotation * Vector3.back * _climb.Ladder.Config.letGoPush : Vector3.zero;
            if (place) transform.position = _climb.ReleasePosition;
            Release(falling && place, back);
        }

        private void Release(bool falling, Vector3 push = default)
        {
            LadderClimb climb = _climb;
            _climb = null;
            climb.End();
            _characterController.enabled = true;
            // The controller still says "grounded" from before the climb: one short move tells it the truth, or he could jump off
            // thin air. The push takes him clear of a climber below.
            if (falling && gameObject.activeInHierarchy) _characterController.Move(push + Vector3.down * 0.01f);
            if (_controller != null) _controller.ResetVerticalVelocity();
            if (_animationDriver != null) _animationDriver.StopClimb(false);
            if (_equipmentVisuals != null && gameObject.activeInHierarchy) _equipmentVisuals.SetHandsFree(false);
            _stateManager.SetClimbing(false, falling);
        }
    }
}
