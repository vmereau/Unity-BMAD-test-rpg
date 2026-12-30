using UnityEngine;

namespace Game.AI
{
    /// <summary>What a farm animal is doing (spec-ox-livestock).</summary>
    public enum LivestockPhase { Standing, Grazing, Looking, Walking }

    /// <summary>Pure choices of <see cref="Livestock"/>: what comes next, and one step of a walk.</summary>
    public static class LivestockRules
    {
        /// <summary>
        /// The phase after <paramref name="current"/>. Every activity ends standing (its clip has to play out); from Standing,
        /// <paramref name="roll"/> (0..1) picks by weight. A weight of zero, or a walk that isn't possible, is never picked.
        /// </summary>
        public static LivestockPhase Next(LivestockPhase current, float roll, float graze, float look, float walk, bool canWalk)
        {
            if (current != LivestockPhase.Standing) return LivestockPhase.Standing;
            graze = Mathf.Max(0f, graze);
            look = Mathf.Max(0f, look);
            walk = canWalk ? Mathf.Max(0f, walk) : 0f;
            float total = graze + look + walk;
            if (total <= 0f) return LivestockPhase.Standing;

            float at = Mathf.Clamp01(roll) * total;
            if (graze > 0f && at <= graze) return LivestockPhase.Grazing;
            at -= graze;
            if (look > 0f && at <= look) return LivestockPhase.Looking;
            return walk > 0f ? LivestockPhase.Walking : look > 0f ? LivestockPhase.Looking : LivestockPhase.Grazing;
        }

        /// <summary>One step towards <paramref name="target"/>: turns by at most <paramref name="maxTurn"/> degrees, then goes forward. Flat.</summary>
        public static void Step(ref Vector3 position, ref float yaw, Vector3 target, float distance, float maxTurn)
        {
            Vector3 to = target - position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.0001f) yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, maxTurn);
            position += Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * distance;
        }

        /// <summary>
        /// True when an arc at this speed and turn rate can end at a point: a target inside the turning circle would be circled for
        /// ever. <paramref name="offset"/> is the target in the animal's own space.
        /// </summary>
        public static bool CanReach(Vector3 offset, float speed, float turnSpeed, float arriveDistance)
        {
            float radius = speed / (Mathf.Max(1f, turnSpeed) * Mathf.Deg2Rad);
            Vector2 centre = new Vector2(offset.x >= 0f ? radius : -radius, 0f);
            return Vector2.Distance(new Vector2(offset.x, offset.z), centre) >= radius - arriveDistance;
        }
    }
}
