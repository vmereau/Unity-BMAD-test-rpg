namespace Game.AI
{
    /// <summary>Pure walk-up rules for <see cref="NpcApproachTalk"/>. Tested by <c>NpcApproachRulesTests</c>.</summary>
    public static class NpcApproachRules
    {
        /// <summary>He stands still while he waits to speak: past this many talk distances the player has left him behind.</summary>
        public const float WALKED_OFF_FACTOR = 2f;

        /// <summary>
        /// The NPC walks up now: its condition is true and the talk not yet played, the encounter is armed (re-armed once the
        /// player left the notice radius after an aborted try), no menu or dialogue is open, the player is up and in no
        /// fight, the NPC is free (on its routine, conscious, awake), neither side is hostile, and the player is within the
        /// notice radius and seen.
        /// </summary>
        public static bool ShouldApproach(bool conditionMet, bool played, bool armed, bool cursorLocked, bool playerUp,
            bool playerFighting, bool npcFree, bool hostile, bool inRadius, bool seen) =>
            conditionMet && !played && armed && cursorLocked && playerUp && !playerFighting && npcFree && !hostile &&
            inRadius && seen;

        /// <summary>
        /// Reached the player but a menu stayed open: gives up once it has waited <paramref name="timeout"/> seconds (the
        /// brain's own intercept timeout stops counting once it has reached the target).
        /// </summary>
        public static bool GivesUpWaiting(float waited, float timeout) => waited >= timeout;

        /// <summary>Seconds the player has been free (up, no menu or dialogue open, in no fight): back to 0 on any frame he isn't.</summary>
        public static float QuietFor(float quietFor, float deltaTime, bool cursorLocked, bool playerUp, bool playerFighting) =>
            cursorLocked && playerUp && !playerFighting ? quietFor + deltaTime : 0f;

        /// <summary>On his way: a fight, or the player on the ground, calls the walk-up off. A menu doesn't: he waits beside it.</summary>
        public static bool CallsOff(bool playerUp, bool playerFighting) => !playerUp || playerFighting;

        /// <summary>The player moved away while the NPC stood next to him, waiting to speak.</summary>
        public static bool HasWalkedOff(float flatDistance, float talkDistance) => flatDistance > talkDistance * WALKED_OFF_FACTOR;

        /// <summary>Within the notice radius on the ground plane, and not a floor above or below.</summary>
        public static bool IsInRadius(float flatDistance, float heightDifference, float radius, float maxHeightDifference) =>
            flatDistance <= radius && System.Math.Abs(heightDifference) <= maxHeightDifference;
    }
}
