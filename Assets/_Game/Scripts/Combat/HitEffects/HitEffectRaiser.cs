using Game.Core;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Builds and raises the hit effect of a contact (spec-combat-hit-effects). Shared by every hit site — player melee and
    /// arrows (<c>PlayerCombat.ResolveHit</c>), NPC melee (<c>EntityMeleeAttacker.HandleHit</c>) and NPC arrows
    /// (<c>EntityArcher</c>) — next to the hit sound. Victim lookups (<see cref="IBlockGear"/>, <see cref="IBloodSource"/>)
    /// run on the target's own GameObject, only when the effect needs them.
    /// </summary>
    public static class HitEffectRaiser
    {
        private const string TAG = "[HitEffects]";
        private static bool _warnedNoChannel;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _warnedNoChannel = false;

        /// <summary>
        /// <paramref name="velocity"/>: the striking hitbox's velocity (m/s) for melee, the arrow's flight velocity for
        /// arrows — its direction shapes slash and pierce sprays (<see cref="HitEffectRules.SprayDirection"/>).
        /// </summary>
        public static void Raise(GameEventSO_HitEffectRequest channel, HitResult result, DamageType damageType,
            GameObject attacker, IDamageable target, Vector3 point, Vector3 velocity)
        {
            if (channel == null)
            {
                if (!_warnedNoChannel)
                {
                    _warnedNoChannel = true;
                    GameLog.Warn(TAG, $"{(attacker != null ? attacker.name : "A hit site")} has no OnHitEffectRequested " +
                                      "channel — its hits show no effect (one warning for all)");
                }
                return;
            }
            if (target is not Component victim || victim == null) return;

            bool hasGear = HitEffectRules.NeedsBlockGear(result)
                           && victim.TryGetComponent(out IBlockGear gear) && gear.HasBlockGear;
            HitEffectKind kind = HitEffectRules.KindFor(result, damageType, hasGear);
            if (kind == HitEffectKind.None) return;

            BloodSO blood = HitEffectRules.IsFlesh(kind) && victim.TryGetComponent(out IBloodSource source)
                ? source.Blood
                : null;
            Vector3 attackerPosition = attacker != null ? attacker.transform.position : victim.transform.position;
            Vector3 direction = HitEffectRules.SprayDirection(kind, point, attackerPosition, velocity);
            channel.Raise(new HitEffectRequest(kind, point, direction, blood));
        }
    }
}
