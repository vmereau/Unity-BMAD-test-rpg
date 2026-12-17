using System.Globalization;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Pure display rule of the HUD ability cooldown slot (spec-hud-kick-cooldown-icon): how much of the glyph has
    /// refilled and the whole seconds left. Tested by <c>AbilityCooldownTests</c>.
    /// </summary>
    public static class AbilityCooldownRules
    {
        /// <summary>
        /// Part of the glyph refilled, 0 (just used) … 1 (ready). Nothing left, or no valid duration, reads as ready.
        /// </summary>
        public static float Refill(float remaining, float duration)
        {
            if (!(remaining > 0f) || !(duration > 0f)) return 1f; // also NaN
            if (float.IsInfinity(remaining)) return 0f;
            return 1f - Mathf.Clamp01(remaining / duration);
        }

        /// <summary>Whole seconds shown while cooling (3, 2, 1 for a 3 s cooldown); 0 when ready.</summary>
        public static int WholeSeconds(float remaining) =>
            !(remaining > 0f) ? 0 : Mathf.CeilToInt(Mathf.Min(remaining, MAX_SECONDS)); // NaN → 0, ∞ → capped

        /// <summary>Cap of the label (a runaway value never wraps <c>CeilToInt</c>).</summary>
        public const float MAX_SECONDS = 999f;

        /// <summary>The label for <see cref="WholeSeconds"/>: empty when ready.</summary>
        public static string Label(int seconds) => seconds <= 0 ? string.Empty : seconds.ToString(CultureInfo.InvariantCulture);

        /// <summary>
        /// True while the ability is learned and still cooling. A missing duration reads as ready (the glyph full and
        /// bone), the seconds still show.
        /// </summary>
        public static bool IsCooling(bool unlocked, float remaining, float duration) =>
            unlocked && remaining > 0f && duration > 0f;
    }
}
