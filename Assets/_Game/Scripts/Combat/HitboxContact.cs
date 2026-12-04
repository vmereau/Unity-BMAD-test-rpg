using UnityEngine;

namespace Game.Combat
{
    /// <summary>One contact reported by <see cref="WeaponHitbox.OnHit"/>.</summary>
    public readonly struct HitboxContact
    {
        /// <summary>Approximate hit point on the target's hurtbox.</summary>
        public readonly Vector3 Point;
        /// <summary>Velocity of the hitbox shape centre over the frame that hit, m/s (zero when it didn't move).</summary>
        public readonly Vector3 Velocity;
        /// <summary>Damage type of the hitbox at the time of the hit.</summary>
        public readonly DamageType DamageType;

        public HitboxContact(Vector3 point, Vector3 velocity, DamageType damageType)
        {
            Point = point;
            Velocity = velocity;
            DamageType = damageType;
        }
    }
}
