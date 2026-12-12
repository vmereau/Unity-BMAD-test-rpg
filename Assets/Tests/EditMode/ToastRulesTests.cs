using Game.UI;
using NUnit.Framework;

namespace Tests.EditMode
{
    /// <summary>Grouped toast cards (spec-hud-slate-and-bone, I/O matrix rows).</summary>
    public class ToastRulesTests
    {
        [Test]
        public void Xp_SumsOnOneLine()
        {
            var card = new ToastCardModel();
            card.AddXp(40);
            card.AddXp(10);
            Assert.AreEqual(1, card.Lines.Count);
            Assert.AreEqual("+50 experience", card.Body);
        }

        [Test]
        public void Xp_StaysFirst_WithLevelUp()
        {
            var card = new ToastCardModel();
            card.AddLine("Level up!");
            card.AddXp(25);
            Assert.AreEqual("+25 experience\nLevel up!", card.Body);
        }

        [Test]
        public void Items_GroupAsLines_WithoutPrefix()
        {
            var card = new ToastCardModel();
            card.AddLine(ToastRules.ItemLine("Received: Iron Ingot"));
            card.AddLine(ToastRules.ItemLine("Received: Healing Draught"));
            Assert.AreEqual("Iron Ingot\nHealing Draught", card.Body);
        }

        [Test]
        public void ItemLine_WithoutPrefix_Unchanged()
        {
            Assert.AreEqual("Gold +100", ToastRules.ItemLine("Gold +100"));
            Assert.AreEqual(string.Empty, ToastRules.ItemLine(null));
        }

        [Test]
        public void LineCap_DropsOldest()
        {
            var card = new ToastCardModel();
            for (int i = 1; i <= ToastRules.MAX_LINES + 1; i++) card.AddLine("Line " + i);
            Assert.AreEqual(ToastRules.MAX_LINES, card.Lines.Count);
            Assert.AreEqual("Line 2", card.Lines[0]);
            Assert.AreEqual("Line 5", card.Lines[card.Lines.Count - 1]);
        }

        [Test]
        public void LineCap_KeepsXpLine()
        {
            var card = new ToastCardModel();
            card.AddXp(5);
            for (int i = 1; i <= ToastRules.MAX_LINES; i++) card.AddLine("Line " + i);
            Assert.AreEqual(ToastRules.MAX_LINES, card.Lines.Count);
            Assert.AreEqual("+5 experience", card.Lines[0]);
            Assert.AreEqual("Line 2", card.Lines[1]);
        }

        [Test]
        public void RepeatLine_NotAdded()
        {
            var card = new ToastCardModel();
            Assert.IsTrue(card.AddLine("You need the Smithing skill"));
            Assert.IsFalse(card.AddLine("You need the Smithing skill"));
            Assert.AreEqual(1, card.Lines.Count);
        }

        [Test]
        public void EmptyLine_NotAdded()
        {
            var card = new ToastCardModel();
            Assert.IsFalse(card.AddLine(null));
            Assert.IsFalse(card.AddLine(string.Empty));
            Assert.AreEqual(0, card.Lines.Count);
        }

        [Test]
        public void Headings_PerKind()
        {
            Assert.AreEqual("Experience", ToastRules.Heading(ToastKind.Experience));
            Assert.AreEqual("Received", ToastRules.Heading(ToastKind.Received));
            Assert.AreEqual("Unlocked", ToastRules.Heading(ToastKind.Unlocked));
            Assert.AreEqual("Game", ToastRules.Heading(ToastKind.Game));
            Assert.AreEqual("Recipe learned", ToastRules.Heading(ToastKind.Recipe));
            Assert.AreEqual("Permanent bonus", ToastRules.Heading(ToastKind.Bonus));
            Assert.AreEqual("Not possible", ToastRules.Heading(ToastKind.Refused));
        }

        [Test]
        public void OnlyRefusals_AreWarnings()
        {
            Assert.IsTrue(ToastRules.IsWarning(ToastKind.Refused));
            Assert.IsFalse(ToastRules.IsWarning(ToastKind.Received));
            Assert.IsFalse(ToastRules.IsWarning(ToastKind.Experience));
        }

        [Test]
        public void Keys_SeparateKindsQuestStepsAndTitles()
        {
            Assert.AreNotEqual(ToastRules.KindKey(ToastKind.Received), ToastRules.KindKey(ToastKind.Refused));
            Assert.AreNotEqual(ToastRules.QuestKey("q1", 0), ToastRules.QuestKey("q1", 1));
            Assert.AreNotEqual(ToastRules.TitledKey("PICKPOCKETED"), ToastRules.TitledKey("CAUGHT"));
            Assert.AreNotEqual(ToastRules.TitledKey("Received"), ToastRules.KindKey(ToastKind.Received));
        }
    }
}
