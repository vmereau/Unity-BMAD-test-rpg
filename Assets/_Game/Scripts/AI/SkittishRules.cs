using Game.Stealth;
using UnityEngine;

namespace Game.AI
{
    /// <summary>What a wild animal that only runs away is doing (spec-area-1-nordic-mountains).</summary>
    public enum SkittishPhase { Standing, Nibbling, Alert, Hopping, Fleeing }

    /// <summary>A distance (m) for each way the player can come: the quieter, the closer he gets.</summary>
    [System.Serializable]
    public struct ScareRange
    {
        [Min(0f)] public float sneaking;
        [Min(0f)] public float still;
        [Min(0f)] public float walking;
        [Min(0f)] public float running;

        public float At(bool isSneaking, MovementNoise noise) =>
            isSneaking ? sneaking : noise == MovementNoise.Run ? running : noise == MovementNoise.Walk ? walking : still;
    }

    /// <summary>Pure choices of <see cref="SkittishAnimal"/>.</summary>
    public static class SkittishRules
    {
        /// <summary>What it does next when nobody frightens it: every activity ends standing, from there it nibbles or hops on.</summary>
        public static SkittishPhase Next(SkittishPhase current, float roll, float nibble, float hop, bool canHop)
        {
            if (current != SkittishPhase.Standing) return SkittishPhase.Standing;
            nibble = Mathf.Max(0f, nibble);
            hop = canHop ? Mathf.Max(0f, hop) : 0f;
            if (nibble + hop <= 0f) return SkittishPhase.Standing;
            return Mathf.Clamp01(roll) * (nibble + hop) <= nibble && nibble > 0f ? SkittishPhase.Nibbling : SkittishPhase.Hopping;
        }

        /// <summary>
        /// How good a heading is for flight: straight away from the danger is best, and past half its range from home the way back
        /// weighs in, so it runs in an arc and doesn't leave its meadow for good. All three directions are flat and unit length.
        /// </summary>
        public static float Score(Vector3 heading, Vector3 away, Vector3 toHome, float homeDistance, float range)
        {
            float pull = range <= 0f ? 0f : Mathf.Clamp01((homeDistance / range - 0.5f) * 2f);
            return Vector3.Dot(heading, away) + pull * 0.9f * Vector3.Dot(heading, toHome);
        }

        /// <summary>True when the ground from here to there is no steeper than <paramref name="maxSlope"/> degrees, up or down.</summary>
        public static bool Walkable(float rise, float run, float maxSlope) =>
            Mathf.Abs(rise) <= Mathf.Tan(maxSlope * Mathf.Deg2Rad) * Mathf.Max(0.05f, run) + 0.05f;
    }
}
