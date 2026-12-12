using System.Collections.Generic;

namespace Game.UI
{
    /// <summary>Kind of a plain toast: events of one kind join the same card (spec-hud-slate-and-bone, pick 10B).</summary>
    public enum ToastKind
    {
        Experience,
        Received,
        Unlocked,
        Game,
        Recipe,
        Bonus,
        Refused,
    }

    /// <summary>
    /// Pure rules of the grouped toast cards (spec-hud-slate-and-bone): headings per kind, line texts, and
    /// <see cref="ToastCardModel"/> (line cap, repeat dedup, summed experience). Unit-tested in <c>ToastRulesTests</c>.
    /// </summary>
    public static class ToastRules
    {
        public const int MAX_LINES = 4;
        public const int MAX_CARDS = 4;
        private const string RECEIVED_PREFIX = "Received: ";

        /// <summary>Card heading (drawn in capitals by the heading font style).</summary>
        public static string Heading(ToastKind kind)
        {
            switch (kind)
            {
                case ToastKind.Experience: return "Experience";
                case ToastKind.Received: return "Received";
                case ToastKind.Unlocked: return "Unlocked";
                case ToastKind.Game: return "Game";
                case ToastKind.Recipe: return "Recipe learned";
                case ToastKind.Bonus: return "Permanent bonus";
                case ToastKind.Refused: return "Not possible";
                default: return string.Empty;
            }
        }

        /// <summary>Refusals get the danger heading (with its word, never colour alone).</summary>
        public static bool IsWarning(ToastKind kind) => kind == ToastKind.Refused;

        /// <summary>Card key of a plain kind; quest and titled cards use <see cref="QuestKey"/> / <see cref="TitledKey"/>.</summary>
        public static string KindKey(ToastKind kind) => "kind:" + (int)kind;

        public static string QuestKey(string questId, int stepIndex) => "quest:" + questId + ":" + stepIndex;

        public static string TitledKey(string title) => "titled:" + title;

        /// <summary>"Received: Iron Ingot" → "Iron Ingot" (the heading says Received); other text unchanged.</summary>
        public static string ItemLine(string message)
        {
            if (string.IsNullOrEmpty(message)) return string.Empty;
            return message.StartsWith(RECEIVED_PREFIX) ? message.Substring(RECEIVED_PREFIX.Length) : message;
        }

        public static string XpLine(int total) => $"+{total} experience";
    }

    /// <summary>
    /// The lines of one toast card. The summed experience line, when there is one, stays first; the oldest other line is
    /// dropped past <see cref="ToastRules.MAX_LINES"/>.
    /// </summary>
    public sealed class ToastCardModel
    {
        public readonly List<string> Lines = new List<string>();

        /// <summary>Experience summed on this card (0 = no experience line).</summary>
        public int XpTotal { get; private set; }

        /// <summary>Adds a line. False when it equals the newest line (nothing added: the caller only restarts the hold).</summary>
        public bool AddLine(string line)
        {
            if (string.IsNullOrEmpty(line)) return false;
            int firstFree = XpTotal > 0 ? 1 : 0;
            if (Lines.Count > firstFree && Lines[Lines.Count - 1] == line) return false;
            Lines.Add(line);
            Trim();
            return true;
        }

        /// <summary>Adds to the summed experience line ("+N experience"), created first in the card.</summary>
        public void AddXp(int amount)
        {
            if (amount <= 0) return;
            if (XpTotal <= 0) Lines.Insert(0, string.Empty);
            XpTotal += amount;
            Lines[0] = ToastRules.XpLine(XpTotal);
            Trim();
        }

        public string Body => string.Join("\n", Lines);

        private void Trim()
        {
            int firstFree = XpTotal > 0 ? 1 : 0;
            while (Lines.Count > ToastRules.MAX_LINES && Lines.Count > firstFree) Lines.RemoveAt(firstFree);
        }
    }
}
