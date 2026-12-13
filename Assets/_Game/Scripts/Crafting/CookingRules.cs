using System;
using System.Collections.Generic;
using Game.Inventory;

namespace Game.Crafting
{
    /// <summary>What the Experiment tab shows for its ingredient slots.</summary>
    public enum ExperimentState { Empty, NotEnough, Ready }

    /// <summary>
    /// Static, pure cooking rules: order-free recipe matching and ingredient availability. Ingredient lists may
    /// contain nulls (empty slots), which are ignored. No Unity lifecycle — tested by <c>CookingRulesTests</c>.
    /// </summary>
    public static class CookingRules
    {
        /// <summary>
        /// An Experiment cook that discovered a meal: the recipe was learned by this cook (not already known, not from a
        /// recipe item) and its output is a cooked <see cref="ConsumableKind.Meal"/> (not a potion, not the failed dish).
        /// </summary>
        public static bool IsMealDiscovery(bool learned, ItemSO output) =>
            learned && output is PotionItemSO potion && potion.Kind == ConsumableKind.Meal;

        /// <summary>
        /// True when <paramref name="item"/> is a material of a <paramref name="kind"/> station: cooking takes
        /// <see cref="ItemSO.isIngredient"/> items, smithing takes <see cref="ItemSO.isCraftingMaterial"/> items.
        /// </summary>
        /// Quest items and keys are never materials (<see cref="ItemSO.CanPlayerPart"/>).
        public static bool IsMaterialFor(CraftingKind kind, ItemSO item) => ItemSO.CanPlayerPart(item) && kind switch
        {
            CraftingKind.Smithing => item.isCraftingMaterial,
            _ => item.isIngredient
        };

        /// <summary>
        /// First complete recipe whose ingredients exactly match the filled <paramref name="slots"/> (same items,
        /// same counts, any order); null entries and incomplete recipes are skipped. Null when nothing matches.
        /// </summary>
        public static RecipeSO FindRecipe(IReadOnlyList<RecipeSO> recipes, IReadOnlyList<ItemSO> slots)
        {
            if (recipes == null || CountFilled(slots) == 0) return null;
            for (int i = 0; i < recipes.Count; i++)
            {
                RecipeSO recipe = recipes[i];
                if (recipe != null && recipe.IsComplete && SameIngredients(recipe.ingredients, slots))
                    return recipe;
            }
            return null;
        }

        /// <summary>True when, for every distinct item in <paramref name="needs"/>, <paramref name="countOf"/> holds enough units.</summary>
        public static bool HasIngredients(IReadOnlyList<ItemSO> needs, Func<ItemSO, int> countOf)
        {
            if (needs == null || countOf == null) return false;
            for (int i = 0; i < needs.Count; i++)
            {
                ItemSO item = needs[i];
                if (item != null && countOf(item) < CountIn(needs, item)) return false;
            }
            return true;
        }

        /// <summary>
        /// How many times <paramref name="needs"/> can be crafted from what <paramref name="countOf"/> holds: the lowest
        /// owned / needed ratio over its distinct items (duplicates counted). 0 for an empty or null list.
        /// </summary>
        public static int MaxCrafts(IReadOnlyList<ItemSO> needs, Func<ItemSO, int> countOf)
        {
            if (needs == null || countOf == null) return 0;
            int max = int.MaxValue;
            for (int i = 0; i < needs.Count; i++)
            {
                ItemSO item = needs[i];
                if (item == null) continue;
                max = Math.Min(max, Math.Max(0, countOf(item)) / CountIn(needs, item));
            }
            return max == int.MaxValue ? 0 : max;
        }

        /// <summary>Units short of one craft of <paramref name="needs"/>, summed over its distinct items (0 = it can be made).</summary>
        public static int MissingUnits(IReadOnlyList<ItemSO> needs, Func<ItemSO, int> countOf)
        {
            if (needs == null || countOf == null) return 0;
            int missing = 0;
            for (int i = 0; i < needs.Count; i++)
            {
                ItemSO item = needs[i];
                if (item == null || IndexOf(needs, item) != i) continue; // first occurrence only
                missing += Math.Max(0, CountIn(needs, item) - Math.Max(0, countOf(item)));
            }
            return missing;
        }

        private static int IndexOf(IReadOnlyList<ItemSO> list, ItemSO item)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i] == item) return i;
            return -1;
        }

        /// <summary>
        /// Experiment state: <see cref="ExperimentState.Empty"/> when no slot is filled,
        /// <see cref="ExperimentState.NotEnough"/> when the slots ask for more units than owned, otherwise Ready.
        /// </summary>
        public static ExperimentState EvaluateExperiment(IReadOnlyList<ItemSO> slots, Func<ItemSO, int> countOf)
        {
            if (CountFilled(slots) == 0) return ExperimentState.Empty;
            return HasIngredients(slots, countOf) ? ExperimentState.Ready : ExperimentState.NotEnough;
        }

        /// <summary>Number of units of <paramref name="item"/> in <paramref name="list"/>.</summary>
        public static int CountIn(IReadOnlyList<ItemSO> list, ItemSO item)
        {
            if (list == null || item == null) return 0;
            int n = 0;
            for (int i = 0; i < list.Count; i++)
                if (list[i] == item) n++;
            return n;
        }

        private static int CountFilled(IReadOnlyList<ItemSO> slots)
        {
            if (slots == null) return 0;
            int n = 0;
            for (int i = 0; i < slots.Count; i++)
                if (slots[i] != null) n++;
            return n;
        }

        private static bool SameIngredients(IReadOnlyList<ItemSO> needs, IReadOnlyList<ItemSO> slots)
        {
            if (needs.Count != CountFilled(slots)) return false;
            for (int i = 0; i < needs.Count; i++)
                if (CountIn(needs, needs[i]) != CountIn(slots, needs[i])) return false;
            return true;
        }
    }
}
