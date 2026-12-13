using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Pure bark rules used by <see cref="SpeechBubbleUI"/>: replacement priority, the fade-in / hold /
    /// fade-out timeline and subtitle visibility. Unit-tested in <c>SpeechBubbleRulesTests</c>.
    /// </summary>
    public static class SpeechBubbleRules
    {
        private const float MIN_DURATION = 0.1f;

        /// <summary>A new request replaces the speaker's visible bubble when its priority is equal or higher.</summary>
        public static bool ShouldReplace(bool hasActive, int activePriority, int newPriority) =>
            !hasActive || newPriority >= activePriority;

        /// <summary>Requested duration, or <paramref name="defaultDuration"/> when ≤ 0; never below 0.1 s.</summary>
        public static float ResolveDuration(float requested, float defaultDuration) =>
            Mathf.Max(MIN_DURATION, requested > 0f ? requested : defaultDuration);

        /// <summary>Total time on screen: fade-in + hold + fade-out (negative fades count as 0).</summary>
        public static float Lifetime(float duration, float fadeIn, float fadeOut) =>
            Mathf.Max(0f, fadeIn) + duration + Mathf.Max(0f, fadeOut);

        /// <summary>Bubble alpha 0..1 at <paramref name="elapsed"/> seconds since it appeared.</summary>
        public static float Alpha(float elapsed, float duration, float fadeIn, float fadeOut)
        {
            fadeIn = Mathf.Max(0f, fadeIn);
            fadeOut = Mathf.Max(0f, fadeOut);
            if (elapsed >= Lifetime(duration, fadeIn, fadeOut)) return 0f;
            if (elapsed < 0f) return 0f;
            if (elapsed < fadeIn) return Mathf.Clamp01(elapsed / fadeIn);
            float holdEnd = fadeIn + duration;
            if (elapsed < holdEnd || fadeOut <= 0f) return 1f;
            return Mathf.Clamp01(1f - (elapsed - holdEnd) / fadeOut);
        }

        /// <summary>
        /// Elapsed time to restart a replaced bubble at without a visual jump: hold / fade-in keep (at most) full
        /// fade-in; a fading-out bubble fades back in from its current alpha.
        /// </summary>
        public static float RestartElapsed(float elapsed, float duration, float fadeIn, float fadeOut)
        {
            fadeIn = Mathf.Max(0f, fadeIn);
            if (elapsed <= fadeIn + duration) return Mathf.Min(elapsed, fadeIn);
            return Alpha(elapsed, duration, fadeIn, fadeOut) * fadeIn;
        }

        /// <summary>
        /// A bark subtitle shows when its speaker is within range, the game is not paused and no dialogue is open
        /// (spec-hud-slate-and-bone). It does not depend on the camera facing the speaker.
        /// </summary>
        public static bool IsSubtitleVisible(float distanceSqr, float maxDistanceSqr, bool paused, bool inDialogue) =>
            !paused && !inDialogue && distanceSqr <= maxDistanceSqr;

        /// <summary>
        /// Subtitle settings (Options → Accessibility, spec-options-screen): nothing shows with subtitles off; with barks
        /// off only story lines (<c>SpeechBubbleRequest.story</c>, raised by <c>EntityBrain.Say</c>) still show.
        /// </summary>
        public static bool IsShownBySettings(bool subtitlesOn, bool showBarks, bool story) =>
            subtitlesOn && (story || showBarks);

        public static bool IsExpired(float elapsed, float duration, float fadeIn, float fadeOut) =>
            elapsed >= Lifetime(duration, fadeIn, fadeOut);
    }
}
