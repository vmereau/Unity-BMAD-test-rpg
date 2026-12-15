using System;
using System.Collections.Generic;
using System.Linq;
using Game.Audio;

namespace Game.Editor.Audio
{
    /// <summary>A word heard in a recording (<c>Tools/Voices/recognise.py</c>).</summary>
    [Serializable]
    public struct HeardWord
    {
        public string text;
        public float start;
        public float end;

        public HeardWord(string text, float start, float end)
        {
            this.text = text;
            this.start = start;
            this.end = end;
        }
    }

    /// <summary>Where one line of the script was heard.</summary>
    public class HeardLine
    {
        /// <summary>Expected words recognised, 0..1.</summary>
        public float Match;
        /// <summary>Every word heard for this line, extra ones included. Empty = nothing heard.</summary>
        public readonly List<HeardWord> Words = new();
        /// <summary>The heard words are exactly the line's.</summary>
        public bool SaysTheText;

        public bool WasHeard => Words.Count > 0;
        /// <summary>Enough of the line was recognised to trust that this is it.</summary>
        public bool IsUsable => WasHeard && Match >= VoiceWordAligner.MIN_MATCH;
        public float Start => Words[0].start;
        public float End => Words[^1].end;
        public string Text => string.Join(" ", Words.Select(w => w.text));
    }

    /// <summary>
    /// Pure: finds each line of a script in the words heard in one long recording, in order (spec-voice-clip-tools).
    /// Words may be misheard, missing or added; a line nobody said doesn't shift the next ones.
    /// </summary>
    public static class VoiceWordAligner
    {
        /// <summary>Below this share of recognised words a line is not imported.</summary>
        public const float MIN_MATCH = 0.5f;

        private const float GAP = 1f;
        private const float SIMILAR = 0.4f;
        private const float OPEN_LINE = 0.3f;
        private const float DIFFERENT = 1.5f; // cheaper than a word missing plus a word added: the misheard word keeps its time
        private const float SIMILAR_MAX_EDITS = 0.4f;

        public static HeardLine[] Align(IReadOnlyList<string> lines, IReadOnlyList<HeardWord> heard)
        {
            var result = new HeardLine[lines.Count];
            var words = new List<string>();
            var lineOf = new List<int>();
            for (int l = 0; l < lines.Count; l++)
            {
                result[l] = new HeardLine();
                foreach (string w in Split(lines[l]))
                {
                    words.Add(w);
                    lineOf.Add(l);
                }
            }

            // "off-limits" is one heard word and two expected ones: heard words are split the same way as the script.
            var spoken = new List<(string word, int source)>();
            for (int i = 0; i < heard.Count; i++)
                foreach (string w in Split(heard[i].text)) spoken.Add((w, i));

            int[] expectedOf = Match(words, lineOf, spoken.Select(s => s.word).ToList(), out bool[] recognised);

            var recognisedCount = new int[lines.Count];
            var lineOfHeard = Enumerable.Repeat(-1, heard.Count).ToArray();
            for (int s = 0; s < spoken.Count; s++)
            {
                if (expectedOf[s] < 0) continue;
                int line = lineOf[expectedOf[s]];
                if (recognised[s]) recognisedCount[line]++;
                if (lineOfHeard[spoken[s].source] < 0) lineOfHeard[spoken[s].source] = line;
            }
            AssignExtraWords(lineOfHeard, heard);

            for (int i = 0; i < heard.Count; i++)
                if (lineOfHeard[i] >= 0) result[lineOfHeard[i]].Words.Add(heard[i]);
            for (int l = 0; l < lines.Count; l++)
            {
                int count = Split(lines[l]).Length;
                result[l].Match = count == 0 ? 0f : (float)recognisedCount[l] / count;
                result[l].SaysTheText = SameSpeech(lines[l], result[l].Text);
            }
            return result;
        }

        /// <summary>Same words, however they are split ("can not" / "cannot", "off-limits" / "off limits").</summary>
        private static bool SameSpeech(string text, string heard) =>
            string.Concat(Split(text)) == string.Concat(Split(heard));

        private static string[] Split(string text) =>
            SpokenTextRules.Words(text).Split(' ', StringSplitOptions.RemoveEmptyEntries);

        // A heard word that is in no line belongs to the line it was said next to.
        private static void AssignExtraWords(int[] lineOfHeard, IReadOnlyList<HeardWord> heard)
        {
            for (int i = 0; i < heard.Count; i++)
            {
                if (lineOfHeard[i] >= 0) continue;
                int next = i;
                while (next < heard.Count && lineOfHeard[next] < 0) next++;
                int before = i > 0 ? lineOfHeard[i - 1] : -1;
                int after = next < heard.Count ? lineOfHeard[next] : -1;
                if (before < 0 && after < 0) return;
                bool toBefore = after < 0 ||
                                (before >= 0 && heard[i].start - heard[i - 1].end <= heard[i + 1].start - heard[i].end);
                lineOfHeard[i] = toBefore ? before : after;
                if (toBefore) continue;
                for (int j = i + 1; j < next; j++) lineOfHeard[j] = after; // keep the words of a line together
            }
        }

