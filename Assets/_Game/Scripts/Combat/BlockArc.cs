using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// The front arc a raised block covers, shared by the player (<c>PlayerCombat.TryReceiveHit</c>) and the NPC guards
    /// (<c>EntityGuard</c>). Pure (<c>BlockArcTests</c>).
    /// </summary>
    public static class BlockArc
    {
        private const float MIN_SQR_LENGTH = 0.0001f;

        /// <summary>True when <paramref name="toAttacker"/> (flattened) is within <paramref name="halfAngle"/>° of <paramref name="forward"/>.</summary>
        public static bool IsInFrontArc(Vector3 forward, Vector3 toAttacker, float halfAngle)
        {
            forward.y = 0f;
            toAttacker.y = 0f;
            if (toAttacker.sqrMagnitude < MIN_SQR_LENGTH) return true; // standing on us: treat as in front
            if (forward.sqrMagnitude < MIN_SQR_LENGTH) return false;
            return Vector3.Angle(forward, toAttacker) <= halfAngle;
        }
    }
}
