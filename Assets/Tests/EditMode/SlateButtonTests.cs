using System.Collections.Generic;
using System.Reflection;
using Game.Core;
using Game.Economy;
using Game.Inventory;
using Game.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Tests.EditMode
{
    /// <summary>Unavailable look of the trade and crafting buttons, and the refused purchase (spec-unavailable-button-look).</summary>
    public class SlateButtonTests
    {
        private const string TRADE = "Assets/_Game/Prefabs/UI/Trade/TradeDetailActions.prefab";
        private const string RECIPE = "Assets/_Game/Prefabs/UI/Cooking/CookingRecipeActions.prefab";
        private const string COOKING = "Assets/_Game/Prefabs/UI/Cooking/CookingUI.prefab";
        private const BindingFlags PRIVATE = BindingFlags.Instance | BindingFlags.NonPublic;

        private readonly List<Object> _cleanup = new List<Object>();

        private static void Set(object target, string name, object value) =>
            target.GetType().GetField(name, PRIVATE).SetValue(target, value);

        private T On<T>() where T : Component
        {
            var go = new GameObject("SlateButtonTest");
            go.SetActive(false);
            _cleanup.Add(go);
            return go.AddComponent<T>();
        }

        private T Asset<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _cleanup.Add(asset);
            return asset;
        }

        [TearDown]
        public void Cleanup()
        {
            foreach (var obj in _cleanup)
                if (obj != null) Object.DestroyImmediate(obj);
            _cleanup.Clear();
        }

        [Test]
        public void SetAvailable_GreysTheWordWithTheButton_AndBringsItBack()
        {
            var button = On<Button>();
            var label = On<TextMeshProUGUI>();

            SlateButton.SetAvailable(button, label, false);
            Assert.That(button.interactable, Is.False);
            Assert.That(label.color, Is.EqualTo(UiSlate.Disabled));

            SlateButton.SetAvailable(button, label, true);
            Assert.That(button.interactable, Is.True);
            Assert.That(label.color, Is.EqualTo(UiSlate.Bone));
        }

        [TestCase(TRADE, "BuyButton")]
        [TestCase(TRADE, "SellButton")]
        [TestCase(RECIPE, "CraftButton")]
        [TestCase(COOKING, "CraftButton")]
        [TestCase(COOKING, "CookButton")]
        public void Prefab_OutlineTurnsTheSameGreyAsTheWord(string path, string buttonName)
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Button button = System.Array.Find(root.GetComponentsInChildren<Button>(true), b => b.name == buttonName);
            Assert.That(button, Is.Not.Null, buttonName);
            Assert.That(ColorUtility.ToHtmlStringRGBA(button.colors.disabledColor),
                Is.EqualTo(ColorUtility.ToHtmlStringRGBA(UiSlate.Disabled)));
        }

        private T Instance<T>(string path) where T : Component
        {
            var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            _cleanup.Add(go);
            return go.GetComponentInChildren<T>(true);
        }

        private static void AssertLook(Component root, string buttonName, bool available)
        {
            Button button = System.Array.Find(root.GetComponentsInChildren<Button>(true), b => b.name == buttonName);
            Assert.That(button.interactable, Is.EqualTo(available), buttonName);
            Assert.That(button.GetComponentInChildren<TMP_Text>(true).color,
                Is.EqualTo(available ? UiSlate.Bone : UiSlate.Disabled), buttonName);
        }

        // Player 5g, trader 30g; the item is bought for 6g and sold for 25g: each side reads its own buyer's purse.
        [TestCase(TradeSide.NPC, "BuyButton", false)]
        [TestCase(TradeSide.Player, "SellButton", true)]
        public void TradeCard_GreysTheWordWhenTheBuyerCantPay(TradeSide side, string buttonName, bool available)
        {
            var playerGold = On<GoldSystem>();
            playerGold.RestoreGold(5);
            var traderGold = On<GoldSystem>();
            traderGold.RestoreGold(30);
            var item = Asset<ItemSO>();
            item.buyValue = 6;
            item.sellValue = 25;
            var actions = Instance<TradeDetailActions>(TRADE);

            actions.Bind(On<NPCTradeUI>(), 0, item, side, playerGold, traderGold);

            AssertLook(actions, buttonName, available);
        }

        [Test]
        public void CraftingCard_GreysTheWordWithTheButton()
        {
            var actions = Instance<CookingRecipeActions>(RECIPE);
            actions.ShowRecipe(null, 1, 0, string.Empty, "Cook", false);
            AssertLook(actions, "CraftButton", false);
            actions.ShowRecipe(null, 1, 1, string.Empty, "Cook", true);
            AssertLook(actions, "CraftButton", true);
            actions.ShowButtonOnly("Add to the pot", false);
            AssertLook(actions, "CraftButton", false);
        }

        [TestCase(true, "Bone")]
        [TestCase(false, "Danger")]
        public void PriceLine_TurnsDangerWhenTheBuyerCantPay(bool affordable, string expected)
        {
            var panel = Instance<ItemDetailPanelUI>("Assets/_Game/Prefabs/UI/Items/ItemDetailPanel.prefab");
            panel.ApplySlateSkin(null);
            var item = Asset<ItemSO>();
            item.buyValue = 6;

            panel.Show(item, ItemPriceContext.Buy, 1, null, affordable);

            var price = (TMP_Text)typeof(ItemDetailPanelUI).GetField("_priceValueText", PRIVATE).GetValue(panel);
            Assert.That(price.text, Is.EqualTo("6g"));
            Assert.That(price.color, Is.EqualTo(expected == "Bone" ? UiSlate.Bone : UiSlate.Danger));
        }

        [TestCase(0, 0, 1)]
        [TestCase(5, 0, 1)]
        [TestCase(6, 1, 0)]
        public void BuyBatch_WithoutTheGold_BuysNothingAndSaysSo(int gold, int bought, int refusals)
        {
            var player = On<InventorySystem>();
            var purse = On<GoldSystem>();
            var trader = On<InventorySystem>();
            purse.RestoreGold(gold);
            var item = Asset<ItemSO>();
            item.itemName = "Salt Pork";
            item.buyValue = 6;
            trader.AddItem(item);

            var heard = new List<string>();
            var refused = Asset<GameEventSO_String>();
            refused.AddListener(s => heard.Add(s));
            var ui = On<NPCTradeUI>();
            Set(ui, "_playerInventory", player);
            Set(ui, "_goldSystem", purse);
            Set(ui, "_npcInventory", trader);
            Set(ui, "_onTradeRefused", refused);

            ui.OnSlotDoubleClicked(0, TradeSide.NPC);

            Assert.That(player.Count, Is.EqualTo(bought));
            Assert.That(heard.Count, Is.EqualTo(refusals));
            if (refusals > 0) Assert.That(heard[0], Is.EqualTo(NPCTradeUI.NOT_ENOUGH_GOLD));
        }
    }
}
