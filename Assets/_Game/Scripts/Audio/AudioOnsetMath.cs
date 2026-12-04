using UnityEngine;

namespace Game.Audio
{
    /// <summary>
    /// Pure onset rule for trimming the lead-in of generated sound effects (used by the editor tool
    /// <c>Tools/Audio/Trim Clip Onsets</c>). ElevenLabs clips open with a faint blip, then near-silence, then the event:
    /// the trim start skips the blip and keeps the event's build-up (a whoosh rising before its peak).
    /// </summary>
    public static class AudioOnsetMath
    {
        /// <summary>Envelope window: max |sample| over this many seconds.</summary>
        public const float WINDOW_SECONDS = 0.005f;
        /// <summary>Below this peak the clip is treated as silent (no trim).</summary>
        public const float SILENT_PEAK = 0.01f;
        /// <summary>The event starts at the first window reaching this fraction of the peak (the blip stays below).</summary>
        public const float EVENT_FRACTION = 0.25f;
        /// <summary>Walking back from the event, the build-up continues while the envelope stays at or above this fraction.</summary>
        public const float FLOOR_FRACTION = 0.03f;
        /// <summary>Kept before the detected start.</summary>
        public const float PRE_ROLL_SECONDS = 0.01f;
        /// <summary>Linear fade-in applied to the trimmed clip's first samples (no click at the cut).</summary>
        public const float FADE_IN_SECONDS = 0.005f;

        /// <summary>
        /// First frame to keep (frame = one sample per channel). 0 = keep everything (silent or already tight clip).
        /// </summary>
        public static int FindTrimStartFrame(float[] interleaved, int channels, int sampleRate)
        {
            if (interleaved == null || channels <= 0 || sampleRate <= 0) return 0;
            int frames = interleaved.Length / channels;
            int windowFrames = Mathf.Max(1, Mathf.RoundToInt(WINDOW_SECONDS * sampleRate));
            int windowCount = (frames + windowFrames - 1) / windowFrames;
            if (windowCount == 0) return 0;

            var envelope = new float[windowCount];
            float peak = 0f;
            for (int w = 0; w < windowCount; w++)
            {
                int from = w * windowFrames * channels;
                int to = Mathf.Min(from + windowFrames * channels, frames * channels);
                float max = 0f;
                for (int i = from; i < to; i++)
                {
                    float a = Mathf.Abs(interleaved[i]);
                    if (a > max) max = a;
                }
                envelope[w] = max;
                if (max > peak) peak = max;
            }
            if (peak < SILENT_PEAK) return 0;

            int hit = 0;
            while (hit < windowCount && envelope[hit] < peak * EVENT_FRACTION) hit++;

            // Uncapped on purpose: a quiet build-up can be long (SFX_Draw's scrape runs ~430 ms before its ring). A noisy gap
            // therefore under-trims (the clip stays late, the tool's report shows the small trim) — never cuts real content.
            int start = hit;
            while (start > 0 && envelope[start - 1] >= peak * FLOOR_FRACTION) start--;

            int frame = start * windowFrames - Mathf.RoundToInt(PRE_ROLL_SECONDS * sampleRate);
            return Mathf.Max(0, frame);
        }

        /// <summary>Linear fade-in over <see cref="FADE_IN_SECONDS"/> on an interleaved buffer, in place.</summary>
        public static void ApplyFadeIn(float[] interleaved, int channels, int sampleRate)
        {
            if (interleaved == null || channels <= 0 || sampleRate <= 0) return;
            int frames = interleaved.Length / channels;
            int fadeFrames = Mathf.Min(frames, Mathf.RoundToInt(FADE_IN_SECONDS * sampleRate));
            for (int f = 0; f < fadeFrames; f++)
            {
                float gain = (float)f / fadeFrames;
                for (int c = 0; c < channels; c++) interleaved[f * channels + c] *= gain;
            }
        }
    }
}
