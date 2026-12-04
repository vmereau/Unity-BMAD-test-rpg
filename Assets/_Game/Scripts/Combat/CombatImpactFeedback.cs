using Game.Core;
using Unity.Cinemachine;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Hit-stop + camera impulse of melee contacts the player is part of (spec-hit-stop-camera-impulse). On the Player root:
    /// listens to <c>OnCombatImpact</c> (raised by <see cref="PlayerCombat"/> and <c>EntityMeleeAttacker</c>), ignores contacts
    /// without the player (NPC vs NPC), freezes both bodies' <see cref="HitStopBody"/> and kicks the camera through the
    /// <see cref="CinemachineImpulseSource"/> (heard by the <c>CinemachineImpulseListener</c> on the Player's Virtual Camera).
    /// Values: <see cref="HitStopConfigSO"/>, read on every contact (tunable in play).
    /// </summary>
    public class CombatImpactFeedback : MonoBehaviour
    {
        private const string TAG = "[Combat]";
        private const float MIN_DIRECTION_SQR = 1e-6f; // below: no usable direction (bodies overlap / zero vector)

        [SerializeField] private HitStopConfigSO _config;
        [SerializeField] private GameEventSO_CombatImpact _onCombatImpact;
        [Tooltip("Impulse source fired on each contact (Uniform type, Bump shape; duration set from the config).")]
        [SerializeField] private CinemachineImpulseSource _impulseSource;
        [Tooltip("Slow-mo + colour pulse after the player's perfect parry (spec-perfect-parry-moment). Optional.")]
        [SerializeField] private ParrySlowMotion _parrySlowMotion;

        // Strongest kick of this frame, fired in LateUpdate: one sweep through three NPCs (or two NPCs hitting at once) raises
        // several contacts, and the listener adds impulses up — one kick per frame keeps the tuned strength.
        private bool _kickPending;
        private float _kickForce;
        private Vector3 _kickDirection;

        private void Awake()
        {
            if (_config == null) GameLog.Warn(TAG, "HitStopConfigSO not assigned — no hit-stop or camera impulse");
            if (_onCombatImpact == null) GameLog.Warn(TAG, "_onCombatImpact not assigned — no hit-stop or camera impulse");
            if (_impulseSource == null) GameLog.Warn(TAG, "CinemachineImpulseSource not assigned — hit-stop without camera impulse");
            if (_parrySlowMotion == null) GameLog.Warn(TAG, "ParrySlowMotion not assigned — no slow-mo on a perfect parry");
        }

        private void OnEnable()
        {
            if (_onCombatImpact != null) _onCombatImpact.AddListener(HandleCombatImpact);
        }

        private void OnDisable()
        {
            if (_onCombatImpact != null) _onCombatImpact.RemoveListener(HandleCombatImpact);
            _kickPending = false;
        }

        private void HandleCombatImpact(CombatImpact impact)
        {
            if (_config == null || impact.attacker == null || impact.victim == null) return;
            HitStopRole role = HitStopRules.RoleOf(IsPlayer(impact.attacker), IsPlayer(impact.victim));
            if (role == HitStopRole.None) return;

            HitStopProfile profile = HitStopRules.Resolve(_config, role, impact.kind, impact.flags);
            bool parry = HitStopRules.TriggersParrySlowMo(role, impact.kind);
            float freeze = profile.Duration * FreezeTimeScale(parry);
            if (freeze > 0f)
            {
                FreezeBody(impact.attacker, freeze);
                FreezeBody(impact.victim, freeze);
            }
            if (profile.ImpulseForce > 0f) QueueKick(impact, profile.ImpulseForce);
            // The player parried: slow time once the parry freeze is over (the freeze runs at normal speed).
            if (_parrySlowMotion != null && parry) _parrySlowMotion.Trigger(profile.Duration);
        }

        // Freezes tick on scaled time: inside the parry slow-mo, shorten them by the time scale so they last the same real
        // time (a parry while slowed restarts the hold at slowMoScale, so its freeze uses that scale).
        private float FreezeTimeScale(bool parry)
        {
            if (_parrySlowMotion == null || !_parrySlowMotion.IsSlowing) return 1f;
            return parry ? _config.slowMoScale : Time.timeScale;
        }

        private void LateUpdate()
        {
            if (!_kickPending) return;
            _kickPending = false;
            if (_impulseSource == null || _config == null) return;
            _impulseSource.ImpulseDefinition.ImpulseDuration = _config.impulseDuration;
            _impulseSource.GenerateImpulseWithVelocity(_kickDirection * _kickForce);
        }

        private bool IsPlayer(GameObject body) => body == gameObject || body.transform.IsChildOf(transform);

        private void FreezeBody(GameObject body, float duration)
        {
            HitStopBody hitStop = body.GetComponentInParent<HitStopBody>();
            if (hitStop != null) hitStop.Freeze(duration, _config.frozenAnimatorSpeed);
        }

        // World-space kick along the blow (horizontal attacker → victim) with a downward part; straight down when the
        // two bodies overlap. The listener has UseCameraSpace off, so this direction is the world one. Keeps the strongest
        // contact of the frame.
        private void QueueKick(CombatImpact impact, float force)
        {
            if (_impulseSource == null || (_kickPending && force <= _kickForce)) return;
            Vector3 blow = impact.victim.transform.position - impact.attacker.transform.position;
            blow.y = 0f;
            Vector3 direction = blow.sqrMagnitude > MIN_DIRECTION_SQR ? blow.normalized : Vector3.zero;
            direction += Vector3.down * _config.impulseDownBias;
            if (direction.sqrMagnitude < MIN_DIRECTION_SQR) direction = Vector3.down;
            _kickPending = true;
            _kickForce = force;
            _kickDirection = direction.normalized;
        }
    }
}
