using UnityEngine;

namespace Game.Audio
{
    /// <summary>Pure maths of the ambience loops and calls.</summary>
    public static class AmbienceRules
    {
        /// <summary>The point of a path nearest to <paramref name="from"/>. One point: that point.</summary>
        public static Vector3 Nearest(Vector3[] path, Vector3 from)
        {
            if (path == null || path.Length == 0) return from;
            Vector3 best = path[0];
            float bestDistance = (best - from).sqrMagnitude;
            for (int i = 1; i < path.Length; i++)
            {
                Vector3 a = path[i - 1], along = path[i] - a;
                float length = along.sqrMagnitude;
                Vector3 at = length < 0.0001f ? a : a + along * Mathf.Clamp01(Vector3.Dot(from - a, along) / length);
                float distance = (at - from).sqrMagnitude;
                if (distance >= bestDistance) continue;
                best = at;
                bestDistance = distance;
            }
            return best;
        }

        /// <summary>1 inside a box, 0 from <paramref name="fade"/> metres outside it. No box (zero size): 1 everywhere.</summary>
        public static float Inside(Bounds box, Vector3 at, float fade)
        {
            if (box.size == Vector3.zero) return 1f;
            float outside = Mathf.Sqrt(box.SqrDistance(at));
            return fade <= 0f ? (outside > 0f ? 0f : 1f) : 1f - Mathf.Clamp01(outside / fade);
        }

        /// <summary>True between two hours of the day; the window may pass midnight (21 to 4). Equal hours: always.</summary>
        public static bool InHours(float hour, float from, float to) =>
            Mathf.Approximately(from, to) || (from < to ? hour >= from && hour < to : hour >= from || hour < to);
    }
}
