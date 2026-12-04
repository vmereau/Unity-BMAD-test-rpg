using Game.Combat;
using Game.Core;
using Game.Inventory;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Moves the player forward during a melee swing (spec-full-body-attacks-root-motion). Attacks play full-body and
    /// <see cref="PlayerStateManager.CanMove"/> is false while attacking, so this step is the only translation of a swing:
    /// the Mixamo clips are in place (no usable root motion). <c>PlayerCombat</c> calls <see cref="Begin"/> on every
    /// attack-state enter; the step stops on its own when the attack ends, is cancelled, or a dodge takes over.
    /// Runs before <c>PlayerController</c> so its gravity <c>Move</c> stays the frame's last one (isGrounded / velocity).
    /// </summary>
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(CharacterController))]
    public class PlayerAttackStep : MonoBehaviour
    {
        private const string TAG = "[Player]";
        // Ledge probe: no ground within this drop below the next step position → the step stops (no lunge off a cliff).
        private const float MAX_GROUND_DROP = 0.75f;

        private CharacterController _characterController;
        private PlayerStateManager _stateManager;
        private HitStopBody _hitStop; // optional: a hit-stop pauses the step with the swing

        private AttackStep _step;
        private float _elapsed;
        private bool _active;

        private void Awake()
        {
            _characterController = GetComponent<CharacterController>();
            _stateManager = GetComponent<PlayerStateManager>();
            _hitStop = GetComponent<HitStopBody>();
            if (_stateManager == null)
            {
                GameLog.Error(TAG, "PlayerStateManager not found — PlayerAttackStep disabled");
                enabled = false;
            }
        }

        /// <summary>Starts <paramref name="step"/> now (attack state entered). Replaces a step still running (combo).</summary>
        public void Begin(AttackStep step)
        {
            _step = step;
            _elapsed = 0f;
            _active = step.distance > 0f && step.duration > 0f;
        }

        private void Update()
        {
            if (!_active) return;
            if (!_stateManager.IsAttacking || _stateManager.IsDodging || _stateManager.IsBusy || _stateManager.IsAirborne
                || !_characterController.enabled)
            {
                _active = false;
                return;
            }

            float from = _elapsed;
            // Step time follows the swing: a hit-stop (Animator speed ≈ 0) pauses it instead of letting it run ahead.
            _elapsed += Time.deltaTime * (_hitStop != null ? _hitStop.TimeFactor : 1f);
            float metres = _step.DisplacementBetween(from, _elapsed);
            if (_elapsed >= _step.startTime + _step.duration) _active = false;
            if (metres <= 0f) return;

            Vector3 delta = transform.forward * metres;
            if (!HasGroundAhead(transform, _characterController, delta))
            {
                _active = false;
                return;
            }
            _characterController.Move(delta);
        }

        /// <summary>
        /// Ledge probe shared with <see cref="ActionRootMotion"/>: ground below the capsule's leading edge after moving by
        /// <paramref name="delta"/>, within <see cref="MAX_GROUND_DROP"/> of the feet.
        /// </summary>
        public static bool HasGroundAhead(Transform body, CharacterController controller, Vector3 delta)
        {
            Vector3 heading = new Vector3(delta.x, 0f, delta.z);
            heading = heading.sqrMagnitude > 1e-10f ? heading.normalized : body.forward;
            Vector3 feet = body.position + controller.center - Vector3.up * (controller.height * 0.5f);
            Vector3 origin = feet + delta + heading * controller.radius + Vector3.up * controller.stepOffset;
            return Physics.Raycast(origin, Vector3.down, controller.stepOffset + MAX_GROUND_DROP,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }
    }
}
