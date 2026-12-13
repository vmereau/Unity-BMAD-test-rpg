using System.Collections.Generic;
using Game.Crafting;
using Game.Inventory;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>Edit Mode tests for the crafting screen's pure texts and stepper limits (spec-crafting-slate-and-bone).</summary>
    public class CraftingScreenRulesTests
    {
        private ItemSO _bread;
        private ItemSO _ingot;
        private readonly Dictionary<ItemSO, int> _owned = new Dictionary<ItemSO, int>();
        private readonly List<CraftingNeed> _needs = new List<CraftingNeed>();

        private int CountOf(ItemSO item) => item != null && _owned.TryGetValue(item, out int n) ? n : 0;

        [SetUp]
        public void SetUp()
        {
            _bread = ScriptableObject.CreateInstance<ItemSO>();
            _ingot = ScriptableObject.CreateInstance<ItemSO>();
            _owned.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_bread);
            Object.DestroyImmediate(_ingot);
        }

        [Test]
        public void RecipeWord_CanMakeOrMissing()
        {
            Assert.AreEqual("CAN MAKE 2", CraftingScreenRules.RecipeWord(2, 0));
            Assert.AreEqual("MISSING 1", CraftingScreenRules.RecipeWord(0, 1));
            Assert.AreEqual("CAN MAKE 0", CraftingScreenRules.RecipeWord(-1, 0));
        }

        [Test]
        public void Needs_OneLinePerDistinctItem_DuplicatesCounted()
        {
            _owned[_ingot] = 5;
            CraftingScreenRules.Needs(new[] { _ingot, _bread, null, _ingot }, CountOf, _needs);
            Assert.AreEqual(2, _needs.Count);
            Assert.AreSame(_ingot, _needs[0].Item);
            Assert.AreEqual("5 / 2", CraftingScreenRules.NeedValue(_needs[0].Have, _needs[0].Need));
            Assert.IsFalse(_needs[0].IsShort);
            Assert.AreEqual("0 / 1", CraftingScreenRules.NeedValue(_needs[1].Have, _needs[1].Need));
            Assert.IsTrue(_needs[1].IsShort);
        }

        [Test]
        public void ClampQuantity_StaysBetweenOneAndMax()
        {
            Assert.AreEqual(2, CraftingScreenRules.ClampQuantity(5, 2));
            Assert.AreEqual(1, CraftingScreenRules.ClampQuantity(0, 2));
            Assert.AreEqual(1, CraftingScreenRules.ClampQuantity(3, 0));
            Assert.AreEqual(3, CraftingScreenRules.ClampQuantity(3, 4));
        }

        [Test]
        public void Titles_AndEmptyLines_PerKind()
        {
            Assert.AreEqual("Cooking fire", CraftingScreenRules.StationTitle(CraftingKind.Cooking));
            Assert.AreEqual("Anvil", CraftingScreenRules.StationTitle(CraftingKind.Smithing));
            Assert.AreEqual("Ingredients", CraftingScreenRules.MaterialsTitle(CraftingKind.Cooking));
            Assert.AreEqual("Materials", CraftingScreenRules.MaterialsTitle(CraftingKind.Smithing));
            Assert.AreEqual("I know no recipe for this anvil.", CraftingScreenRules.NoRecipesLine(CraftingKind.Smithing));
            Assert.AreEqual("I carry no ingredients.", CraftingScreenRules.NoMaterialsLine(CraftingKind.Cooking));
        }
    }
}
