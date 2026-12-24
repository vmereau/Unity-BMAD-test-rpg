using UnityEngine;

namespace Game.Stealth
{
    /// <summary>
    /// Pure vision-cone / awareness math used by <c>EntityPerception</c>. No Unity object access, no allocations,
    /// unit-tested in <c>StealthDetectionTests</c>. Line of sight is not part of this class (it needs physics):
    /// callers pass <c>visibility = 0</c> when the ray is blocked.
    /// </summary>
    public static class StealthDetection
    {
        private const float ZERO_VECTOR_SQR = 0.000001f;

        public static float EffectiveSightRange(float sightRange, bool sneaking, float sneakMultiplier) =>
            sneaking ? sightRange * sneakMultiplier : sightRange;

        public static float EffectiveProximityRadius(float radius, bool sneaking, float sneakMultiplier) =>
            sneaking ? radius * sneakMultiplier : radius;

        /// <summary>Angle in degrees (0..180) between <paramref name="forward"/> and <paramref name="toTarget"/> on the XZ plane.</summary>
        public static float AngleToTarget(Vector3 forward, Vector3 toTarget)
        {
            forward.y = 0f;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude < ZERO_VECTOR_SQR || forward.sqrMagnitude < ZERO_VECTOR_SQR) return 0f;
            return Vector3.Angle(forward, toTarget);
        }

        /// <summary>
        /// Visibility 0..1. Inside the proximity radius → 1 at any angle. Outside the sight range or the cone → 0.
        /// Otherwise falls off linearly with distance (to <paramref name="edgeDistanceFactor"/> at the far edge)
        /// and with angle (to <paramref name="peripheralAngleFactor"/> at the cone's side edge).
        /// </summary>
        public static float ComputeVisibility(float distance, float angleDeg, float sightRange, float viewAngle,
            float proximityRadius, float edgeDistanceFactor, float peripheralAngleFactor)
        {
            if (proximityRadius > 0f && distance <= proximityRadius) return 1f; // radius 0 = no proximity sense
            float halfAngle = viewAngle * 0.5f;
            if (distance > sightRange || sightRange <= 0f || angleDeg > halfAngle) return 0f;

            float distanceFactor = Mathf.Lerp(1f, edgeDistanceFactor, distance / sightRange);
            float angleFactor = halfAngle > 0f ? Mathf.Lerp(1f, peripheralAngleFactor, angleDeg / halfAngle) : 1f;
            return distanceFactor * angleFactor;
        }

        /// <summary>
        /// Visibility for a non-hostile witness: <see cref="ComputeVisibility"/> while the target sneaks, 0 otherwise
        /// (witnesses only care about a sneaking player).
        /// </summary>
        public static float ComputeWitnessVisibility(bool targetSneaking, float distance, float angleDeg, float witnessRange,
            float viewAngle, float proximityRadius, float edgeDistanceFactor, float peripheralAngleFactor) =>
            targetSneaking
                ? ComputeVisibility(distance, angleDeg, witnessRange, viewAngle, proximityRadius, edgeDistanceFactor,
                    peripheralAngleFactor)
                : 0f;

        /// <summary>Awareness gained per second at the given visibility. 0 when <paramref name="fillTime"/> ≤ 0.</summary>
        public static float FillPerSecond(float visibility, float fillTime, bool sneaking, float sneakFillMultiplier)
        {
            if (fillTime <= 0f) return 0f;
            return visibility / fillTime * (sneaking ? sneakFillMultiplier : 1f);
        }

        /// <summary>Fills while visible with a positive rate, drains otherwise; clamped to [0, 1].</summary>
        public static float StepAwareness(float current, float fillPerSecond, float drainPerSecond, bool visible, float dt)
        {
            float next = visible && fillPerSecond > 0f
                ? current + fillPerSecond * dt
                : current - drainPerSecond * dt;
            return Mathf.Clamp01(next);
        }

        // --- Hearing ---

        /// <summary>
        /// Movement noise from the target's state and flat speed: sneaking or slower than <paramref name="minSpeed"/>
        /// → Silent; swimming → Run while swim-sprinting, else Walk; on foot → Run from <paramref name="runSpeed"/>, else Walk.
        /// </summary>
        public static MovementNoise ClassifyNoise(bool sneaking, bool swimming, bool swimSprinting, float horizontalSpeed,
            float minSpeed, float runSpeed)
        {
            if (sneaking || horizontalSpeed < minSpeed) return MovementNoise.Silent;
            if (swimming) return swimSprinting ? MovementNoise.Run : MovementNoise.Walk;
            return horizontalSpeed >= runSpeed ? MovementNoise.Run : MovementNoise.Walk;
        }

        /// <summary>
        /// Radius within which <paramref name="noise"/> is heard: 0 when Silent, the walk or run radius otherwise,
        /// multiplied by <paramref name="occludedFactor"/> when line of sight is blocked (sound muffled by walls).
        /// </summary>
        public static float HearingRadius(MovementNoise noise, float walkRadius, float runRadius, bool hasLineOfSight,
            float occludedFactor)
        {
            float radius = noise switch
            {
                MovementNoise.Walk => walkRadius,
                MovementNoise.Run => runRadius,
                _ => 0f
            };
            if (radius <= 0f) return 0f;
            return hasLineOfSight ? radius : radius * Mathf.Max(0f, occludedFactor);
        }

        /// <summary>
        /// Occlusion factor in use: a wall, a floor or a closed door between them muffles steps much more for a sleeper than for
        /// somebody awake and listening.
        /// </summary>
        public static float OccludedFactor(bool asleep, float awakeFactor, float asleepFactor) => asleep ? asleepFactor : awakeFactor;

        /// <summary>True when <paramref name="distance"/> is inside a positive hearing <paramref name="radius"/>.</summary>
        public static bool IsHeard(float distance, float radius) => radius > 0f && distance <= radius;

        /// <summary>Awareness gained per second while the target is heard. 0 when <paramref name="hearingFillTime"/> ≤ 0.</summary>
        public static float HearingFillPerSecond(bool heard, float hearingFillTime) =>
            heard && hearingFillTime > 0f ? 1f / hearingFillTime : 0f;

        /// <summary>
        /// Hearing fill time in use: <paramref name="trespassFillTime"/> for an awake owner hearing a trespasser,
        /// <paramref name="normalFillTime"/> otherwise (hostile mode, or asleep in any mode).
        /// </summary>
        public static float HearingFillTime(bool trespassing, bool asleep, float normalFillTime, float trespassFillTime) =>
            trespassing && !asleep ? trespassFillTime : normalFillTime;
    }
}
