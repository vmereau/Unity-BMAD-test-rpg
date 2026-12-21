using Game.Animations;
using Game.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Game.AI
{
    /// <summary>
    /// Opt-in rest behaviour for a monster (spec-wolf-pair-meadow): lies at its scene spot while the brain is Idle, gets up
    /// (a held clip) when anything takes the brain out of Idle or hurts it, and lies down again once back at the spot.
    /// <see cref="EntityBrain"/> calls <see cref="Tick"/> every frame, walks it back to <see cref="Spot"/> instead of
    /// wandering, and skips its state logic while <see cref="IsHolding"/>. Not saved: a loaded monster in Idle lies down
    /// as at scene start.
    /// </summary>
    public class MonsterRest : MonoBehaviour
    {
        private const string TAG = "[AI]";
        private const float SPOT_SNAP_RADIUS = 2f;

        [SerializeField] private AIAnimationDriver _animationDriver;
        [Tooltip("Seconds standing idle at the spot before lying down again.")]
        [SerializeField] private float _lieDownDelay = 4f;
        [Tooltip("Seconds the brain waits while the get-up clip plays.")]
        [SerializeField] private float _getUpHold = 1.2f;
        [Tooltip("Lies at its spot from scene start (no lie-down clip).")]
        [SerializeField] private bool _restAtStart = true;
        [Tooltip("Degrees per second while turning back to the spot's facing before lying down.")]
        [SerializeField] private float _turnSpeed = 180f;

        private Vector3 _spot;
        private Quaternion _spotRotation;
        private RestPhase _phase = RestPhase.Up;
        private float _timer;
        private bool _started;

        public Vector3 Spot => _spot;
        public bool IsResting => _phase == RestPhase.Resting;
        public bool IsHolding => MonsterRestRules.HoldsBrain(_phase);

        private void Awake()
        {
            if (_animationDriver == null) _animationDriver = GetComponent<AIAnimationDriver>();
            _spot = transform.position;
            _spotRotation = transform.rotation;
            // The brain compares positions on the NavMesh: a spot authored a little off it would never count as reached.
            if (NavMesh.SamplePosition(_spot, out NavMeshHit hit, SPOT_SNAP_RADIUS, NavMesh.AllAreas)) _spot = hit.position;
        }

        private void Start()
        {
            _started = true;
            if (_animationDriver == null)
            {
                GameLog.Warn(TAG, $"{gameObject.name}: MonsterRest has no AIAnimationDriver — rest disabled");
                enabled = false;
                return;
            }
            if (!_restAtStart) return;
            if (TryGetComponent(out EntityHealth health) && health.IsDead) return; // a restored corpse keeps its death pose
            if (!_animationDriver.SetResting(true, instant: true))
            {
                Disable();
                return;
            }
            _phase = RestPhase.Resting;
        }

        private void OnEnable()
        {
            // Re-enabled after Start (hidden and shown again): the Animator restarted in Idle, so put it back in the phase.
            if (!_started || _animationDriver == null) return;
            _animationDriver.SetResting(_phase == RestPhase.Resting, instant: true);
        }

        /// <summary>One rest step. <paramref name="idle"/>: the brain is in Idle; <paramref name="atSpot"/>: it stands at <see cref="Spot"/>.</summary>
        public void Tick(bool idle, bool atSpot, float deltaTime)
        {
            if (!enabled) return;
            RestPhase before = _phase;
            _phase = MonsterRestRules.Next(_phase, ref _timer, idle, atSpot, deltaTime, _lieDownDelay, _getUpHold);

            if (_phase == RestPhase.Up && idle && atSpot)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, _spotRotation, _turnSpeed * deltaTime);

            if (before == _phase) return;
            if (_phase == RestPhase.Resting)
            {
                transform.rotation = _spotRotation;
                if (!_animationDriver.SetResting(true, instant: false)) Disable();
            }
            else if (before == RestPhase.Resting)
                _animationDriver.SetResting(false, instant: false);
        }

        /// <summary>Hurt, or lying away from its spot: gets up (held clip) even though the brain may still be Idle.</summary>
        public void Disturb()
        {
            if (!enabled || _phase != RestPhase.Resting) return;
            _phase = _getUpHold > 0f ? RestPhase.GettingUp : RestPhase.Up;
            _timer = _getUpHold;
            _animationDriver.SetResting(false, instant: false);
        }

        /// <summary>Up at once, no hold (a save loaded it into a fight).</summary>
        public void StandUp()
        {
            if (!enabled || _phase == RestPhase.Up) return;
            bool wasLying = _phase == RestPhase.Resting;
            _phase = RestPhase.Up;
            _timer = 0f;
            if (wasLying) _animationDriver.SetResting(false, instant: false);
        }

        /// <summary>Died: no rest phase is left running (the hold must never outlive the body).</summary>
        public void Clear()
        {
            _phase = RestPhase.Up;
            _timer = 0f;
        }

        private void Disable()
        {
            GameLog.Warn(TAG, $"{gameObject.name}: the monster controller has no mapped rest clips — rest disabled");
            _phase = RestPhase.Up;
            enabled = false;
        }
    }
}
