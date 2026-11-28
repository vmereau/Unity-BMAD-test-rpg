using System.Collections.Generic;
using Game.World;
using NUnit.Framework;

namespace Tests.EditMode
{
    /// <summary>Edit Mode tests for <see cref="FactSeizureRules"/> (when a seizure runs, which slots it takes).</summary>
    public class FactSeizureRulesTests
    {
        private const string Bread = "Bread", Gold = "Gold", Tally = "Tally", Key = "Key";

        // ── ShouldSeize ──

        [Test]
        public void FactTrue_NotDone_Seizes() => Assert.IsTrue(FactSeizureRules.ShouldSeize(true, false));

        [Test]
        public void FactTrue_Done_NeverAgain() => Assert.IsFalse(FactSeizureRules.ShouldSeize(true, true));

        [Test]
        public void FactFalse_NotDone_Nothing() => Assert.IsFalse(FactSeizureRules.ShouldSeize(false, false));

        [Test]
        public void FactFalse_Done_Nothing() => Assert.IsFalse(FactSeizureRules.ShouldSeize(false, true));

        // ── PlanTakes ──

        [Test]
        public void Stash_SparesTallyAndKey_TakesTheRest_HighestFirst()
        {
            var slots = new[] { Bread, Gold, Tally, Key };
            CollectionAssert.AreEqual(new[] { 1, 0 }, FactSeizureRules.PlanTakes(slots, new[] { Tally, Key }));
        }

        [Test]
        public void Crate_OnlyGoldTaken_WhenTheTallyIsSpared()
        {
            var slots = new[] { Tally, Gold };
            CollectionAssert.AreEqual(new[] { 1 }, FactSeizureRules.PlanTakes(slots, new[] { Tally, Key }));
        }

        [Test]
        public void NoSpareList_TakesEverything()
        {
            var slots = new[] { Bread, Gold, Bread };
            CollectionAssert.AreEqual(new[] { 2, 1, 0 }, FactSeizureRules.PlanTakes(slots, null));
        }

        [Test]
        public void EmptyOrNullContainer_TakesNothing()
        {
            CollectionAssert.IsEmpty(FactSeizureRules.PlanTakes(new string[0], new[] { Tally }));
            CollectionAssert.IsEmpty(FactSeizureRules.PlanTakes<string>(null, new[] { Tally }));
        }

        [Test]
        public void EverythingSpared_TakesNothing() =>
            CollectionAssert.IsEmpty(FactSeizureRules.PlanTakes(new[] { Tally, Key }, new[] { Key, Tally }));

        [Test]
        public void NullSlotItem_Skipped() =>
            CollectionAssert.AreEqual(new[] { 2 }, FactSeizureRules.PlanTakes(new[] { Tally, null, Bread }, new[] { Tally }));

        [Test]
        public void NullSpareEntry_SparesNothing() =>
            CollectionAssert.AreEqual(new[] { 0 }, FactSeizureRules.PlanTakes(new[] { Bread }, new string[] { null }));

        [Test]
        public void TakingInPlanOrder_LeavesOnlySpared()
        {
            var slots = new List<string> { Bread, Tally, Gold, Key, Bread };
            foreach (int index in FactSeizureRules.PlanTakes<string>(slots, new[] { Tally, Key })) slots.RemoveAt(index);
            CollectionAssert.AreEqual(new[] { Tally, Key }, slots);
        }
    }
}
