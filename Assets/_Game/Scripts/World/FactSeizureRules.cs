using System.Collections.Generic;

namespace Game.World
{
    /// <summary>
    /// <b>Static, pure.</b> Decides when a <see cref="FactSeizure"/> runs and which container slots it takes.
    /// Tested by <c>FactSeizureRulesTests</c>.
    /// </summary>
    public static class FactSeizureRules
    {
        /// <summary>Seize once any trigger fact is true, and never again once the done fact is set.</summary>
        public static bool ShouldSeize(bool anyFactTrue, bool done) => anyFactTrue && !done;

        /// <summary>
        /// The slot indices to take, highest first so removing one keeps the others valid. A slot is taken unless its
        /// item is in <paramref name="spare"/>; a null item is skipped. Null entries in <paramref name="spare"/> spare
        /// nothing.
        /// </summary>
        public static List<int> PlanTakes<T>(IReadOnlyList<T> slotItems, IReadOnlyList<T> spare) where T : class
        {
            var takes = new List<int>();
            if (slotItems == null) return takes;
            for (int i = slotItems.Count - 1; i >= 0; i--)
            {
                T item = slotItems[i];
                if (item != null && !IsSpared(item, spare)) takes.Add(i);
            }
            return takes;
        }

        private static bool IsSpared<T>(T item, IReadOnlyList<T> spare) where T : class
        {
            if (spare == null) return false;
            for (int i = 0; i < spare.Count; i++)
                if (spare[i] != null && ReferenceEquals(spare[i], item)) return true;
            return false;
        }
    }
}
