using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Pure rules for ground too steep to stand on (tested in SlopeRulesTests). A surface is given by its normal; the limit is
    /// the CharacterController's slope limit, in degrees.
    /// </summary>
    public static class SlopeRules
    {
        /// <summary>True when a surface, or the sum of the surfaces that hold him, is gentle enough to stand on.</summary>
        public static bool IsWalkable(Vector3 normal, float limit) =>
            normal.sqrMagnitude > 0.0001f && Vector3.Angle(normal, Vector3.up) <= limit;

        /// <summary>Unit vector straight down the surface; straight down when it has no slope to follow (a wall, an overhang).</summary>
        public static Vector3 Downhill(Vector3 normal)
        {
            Vector3 down = Vector3.ProjectOnPlane(Vector3.down, normal);
            return down.sqrMagnitude > 0.0001f ? down.normalized : Vector3.down;
        }

        /// <summary>
        /// Acceleration down the surface (m/s²) with the friction that just holds a body at the limit: nothing at the limit,
        /// close to <paramref name="gravity"/> (positive) on a cliff.
        /// </summary>
        public static float Acceleration(Vector3 normal, float limit, float gravity)
        {
            float angle = Mathf.Min(Vector3.Angle(normal, Vector3.up), 90f) * Mathf.Deg2Rad;
            return Mathf.Max(0f, gravity * (Mathf.Sin(angle) - Mathf.Cos(angle) * Mathf.Tan(limit * Mathf.Deg2Rad)));
        }

        /// <summary>The part of the horizontal velocity <paramref name="wanted"/> that runs along the surface, neither up nor down it.</summary>
        public static Vector3 Sideways(Vector3 wanted, Vector3 normal)
        {
            var outward = new Vector3(normal.x, 0f, normal.z);
            return outward.sqrMagnitude > 0.0001f ? Vector3.ProjectOnPlane(wanted, outward) : wanted;
        }
    }
}
