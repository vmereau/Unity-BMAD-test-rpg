using System.Collections.Generic;
using System.Reflection;
using Game.Core;
using Game.Economy;
using Game.Inventory;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>NPCTradeUI.SellAllTradeGoods against the trader's gold (spec-inventory-context-menu matrix).</summary>
    public class SellAllTradeGoodsTests
    {
        private const BindingFlags PRIVATE = BindingFlags.Instance | BindingFlags.NonPublic;
        private readonly List<Object> _cleanup = new List<Object>();

        private InventorySystem _player, _trader;
        private GoldSystem _playerGold, _traderGold;
        private NPCTradeUI _ui;
        private readonly List<TitledToast> _toasts = new List<TitledToast>();
        private readonly List<string> _refusals = new List<string>();

        private static void Set(object target, string name, object value) =>
            target.GetType().GetField(name, PRIVATE).SetValue(target, value);

        private GameObject Go()
        {
            var go = new GameObject("SellAllTest");
            go.SetActive(false);
            _cleanup.Add(go);
            return go;
        }

        private T Asset<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _cleanup.Add(asset);
            return asset;
        }

        private ItemSO TradeGood(string name, int sellValue)
        {
            var item = Asset<ItemSO>();
            item.itemName = name;
            item.isTradeGood = true;
            item.sellValue = sellValue;
            item.maxStacks = 10;
            return item;
        }

        private void Setup(int traderGold)
        {
            var playerGo = Go();
            _player = playerGo.AddComponent<InventorySystem>();
            _playerGold = playerGo.AddComponent<GoldSystem>();
            var traderGo = Go();
            _trader = traderGo.AddComponent<InventorySystem>();
            _traderGold = traderGo.AddComponent<GoldSystem>();
            _traderGold.RestoreGold(traderGold);

            var dice = TradeGood("Bone Dice", 6);
            var pipe = TradeGood("Clay Pipe", 12);
            for (int i = 0; i < 3; i++) _player.AddItem(dice);
            for (int i = 0; i < 2; i++) _player.AddItem(pipe);
            var onion = Asset<ItemSO>();
            onion.itemName = "Onion";
            onion.sellValue = 1;
            _player.AddItem(onion); // not a trade good: never sold

            _ui = Go().AddComponent<NPCTradeUI>();
            Set(_ui, "_playerInventory", _player);
            Set(_ui, "_goldSystem", _playerGold);
            Set(_ui, "_npcInventory", _trader);
            Set(_ui, "_npcGoldSystem", _traderGold);
            var toast = Asset<GameEventSO_TitledToast>();
            toast.AddListener(t => _toasts.Add(t));
            var refused = Asset<GameEventSO_String>();
            refused.AddListener(s => _refusals.Add(s));
            Set(_ui, "_onTitledToast", toast);
            Set(_ui, "_onTradeRefused", refused);
        }

        [TearDown]
        public void Cleanup()
        {
            foreach (var obj in _cleanup)
                if (obj != null) Object.DestroyImmediate(obj);
            _cleanup.Clear();
            _toasts.Clear();
            _refusals.Clear();
        }

        [Test]
        public void RichTrader_SellsEverything_OneToast()
        {
            Setup(100);
            _ui.SellAllTradeGoods();

            Assert.AreEqual(42, _playerGold.Gold);
            Assert.AreEqual(58, _traderGold.Gold);
            Assert.AreEqual(1, _player.Count, "only the onion stays");
            Assert.AreEqual(1, _toasts.Count);
            Assert.AreEqual("SOLD", _toasts[0].title);
            Assert.AreEqual("5 trade goods for 42g", _toasts[0].body);
            Assert.AreEqual(0, _refusals.Count);
        }

        [Test]
        public void PoorTrader_SellsWhileAffordable()
        {
            Setup(20);
            _ui.SellAllTradeGoods();

            Assert.AreEqual(18, _playerGold.Gold);
            Assert.AreEqual(2, _traderGold.Gold);
            Assert.AreEqual(1, _toasts.Count);
            Assert.AreEqual("3 of 5 trade goods for 18g", _toasts[0].body);
        }

        [Test]
        public void BrokeTrader_RefusesWithoutToast()
        {
            Setup(0);
            _ui.SellAllTradeGoods();

            Assert.AreEqual(0, _playerGold.Gold);
            Assert.AreEqual(3, _player.Count);
            Assert.AreEqual(0, _toasts.Count);
            CollectionAssert.AreEqual(new[] { TradeGoodsSale.REFUSED }, _refusals);
        }

        // The gold event of every sale repaints the picked row, as in game (OnEnable doesn't run in Edit Mode).
        private void PickPlayerRow(int index)
        {
            var bread = Asset<ItemSO>();
            bread.itemName = "Bread";
            _player.AddItem(bread); // after the onion: the row that slides under the old index
            var gold = Asset<GameEventSO_Int>();
            var repaint = typeof(NPCTradeUI).GetMethod("HandleGoldChanged", PRIVATE);
            gold.AddListener(g => repaint.Invoke(_ui, new object[] { g }));
            Set(_playerGold, "_onGoldChanged", gold);

            var prefab = Go();
            prefab.SetActive(true);
            var slot = prefab.AddComponent<ItemSlotUI>();
            var icon = new GameObject("Icon").AddComponent<UnityEngine.UI.Image>();
            var label = new GameObject("Name").AddComponent<TMPro.TextMeshProUGUI>();
            icon.transform.SetParent(prefab.transform);
            label.transform.SetParent(prefab.transform);
            SetField(typeof(ItemSlotUI), slot, "_iconImage", icon);
            SetField(typeof(ItemSlotUI), slot, "_nameText", label);
            Set(_ui, "_itemSlotPrefab", prefab);
            Set(_ui, "_playerContentRoot", Go().transform);

            Set(_ui, "_selectedIndex", index);
            Set(_ui, "_selectedItem", _player.Items[index].Item);
            Set(_ui, "_selectedSide", TradeSide.Player);
        }

        private static void SetField(System.Type type, object target, string name, object value) =>
            type.GetField(name, PRIVATE).SetValue(target, value);

        private static T Get<T>(object target, string name) => (T)target.GetType().GetField(name, PRIVATE).GetValue(target);

        [Test]
        public void PickedItemThatStays_IsStillPicked()
        {
            Setup(100);
            PickPlayerRow(2);
            _ui.SellAllTradeGoods();

            Assert.AreEqual(0, Get<int>(_ui, "_selectedIndex"), "the onion is the first row now");
            Assert.AreEqual("Onion", Get<ItemSO>(_ui, "_selectedItem").itemName);
        }

        [Test]
        public void PickedItemThatIsSold_IsUnpicked()
        {
            Setup(100);
            PickPlayerRow(0);
            _ui.SellAllTradeGoods();

            Assert.AreEqual(-1, Get<int>(_ui, "_selectedIndex"));
        }
    }
}
