using UnityEngine;

namespace Game.Combat
{
    /// <summary>What a kick does to the target it meets, by hit result (<see cref="KickRules.Resolve"/>).</summary>
    public readonly struct KickOutcome
    {
        /// <summary>Health damage is dealt (<c>TakeDamage</c>).</summary>
        public readonly bool DealsHealthDamage;
        /// <summary>The full kick stance damage is applied with <c>canKnockDown</c> true (<c>ApplyStanceDamage</c>).</summary>
        public readonly bool DealsStanceDamage;
        /// <summary>The kicker takes the parry's stance damage, as for any parried blow.</summary>
        public readonly bool Parried;
        /// <summary>A player target loses <c>CombatConfigSO.kickStaminaDrain</c>.</summary>
        public readonly bool DrainsStamina;

        public KickOutcome(bool health, bool stance, bool parried, bool drainsStamina)
        {
            DealsHealthDamage = health;
            DealsStanceDamage = stance;
            Parried = parried;
            DrainsStamina = drainsStamina;
        }
    }

    /// <summary>
    /// The kick (spec-arena-fights-1-kick), shared by the player and NPC attackers. The target can't tell a kick from a
    /// punch (<c>TryReceiveHit(attacker)</c> decides the result), so the attacker applies this rule: a regular block takes
    /// the full stance damage, knockdown included, instead of the reduced blocked amount — the kick breaks a guard. A
    /// perfect block parries it like any blow, a dodge avoids it. Covered by KickTests.
    /// </summary>
    public static class KickRules
    {
        /// <summary>
        /// Seconds left before the next kick: <paramref name="cooldown"/> counted from <paramref name="lastKickTime"/> (the
        /// start of the last kick, same clock as <paramref name="now"/>), never below 0. No kick yet = negative infinity.
        /// </summary>
        public static float CooldownRemaining(float now, float lastKickTime, float cooldown) =>
            Mathf.Max(0f, lastKickTime + cooldown - now);

        public static KickOutcome Resolve(HitResult result) => result switch
        {
            HitResult.NotBlocked   => new KickOutcome(health: true, stance: true, parried: false, drainsStamina: true),
            HitResult.Blocked      => new KickOutcome(health: false, stance: true, parried: false, drainsStamina: true),
            HitResult.PerfectBlock => new KickOutcome(health: false, stance: false, parried: true, drainsStamina: false),
            _                      => new KickOutcome(health: false, stance: false, parried: false, drainsStamina: false),
        };
    }
}