        // Lowest-cost alignment of two word lists. Per spoken word: the expected word it stands for (-1 = extra).
        // Two layers: nothing of the current line heard yet (closed), or something (open). Opening a line costs a little,
        // so a line nobody said doesn't take a word it shares with its neighbour ("I warned you!" / "You were told…").
        private static int[] Match(List<string> expected, List<int> lineOf, List<string> spoken, out bool[] recognised)
        {
            const int CLOSED = 0, OPEN = 1;
            const byte SKIP_EXPECTED = 0, EXTRA_SPOKEN = 1, PAIR = 2;
            int n = expected.Count, m = spoken.Count;
            var cost = new float[2, n + 1, m + 1];
            var step = new byte[2, n + 1, m + 1];
            var from = new byte[2, n + 1, m + 1]; // layer the step comes from

            for (int i = 0; i <= n; i++)
            {
                bool newLine = i > 0 && (i == 1 || lineOf[i - 1] != lineOf[i - 2]);
                for (int j = 0; j <= m; j++)
                {
                    cost[CLOSED, i, j] = i == 0 && j == 0 ? 0f : float.PositiveInfinity;
                    cost[OPEN, i, j] = float.PositiveInfinity;
                    if (i > 0)
                    {
                        // Entering a new line, whatever was heard of the previous one no longer matters.
                        Try(CLOSED, i, j, CLOSED, cost[CLOSED, i - 1, j] + GAP, SKIP_EXPECTED);
                        Try(newLine ? CLOSED : OPEN, i, j, OPEN, cost[OPEN, i - 1, j] + GAP, SKIP_EXPECTED);
                    }
                    if (i > 0 && j > 0)
                    {
                        float word = WordCost(expected[i - 1], spoken[j - 1]);
                        Try(OPEN, i, j, CLOSED, cost[CLOSED, i - 1, j - 1] + word + OPEN_LINE, PAIR);
                        Try(OPEN, i, j, OPEN, cost[OPEN, i - 1, j - 1] + word + (newLine ? OPEN_LINE : 0f), PAIR);
                    }
                    if (j > 0)
                    {
                        Try(CLOSED, i, j, CLOSED, cost[CLOSED, i, j - 1] + GAP, EXTRA_SPOKEN);
                        Try(OPEN, i, j, OPEN, cost[OPEN, i, j - 1] + GAP, EXTRA_SPOKEN);
                    }
                }
            }

            var expectedOf = Enumerable.Repeat(-1, m).ToArray();
            recognised = new bool[m];
            int e = n, s = m, layer = cost[OPEN, n, m] <= cost[CLOSED, n, m] ? OPEN : CLOSED;
            while (e > 0 || s > 0)
            {
                byte taken = step[layer, e, s], previous = from[layer, e, s];
                if (taken == PAIR)
                {
                    expectedOf[s - 1] = e - 1;
                    recognised[s - 1] = WordCost(expected[e - 1], spoken[s - 1]) < DIFFERENT;
                }
                if (taken != EXTRA_SPOKEN) e--;
                if (taken != SKIP_EXPECTED) s--;
                layer = previous;
            }
            return expectedOf;

            void Try(int to, int i, int j, int before, float total, byte how)
            {
                if (total >= cost[to, i, j]) return;
                cost[to, i, j] = total;
                step[to, i, j] = how;
                from[to, i, j] = (byte)before;
            }
        }

        private static float WordCost(string a, string b)
        {
            if (a == b) return 0f;
            return Edits(a, b) <= SIMILAR_MAX_EDITS * Math.Max(a.Length, b.Length) ? SIMILAR : DIFFERENT;
        }

        private static int Edits(string a, string b)
        {
            var row = new int[b.Length + 1];
            for (int j = 0; j <= b.Length; j++) row[j] = j;
            for (int i = 1; i <= a.Length; i++)
            {
                int diagonal = row[0];
                row[0] = i;
                for (int j = 1; j <= b.Length; j++)
                {
                    int above = row[j];
                    row[j] = Math.Min(Math.Min(row[j], row[j - 1]) + 1, diagonal + (a[i - 1] == b[j - 1] ? 0 : 1));
                    diagonal = above;
                }
            }
            return row[b.Length];
        }
    }
}
