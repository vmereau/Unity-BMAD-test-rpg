using System;
using System.Collections.Generic;
using Game.Dialogue;
using UnityEngine;

namespace Game.Editor.Audio
{
    /// <summary>One line's sound, cut out of a recording.</summary>
    public class VoiceCut
    {
        public float[] Samples;
        /// <summary>Where it starts in the recording (s).</summary>
        public float Start;
        public float End;
        /// <summary>Seconds of sound without any heard word beside it: maybe a line the recogniser missed.</summary>
        public float Unexplained;
        /// <summary>Decibels below the loudness target, because the peak limit was reached. 0 = on target.</summary>
        public float Shortfall;
    }

    /// <summary>
    /// Pure: cuts one mono recording into lines, trims both ends and gives each clip one fixed gain (spec-voice-clip-tools).
    /// The recogniser says roughly when each line is spoken; the exact edges come from the sound: stretches of sound
    /// separated by quiet, each given to the line it overlaps most.
    /// </summary>
    public static class VoiceCutter
    {
        private const float WINDOW_SECONDS = 0.01f;
        /// <summary>Quiet = below this share of the recording's peak (about −47 dB): keeps breathy first and last sounds.</summary>
        private const float QUIET = 0.0045f;
        /// <summary>Shorter quiet stretches are part of a word (the closure of a "t").</summary>
        private const float MIN_QUIET_SECONDS = 0.15f;
        /// <summary>A sound this close to a line's words is part of it (a last consonant the recogniser left out).</summary>
        private const float MAX_STRAY_SECONDS = 0.2f;
        /// <summary>How far a heard word's times can be off.</summary>
        private const float WORD_SLACK_SECONDS = 0.25f;
        /// <summary>No single word of a bark lasts longer: the rest of its sound is something else.</summary>
        private const float LONGEST_WORD_SECONDS = 1f;
        private const float PRE_ROLL_SECONDS = 0.02f;
        private const float TAIL_SECONDS = 0.06f;
        private const float FADE_IN_SECONDS = 0.005f;
        private const float FADE_OUT_SECONDS = 0.03f;
        /// <summary>Loudness counts the windows within 20 dB of the loudest: pauses inside a line don't make it louder.</summary>
        private const float SPOKEN = 0.1f;
        private const float MAX_PEAK_DB = -1f;

        private struct Sound
        {
            public int From; // windows
            public int To;
            public int Line;
        }

        /// <summary>Loudness of the spoken parts (dB) a clip is brought to. The game adds volume and range per delivery.</summary>
        public static float TargetLoudness(BarkDelivery delivery) => delivery switch
        {
            BarkDelivery.Shout => -16f,
            BarkDelivery.Threat => -22f,
            BarkDelivery.Whisper => -24f,
            _ => -20f,
        };

        /// <summary>
        /// One cut per line, null when the line was not heard or has no sound. <paramref name="unused"/> = sounds (s) that
        /// belong to no line.
        /// </summary>
        public static VoiceCut[] Cut(float[] samples, int rate, IReadOnlyList<HeardLine> lines, List<Vector2> unused = null)
        {
            var cuts = new VoiceCut[lines.Count];
            int window = Mathf.Max(1, Mathf.RoundToInt(WINDOW_SECONDS * rate));
            float seconds = (float)window / rate; // not exactly WINDOW_SECONDS at every sample rate
            float[] level = Levels(samples, window);
            float quiet = Peak(samples) * QUIET;
            List<Sound> sounds = FindSounds(level, quiet, seconds);
            SplitBetweenLines(sounds, lines, level, quiet, seconds);

            for (int i = 0; i < sounds.Count; i++)
            {
                Sound sound = sounds[i];
                sound.Line = LineOf(sound, lines, seconds);
                sounds[i] = sound;
                if (sound.Line < 0) unused?.Add(new Vector2(sound.From * seconds, sound.To * seconds));
            }

            for (int l = 0; l < lines.Count; l++)
            {
                int first = sounds.FindIndex(s => s.Line == l), last = sounds.FindLastIndex(s => s.Line == l);
                if (first < 0) continue;
                // The margins never reach into the neighbouring sound.
                int from = Mathf.Max(sounds[first].From * window - Mathf.RoundToInt(PRE_ROLL_SECONDS * rate),
                    first > 0 ? sounds[first - 1].To * window : 0);
                int to = Mathf.Min(sounds[last].To * window + Mathf.RoundToInt(TAIL_SECONDS * rate),
                    last < sounds.Count - 1 ? sounds[last + 1].From * window : samples.Length, samples.Length);
                var cut = new float[to - from];
                Array.Copy(samples, from, cut, 0, cut.Length);
                Fade(cut, rate);
                cuts[l] = new VoiceCut
                {
                    Samples = cut, Start = (float)from / rate, End = (float)to / rate,
                    Unexplained = Unexplained(lines[l], level, sounds[first].From, sounds[last].To, quiet, seconds),
                };
            }
            return cuts;
        }

