using System.Collections.Generic;
using Game.DevTools;
using Game.Inventory;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    public class SandboxShopStockTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private T Make<T>(string name) where T : ItemSO
        {
            var item = ScriptableObject.CreateInstance<T>();
            item.name = name;
            _created.Add(item);
            return item;
        }

        [Test]
        public void IsSold_ExcludesNullGoldQuestItemsAndKeys()
        {
            var quest = Make<ItemSO>("Quest");
            quest.isQuestItem = true;

            Assert.IsFalse(SandboxShopStock.IsSold(null));
            Assert.IsFalse(SandboxShopStock.IsSold(Make<GoldItemSO>("Gold")));
            Assert.IsFalse(SandboxShopStock.IsSold(quest));
            Assert.IsFalse(SandboxShopStock.IsSold(Make<KeyItemSO>("Key")));
            Assert.IsTrue(SandboxShopStock.IsSold(Make<ItemSO>("Bread")));
        }

        [Test]
        public void Build_StocksSoldItemsOnceAtDefaultOrOverrideCount()
        {
            var bread = Make<ItemSO>("Bread");
            var arrow = Make<ItemSO>("Arrow");
            var key = Make<KeyItemSO>("Key");
            var catalog = new List<ItemSO> { bread, null, key, arrow, bread };
            var overrides = new Dictionary<ItemSO, int> { { arrow, 50 } };

            List<StartingItem> stock = SandboxShopStock.Build(catalog, overrides);

            Assert.AreEqual(2, stock.Count);
            Assert.AreSame(bread, stock[0].item);
            Assert.AreEqual(SandboxShopStock.DEFAULT_COUNT, stock[0].count);
            Assert.AreSame(arrow, stock[1].item);
            Assert.AreEqual(50, stock[1].count);
        }

        [Test]
        public void Build_NullCatalog_IsEmpty() =>
            Assert.IsEmpty(SandboxShopStock.Build(null));
    }
}
