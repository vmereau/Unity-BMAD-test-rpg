using System.Collections.Generic;
using Game.Inventory;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>Inventory list row content and detail-card placement (spec-inventory-slate-and-bone-proof).</summary>
    public class ItemRowRulesTests
    {
        private readonly List<Object> _created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in _created)
                if (obj != null) Object.DestroyImmediate(obj);
            _created.Clear();
        }

        private T Create<T>(string name, int sellValue = 1) where T : ItemSO
        {
            var so = ScriptableObject.CreateInstance<T>();
            so.itemName = name;
            so.sellValue = sellValue;
            _created.Add(so);
            return so;
        }

        [Test]
        public void Sword_Row_ShowsNameTypeAndValue()
        {
            var sword = Create<SwordSO>("Sword", 45); // WeaponSO is abstract

            Assert.AreEqual("Sword", ItemRowRules.Name(sword, 1));
            Assert.AreEqual(ItemDetailFormatter.GetCategory(sword), ItemRowRules.Type(sword));
            Assert.AreEqual("45", ItemRowRules.Value(sword));
        }

        [Test]
        public void Stack_NameCarriesTheCount_ValueStaysPerUnit()
        {
            var trout = Create<ItemSO>("Trout", 4);
            trout.maxStacks = 20;

            Assert.AreEqual("Trout ×2", ItemRowRules.Name(trout, 2));
            Assert.AreEqual("4", ItemRowRules.Value(trout));
        }

        [Test]
        public void NullItem_GivesEmptyTexts()
        {
            Assert.AreEqual(string.Empty, ItemRowRules.Name(null, 3));
            Assert.AreEqual(string.Empty, ItemRowRules.Type(null));
            Assert.AreEqual(string.Empty, ItemRowRules.Value(null));
            Assert.AreEqual(string.Empty, ItemRowRules.Badge(null));
        }

        [Test]
        public void QuestItem_HasTheQuestBadge_OthersNone()
        {
            var tally = Create<ItemSO>("Brann's Tally");
            tally.isQuestItem = true;

            Assert.AreEqual(ItemRowRules.QUEST_BADGE, ItemRowRules.Badge(tally));
            Assert.AreEqual(string.Empty, ItemRowRules.Badge(Create<ItemSO>("Clay Pipe")));
        }

        // CardTop(rowTop, cardHeight, listTop, listBottom, minTop, maxBottom)

        [Test]
        public void Card_StartsLevelWithTheSelectedRow()
        {
            Assert.AreEqual(342f, ItemRowRules.CardTop(342f, 400f, 250f, 904f, 20f, 1060f));
        }

        [Test]
        public void Card_NearTheBottom_IsPushedUpToStayOnScreen()
        {
            Assert.AreEqual(660f, ItemRowRules.CardTop(850f, 400f, 250f, 904f, 20f, 1060f));
        }

        [Test]
        public void Card_RowScrolledAbove_StaysAtTheTopOfTheList()
        {
            Assert.AreEqual(250f, ItemRowRules.CardTop(-120f, 400f, 250f, 904f, 20f, 1060f));
        }

        [Test]
        public void Card_RowScrolledBelow_StaysAtTheBottomOfTheList()
        {
            // A short card, so only the list clamp (not the screen clamp) can give 904.
            Assert.AreEqual(904f, ItemRowRules.CardTop(1500f, 100f, 250f, 904f, 20f, 1060f));
        }

        [Test]
        public void Card_RowScrolledBelow_TallCardIsAlsoKeptOnScreen()
        {
            Assert.AreEqual(660f, ItemRowRules.CardTop(1500f, 400f, 250f, 904f, 20f, 1060f));
        }

        [Test]
        public void Card_ForAnEquippedItem_SitsAtItsFixedTop()
        {
            Assert.AreEqual(150f, ItemRowRules.CardTop(150f, 400f, 150f, 150f, 20f, 1060f));
            Assert.AreEqual(60f, ItemRowRules.CardTop(150f, 1000f, 150f, 150f, 20f, 1060f)); // tall card pushed up
        }

        [Test]
        public void Card_ListBottomAboveItsTop_FallsBackToTheListTop()
        {
            Assert.AreEqual(250f, ItemRowRules.CardTop(500f, 400f, 250f, 100f, 20f, 1060f));
        }

        [Test]
        public void Card_TallerThanTheScreenBand_IsPinnedToTheTop()
        {
            Assert.AreEqual(20f, ItemRowRules.CardTop(500f, 1200f, 250f, 904f, 20f, 1060f));
        }
    }
}