        /// <summary>Brings a cut to its delivery's loudness with one gain, less when the peak limit comes first.</summary>
        public static void Level(VoiceCut cut, int rate, BarkDelivery delivery)
        {
            float peak = Peak(cut.Samples);
            if (peak <= 0f) return;
            float wanted = TargetLoudness(delivery) - Loudness(cut.Samples, rate);
            float allowed = MAX_PEAK_DB - ToDecibels(peak);
            float gain = Mathf.Pow(10f, Mathf.Min(wanted, allowed) / 20f);
            for (int i = 0; i < cut.Samples.Length; i++) cut.Samples[i] *= gain;
            cut.Shortfall = Mathf.Max(0f, wanted - allowed);
        }

        /// <summary>Average level (dB) of the spoken parts.</summary>
        public static float Loudness(float[] samples, int rate)
        {
            float[] level = Levels(samples, Mathf.Max(1, Mathf.RoundToInt(WINDOW_SECONDS * rate)));
            float floor = Peak(level) * SPOKEN, sum = 0f;
            int count = 0;
            foreach (float l in level)
            {
                if (l < floor) continue;
                sum += l * l;
                count++;
            }
            return ToDecibels(count == 0 ? 0f : Mathf.Sqrt(sum / count));
        }

        public static float ToDecibels(float amplitude) => 20f * Mathf.Log10(Mathf.Max(amplitude, 1e-9f));

        public static float Peak(float[] samples)
        {
            float peak = 0f;
            foreach (float s in samples) peak = Mathf.Max(peak, Mathf.Abs(s));
            return peak;
        }

        private static float[] Levels(float[] samples, int window)
        {
            var level = new float[(samples.Length + window - 1) / window];
            for (int w = 0; w < level.Length; w++)
            {
                int from = w * window, to = Mathf.Min(from + window, samples.Length);
                float sum = 0f;
                for (int i = from; i < to; i++) sum += samples[i] * samples[i];
                level[w] = Mathf.Sqrt(sum / (to - from));
            }
            return level;
        }

        private static List<Sound> FindSounds(float[] level, float quiet, float seconds)
        {
            var sounds = new List<Sound>();
            int minQuiet = Mathf.RoundToInt(MIN_QUIET_SECONDS / seconds);
            for (int w = 0; w < level.Length; w++)
            {
                if (level[w] <= quiet) continue;
                int last = sounds.Count - 1;
                if (last >= 0 && w - sounds[last].To < minQuiet)
                {
                    Sound sound = sounds[last];
                    sound.To = w + 1;
                    sounds[last] = sound;
                }
                else sounds.Add(new Sound { From = w, To = w + 1 });
            }
            return sounds;
        }

