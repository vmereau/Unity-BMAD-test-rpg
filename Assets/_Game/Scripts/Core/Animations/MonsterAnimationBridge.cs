using UnityEngine;

namespace Game.Animations
{
    /// <summary>
    /// Pure animator-parameter wrapper for monster entities — 1D <c>Speed</c> locomotion
    /// + Attack/GetHit/Death triggers. Mirrors <see cref="HumanoidAnimationBridge"/>.
    /// Lifecycle (ragdoll, AnimatorOverride, death-component-disable) lives on
    /// <c>MonsterAnimationDriver</c>, not here.
    /// </summary>
    public class MonsterAnimationBridge : MonoBehaviour
    {
        private static readonly int SpeedHash     = Animator.StringToHash("Speed");
        private static readonly int AttackHash    = Animator.StringToHash("Attack");
        private static readonly int GetHitHash    = Animator.StringToHash("GetHit");
        private static readonly int DeathHash     = Animator.StringToHash("Death");
        private static readonly int IsWarningHash = Animator.StringToHash("IsWarning");
        private static readonly int IsRestingHash = Animator.StringToHash("IsResting");
        private static readonly int RestingStateHash = Animator.StringToHash("Base Layer.Resting");
        private static readonly int DeathStateHash = Animator.StringToHash("Base Layer.Death");
        private static readonly int DeadStateHash = Animator.StringToHash("Base Layer.Dead");

        private static readonly int RunStateHash = Animator.StringToHash("Base Layer.Run");
        private const float BOLT_BLEND = 0.08f;

        [SerializeField] private Animator _animator;

        private void Awake()
        {
            if (_animator == null) _animator = GetComponentInChildren<Animator>();
        }

        public Animator Animator => _animator;

        public void SetMoveSpeed(float speed)
        {
            if (_animator == null) return;
            _animator.SetFloat(SpeedHash, speed);
        }

        /// <summary>Cuts whatever plays short and runs. The caller sets the speed first, or the run state is left again at once.</summary>
        public void Bolt()
        {
            if (_animator != null && _animator.HasState(0, RunStateHash)) _animator.CrossFadeInFixedTime(RunStateHash, BOLT_BLEND, 0);
        }

        public void TriggerAttack() => _animator?.SetTrigger(AttackHash);
        public void TriggerGetHit() => _animator?.SetTrigger(GetHitHash);
        public void TriggerDeath()  => _animator?.SetTrigger(DeathHash);

        /// <summary>Drops an attack trigger not consumed yet, so an ended attack can't replay later as a harmless bite.</summary>
        public void ResetAttack()
        {
            if (_animator != null) _animator.ResetTrigger(AttackHash);
        }

        public void SetWarning(bool active)
        {
            if (_animator == null) return;
            _animator.SetBool(IsWarningHash, active);
        }

        /// <summary>
        /// Jumps to <c>Dead</c> (the death clip held on its last frame by the <c>DeadTime</c> motion time) unless the death clip
        /// is already playing or over — a corpse restored from a save never played it.
        /// </summary>
        public void HoldDeathPose()
        {
            if (_animator == null || _animator.runtimeAnimatorController == null) return;
            var state = _animator.GetCurrentAnimatorStateInfo(0);
            if (state.fullPathHash == DeathStateHash || state.fullPathHash == DeadStateHash) return;
            if (_animator.IsInTransition(0))
            {
                var next = _animator.GetNextAnimatorStateInfo(0);
                if (next.fullPathHash == DeathStateHash || next.fullPathHash == DeadStateHash) return;
            }
            if (_animator.HasState(0, DeadStateHash)) _animator.Play(DeadStateHash, 0, 0f);
        }

        /// <summary>The controller has the rest states (<c>LieDown</c> → <c>Resting</c> → <c>GetUp</c>, spec-wolf-pair-meadow).</summary>
        public bool HasRestStates => _animator != null && _animator.runtimeAnimatorController != null &&
                                     _animator.HasState(0, RestingStateHash);

        /// <summary>
        /// <c>IsResting</c> bool: true lies down, false gets up. <paramref name="instant"/> (with true) jumps straight into the
        /// rest loop at a random point, so several monsters resting at scene start don't breathe in step.
        /// </summary>
        public void SetResting(bool resting, bool instant)
        {
            if (_animator == null) return;
            _animator.SetBool(IsRestingHash, resting);
            if (resting && instant) _animator.Play(RestingStateHash, 0, Random.value);
        }
    }
}
