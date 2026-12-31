using Game.Core;
using Game.World;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Animations
{
    /// <summary>
    /// Monster concrete <see cref="AIAnimationDriver"/>. Owns Speed smoothing, ragdoll-bone
    /// discovery, <c>Entity.AnimatorOverride</c> application, and death-component-disable
    /// lifecycle. Delegates animator parameter writes to <see cref="MonsterAnimationBridge"/>.
    /// Humanoid AI uses <c>HumanoidAIAnimationDriver</c> instead — its <c>Speed</c> value is in
    /// raw units and would saturate the humanoid 2D blend tree.
    /// </summary>
    public class MonsterAnimationDriver : AIAnimationDriver
    {
        private const string TAG = "[AI]";
        private const float SPEED_SMOOTHING_RATE = 10f;

        [SerializeField] private PersistentID _persistentID;
        [SerializeField] private MonsterAnimationBridge _bridge;
        [Tooltip("Optional: this prefab's own clips, instead of its Entity's (an ox in a stall eats from a manger, not from the grass).")]
        [SerializeField] private AnimatorOverrideController _animatorOverride;
        [SerializeField] private MonoBehaviour[] _componentsToDisableOnDeath;

        private Rigidbody[] _ragdollBodies;
        private bool _ragdollActive;
        private float _smoothedAnimSpeed;

        private void Awake()
        {
            if (_bridge == null) _bridge = GetComponent<MonsterAnimationBridge>();
            if (_bridge == null)
            {
                GameLog.Warn(TAG, $"{gameObject.name}: No MonsterAnimationBridge assigned — MonsterAnimationDriver is a no-op");
                return;
            }

            AnimatorOverrideController clips = _animatorOverride;
            if (clips == null && _persistentID != null && _persistentID.Entity != null) clips = _persistentID.Entity.AnimatorOverride;
            if (clips != null && _bridge.Animator != null) _bridge.Animator.runtimeAnimatorController = clips;

            if (_bridge.Animator != null)
            {
                _ragdollBodies = _bridge.Animator.GetComponentsInChildren<Rigidbody>();
                foreach (var rb in _ragdollBodies)
                    rb.isKinematic = true;
            }
        }

        public override void DriveLocomotion(NavMeshAgent agent)
        {
            if (agent != null) DriveSpeed(agent.velocity.magnitude);
        }

        public override void DriveSpeed(float speed)
        {
            if (_bridge == null) return;
            _smoothedAnimSpeed = Mathf.Lerp(_smoothedAnimSpeed, speed, Time.deltaTime * SPEED_SMOOTHING_RATE);
            _bridge.SetMoveSpeed(_smoothedAnimSpeed);
        }

        public override void Bolt(float speed)
        {
            if (_bridge == null) return;
            _smoothedAnimSpeed = speed;
            _bridge.SetMoveSpeed(speed);
            _bridge.SetWarning(false);
            _bridge.SetResting(false, false);
            _bridge.Bolt();
        }

        public override void TriggerAttack() => _bridge?.TriggerAttack();
        public override void TriggerGetHit() => _bridge?.TriggerGetHit();
        public override bool HitCutsWindUp => true;

        public override void CancelAttack()
        {
            if (_bridge != null) _bridge.ResetAttack();
        }

        public override void TriggerDeath()  => _bridge?.TriggerDeath();
        public override void SetWarning(bool active) => _bridge?.SetWarning(active);

        public override bool SetResting(bool resting, bool instant)
        {
            if (_bridge == null || !_bridge.HasRestStates || !RestClipsMapped()) return false;
            _bridge.SetResting(resting, instant);
            return true;
        }

        // Every monster override shares EntityBase.controller, whose rest states hold the wolf's clips: an override must
        // map all three slots itself, or its monster would lie down with the wolf's clips on its own rig.
        private static readonly string[] REST_SLOTS = { "Resting", "GoToRest", "GoBackUp" };
        private int _restClipsMapped = -1; // -1 unknown, 0 no, 1 yes

        private bool RestClipsMapped()
        {
            if (_restClipsMapped >= 0) return _restClipsMapped == 1;
            _restClipsMapped = 1;
            if (_bridge.Animator.runtimeAnimatorController is AnimatorOverrideController overrides)
            {
                var pairs = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>>();
                overrides.GetOverrides(pairs);
                foreach (string slot in REST_SLOTS)
                {
                    bool mapped = false;
                    foreach (var pair in pairs)
                        if (pair.Key != null && pair.Key.name == slot && pair.Value != null) { mapped = true; break; }
                    if (!mapped) { _restClipsMapped = 0; break; }
                }
            }
            return _restClipsMapped == 1;
        }

        public override void EnableRagdoll()
        {
            if (_ragdollActive) return;

            if (_ragdollBodies == null || _ragdollBodies.Length == 0)
            {
                // No ragdoll (wolf): the Dead state holds the death clip's last frame, every frame (so a body that died out of
                // view, its Animator culled, still lies down once seen). A corpse restored from a save jumps there.
                if (_bridge != null) _bridge.HoldDeathPose();
                _ragdollActive = true;
                DisableDeathComponents();
                return;
            }

            if (_bridge != null && _bridge.Animator != null) _bridge.Animator.enabled = false;
            foreach (var rb in _ragdollBodies)
                rb.isKinematic = false;

            _ragdollActive = true;
            DisableDeathComponents();
        }

        private void DisableDeathComponents()
        {
            if (_componentsToDisableOnDeath == null) return;
            foreach (var component in _componentsToDisableOnDeath)
            {
                if (component != null)
                    component.enabled = false;
            }
        }
    }
}
