using Game.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Combat
{
    /// <summary>
    /// Freezes one character for a hit-stop (spec-hit-stop-camera-impulse): its Animator speed drops to the requested factor
    /// and its <see cref="NavMeshAgent"/> velocity is zeroed every frozen frame (the brain's <c>isStopped</c> / <c>speed</c>
    /// writes are left alone). Code-driven movement reads <see cref="TimeFactor"/> (player walk, scripted attack steps), and
    /// attack timers read <see cref="LocalTime"/> so the freeze never ages them. On the Player root and every entity root.
    /// Ticks before every movement script (order −20) so a freeze ending this frame releases this frame.
    /// </summary>
    [DefaultExecutionOrder(-20)]
    public class HitStopBody : MonoBehaviour
    {
        private const string TAG = "[Combat]";

        [Tooltip("Animator to freeze. Empty = the one on this GameObject, else the first in its children (Character / CreatureVisual).")]
        [SerializeField] private Animator _animator;
        [Tooltip("Agent stopped while frozen. Empty = the one on this GameObject (none on the Player).")]
        [SerializeField] private NavMeshAgent _agent;

        private HitStopClock _clock;
        private float _frozenFactor = 1f;
        private float _restoreSpeed = 1f;

        /// <summary>True while a hit-stop holds this body.</summary>
        public bool IsFrozen => _clock != null && _clock.IsFrozen;

        /// <summary>Speed factor of time-driven motion: the frozen Animator speed while frozen, else 1.</summary>
        public float TimeFactor => IsFrozen ? _frozenFactor : 1f;

        /// <summary>Scaled time minus the frozen time — compare attack timestamps on this clock, not <c>Time.time</c>.</summary>
        public float LocalTime => _clock != null ? _clock.LocalTimeAt(Time.time) : Time.time;

        private void Awake()
        {
            if (_animator == null && !TryGetComponent(out _animator)) _animator = GetComponentInChildren<Animator>(true);
            if (_agent == null) TryGetComponent(out _agent);
            if (_animator == null) GameLog.Warn(TAG, $"{gameObject.name}: HitStopBody found no Animator — only movement freezes");
            _clock = new HitStopClock();
        }

        /// <summary>
        /// Freezes for <paramref name="duration"/> s at Animator speed <paramref name="frozenSpeed"/> (0 = full stop). A running
        /// freeze is extended to the longer one; the speed of the first freeze is kept until it ends.
        /// </summary>
        public void Freeze(float duration, float frozenSpeed)
        {
            if (!isActiveAndEnabled || duration <= 0f || _clock == null) return;
            if (!_clock.IsFrozen)
            {
                _frozenFactor = Mathf.Clamp01(frozenSpeed);
                if (_animator != null)
                {
                    _restoreSpeed = _animator.speed;
                    _animator.speed = _frozenFactor;
                }
            }
            _clock.Request(duration);
            StopAgent();
        }

        private void Update()
        {
            if (_clock.Tick(Time.deltaTime, _frozenFactor)) Release();
            else if (_clock.IsFrozen) StopAgent();
        }

        // Disabled / killed mid-freeze: hand the Animator back at once.
        private void OnDisable()
        {
            if (_clock == null || !_clock.IsFrozen) return;
            _clock.Clear();
            Release();
        }

        private void Release()
        {
            if (_animator != null) _animator.speed = _restoreSpeed;
        }

        // Re-zeroed every frozen frame: the agent re-accelerates from 0 inside its update, a creep of accel × dt² per frame.
        private void StopAgent()
        {
            if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh) _agent.velocity = Vector3.zero;
        }
    }
}
