namespace Game.UI
{
    /// <summary>How a stat value is tinted in the item detail panel.</summary>
    public enum StatPolarity { Neutral, Positive, Negative, Muted }

    /// <summary>One label/value row shown in the item detail panel's stats block.</summary>
    public readonly struct ItemStatLine
    {
        public readonly string Label;
        /// <summary>Empty for label-only tag rows (e.g. "Consumable").</summary>
        public readonly string Value;
        public readonly StatPolarity Polarity;

        /// <summary>The value as a number for the comparison with a worn item (<see cref="ItemComparison"/>); read only when <see cref="IsNumeric"/>.</summary>
        public readonly float Number;
        // A flag, not a NaN sentinel: default(ItemStatLine) must be a word row, never a number 0.
        private readonly bool _hasNumber;
        /// <summary>A smaller number is the better one (shield block stamina): flips the difference's colour, not its sign.</summary>
        public readonly bool LowerIsBetter;
        /// <summary>Decimals the value is shown with; the difference uses the same.</summary>
        public readonly int Decimals;
        /// <summary>Unit after the number (" s"); the difference repeats it.</summary>
        public readonly string Unit;

        /// <summary>Difference with the worn item, shown after the value ("+4", "−2", "was Strength"); null = none.</summary>
        public readonly string Diff;
        public readonly StatPolarity DiffPolarity;

        public ItemStatLine(string label, string value, StatPolarity polarity = StatPolarity.Neutral)
            : this(label, value, polarity, false, 0f, false, 0, null, null, StatPolarity.Neutral) { }

        private ItemStatLine(string label, string value, StatPolarity polarity, bool hasNumber, float number, bool lowerIsBetter,
            int decimals, string unit, string diff, StatPolarity diffPolarity)
        {
            _hasNumber = hasNumber;
            Label = label;
            Value = value;
            Polarity = polarity;
            Number = number;
            LowerIsBetter = lowerIsBetter;
            Decimals = decimals;
            Unit = unit;
            Diff = diff;
            DiffPolarity = diffPolarity;
        }

        /// <summary>A row whose value is a number the comparison can subtract.</summary>
        public static ItemStatLine Numeric(string label, string value, float number, StatPolarity polarity = StatPolarity.Neutral,
            bool lowerIsBetter = false, int decimals = 0, string unit = null) =>
            new(label, value, polarity, true, number, lowerIsBetter, decimals, unit, null, StatPolarity.Neutral);

        public bool IsNumeric => _hasNumber;

        public ItemStatLine WithDiff(string diff, StatPolarity diffPolarity) =>
            new(Label, Value, Polarity, _hasNumber, Number, LowerIsBetter, Decimals, Unit, diff, diffPolarity);
    }
}
