using System.Text;

namespace Game.Audio
{
    /// <summary>What changed between a recording and the line's text.</summary>
    public enum SpokenTextChange
    {
        None,
        /// <summary>Punctuation or capitals: the clip still plays, but the acting may no longer fit.</summary>
        PunctuationOnly,
        /// <summary>A word: the clip is muted until the line is recorded again.</summary>
        Words,
    }

    /// <summary>
    /// Pure comparison of a line with the text its clip was recorded from (spec-npc-voice-system): punctuation and capitals
    /// may change, a word may not. Tested by <c>SpokenTextRulesTests</c>.
    /// </summary>
    public static class SpokenTextRules
    {
        /// <summary>Same words in the same order. Apostrophes inside a word count ("we're" is not "were").</summary>
        public static bool SameWords(string recorded, string current) =>
            string.Equals(Words(recorded), Words(current), System.StringComparison.Ordinal);

        public static SpokenTextChange Compare(string recorded, string current)
        {
            if (!SameWords(recorded, current)) return SpokenTextChange.Words;
            return string.Equals(recorded, current, System.StringComparison.Ordinal)
                ? SpokenTextChange.None
                : SpokenTextChange.PunctuationOnly;
        }

        /// <summary>Lower-case words separated by single spaces, without punctuation.</summary>
        public static string Words(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            var words = new StringBuilder(text.Length);
            bool gap = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i] == '’' ? '\'' : text[i]; // typographic apostrophe
                bool apostrophe = c == '\'' && i > 0 && i < text.Length - 1 &&
                                  char.IsLetterOrDigit(text[i - 1]) && char.IsLetterOrDigit(text[i + 1]);
                if (!apostrophe && !char.IsLetterOrDigit(c))
                {
                    gap = true;
                    continue;
                }
                if (gap && words.Length > 0) words.Append(' ');
                gap = false;
                words.Append(char.ToLowerInvariant(c));
            }
            return words.ToString();
        }
    }
}
