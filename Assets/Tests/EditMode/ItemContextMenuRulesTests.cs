using System.Collections.Generic;
using System.Linq;
using Game.Inventory;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>Context menu 34C, split card and Sell all trade goods rules (spec-inventory-context-menu).</summary>
    public class ItemContextMenuRulesTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private T Create<T>(string name) where T : ItemSO
        {
            var item = ScriptableObject.CreateInstance<T>();
            item.itemName = name;
            _created.Add(item);
            return item;
        }

        // Only an item with a world prefab can be dropped.
        private T Droppable<T>(string name) where T : ItemSO
        {
            T item = Create<T>(name);
            item.worldItemPrefab = new GameObject(name);
            _created.Add(item.worldItemPrefab);
            return item;
        }

        private static string[][] Labels(ContextMenuModel model) =>
            model.Groups.Select(g => g.Select(e => e.Label).ToArray()).ToArray();

        // ── Groups per list ──────────────────────────────────────────────────

        [Test]
        public void InventoryList_Sword_EquipQuickBarThenDrop()
        {
            var sword = Droppable<SwordSO>("Short Iron Sword");
            var model = ItemContextMenuRules.Build(ContextMenuHost.InventoryList,
                new ContextMenuFacts { Item = sword, Count = 1, CanEquip = true });

            Assert.AreEqual("SHORT IRON SWORD", model.Title);
            CollectionAssert.AreEqual(new[] { "Equip", "Put on quick bar" }, Labels(model)[0]);
            CollectionAssert.AreEqual(new[] { "Drop" }, Labels(model)[1]);
            Assert.AreEqual(2, model.Groups.Count);
            Assert.IsTrue(model.Groups[1][0].Danger);
            Assert.IsTrue(model.Groups[0][1].HasSubmenu);
        }

        [Test]
        public void InventoryList_QuestNoteWithText_OnlyRead()
        {
            var note = Create<ItemSO>("Folded Note");
            note.isQuestItem = true;
            Readable(note);
            var model = ItemContextMenuRules.Build(ContextMenuHost.InventoryList, new ContextMenuFacts { Item = note, Count = 1 });

            Assert.AreEqual(1, model.Groups.Count);
            CollectionAssert.AreEqual(new[] { "Read" }, Labels(model)[0]);
            Assert.AreEqual(ContextMenuAction.Read, model.Groups[0][0].Action);
        }

        [Test]
        public void InventoryList_Recipe_ReadBeforeUse()
        {
            var recipe = Droppable<RecipeItemSO>("Recipe");
            Readable(recipe);
            var model = ItemContextMenuRules.Build(ContextMenuHost.InventoryList,
                new ContextMenuFacts { Item = recipe, Count = 1, UseEnabled = true });
            CollectionAssert.AreEqual(new[] { "Read", "Use" }, Labels(model)[0].Take(2));
        }

        [Test]
        public void OtherLists_OfferNoRead()
        {
            var note = Droppable<ItemSO>("Old Ledger");
            Readable(note);
            foreach (ContextMenuHost host in System.Enum.GetValues(typeof(ContextMenuHost)))
            {
                if (host == ContextMenuHost.InventoryList) continue;
                var model = ItemContextMenuRules.Build(host, new ContextMenuFacts { Item = note, Count = 1 });
                Assert.IsFalse(Labels(model).Any(g => g.Contains("Read")), host.ToString());
            }
        }

        private void Readable(ItemSO item)
        {
            item.document = ScriptableObject.CreateInstance<DocumentSO>();
            item.document.EditorSet(DocumentLook.Sheet, "", new[] { "text" }, "");
            _created.Add(item.document);
        }

        [Test]
        public void InventoryList_PotionStack_UseDisabledSplitDrop()
        {
            var potion = Droppable<PotionItemSO>("Health Potion");
            potion.maxStacks = 10;
            var model = ItemContextMenuRules.Build(ContextMenuHost.InventoryList,
                new ContextMenuFacts { Item = potion, Count = 4, UseEnabled = false });

            CollectionAssert.AreEqual(new[] { "Use", "Put on quick bar" }, Labels(model)[0]);
            Assert.IsFalse(model.Groups[0][0].Enabled);
            CollectionAssert.AreEqual(new[] { "Split stack" }, Labels(model)[1]);
            CollectionAssert.AreEqual(new[] { "Drop" }, Labels(model)[2]);
        }

        [Test]
        public void InventoryList_SingleItem_NoSplit()
        {
            var dice = Create<ItemSO>("Bone Dice");
            var model = ItemContextMenuRules.Build(ContextMenuHost.InventoryList, new ContextMenuFacts { Item = dice, Count = 1 });

            Assert.IsFalse(model.Groups.SelectMany(g => g).Any(e => e.Action == ContextMenuAction.Split));
        }

        [Test]
        public void InventoryList_QuestItem_NoEntry_NoMenu()
        {
            var tally = Create<ItemSO>("Brann's Grain Tally");
            tally.isQuestItem = true;
            var model = ItemContextMenuRules.Build(ContextMenuHost.InventoryList, new ContextMenuFacts { Item = tally, Count = 1 });

            Assert.IsTrue(model.IsEmpty);
        }

        [Test]
        public void InventoryList_KeyItem_NoDropNoQuickBar()
        {
            var key = Create<KeyItemSO>("Rusty Key");
            var model = ItemContextMenuRules.Build(ContextMenuHost.InventoryList, new ContextMenuFacts { Item = key, Count = 1 });

            Assert.IsTrue(model.IsEmpty);
        }

        [Test]
        public void NoWorldPrefab_NoDrop()
        {
            var dice = Create<ItemSO>("Bone Dice");
            foreach (ContextMenuHost host in new[] { ContextMenuHost.InventoryList, ContextMenuHost.PaperDoll })
            {
                var model = ItemContextMenuRules.Build(host, new ContextMenuFacts { Item = dice, Count = 1 });
                Assert.IsFalse(model.Groups.SelectMany(g => g).Any(e => e.Action == ContextMenuAction.Drop), host.ToString());
                Assert.IsTrue(model.Groups.SelectMany(g => g).Any(e => e.Action == ContextMenuAction.QuickBar), host.ToString());
            }
        }

        [Test]
        public void PaperDoll_UnequipQuickBarThenDrop()
        {
            var sword = Droppable<SwordSO>("Woodcutter's Axe");
            var model = ItemContextMenuRules.Build(ContextMenuHost.PaperDoll, new ContextMenuFacts { Item = sword, Count = 1 });

            CollectionAssert.AreEqual(new[] { "Unequip", "Put on quick bar" }, Labels(model)[0]);
            CollectionAssert.AreEqual(new[] { "Drop" }, Labels(model)[1]);
        }

        [Test]
        public void OtherList_OnlyTheTransfer()
        {
            var onion = Create<ItemSO>("Onion");
            var model = ItemContextMenuRules.Build(ContextMenuHost.OtherList,
                new ContextMenuFacts { Item = onion, Count = 5, TransferLabel = "Buy ×5 (5g)", TransferEnabled = false });

            Assert.AreEqual(1, model.Groups.Count);
            CollectionAssert.AreEqual(new[] { "Buy ×5 (5g)" }, Labels(model)[0]);
            Assert.IsFalse(model.Groups[0][0].Enabled);
        }

        [Test]
        public void PlayerList_TransferThenEquipQuickBarThenSplit()
        {
            var sword = Create<SwordSO>("Short Iron Sword");
            sword.maxStacks = 5;
            var model = ItemContextMenuRules.Build(ContextMenuHost.PlayerList,
                new ContextMenuFacts { Item = sword, Count = 2, CanEquip = true, TransferLabel = "Sell (40g)", TransferEnabled = true });

            CollectionAssert.AreEqual(new[] { "Sell (40g)" }, Labels(model)[0]);
            CollectionAssert.AreEqual(new[] { "Equip", "Put on quick bar" }, Labels(model)[1]);
            CollectionAssert.AreEqual(new[] { "Split stack" }, Labels(model)[2]);
            Assert.IsFalse(model.Groups.SelectMany(g => g).Any(e => e.Action == ContextMenuAction.Drop || e.Action == ContextMenuAction.Use));
        }

        [Test]
        public void PlayerList_TakeOnlyLoot_NoTransfer_KeepsQuickBarAndSplit()
        {
            var onion = Create<ItemSO>("Onion");
            var model = ItemContextMenuRules.Build(ContextMenuHost.PlayerList,
                new ContextMenuFacts { Item = onion, Count = 3, TransferLabel = null });

            CollectionAssert.AreEqual(new[] { "Put on quick bar" }, Labels(model)[0]);
            CollectionAssert.AreEqual(new[] { "Split stack" }, Labels(model)[1]);
        }

        [Test]
        public void QuickBarSubmenu_SlotNamesAndHoldings()
        {
            var axe = Create<SwordSO>("Woodcutter's Axe");
            Assert.AreEqual("Slot 1", ItemContextMenuRules.SlotLabel(0));
            Assert.AreEqual("Slot 6", ItemContextMenuRules.SlotLabel(5));
            Assert.AreEqual("Woodcutter's Axe", ItemContextMenuRules.SlotHolding(axe));
            Assert.AreEqual("empty", ItemContextMenuRules.SlotHolding(null));
        }

        // ── Split card ───────────────────────────────────────────────────────

        [TestCase(5, 2)]
        [TestCase(4, 2)]
        [TestCase(2, 1)]
        [TestCase(20, 10)]
        public void Split_DefaultsToHalf(int count, int expected) => Assert.AreEqual(expected, SplitStackRules.Default(count));

        [Test]
        public void Split_ClampsBetweenOneAndCountMinusOne()
        {
            Assert.AreEqual(1, SplitStackRules.Clamp(0, 5));
            Assert.AreEqual(4, SplitStackRules.Clamp(9, 5));
            Assert.AreEqual(1, SplitStackRules.Step(1, -1, false, 2)); // ×2: fixed at 1
            Assert.AreEqual(1, SplitStackRules.Step(1, 1, false, 2));
            Assert.AreEqual(19, SplitStackRules.Step(10, 1, true, 20));
            Assert.AreEqual(1, SplitStackRules.Step(5, -1, true, 20));
            Assert.IsFalse(SplitStackRules.CanSplit(1));
            Assert.IsTrue(SplitStackRules.CanSplit(2));
        }

        // ── Sell all trade goods ─────────────────────────────────────────────

        [Test]
        public void TradeGoods_TotalCountsOnlySellableTradeGoods()
        {
            var dice = Create<ItemSO>("Bone Dice");
            dice.isTradeGood = true;
            dice.sellValue = 6;
            var free = Create<ItemSO>("Pebble");
            free.isTradeGood = true;
            free.sellValue = 0;
            var onion = Create<ItemSO>("Onion");
            onion.sellValue = 1;
            var slots = new List<InventorySlot>
            {
                new InventorySlot(dice, 3), new InventorySlot(free, 2), new InventorySlot(onion, 5), new InventorySlot(dice, 1)
            };

            Assert.AreEqual(4, TradeGoodsSale.Units(slots));
            Assert.AreEqual(24, TradeGoodsSale.TotalValue(slots));
            Assert.AreEqual("Sell all trade goods (24g)", TradeGoodsSale.ButtonLabel(24));
        }

        [Test]
        public void TradeGoods_Plan_SellsInListOrderWhileTheTraderCanPay()
        {
            var pipe = Create<ItemSO>("Clay Pipe");
            pipe.isTradeGood = true;
            pipe.sellValue = 12;
            var dice = Create<ItemSO>("Bone Dice");
            dice.isTradeGood = true;
            dice.sellValue = 6;
            var onion = Create<ItemSO>("Onion");
            onion.sellValue = 1;
            var slots = new List<InventorySlot> { new InventorySlot(pipe, 2), new InventorySlot(onion, 5), new InventorySlot(dice, 3) };

            CollectionAssert.AreEqual(new[] { (0, 2), (2, 3) }, TradeGoodsSale.Plan(slots, 100));
            // 20g: one pipe (12g), then the 8g left still buys a die — a stack the trader can't finish doesn't stop the rest.
            CollectionAssert.AreEqual(new[] { (0, 1), (2, 1) }, TradeGoodsSale.Plan(slots, 20));
            Assert.IsEmpty(TradeGoodsSale.Plan(slots, 5));
            Assert.IsEmpty(TradeGoodsSale.Plan(slots, 0));
        }

        [Test]
        public void TradeGoods_ResultLines()
        {
            Assert.AreEqual("5 trade goods for 42g", TradeGoodsSale.ResultLine(5, 5, 42));
            Assert.AreEqual("3 of 5 trade goods for 30g", TradeGoodsSale.ResultLine(3, 5, 30));
            Assert.AreEqual("1 trade good for 6g", TradeGoodsSale.ResultLine(1, 1, 6));
        }
    }
}
