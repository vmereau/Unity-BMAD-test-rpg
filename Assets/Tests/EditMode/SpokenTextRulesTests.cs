using Game.Audio;
using NUnit.Framework;

namespace Tests.EditMode
{
    /// <summary>Edit Mode tests for <see cref="SpokenTextRules"/>: which text changes keep a recorded clip usable.</summary>
    public class SpokenTextRulesTests
    {
        [TestCase("Thief!", "Thief!")]
        [TestCase("Thief!", "thief")]
        [TestCase("Move along, the company has no business with you.", "Move along. The Company has no business with you.")]
        [TestCase("This place is off-limits.", "This place is off limits!")]
        [TestCase("You can\u2019t be in here!", "You can't be in here!")]
        [TestCase("'Stop!'", "Stop!")]
        [TestCase("  Hey!   Stop. ", "Hey, stop")]
        public void SameWords_PunctuationAndCapitalsOnly_IsTrue(string recorded, string current) =>
            Assert.IsTrue(SpokenTextRules.SameWords(recorded, current));

        [TestCase("I see you here again, you'll regret it.", "Come back here and you'll be sorry for it.")]
        [TestCase("Stop right there!", "Stop right here!")]
        [TestCase("Stop!", "Stop! Stop!")]
        [TestCase("We're done", "Were done")]
        [TestCase("Off you go", "You go off")]
        [TestCase("", "Thief!")]
        [TestCase(null, "Thief!")]
        public void SameWords_AnyWordChanged_IsFalse(string recorded, string current) =>
            Assert.IsFalse(SpokenTextRules.SameWords(recorded, current));

        [TestCase("Thief!", "Thief!", SpokenTextChange.None)]
        [TestCase("Thief!", "Thief.", SpokenTextChange.PunctuationOnly)]
        [TestCase("Thief!", "thief!", SpokenTextChange.PunctuationOnly)]
        [TestCase("Thief!", "Thieves!", SpokenTextChange.Words)]
        public void Compare_SeparatesPunctuationFromWords(string recorded, string current, SpokenTextChange expected) =>
            Assert.AreEqual(expected, SpokenTextRules.Compare(recorded, current));
    }
}
