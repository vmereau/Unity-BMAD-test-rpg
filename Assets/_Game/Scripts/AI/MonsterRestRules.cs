namespace Game.AI
{
    /// <summary>Where a resting monster is in its rest cycle (spec-wolf-pair-meadow).</summary>
    public enum RestPhase
    {
        /// <summary>Up: walks back to its rest spot, then lies down once it has stood idle there for the delay.</summary>
        Up,
        /// <summary>Lying at its spot (lie-down clip, then the rest loop). Brain state Idle.</summary>
        Resting,
        /// <summary>Playing the get-up clip: the brain's state logic is held until the timer runs out.</summary>
        GettingUp,
    }

    /// <summary>
    /// Pure rest-cycle step for <see cref="MonsterRest"/>: Up → (idle at the spot for <c>lieDownDelay</c>) → Resting →
    /// (anything takes the brain out of Idle) → GettingUp (held for <c>getUpHold</c>) → Up.
    /// </summary>
    public static class MonsterRestRules
    {
        /// <param name="phase">Current phase.</param>
        /// <param name="timer">Up: seconds idle at the spot; GettingUp: hold seconds left. Updated in place.</param>
        /// <param name="idle">The brain is in Idle.</param>
        /// <param name="atSpot">The monster stands at its rest spot (only read while Up).</param>
        public static RestPhase Next(RestPhase phase, ref float timer, bool idle, bool atSpot, float deltaTime,
            float lieDownDelay, float getUpHold)
        {
            switch (phase)
            {
                case RestPhase.Up:
                    if (!idle || !atSpot) { timer = 0f; return RestPhase.Up; }
                    timer += deltaTime;
                    if (timer < lieDownDelay) return RestPhase.Up;
                    timer = 0f;
                    return RestPhase.Resting;

                case RestPhase.Resting:
                    if (idle) return RestPhase.Resting;
                    timer = getUpHold;
                    return getUpHold > 0f ? RestPhase.GettingUp : RestPhase.Up;

                case RestPhase.GettingUp:
                    timer -= deltaTime;
                    if (timer > 0f) return RestPhase.GettingUp;
                    timer = 0f;
                    return RestPhase.Up;
            }
            return phase;
        }

        /// <summary>The brain's state logic waits while the get-up clip plays.</summary>
        public static bool HoldsBrain(RestPhase phase) => phase == RestPhase.GettingUp;
    }
}
