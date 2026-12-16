using Game.Core;
using Game.Dialogue;
using UnityEngine;

namespace Game.Animations
{
    /// <summary>
    /// Plays the turn clips of an NPC that turns on the spot (spec-dialogue-turn-in-place) through
    /// <see cref="HumanoidAnimationBridge"/> and tells its brain how far the root turns with them. Polled: a turn lives while
    /// <see cref="Request"/> is called every frame, so whatever stops the asking ends it (<see cref="Tick"/>).
    /// </summary>
    public class TurnInPlacePlayer
    {
        private const string TAG = "[TurnInPlace]";
        private const int START_FRAMES = 2; // frames before a state asked for shows up in the Animator
        private const int MISSED_FRAMES = 2; // one frame without a request (the brain changing state), whichever updates first
        private const int CUT_FRAMES = 2; // frames left to a reaction to take the Base layer
        private const float MAX_WALK_WAIT = 1f; // s: stopped but still pushed around by other agents, it turns anyway
        private const float DONE_TIME = 0.9f; // left by itself past this clip time: the turn is complete, not cut

        private readonly HumanoidAnimationBridge _bridge;
        private readonly Transform _body;
        private readonly TurnInPlaceSetSO _set;
        private TurnInPlaceSetSO.Turn _turn; // null = not turning
        private float _angle;
        private float _time;
        private float _share;
        private int _lastState; // also while it blends out after StopTurn
        private int _cutFrame = -1 - CUT_FRAMES;
        private float _walkWait;
        private int _startFrame;
        private bool _shown; // the Animator has taken the running turn's state
        private int _requestFrame;
        private bool _checkedStates;
        private bool _hasStates;

        public TurnInPlacePlayer(HumanoidAnimationBridge bridge, Transform body, TurnInPlaceSetSO set)
        {
            _bridge = bridge;
            _body = body;
            _set = set;
        }

        /// <summary>
        /// The NPC wants to face a point <paramref name="angle"/> degrees to its right (- = left). True = handled: turn the
        /// root by <paramref name="yaw"/> degrees this frame and nothing else. False = no clips (or a fight), the caller turns it
        /// itself. <paramref name="tracking"/>: the point moves about, a turn starts at <c>trackAngle</c> only.
        /// </summary>
        public bool Request(float angle, bool tracking, float walkSpeed, float deltaTime, int frame, out float yaw)
        {
            yaw = 0f;
            if (_set == null || !HasStates() || _bridge.IsInCombat) return false;
            _requestFrame = frame;
            if (_turn != null)
            {
                yaw = Advance(deltaTime, frame);
                return true;
            }
            if (Mathf.Abs(angle) < TurnInPlaceRules.StartAngle(_set, tracking)) return true; // near enough: stands still
            // Asleep, getting up, still blending out of something: first things first.
            if (!_bridge.IsBaseLocomotion || _bridge.IsBaseInTransition || frame - _cutFrame <= CUT_FRAMES) return true;
            if (walkSpeed > _set.maxWalkSpeed && (_walkWait += deltaTime) < MAX_WALK_WAIT) return true;
            int index = TurnInPlaceRules.Pick(_set, angle);
            if (index < 0) return false; // no clip to that side

            TurnInPlaceSetSO.Turn turn = _set.turns[index];
            if (!_bridge.PlayTurn(turn.StateHash, TurnInPlaceRules.Amount(angle, turn.angle), _set.speed, _set.blendInTime)) return false;
            _turn = turn;
            _lastState = turn.StateHash;
            _angle = TurnInPlaceRules.Reach(angle, turn.angle);
            _time = _share = _walkWait = 0f;
            _startFrame = frame;
            _shown = false;
            return true;
        }

        /// <summary>Every frame: a turn nobody asks for any more blends out.</summary>
        public void Tick(int frame)
        {
            if (frame - _requestFrame <= MISSED_FRAMES) return;
            _walkWait = 0f;
            End();
        }

        public bool IsTurning => _turn != null;

        /// <summary>Blends a running turn out where it is; the next one waits for that blend.</summary>
        public void End()
        {
            if (_turn == null) return;
            _bridge.StopTurn(_turn.StateHash, _set.blendOutTime, notShownYet: !_shown);
            _turn = null;
        }

        /// <summary>A reaction (stagger, knockdown, knockout, death) takes the body: nothing of the turn may hold it back.</summary>
        public void Cut(int frame)
        {
            if (_lastState == 0) return;
            _turn = null;
            _cutFrame = frame;
            _bridge.DropTurnBlend(_lastState);
        }

        // Checked once: a controller built without the turns keeps the plain rotation, all the way to the player.
        private bool HasStates()
        {
            if (_checkedStates) return _hasStates;
            if (!_bridge.IsBaseLive) return false;
            _checkedStates = true;
            _hasStates = _set.turns.Length > 0;
            foreach (TurnInPlaceSetSO.Turn turn in _set.turns)
            {
                if (turn.clip != null && _bridge.HasBaseState(turn.StateHash)) continue;
                _hasStates = false;
                GameLog.Warn(TAG, $"{_body.name}: no Animator state for a turn of {_set.name} — run Tools/Characters/Build Turn In Place");
                break;
            }
            return _hasStates;
        }

        // Degrees of root turn for this frame: the same share of the turn as the clip shows.
        private float Advance(float deltaTime, int frame)
        {
            if (_bridge.TryGetTurnTime(_turn.StateHash, out float time))
            {
                _shown = true;
                _time = Mathf.Max(_time, TurnInPlaceRules.NextTime(time, _turn.clip.length, _set.speed * _bridge.Animator.speed, deltaTime));
                return YawTo(_turn.progress.Evaluate(_time));
            }
            if (_time <= 0f && frame - _startFrame <= START_FRAMES) return 0f;
            // The state left: at the end of its clip (finish the last degrees), or for a reaction or a fight (stay there).
            float yaw = _time >= DONE_TIME && _bridge.IsBaseLocomotion ? YawTo(1f) : 0f;
            _turn = null;
            return yaw;
        }

        private float YawTo(float share)
        {
            float yaw = _angle * (share - _share);
            _share = share;
            return yaw;
        }
    }
}