        // Two lines said without a real pause share one stretch of sound: split it at its quietest point between them.
        private static void SplitBetweenLines(List<Sound> sounds, IReadOnlyList<HeardLine> lines, float[] level, float quiet,
            float seconds)
        {
            int previous = -1;
            for (int l = 0; l < lines.Count; l++)
            {
                if (!lines[l].WasHeard) continue;
                if (previous >= 0) SplitBetween(lines[previous].Words[^1], lines[l].Words[0]);
                previous = l;
            }

            void SplitBetween(HeardWord last, HeardWord first)
            {
                int index = SoundOf(sounds, last, seconds);
                if (index < 0 || index != SoundOf(sounds, first, seconds)) return;
                Sound before = sounds[index], after = before;
                // Heard times are approximate and can run past the sound: search inside it, away from its edges.
                int edge = Mathf.Min(5, (before.To - before.From) / 4);
                int lowest = before.From + edge, highest = before.To - 1 - edge;
                int from = Mathf.Clamp(Mathf.FloorToInt(Middle(last) / seconds), lowest, highest);
                int to = Mathf.Clamp(Mathf.FloorToInt(Middle(first) / seconds), lowest, highest);
                if (from > to) (from, to) = (to, from);
                int cut = from;
                for (int w = from; w <= to; w++)
                    if (level[w] < level[cut]) cut = w;
                before.To = cut;
                after.From = cut;
                while (before.To > before.From && level[before.To - 1] <= quiet) before.To--;
                while (after.From < after.To && level[after.From] <= quiet) after.From++;
                if (before.To <= before.From || after.To <= after.From) return;
                sounds[index] = before;
                sounds.Insert(index + 1, after);
            }
        }

        // The sound a word overlaps most, -1 when it overlaps none.
        private static int SoundOf(List<Sound> sounds, HeardWord word, float seconds)
        {
            int best = -1;
            float most = 0f;
            for (int i = 0; i < sounds.Count; i++)
            {
                float overlap = Mathf.Min(sounds[i].To * seconds, word.end) - Mathf.Max(sounds[i].From * seconds, word.start);
                if (overlap <= most) continue;
                most = overlap;
                best = i;
            }
            return best;
        }

        // Sound of a cut that its heard words don't account for: away from every word, or under a word far too long.
        private static float Unexplained(HeardLine line, float[] level, int from, int to, float quiet, float seconds)
        {
            float alone = 0f, stretched = 0f;
            var perWord = new float[line.Words.Count];
            for (int w = from; w < to; w++)
            {
                if (level[w] <= quiet) continue;
                float time = (w + 0.5f) * seconds;
                int inside = line.Words.FindIndex(h => time >= h.start && time < h.end);
                if (inside >= 0) perWord[inside] += seconds;
                else if (!line.Words.Exists(h => time >= h.start - WORD_SLACK_SECONDS && time < h.end + WORD_SLACK_SECONDS)) alone += seconds;
            }
            foreach (float spoken in perWord) stretched += Mathf.Max(0f, spoken - LONGEST_WORD_SECONDS);
            return alone + stretched;
        }

        private static int LineOf(Sound sound, IReadOnlyList<HeardLine> lines, float seconds)
        {
            int best = -1;
            float most = -MAX_STRAY_SECONDS, from = sound.From * seconds, to = sound.To * seconds;
            for (int l = 0; l < lines.Count; l++)
            {
                if (!lines[l].WasHeard) continue;
                float overlap = Mathf.Min(to, lines[l].End) - Mathf.Max(from, lines[l].Start);
                if (overlap <= most) continue;
                most = overlap;
                best = l;
            }
            return best;
        }

        private static float Middle(HeardWord word) => (word.start + word.end) * 0.5f;

        private static void Fade(float[] samples, int rate)
        {
            int fadeIn = Mathf.Min(samples.Length, Mathf.RoundToInt(FADE_IN_SECONDS * rate));
            for (int i = 0; i < fadeIn; i++) samples[i] *= (float)i / fadeIn;
            int fadeOut = Mathf.Min(samples.Length, Mathf.RoundToInt(FADE_OUT_SECONDS * rate));
            for (int i = 0; i < fadeOut; i++) samples[samples.Length - 1 - i] *= (float)i / fadeOut;
        }
    }
}
