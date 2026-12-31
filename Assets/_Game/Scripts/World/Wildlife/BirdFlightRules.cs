using UnityEngine;

namespace Game.World
{
    /// <summary>Pure flight maths of <see cref="BirdFlock"/>.</summary>
    public static class BirdFlightRules
    {
        /// <summary>A curve from one place and velocity to another, <paramref name="t"/> 0..1 of <paramref name="seconds"/>: a landing.</summary>
        public static Vector3 Glide(Vector3 from, Vector3 fromVelocity, Vector3 to, Vector3 toVelocity, float seconds, float t, out Vector3 velocity)
        {
            t = Mathf.Clamp01(t);
            float t2 = t * t, t3 = t2 * t;
            Vector3 m0 = fromVelocity * seconds, m1 = toVelocity * seconds;
            velocity = ((6f * t2 - 6f * t) * (from - to) + (3f * t2 - 4f * t + 1f) * m0 + (3f * t2 - 2f * t) * m1) / Mathf.Max(0.01f, seconds);
            return (2f * t3 - 3f * t2 + 1f) * from + (t3 - 2f * t2 + t) * m0 + (3f * t2 - 2f * t3) * to + (t3 - t2) * m1;
        }

        /// <summary>The velocity turned towards a wish by at most <paramref name="maxTurn"/> degrees, its speed eased to the wished one.</summary>
        public static Vector3 Steer(Vector3 velocity, Vector3 wish, float maxTurn, float maxSpeedChange)
        {
            if (wish.sqrMagnitude < 0.0001f) return velocity;
            if (velocity.sqrMagnitude < 0.0001f) return wish.normalized * Mathf.Min(wish.magnitude, maxSpeedChange);
            return Vector3.RotateTowards(velocity, wish, maxTurn * Mathf.Deg2Rad, maxSpeedChange);
        }

        /// <summary>The next point of a ring flown round <paramref name="centre"/>, a little ahead of where the bird is; negative = clockwise.</summary>
        public static Vector3 RingPoint(Vector3 centre, Vector3 position, float radius, float height, float aheadDegrees)
        {
            Vector3 out_ = position - centre;
            out_.y = 0f;
            if (out_.sqrMagnitude < 0.01f) out_ = Vector3.forward;
            return centre + Quaternion.Euler(0f, aheadDegrees, 0f) * out_.normalized * radius + Vector3.up * height;
        }
    }
}
