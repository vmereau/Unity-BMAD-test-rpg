using Game.Core;
using Game.Inventory;
using Game.World;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// The player climbs a <see cref="Ladder"/> (spec-climbable-ladders-arrival-towers): <c>Ladder.Interact</c> raises
    /// <c>OnLadderRequested</c> from either end. He first walks to that end and turns to the rungs (<see cref="PlayerWalkUp"/>;
    /// any action cancels it), then the climb starts. Forward / back climb up / down, the camera stays free, the top and the foot
    /// step off by themselves, Jump or Dodge lets go (normal fall and fall damage). A stagger, a knockout, death, a story
    /// hold or the ladder going away lets go too. The weapon goes back in its sheath (<c>PlayerCombat</c>) and the torch is
    /// hidden meanwhile. The CharacterController is off during the climb: this component places the body. Not saved: a save
    /// records the nearest end, a load lets go.
    /// </summary>
    [DefaultExecutionOrder(-10)] // before PlayerController, after PlayerWalkUp: a climb starts the frame the walk ends
    public class PlayerClimbing : MonoBehaviour, IWalkUpUser
    {
        private const string TAG = "[Ladder]";
        private const float INPUT_DEADZONE = 0.2f;
        private const float MOVED_SQR = 0.25f; // further than this from where the climb put him: placed elsewhere

        [SerializeField] private GameEventSO_LadderRequest _onLadderRequested;
        [SerializeField] private PlayerStateManager _stateManager;
        [SerializeField] private CharacterController _characterController;
        [SerializeField] private PlayerController _controller;
        [SerializeField] private PlayerAnimationDriver _animationDriver;
        [SerializeField] private EquipmentVisuals _equipmentVisuals;
        [SerializeField] private PlayerWalkUp _walkUp;

        private InputSystem_Actions _input;
        private LadderClimb _climb;
        private int _heldInput; // the way the stick was held when getting on, ignored until released (no climbing straight back off)
        private int _lockedFrames; // frames in a row with the cursor locked: the click that relocks it lets nothing go
        private bool _warnedClips;
        private Vector3 _placed; // where the climb put him last frame

        private LadderRequestData _request; // the ladder walked to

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
            if (_walkUp == null) _walkUp = GetComponent<PlayerWalkUp>();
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
            if (_walkUp != null && _walkUp.Ignores(data.ladder)) return;
            string reason = RefusalReason(data);
            if (reason != null)
            {
                GameLog.Info(TAG, $"Can't climb {data.ladder.name} now: {reason}");
                return;
            }
            _request = data;
            if (_walkUp == null || !_walkUp.TryStart(this, data.ladder, StartPoint(data.ladder, data.end),
                    data.ladder.ClimbRotation * Vector3.forward, data.ladder.Config.WalkUp)) GetOn(data);
        }

        private void GetOn(LadderRequestData data)
        {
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

        private string UnableReason() => _walkUp != null ? _walkUp.UnableReason() : _stateManager.IsBusy ? "busy" : null;

        // --- The walk to the ladder (PlayerWalkUp) ---

        // Where the climb starts at an end.
        private static Vector3 StartPoint(Ladder ladder, LadderEnd end) =>
            end == LadderEnd.Top ? ladder.TopStand : ladder.PointAt(0f, 0f);

        string IWalkUpUser.WalkUpRefusal =>
            _request.ladder == null || !_request.ladder.isActiveAndEnabled ? "the ladder is gone" : null;

        void IWalkUpUser.WalkUpArrived(bool blocked)
        {
            LadderRequestData data = _request;
            string reason = RefusalReason(data);
            if (reason == null && blocked && !CanSlideOn(data)) reason = "the way is blocked";
            if (reason == null) GetOn(data);
            else GameLog.Info(TAG, $"Player doesn't get on {data.ladder.name}: {reason}");
        }

        void IWalkUpUser.WalkUpStopped() { }

        // Held up close to the end, with nothing but floor in between: getting on covers the rest.
        private bool CanSlideOn(LadderRequestData data)
        {
            Vector3 start = StartPoint(data.ladder, data.end);
            LadderConfigSO config = data.ladder.Config;
            return Vector3.Distance(transform.position, start) <= config.mountTime * config.mountSpeed && _walkUp.IsClearTo(start);
        }

        // --- The climb ---

        private void Update()
        {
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
            if (_walkUp != null) _walkUp.Cancel();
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
