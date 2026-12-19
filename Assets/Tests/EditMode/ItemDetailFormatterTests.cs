using System.Collections.Generic;
using Game.Core;
using Game.Crafting;
using Game.Inventory;
using Game.Player;
using Game.Progression;
using Game.StatusEffects;
using Game.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    public class ItemDetailFormatterTests
    {
        private readonly List<Object> _created = new();
        private readonly List<ItemStatLine> _lines = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in _created)
                if (obj != null) Object.DestroyImmediate(obj);
            _created.Clear();
            _lines.Clear();
        }

        private T Create<T>() where T : ScriptableObject
        {
            var so = ScriptableObject.CreateInstance<T>();
            _created.Add(so);
            return so;
        }

        private static void SetSerialized(Object target, string field, System.Action<SerializedProperty> assign)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            Assert.IsNotNull(prop, $"Serialized field '{field}' not found on {target.GetType().Name}");
            assign(prop);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private PotionItemSO CreatePotion(float heal)
        {
            var potion = Create<PotionItemSO>();
            SetSerialized(potion, "_healAmount", p => p.floatValue = heal);
            return potion;
        }

        private SkillSO CreateSkill(string name, int lpCost, string description)
        {
            var skill = Create<SkillSO>();
            SetSerialized(skill, "_displayName", p => p.stringValue = name);
            SetSerialized(skill, "_lpCost", p => p.intValue = lpCost);
            SetSerialized(skill, "_description", p => p.stringValue = description);
            return skill;
        }

        private SkillItemSO CreateTome(SkillSO skill)
        {
            var tome = Create<SkillItemSO>();
            if (skill != null)
                SetSerialized(tome, "_skill", p => p.objectReferenceValue = skill);
            return tome;
        }

        private static void AssertLine(ItemStatLine line, string label, string value, StatPolarity polarity)
        {
            Assert.AreEqual(label, line.Label);
            Assert.AreEqual(value, line.Value);
            Assert.AreEqual(polarity, line.Polarity);
        }

        [Test]
        public void GoldShowsCurrencyAndAutomaticPickupValue()
        {
            var coin = Create<GoldItemSO>();
            coin.maxStacks = 100;
            ItemDetailFormatter.BuildStatLines(coin, _lines);
            Assert.AreEqual("Currency", ItemDetailFormatter.GetCategory(coin));
            AssertLine(_lines[0], "Gold on pickup", "+1", StatPolarity.Positive);
            AssertLine(_lines[1], "Stack", "up to 100", StatPolarity.Neutral);
            Assert.AreEqual(ItemFilter.Misc, ItemFilterRules.Classify(coin));
        }

        // AC 1
        [Test]
        public void Weapon_ShowsDamageThenBonusesInOrder()
        {
            var sword = Create<SwordSO>();
            sword.damageBonus = 20f;
            sword.strengthBonus = 3;
            sword.dexterityBonus = 1;

            ItemDetailFormatter.BuildStatLines(sword, _lines);

            Assert.AreEqual(4, _lines.Count);
            AssertLine(_lines[0], "Damage", "+20", StatPolarity.Positive);
            AssertLine(_lines[1], "Scales with", "Strength", StatPolarity.Neutral);
            AssertLine(_lines[2], "Strength", "+3", StatPolarity.Positive);
            AssertLine(_lines[3], "Dexterity", "+1", StatPolarity.Positive);
            Assert.AreEqual("Weapon", ItemDetailFormatter.GetCategory(sword));
        }

        // AC 2
        [Test]
        public void Armor_SlotInCategory_NegativeBonusIsNegative_ZeroBonusesOmitted()
        {
            var helmet = Create<ArmorSO>();
            helmet.slot = EquipmentSlot.Helmet;
            helmet.defense = Game.Combat.DamageDefense.Uniform(2);
            helmet.strengthBonus = -1;

            ItemDetailFormatter.BuildStatLines(helmet, _lines);

            Assert.AreEqual("Armor · Helmet", ItemDetailFormatter.GetCategory(helmet));
            Assert.AreEqual(4, _lines.Count);
            AssertLine(_lines[0], "Strength", "-1", StatPolarity.Negative);
            AssertLine(_lines[1], "Slash Defense", "+2", StatPolarity.Positive);
            AssertLine(_lines[2], "Blunt Defense", "+2", StatPolarity.Positive);
            AssertLine(_lines[3], "Pierce Defense", "+2", StatPolarity.Positive);
        }

        [Test]
        public void Shield_CategoryAndBlockRows_ThenDefense()
        {
            var shield = Create<ShieldSO>();
            shield.blockStaminaCost = 12f;
            shield.perfectBlockWindow = 0.2f;
            shield.defense = Game.Combat.DamageDefense.Uniform(6);

            ItemDetailFormatter.BuildStatLines(shield, _lines);

            Assert.AreEqual("Shield", ItemDetailFormatter.GetCategory(shield));
            Assert.AreEqual(5, _lines.Count);
            AssertLine(_lines[0], "Block Stamina", "12", StatPolarity.Neutral);
            AssertLine(_lines[1], "Perfect Block", "0.20 s", StatPolarity.Neutral);
            AssertLine(_lines[2], "Slash Defense", "+6", StatPolarity.Positive);
            AssertLine(_lines[3], "Blunt Defense", "+6", StatPolarity.Positive);
            AssertLine(_lines[4], "Pierce Defense", "+6", StatPolarity.Positive);
        }

        // spec-damage-type-defense: one line per damage type, a zero type omitted.
        [Test]
        public void Armor_DefensePerType_ZeroTypeOmitted()
        {
            var armor = Create<ArmorSO>();
            armor.slot = EquipmentSlot.Armor;
            armor.defense = new Game.Combat.DamageDefense(slash: 8, blunt: 0, pierce: 3);

            ItemDetailFormatter.BuildStatLines(armor, _lines);

            Assert.AreEqual(2, _lines.Count);
            AssertLine(_lines[0], "Slash Defense", "+8", StatPolarity.Positive);
            AssertLine(_lines[1], "Pierce Defense", "+3", StatPolarity.Positive);
        }

        [Test]
        public void Armor_BodySlot_CategoryReadsBodyArmor()
        {
            var armor = Create<ArmorSO>();
            armor.slot = EquipmentSlot.Armor;
            Assert.AreEqual("Armor · Body Armor", ItemDetailFormatter.GetCategory(armor));
        }

        [TestCase(EquipmentSlot.Ring1, "Armor · Ring")]
        [TestCase(EquipmentSlot.Ring2, "Armor · Ring")]
        [TestCase(EquipmentSlot.Necklace, "Armor · Necklace")]
        public void Armor_JewelrySlots_CategoryNames(EquipmentSlot slot, string expected)
        {
            var armor = Create<ArmorSO>();
            armor.slot = slot;
            Assert.AreEqual(expected, ItemDetailFormatter.GetCategory(armor));
        }

        [Test]
        public void Weapon_NegativeDamage_IsNegative()
        {
            var sword = Create<SwordSO>();
            sword.damageBonus = -4f;

            ItemDetailFormatter.BuildStatLines(sword, _lines);

            Assert.AreEqual(2, _lines.Count);
            AssertLine(_lines[0], "Damage", "-4", StatPolarity.Negative);
        }

        [Test]
        public void Bow_ScalesWithDexterity()
        {
            var bow = Create<BowSO>();
            bow.damageBonus = 12f;
            bow.scalingStat = StatType.Dexterity;

            ItemDetailFormatter.BuildStatLines(bow, _lines);

            Assert.AreEqual(2, _lines.Count);
            AssertLine(_lines[0], "Damage", "+12", StatPolarity.Positive);
            AssertLine(_lines[1], "Scales with", "Dexterity", StatPolarity.Neutral);
        }

        [Test]
        public void Weapon_DamageRoundingToZero_HasNoDamageRow()
        {
            var sword = Create<SwordSO>();
            sword.damageBonus = 0.4f;

            ItemDetailFormatter.BuildStatLines(sword, _lines);

            Assert.AreEqual(0, _lines.Count);
        }

        // AC 3
        [Test]
        public void Potion_ShowsHealConsumableAndStack()
        {
            var potion = CreatePotion(30f);
            potion.consumable = true;
            potion.maxStacks = 10;

            ItemDetailFormatter.BuildStatLines(potion, _lines);

            Assert.AreEqual("Potion", ItemDetailFormatter.GetCategory(potion));
            Assert.AreEqual(3, _lines.Count);
            AssertLine(_lines[0], "Restores Health", "+30", StatPolarity.Positive);
            AssertLine(_lines[1], "Consumable", "", StatPolarity.Neutral);
            AssertLine(_lines[2], "Stack", "up to 10", StatPolarity.Neutral);
        }

        [Test]
        public void Meal_CategoryIsMeal()
        {
            var meal = CreatePotion(35f);
            SetSerialized(meal, "_kind", p => p.enumValueIndex = (int)ConsumableKind.Meal);

            Assert.AreEqual("Meal", ItemDetailFormatter.GetCategory(meal));
        }

        [Test]
        public void Drink_CategoryIsDrink()
        {
            var beer = CreatePotion(8f);
            SetSerialized(beer, "_kind", p => p.enumValueIndex = (int)ConsumableKind.Drink);

            Assert.AreEqual("Drink", ItemDetailFormatter.GetCategory(beer));
        }

        [Test]
        public void CraftingMaterial_CategoryIsCraftingMaterial()
        {
            var ingot = Create<ItemSO>();
            ingot.isCraftingMaterial = true;

            Assert.AreEqual("Crafting Material", ItemDetailFormatter.GetCategory(ingot));
        }

        [Test]
        public void TradeGood_CategoryIsTradeGood()
        {
            var dice = Create<ItemSO>();
            dice.isTradeGood = true;

            Assert.AreEqual("Trade Good", ItemDetailFormatter.GetCategory(dice));
        }

        [Test]
        public void Map_CategoryIsMap()
        {
            Assert.AreEqual("Map", ItemDetailFormatter.GetCategory(Create<MapItemSO>()));
        }

        [Test]
        public void TradeGood_QuestFlagWins()
        {
            var item = Create<ItemSO>();
            item.isTradeGood = true;
            item.isQuestItem = true;

            Assert.AreEqual("Quest Item", ItemDetailFormatter.GetCategory(item));
        }

        [Test]
        public void ForgedWeapon_CategoryForged_DamageRowOnly()
        {
            var standard = Create<SwordSO>();
            standard.damageBonus = 10f;
            var forged = Create<SwordSO>();
            forged.damageBonus = 14f;
            forged.baseWeapon = standard;

            ItemDetailFormatter.BuildStatLines(forged, _lines);

            Assert.AreEqual("Weapon · Forged", ItemDetailFormatter.GetCategory(forged));
            Assert.AreEqual(2, _lines.Count); // the forged bonus is already in the damage value
            AssertLine(_lines[0], "Damage", "+14", StatPolarity.Positive);
            AssertLine(_lines[1], "Scales with", "Strength", StatPolarity.Neutral);
            Assert.AreEqual("Weapon", ItemDetailFormatter.GetCategory(standard));
        }

        [Test]
        public void IngredientFood_CategoryIsIngredient()
        {
            var apple = CreatePotion(8f);
            apple.isIngredient = true;

            Assert.AreEqual("Ingredient", ItemDetailFormatter.GetCategory(apple));
        }

        [Test]
        public void MealFlaggedIngredient_IngredientWins()
        {
            var meal = CreatePotion(35f);
            SetSerialized(meal, "_kind", p => p.enumValueIndex = (int)ConsumableKind.Meal);
            meal.isIngredient = true;

            Assert.AreEqual("Ingredient", ItemDetailFormatter.GetCategory(meal));
        }

        [Test]
        public void IngredientPlainItem_CategoryIsIngredient()
        {
            var salt = Create<ItemSO>();
            salt.isIngredient = true;

            Assert.AreEqual("Ingredient", ItemDetailFormatter.GetCategory(salt));
        }

        [Test]
        public void Food_HealOverTime_ShowsDuration()
        {
            var food = CreatePotion(8f);
            var effect = Create<StatusEffectSO>();
            SetSerialized(food, "_overTimeEffect", p => p.objectReferenceValue = effect);
            SetSerialized(food, "_durationMinutes", p => p.floatValue = 90f);

            ItemDetailFormatter.BuildStatLines(food, _lines);

            AssertLine(_lines[0], "Restores Health", "+8 over 1 h 30 min", StatPolarity.Positive);
        }

        [Test]
        public void Food_HealOverTime_WithClock_ShowsRealDuration()
        {
            var food = CreatePotion(8f);
            var effect = Create<StatusEffectSO>();
            SetSerialized(food, "_overTimeEffect", p => p.objectReferenceValue = effect);
            SetSerialized(food, "_durationMinutes", p => p.floatValue = 90f);

            // 180 real minutes per game day = 8 game seconds per real second: 90 game min = 11 min 15 s real.
            ItemDetailFormatter.BuildStatLines(food, _lines, clockRate: 8d);

            AssertLine(_lines[0], "Restores Health", "+8 over 11 min 15 s", StatPolarity.Positive);
        }

        [Test]
        public void Food_EffectWithoutDuration_ShowsInstantHeal()
        {
            var food = CreatePotion(8f);
            SetSerialized(food, "_overTimeEffect", p => p.objectReferenceValue = Create<StatusEffectSO>());

            ItemDetailFormatter.BuildStatLines(food, _lines);

            AssertLine(_lines[0], "Restores Health", "+8", StatPolarity.Positive);
        }

        [Test]
        public void Usable_NotConsumable_ShowsReusableTag()
        {
            var potion = CreatePotion(0f);
            potion.consumable = false;

            ItemDetailFormatter.BuildStatLines(potion, _lines);

            Assert.AreEqual(1, _lines.Count);
            AssertLine(_lines[0], "Reusable", "", StatPolarity.Neutral);
        }

        // AC 4
        [Test]
        public void SkillTome_ShowsTeachesAndLpCost_AndSkillDescription()
        {
            var tome = CreateTome(CreateSkill("Power Strike", 3, "X"));

            ItemDetailFormatter.BuildStatLines(tome, _lines);

            Assert.AreEqual("Skill Tome", ItemDetailFormatter.GetCategory(tome));
            Assert.GreaterOrEqual(_lines.Count, 2);
            AssertLine(_lines[0], "Teaches", "Power Strike", StatPolarity.Neutral);
            AssertLine(_lines[1], "LP Cost", "3", StatPolarity.Neutral);
            Assert.AreEqual("X", ItemDetailFormatter.GetSkillDescription(tome));
        }

        [Test]
        public void SkillTome_BlankSkillDescription_ReturnsNull()
        {
            var tome = CreateTome(CreateSkill("Power Strike", 3, "   "));
            Assert.IsNull(ItemDetailFormatter.GetSkillDescription(tome));
        }

        [Test]
        public void SkillTome_DescriptionAndEffect_JoinedOnTwoLines()
        {
            var skill = CreateSkill("Power Strike", 2, "A strong swing. ");
            SetSerialized(skill, "_effectDescription", p => p.stringValue = " +10 damage on all melee attacks.");
            var tome = CreateTome(skill);

            Assert.AreEqual("A strong swing.\n+10 damage on all melee attacks.", ItemDetailFormatter.GetSkillDescription(tome));
        }

        [Test]
        public void SkillTome_EffectOnly_ReturnsEffect()
        {
            var skill = CreateSkill("Power Strike", 2, "  ");
            SetSerialized(skill, "_effectDescription", p => p.stringValue = "+10 damage on all melee attacks.");
            var tome = CreateTome(skill);

            Assert.AreEqual("+10 damage on all melee attacks.", ItemDetailFormatter.GetSkillDescription(tome));
        }

        // AC 5
        [Test]
        public void SkillTome_NoSkill_NoSkillRowsAndNullDescription()
        {
            var tome = CreateTome(null);

            Assert.DoesNotThrow(() => ItemDetailFormatter.BuildStatLines(tome, _lines));

            foreach (var line in _lines)
            {
                Assert.AreNotEqual("Teaches", line.Label);
                Assert.AreNotEqual("LP Cost", line.Label);
            }
            Assert.IsNull(ItemDetailFormatter.GetSkillDescription(tome));
        }

        // AC 6
        [Test]
        public void PlainItem_NotStackable_HasNoRowsAndMiscCategory()
        {
            var item = Create<ItemSO>();
            item.maxStacks = 1;

            ItemDetailFormatter.BuildStatLines(item, _lines);

            Assert.AreEqual(0, _lines.Count);
            Assert.AreEqual("Miscellaneous", ItemDetailFormatter.GetCategory(item));
        }

        [Test]
        public void PlainItem_Stackable_HasSingleStackRow()
        {
            var item = Create<ItemSO>();
            item.maxStacks = 50;

            ItemDetailFormatter.BuildStatLines(item, _lines);

            Assert.AreEqual(1, _lines.Count);
            AssertLine(_lines[0], "Stack", "up to 50", StatPolarity.Neutral);
        }

        // AC 7
        [Test]
        public void Price_DependsOnContext()
        {
            var item = Create<ItemSO>();
            item.buyValue = 15;
            item.sellValue = 5;

            Assert.AreEqual("Value", ItemDetailFormatter.GetPriceLabel(ItemPriceContext.Value));
            Assert.AreEqual(5, ItemDetailFormatter.GetPrice(item, ItemPriceContext.Value));
            Assert.AreEqual("Price", ItemDetailFormatter.GetPriceLabel(ItemPriceContext.Buy));
            Assert.AreEqual(15, ItemDetailFormatter.GetPrice(item, ItemPriceContext.Buy));
            Assert.AreEqual("Sells for", ItemDetailFormatter.GetPriceLabel(ItemPriceContext.Sell));
            Assert.AreEqual(5, ItemDetailFormatter.GetPrice(item, ItemPriceContext.Sell));
        }

        // Shift bulk trade: the price row totals the batch and the label carries the count.
        [Test]
        public void Price_TotalsQuantity()
        {
            var item = Create<ItemSO>();
            item.buyValue = 15;
            item.sellValue = 5;

            Assert.AreEqual("Price (×4)", ItemDetailFormatter.GetPriceLabel(ItemPriceContext.Buy, 4));
            Assert.AreEqual(60, ItemDetailFormatter.GetPrice(item, ItemPriceContext.Buy, 4));
            Assert.AreEqual("Sells for (×6)", ItemDetailFormatter.GetPriceLabel(ItemPriceContext.Sell, 6));
            Assert.AreEqual(30, ItemDetailFormatter.GetPrice(item, ItemPriceContext.Sell, 6));
            Assert.AreEqual("Price", ItemDetailFormatter.GetPriceLabel(ItemPriceContext.Buy, 1));
            Assert.AreEqual(15, ItemDetailFormatter.GetPrice(item, ItemPriceContext.Buy, 0));
            Assert.AreEqual("", ItemDetailFormatter.GetPriceLabel(ItemPriceContext.None, 3));
        }

        // Crafting recipe card: None hides the price section, every other context shows it.
        [TestCase(ItemPriceContext.Value, true)]
        [TestCase(ItemPriceContext.Buy, true)]
        [TestCase(ItemPriceContext.Sell, true)]
        [TestCase(ItemPriceContext.None, false)]
        public void ShowsPrice_OnlyNoneHidesIt(ItemPriceContext context, bool expected)
        {
            Assert.AreEqual(expected, ItemDetailFormatter.ShowsPrice(context));
        }

        [Test]
        public void NoneContext_HasNoPriceLabelOrValue()
        {
            var item = Create<ItemSO>();
            item.buyValue = 15;
            item.sellValue = 5;

            Assert.AreEqual("", ItemDetailFormatter.GetPriceLabel(ItemPriceContext.None));
            Assert.AreEqual(0, ItemDetailFormatter.GetPrice(item, ItemPriceContext.None));
        }

        // AC 8
        [Test]
        public void NullItem_IsSafe()
        {
            _lines.Add(new ItemStatLine("Stale", "1"));

            Assert.DoesNotThrow(() => ItemDetailFormatter.BuildStatLines(null, _lines));
            Assert.AreEqual(0, _lines.Count);
            Assert.AreEqual("", ItemDetailFormatter.GetCategory(null));
            Assert.IsNull(ItemDetailFormatter.GetSkillDescription(null));
            Assert.AreEqual(0, ItemDetailFormatter.GetPrice(null, ItemPriceContext.Buy));
        }

        // AC 9
        [Test]
        public void BuildStatLines_ReusedList_ContainsOnlyNewItemLines()
        {
            var sword = Create<SwordSO>();
            sword.damageBonus = 5f;
            sword.strengthBonus = 3;
            var leg = Create<ItemSO>();
            leg.maxStacks = 50;

            ItemDetailFormatter.BuildStatLines(sword, _lines);
            ItemDetailFormatter.BuildStatLines(leg, _lines);

            Assert.AreEqual(1, _lines.Count);
            AssertLine(_lines[0], "Stack", "up to 50", StatPolarity.Neutral);
        }

        private RecipeItemSO CreateRecipeItem(string outputName)
        {
            var fact = Create<RecipeFact>();
            fact.Init(outputName);
            var recipe = Create<RecipeSO>();
            recipe.knownFact = fact;
            recipe.ingredients = new[] { Create<ItemSO>() };
            recipe.output = Create<ItemSO>();
            recipe.output.itemName = outputName;
            var item = Create<RecipeItemSO>();
            item.consumable = true;
            SetSerialized(item, "_recipe", p => p.objectReferenceValue = recipe);
            return item;
        }

        [Test]
        public void RecipeItem_Category()
        {
            Assert.AreEqual("Recipe", ItemDetailFormatter.GetCategory(CreateRecipeItem("Sandwich")));
        }

        [Test]
        public void RecipeItem_NotLearned_ShowsTeachesAndPositiveStatus()
        {
            ItemDetailFormatter.BuildStatLines(CreateRecipeItem("Sandwich"), _lines, _ => false);

            AssertLine(_lines[0], "Teaches", "Sandwich", StatPolarity.Neutral);
            AssertLine(_lines[1], "Status", "Not learned", StatPolarity.Positive);
            AssertLine(_lines[2], "Consumable", "", StatPolarity.Neutral);
        }

        [Test]
        public void RecipeItem_Known_ShowsNegativeStatus()
        {
            ItemDetailFormatter.BuildStatLines(CreateRecipeItem("Sandwich"), _lines, _ => true);

            AssertLine(_lines[1], "Status", "Already known", StatPolarity.Negative);
        }

        [Test]
        public void RecipeItem_NoKnownCheck_OmitsStatus()
        {
            ItemDetailFormatter.BuildStatLines(CreateRecipeItem("Sandwich"), _lines);

            Assert.AreEqual(2, _lines.Count);
            AssertLine(_lines[0], "Teaches", "Sandwich", StatPolarity.Neutral);
        }

        [Test]
        public void RecipeItem_Misconfigured_OnlyGenericRows()
        {
            var item = Create<RecipeItemSO>();
            item.consumable = true;

            ItemDetailFormatter.BuildStatLines(item, _lines, _ => true);

            Assert.AreEqual(1, _lines.Count);
            AssertLine(_lines[0], "Consumable", "", StatPolarity.Neutral);
        }
    }
}
