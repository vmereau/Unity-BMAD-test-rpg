using System.Collections.Generic;

namespace Game.World
{
    /// <summary>
    /// <b>Static, pure.</b> Decides when a <see cref="FactStock"/> runs and which of its entries it adds.
    /// Tested by <c>FactStockRulesTests</c>.
    /// </summary>
    public static class FactStockRules
    {
        /// <summary>Stock once any trigger fact is true, and never again once the done fact is set.</summary>
        public static bool ShouldStock(bool anyFactTrue, bool done) => anyFactTrue && !done;

        /// <summary>
        /// The entry indices to add, in order: an entry is added when its item is set and its count is above 0.
        /// </summary>
        public static List<int> PlanGrants<T>(IReadOnlyList<T> items, IReadOnlyList<int> counts) where T : class
        {
            var grants = new List<int>();
            if (items == null || counts == null) return grants;
            int n = items.Count < counts.Count ? items.Count : counts.Count;
            for (int i = 0; i < n; i++)
                if (items[i] != null && counts[i] > 0) grants.Add(i);
            return grants;
        }
    }
}
