using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Pure rules of the combat hit effects (spec-combat-hit-effects): which effect a contact shows, which way it sprays
    /// and what colour flesh effects take. Covered by <c>HitEffectRulesTests</c>.
    /// </summary>
    public static class HitEffectRules
    {
        /// <summary>Below this speed (m/s) a hitbox velocity is too slow to give a slash direction.</summary>
        public const float MIN_SLASH_SPEED = 0.5f;

        /// <summary>
        /// Effect of a contact: flesh by damage type on NotBlocked, sparks on a block / perfect block with a weapon or
        /// shield, a thud on one without, nothing on Dodged.
        /// </summary>
        public static HitEffectKind KindFor(HitResult result, DamageType damageType, bool blockerHasGear) => result switch
        {
            HitResult.NotBlocked => damageType switch
            {
                DamageType.Slash => HitEffectKind.SlashFlesh,
                DamageType.Pierce => HitEffectKind.PierceFlesh,
                _ => HitEffectKind.BluntFlesh,
            },
            HitResult.Blocked => blockerHasGear ? HitEffectKind.Sparks : HitEffectKind.Thud,
            HitResult.PerfectBlock => blockerHasGear ? HitEffectKind.PerfectSparks : HitEffectKind.Thud,
            _ => HitEffectKind.None,
        };

        /// <summary>True for the effects tinted by the victim's blood.</summary>
        public static bool IsFlesh(HitEffectKind kind) =>
            kind == HitEffectKind.BluntFlesh || kind == HitEffectKind.SlashFlesh || kind == HitEffectKind.PierceFlesh;

        /// <summary>True when the contact needs to know whether the blocker holds a weapon or shield.</summary>
        public static bool NeedsBlockGear(HitResult result) =>
            result == HitResult.Blocked || result == HitResult.PerfectBlock;

        /// <summary>
        /// Unit spray direction. Slash: along the blade's travel (<paramref name="velocity"/>, when at least
        /// <see cref="MIN_SLASH_SPEED"/>), else away from the attacker. Blunt: away from the attacker. Pierce: back along the
        /// strike (−velocity: an arrow's flight, a bite's lunge), else toward the attacker. Sparks, thud: back toward the
        /// attacker. "Away" / "toward" are horizontal (the attacker position is at its feet); a degenerate direction gives up.
        /// </summary>
        public static Vector3 SprayDirection(HitEffectKind kind, Vector3 point, Vector3 attackerPosition, Vector3 velocity)
        {
            Vector3 away = Flat(point - attackerPosition);
            Vector3 toward = away == Vector3.up ? Vector3.up : -away;
            switch (kind)
            {
                case HitEffectKind.SlashFlesh:
                    return velocity.sqrMagnitude >= MIN_SLASH_SPEED * MIN_SLASH_SPEED ? velocity.normalized : away;
                case HitEffectKind.BluntFlesh:
                    return away;
                case HitEffectKind.PierceFlesh:
                    return velocity.sqrMagnitude > 1e-6f ? -velocity.normalized : toward;
                default:
                    return toward;
            }
        }

        /// <summary>A blocker shows sparks with a shield in hand or a melee weapon (a bow is not block gear).</summary>
        public static bool HasBlockGear(bool shieldInHand, bool hasWeapon, bool weaponIsBow) =>
            shieldInHand || (hasWeapon && !weaponIsBow);

        /// <summary>Tint of an effect: the blood colour (or <paramref name="defaultBlood"/>) for flesh, white otherwise.</summary>
        public static Color TintFor(HitEffectKind kind, BloodSO blood, Color defaultBlood)
        {
            if (!IsFlesh(kind)) return Color.white;
            return blood != null ? blood.color : defaultBlood;
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.up;
        }
    }
}
