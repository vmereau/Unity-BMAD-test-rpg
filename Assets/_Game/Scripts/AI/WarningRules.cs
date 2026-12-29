namespace Game.AI
{
    /// <summary>
    /// When an entity warns instead of attacking, and when a warning turns into an attack (spec-monster-visible-warning).
    /// <c>closeTime</c> is the shortest warning: 0 keeps the attack at once inside the warning range.
    /// </summary>
    public static class WarningRules
    {
        /// <summary>First contact: warn beyond <paramref name="warningRange"/>, and inside it with a close warning time.</summary>
        public static bool ShouldWarn(float distance, float warningRange, float closeTime) =>
            distance > warningRange || closeTime > 0f;

        /// <summary>
        /// The warning is over: the player stayed for <paramref name="engageTime"/>, or is inside the warning range once it
        /// has lasted <paramref name="closeTime"/>.
        /// </summary>
        public static bool ShouldAttack(float distance, float warningRange, float elapsed, float engageTime, float closeTime) =>
            elapsed >= engageTime || (distance <= warningRange && elapsed >= closeTime);
    }
}
