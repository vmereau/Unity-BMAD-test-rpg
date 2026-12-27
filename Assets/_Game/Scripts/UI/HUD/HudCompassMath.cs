using UnityEngine;

namespace Game.UI
{
    /// <summary><b>Static, pure.</b> HUD compass layout. North is world +Z, as on the maps. Tested by <c>HudCompassMathTests</c>.</summary>
    public static class HudCompassMath
    {
        /// <summary>Degrees clockwise from north a view points to, in [0, 360). Pitch is ignored.</summary>
        public static float Bearing(Vector3 forward) => Mathf.Repeat(Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg, 360f);

        /// <summary>Where the mark of <paramref name="bearing"/> stands round the dial while looking to <paramref name="view"/>: straight ahead is the top.</summary>
        public static Vector2 MarkPosition(float bearing, float view, float radius)
        {
            float angle = (bearing - view) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * radius;
        }
    }
}
