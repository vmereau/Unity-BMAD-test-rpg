using System;
using System.Collections.Generic;
using Game.Crafting;
using Game.Inventory;

namespace Game.UI
{
    /// <summary>One NEEDS line of the recipe card: an ingredient, the units held and the units one craft needs.</summary>
    public readonly struct CraftingNeed
    {
        public readonly ItemSO Item;
        public readonly int Have;
        public readonly int Need;

        public CraftingNeed(ItemSO item, int have, int need)
        {
            Item = item;
            Have = have;
            Need = need;
        }

        public bool IsShort => Have < Need;
    }

    /// <summary>
    /// Pure texts and limits of the crafting screen in the Slate &amp; Bone look (spec-crafting-slate-and-bone, UX 21A / 22A):
    /// column titles, empty lines, the recipe row word, the NEEDS lines and the quantity stepper. Covered by
    /// <c>CraftingScreenRulesTests</c>.
    /// </summary>
    public static class CraftingScreenRules
    {
        public const string ADD_TO_POT = "Add to the pot";
        public const string EMPTY_WELL = "Empty";
        public const string RESULT_LABEL = "Result";
        public const string EXPERIMENT_HINT = "Double-click an ingredient to add it; click a well to empty it.";
        public const string NEEDS_HEADING = "Needs";

        public static string StationTitle(CraftingKind kind) => kind == CraftingKind.Smithing ? "Anvil" : "Cooking fire";

        public static string MaterialsTitle(CraftingKind kind) => kind == CraftingKind.Smithing ? "Materials" : "Ingredients";

        public static string NoRecipesLine(CraftingKind kind) =>
            kind == CraftingKind.Smithing ? "I know no recipe for this anvil." : "I know no recipe for this fire.";

        public static string NoMaterialsLine(CraftingKind kind) =>
            kind == CraftingKind.Smithing ? "I carry no materials." : "I carry no ingredients.";

        /// <summary>"MISSING n" while units are short (shown in danger), else "CAN MAKE n".</summary>
        public static string RecipeWord(int canMake, int missing) =>
            missing > 0 ? $"MISSING {missing}" : $"CAN MAKE {Math.Max(0, canMake)}";

        /// <summary>Value of a NEEDS line: "have / need".</summary>
        public static string NeedValue(int have, int need) => $"{Math.Max(0, have)} / {need}";

        /// <summary>One line per distinct ingredient of <paramref name="ingredients"/>, in recipe order (nulls skipped).</summary>
        public static void Needs(IReadOnlyList<ItemSO> ingredients, Func<ItemSO, int> countOf, List<CraftingNeed> into)
        {
            into.Clear();
            if (ingredients == null) return;
            for (int i = 0; i < ingredients.Count; i++)
            {
                ItemSO item = ingredients[i];
                if (item == null || FirstIndex(ingredients, item) != i) continue;
                into.Add(new CraftingNeed(item, countOf != null ? countOf(item) : 0, CookingRules.CountIn(ingredients, item)));
            }
        }

        /// <summary>Stepper value kept between 1 and what the materials allow (1 while nothing can be made).</summary>
        public static int ClampQuantity(int quantity, int maxCrafts) => Math.Clamp(quantity, 1, Math.Max(1, maxCrafts));

        private static int FirstIndex(IReadOnlyList<ItemSO> list, ItemSO item)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i] == item) return i;
            return -1;
        }
    }
}
