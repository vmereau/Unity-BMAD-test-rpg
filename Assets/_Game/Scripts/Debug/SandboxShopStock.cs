using System.Collections.Generic;
using Game.Inventory;

namespace Game.DevTools
{
    /// <summary>
    /// Which catalog items the Sandbox merchant sells, and how many (spec-test-sandbox-scene). Pure: used by the editor
    /// tool <c>Tools/Sandbox/Restock Merchant</c>, tested by <c>SandboxShopStockTests</c>.
    /// </summary>
    public static class SandboxShopStock
    {
        public const int DEFAULT_COUNT = 5;

        /// <summary>
        /// False for null, gold, quest items and keys (<see cref="ItemSO.CanPlayerPart"/>): the rest of the catalog
        /// is for sale.
        /// </summary>
        public static bool IsSold(ItemSO item) => item != null && !(item is GoldItemSO) && ItemSO.CanPlayerPart(item);

        /// <summary>
        /// The stock for <paramref name="catalog"/>: every sold item once, at its <paramref name="countOverrides"/>
        /// count or <paramref name="defaultCount"/>, in catalog order.
        /// </summary>
        public static List<StartingItem> Build(IEnumerable<ItemSO> catalog,
            IReadOnlyDictionary<ItemSO, int> countOverrides = null, int defaultCount = DEFAULT_COUNT)
        {
            var stock = new List<StartingItem>();
            if (catalog == null) return stock;
            var seen = new HashSet<ItemSO>();
            foreach (ItemSO item in catalog)
            {
                if (!IsSold(item) || !seen.Add(item)) continue;
                int count = countOverrides != null && countOverrides.TryGetValue(item, out int c) ? c : defaultCount;
                if (count > 0) stock.Add(new StartingItem { item = item, count = count });
            }
            return stock;
        }
    }
}
