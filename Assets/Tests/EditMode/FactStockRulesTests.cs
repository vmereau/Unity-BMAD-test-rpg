using Game.World;
using NUnit.Framework;

namespace Tests.EditMode
{
    /// <summary>Edit Mode tests for <see cref="FactStockRules"/> (when a stock grant runs, which entries it adds).</summary>
    public class FactStockRulesTests
    {
        private const string Lockpick = "Lockpick", Beer = "Beer";

        // ── ShouldStock ──

        [Test]
        public void FactTrue_NotDone_Stocks() => Assert.IsTrue(FactStockRules.ShouldStock(true, false));

        [Test]
        public void FactTrue_Done_NeverAgain() => Assert.IsFalse(FactStockRules.ShouldStock(true, true));

        [Test]
        public void FactFalse_NotDone_Nothing() => Assert.IsFalse(FactStockRules.ShouldStock(false, false));

        [Test]
        public void FactFalse_Done_Nothing() => Assert.IsFalse(FactStockRules.ShouldStock(false, true));

        // ── PlanGrants ──

        [Test]
        public void AllValid_AllGranted_InOrder()
        {
            var plan = FactStockRules.PlanGrants(new[] { Lockpick, Beer }, new[] { 10, 2 });
            CollectionAssert.AreEqual(new[] { 0, 1 }, plan);
        }

        [Test]
        public void NullItem_Skipped()
        {
            var plan = FactStockRules.PlanGrants(new[] { null, Beer }, new[] { 10, 2 });
            CollectionAssert.AreEqual(new[] { 1 }, plan);
        }

        [Test]
        public void ZeroOrNegativeCount_Skipped()
        {
            var plan = FactStockRules.PlanGrants(new[] { Lockpick, Beer, Lockpick }, new[] { 0, -1, 3 });
            CollectionAssert.AreEqual(new[] { 2 }, plan);
        }

        [Test]
        public void NullLists_Empty()
        {
            Assert.IsEmpty(FactStockRules.PlanGrants<string>(null, new[] { 1 }));
            Assert.IsEmpty(FactStockRules.PlanGrants(new[] { Beer }, null));
        }

        [Test]
        public void MismatchedLengths_UsesShorter()
        {
            var plan = FactStockRules.PlanGrants(new[] { Lockpick, Beer }, new[] { 1 });
            CollectionAssert.AreEqual(new[] { 0 }, plan);
        }
    }
}
