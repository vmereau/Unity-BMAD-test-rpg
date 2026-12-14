using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Game.DevTools
{
    /// <summary>
    /// Pure file rules for playtest notes (<see cref="PlaytestNoteRecorder"/>): session folder per day, note
    /// numbering (<c>note-008</c>) and the 16-bit mono PCM WAV encoding of a microphone clip. Tested by
    /// <c>PlaytestNoteFilesTests</c>.
    /// </summary>
    public static class PlaytestNoteFiles
    {
        public const string NOTE_PREFIX = "note-";
        private const int WAV_HEADER_BYTES = 44;

        /// <summary><c>root/yyyy-MM-dd</c> — one session folder per day.</summary>
        public static string SessionFolder(string root, DateTime date) =>
            Path.Combine(root, date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

        /// <summary><c>note-008</c> for 8 (three digits, wider past 999).</summary>
        public static string NoteBaseName(int index) => NOTE_PREFIX + index.ToString("D3", CultureInfo.InvariantCulture);

        /// <summary>
        /// One past the highest <c>note-NNN</c> number among <paramref name="fileNames"/> (any extension, any directory
        /// prefix); 1 when there is none. Names that don't parse are ignored.
        /// </summary>
        public static int NextNoteIndex(IEnumerable<string> fileNames)
        {
            int highest = 0;
            if (fileNames == null) return 1;
            foreach (string path in fileNames)
            {
                if (string.IsNullOrEmpty(path)) continue;
                string name = Path.GetFileNameWithoutExtension(path);
                if (!name.StartsWith(NOTE_PREFIX, StringComparison.Ordinal)) continue;
                if (int.TryParse(name.Substring(NOTE_PREFIX.Length), out int n) && n > highest) highest = n;
            }
            return highest + 1;
        }

        /// <summary>
        /// A complete WAV file (RIFF header + PCM16 mono) of the first <paramref name="count"/> samples, clamped to
        /// [-1, 1]. <paramref name="count"/> is clamped to the array length; null / empty gives a header-only file.
        /// </summary>
        public static byte[] EncodeWav(float[] samples, int count, int sampleRate)
        {
            if (samples == null) count = 0;
            else count = Math.Max(0, Math.Min(count, samples.Length));

            int dataBytes = count * 2;
            var bytes = new byte[WAV_HEADER_BYTES + dataBytes];
            WriteAscii(bytes, 0, "RIFF");
            WriteInt(bytes, 4, 36 + dataBytes);
            WriteAscii(bytes, 8, "WAVE");
            WriteAscii(bytes, 12, "fmt ");
            WriteInt(bytes, 16, 16);              // fmt chunk size
            WriteShort(bytes, 20, 1);             // PCM
            WriteShort(bytes, 22, 1);             // mono
            WriteInt(bytes, 24, sampleRate);
            WriteInt(bytes, 28, sampleRate * 2);  // byte rate
            WriteShort(bytes, 32, 2);             // block align
            WriteShort(bytes, 34, 16);            // bits per sample
            WriteAscii(bytes, 36, "data");
            WriteInt(bytes, 40, dataBytes);

            for (int i = 0; i < count; i++)
            {
                float s = samples[i];
                if (s > 1f) s = 1f;
                else if (s < -1f) s = -1f;
                WriteShort(bytes, WAV_HEADER_BYTES + i * 2, (short)Math.Round(s * short.MaxValue));
            }
            return bytes;
        }

        /// <summary>
        /// The first <paramref name="frames"/> frames of interleaved <paramref name="samples"/> averaged to mono. One
        /// channel returns the same array. Frames are clamped to what the array holds.
        /// </summary>
        public static float[] DownmixToMono(float[] samples, int frames, int channels)
        {
            if (samples == null) return Array.Empty<float>();
            if (channels <= 1) return samples;
            frames = Math.Max(0, Math.Min(frames, samples.Length / channels));
            var mono = new float[frames];
            for (int f = 0; f < frames; f++)
            {
                float sum = 0f;
                for (int c = 0; c < channels; c++) sum += samples[f * channels + c];
                mono[f] = sum / channels;
            }
            return mono;
        }

        /// <summary>Highest absolute sample among the first <paramref name="count"/> (0 for none) — near 0 = silent clip.</summary>
        public static float Peak(float[] samples, int count)
        {
            if (samples == null) return 0f;
            count = Math.Max(0, Math.Min(count, samples.Length));
            float peak = 0f;
            for (int i = 0; i < count; i++)
            {
                float a = Math.Abs(samples[i]);
                if (a > peak) peak = a;
            }
            return peak;
        }

        private static void WriteAscii(byte[] b, int at, string s)
        {
            for (int i = 0; i < s.Length; i++) b[at + i] = (byte)s[i];
        }

        private static void WriteInt(byte[] b, int at, int v)
        {
            b[at] = (byte)v;
            b[at + 1] = (byte)(v >> 8);
            b[at + 2] = (byte)(v >> 16);
            b[at + 3] = (byte)(v >> 24);
        }

        private static void WriteShort(byte[] b, int at, short v)
        {
            b[at] = (byte)v;
            b[at + 1] = (byte)(v >> 8);
        }
    }
}
