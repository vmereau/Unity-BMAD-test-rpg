using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Contract for any GameObject that can receive damage from AI attacks
    /// or player weapons. Implemented by EntityHealth (AI) and PlayerHealth (Player).
    /// </summary>
    public interface IDamageable
    {
        bool IsDead { get; }

        /// <summary>
        /// Knocked out by a non-lethal blow (spec-unconscious-knockout): lying on the ground until it gets back up.
        /// Not dead — stance and humanoid hits are ignored meanwhile, lethal hits still kill.
        /// </summary>
        bool IsUnconscious { get; }

        /// <summary>
        /// Damage from an unknown source and of unknown type — mitigated by the victim's lowest defence
        /// (<see cref="DamageDefense.Lowest"/>), always lethal at 0 HP.
        /// </summary>
        void TakeDamage(float amount);

        /// <summary>
        /// Raw damage of <paramref name="type"/> from <paramref name="attacker"/>, mitigated by the victim's defence against
        /// that type (spec-damage-type-defense). The victim decides whether a blow reaching 0 HP kills or knocks out
        /// (<see cref="KnockoutRules"/>); a null attacker is lethal like <see cref="TakeDamage(float)"/>.
        /// </summary>
        void TakeDamage(float amount, GameObject attacker, DamageType type);

        HitResult TryReceiveHit(GameObject attacker);
    }
}
