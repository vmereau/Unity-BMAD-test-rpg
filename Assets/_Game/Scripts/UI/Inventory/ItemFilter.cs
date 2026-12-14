using Game.Inventory;

namespace Game.UI
{
    /// <summary>Inventory filter tabs, in display order. <see cref="All"/> is never an item's own category.</summary>
    public enum ItemFilter
    {
        All,
        Weapons,
        Armor,
        Potions,
        Meals,
        Ingredients,
        CraftingMaterials,
        BooksAndRecipes,
        TradeGoods,
        Misc
    }

    /// <summary>
    /// Pure filter logic for the inventory tabs. Same precedence as <see cref="ItemDetailFormatter.GetCategory"/>
    /// (the ingredient / crafting flags win over the class), so a tab and the detail category always agree.
    /// </summary>
    public static class ItemFilterRules
    {
        public const int COUNT = (int)ItemFilter.Misc + 1;

        public static ItemFilter Classify(ItemSO item) => item switch
        {
            null => ItemFilter.Misc,
            { isQuestItem: true } => ItemFilter.Misc,
            KeyItemSO => ItemFilter.Misc,
            MapItemSO => ItemFilter.Misc,
            { isIngredient: true } => ItemFilter.Ingredients,
            { isCraftingMaterial: true } => ItemFilter.CraftingMaterials,
            // Sold, never used: Trade Goods, whatever the class (same precedence as the "Trade Good" detail category).
            { isTradeGood: true } => ItemFilter.TradeGoods,
            WeaponSO => ItemFilter.Weapons,
            ArmorSO => ItemFilter.Armor,
            ShieldSO => ItemFilter.Armor,
            PotionItemSO { Kind: ConsumableKind.Meal } => ItemFilter.Meals,
            // A drink (beer) is canteen fare, not medicine: the food tab.
            PotionItemSO { Kind: ConsumableKind.Drink } => ItemFilter.Meals,
            PotionItemSO => ItemFilter.Potions,
            SkillItemSO => ItemFilter.BooksAndRecipes,
            RecipeItemSO => ItemFilter.BooksAndRecipes,
            _ => ItemFilter.Misc
        };

        public static bool Matches(ItemSO item, ItemFilter filter) => filter == ItemFilter.All || Classify(item) == filter;

        public static string Label(ItemFilter filter) => filter switch
        {
            ItemFilter.All => "All",
            ItemFilter.Weapons => "Weapons",
            ItemFilter.Armor => "Armor",
            ItemFilter.Potions => "Potions",
            ItemFilter.Meals => "Meals",
            ItemFilter.Ingredients => "Ingredients",
            ItemFilter.CraftingMaterials => "Crafting Materials",
            ItemFilter.BooksAndRecipes => "Books & Recipes",
            ItemFilter.TradeGoods => "Trade Goods",
            _ => "Misc"
        };

        public const string HEADER = "TYPE";

        /// <summary>
        /// Text of the list's type heading: "TYPE", or the picked type ("MEALS"). No "TYPE:" prefix: the longest
        /// label would run into the VALUE heading.
        /// </summary>
        public static string HeaderText(ItemFilter filter) =>
            filter == ItemFilter.All ? HEADER : Label(filter).ToUpperInvariant();
    }
}
