using UnityEngine;

namespace Game.AI
{
    /// <summary>
    /// Pure rules of the fighter tools on <see cref="CombatStyleSO"/> (spec-arena-fights-3-fighter-ai), read by
    /// <see cref="EntityCombatTactics"/>: kick a guard held long enough, press a target that backs off or heals. Which tools an
    /// NPC uses is data (its style: the Untrained / Trained / Expert tier assets), never decided here.
    /// </summary>
    public static class FighterRules
    {
        /// <summary>Time constant (s) of the opening-speed smoothing: one frame of jitter never resets the retreat timer.</summary>
        public const float OPENING_SPEED_SMOOTHING = 0.15f;

        /// <summary>
        /// Kick instead of the combo: the style kicks (<paramref name="kickGuardTime"/> &gt; 0), the target's guard has been up
        /// that long, the kick can start (hitbox, config, off cooldown) and the roll passes <paramref name="kickChance"/>.
        /// </summary>
        public static bool WantsKick(float kickGuardTime, float guardHeld, bool kickReady, float roll, float kickChance) =>
            kickGuardTime > 0f && guardHeld >= kickGuardTime && kickReady && roll < kickChance;

        /// <summary>Seconds the guard has been up: grows while guarding, back to 0 the moment it drops.</summary>
        public static float AdvanceGuardHeld(float held, bool guarding, float deltaTime) => guarding ? held + deltaTime : 0f;

        /// <summary>
        /// The target's own speed away from <paramref name="self"/> (m/s, flat): its displacement over the frame projected on
        /// self → target. The entity's own movement never counts (its back-off is not the target retreating). Negative =
        /// closing in. 0 for a zero <paramref name="deltaTime"/> or a target standing on the entity.
        /// </summary>
        public static float OpeningSpeed(Vector3 self, Vector3 targetBefore, Vector3 targetNow, float deltaTime)
        {
            if (deltaTime <= 0f) return 0f;
            Vector3 away = targetNow - self;
            away.y = 0f;
            if (away.sqrMagnitude < 0.0001f) return 0f;
            Vector3 moved = targetNow - targetBefore;
            moved.y = 0f;
            return Vector3.Dot(moved, away.normalized) / deltaTime;
        }

        /// <summary>Exponential smoothing of the opening speed (<see cref="OPENING_SPEED_SMOOTHING"/>).</summary>
        public static float SmoothSpeed(float smoothed, float raw, float deltaTime)
        {
            if (deltaTime <= 0f) return smoothed;
            float t = 1f - Mathf.Exp(-deltaTime / OPENING_SPEED_SMOOTHING);
            return smoothed + (raw - smoothed) * t;
        }

        /// <summary>Seconds backing off: grows while the (smoothed) opening speed reaches <paramref name="retreatSpeed"/>, else 0.</summary>
        public static float AdvanceRetreat(float elapsed, float openingSpeed, float retreatSpeed, float deltaTime) =>
            openingSpeed >= retreatSpeed ? elapsed + deltaTime : 0f;

        /// <summary>
        /// Press the target: it has backed off for <paramref name="retreatTime"/> (and at least one frame) with
        /// <paramref name="pressRetreating"/>, or it heals with <paramref name="pressHealing"/>.
        /// </summary>
        public static bool WantsPress(bool pressRetreating, float retreatElapsed, float retreatTime, bool pressHealing,
            bool healing) =>
            (pressRetreating && retreatElapsed > 0f && retreatElapsed >= retreatTime) || (pressHealing && healing);
    }
}
