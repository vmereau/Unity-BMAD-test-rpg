using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Game.Inventory;
using Game.Player;
using Game.UI;
using UnityEngine;

namespace Tests.EditMode
{
    public class InventorySystemTests
    {
        private InventorySystem _inventory;
        private readonly List<ItemSO> _createdItems = new List<ItemSO>();

        [SetUp]
        public void SetUp()
        {
            var go = new GameObject("TestInventory");
            _inventory = go.AddComponent<InventorySystem>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_inventory.gameObject);
            foreach (var item in _createdItems)
                Object.DestroyImmediate(item);
            _createdItems.Clear();
        }

        private ItemSO CreateTestItem(string name = "Test Item")
        {
            var item = ScriptableObject.CreateInstance<ItemSO>();
            item.itemName = name;
            _createdItems.Add(item);
            return item;
        }

        private PotionItemSO CreateTestPotion(string name = "Test Potion", int maxStacks = 10)
        {
            var item = ScriptableObject.CreateInstance<PotionItemSO>();
            item.itemName = name;
            item.maxStacks = maxStacks;
            item.consumable = true;
            _createdItems.Add(item);
            return item;
        }

        [Test]
        public void AddItem_ValidItem_ReturnsTrue()
        {
            var item = CreateTestItem();
            Assert.IsTrue(_inventory.AddItem(item));
        }

        [Test]
        public void AddItem_ValidItem_IncreasesCount()
        {
            var item = CreateTestItem();
            _inventory.AddItem(item);
            Assert.AreEqual(1, _inventory.Count);
        }

        [Test]
        public void AddItem_NullItem_ReturnsFalse()
        {
            Assert.IsFalse(_inventory.AddItem(null));
        }

        [Test]
        public void AddItem_NullItem_CountUnchanged()
        {
            _inventory.AddItem(null);
            Assert.AreEqual(0, _inventory.Count);
        }

        [Test]
        public void AddItem_MultipleItems_AllAdded()
        {
            _inventory.AddItem(CreateTestItem("A"));
            _inventory.AddItem(CreateTestItem("B"));
            _inventory.AddItem(CreateTestItem("C"));
            Assert.AreEqual(3, _inventory.Count);
        }

        [Test]
        public void Items_ReflectsAddedItems()
        {
            var item1 = CreateTestItem("Sword");
            var item2 = CreateTestItem("Shield");
            _inventory.AddItem(item1);
            _inventory.AddItem(item2);

            Assert.AreEqual(2, _inventory.Items.Count);
            Assert.AreEqual(item1, _inventory.Items[0].Item);
            Assert.AreEqual(item2, _inventory.Items[1].Item);
        }

        [Test]
        public void ItemPickup_Configure_SetsInteractPrompt()
        {
            var go = new GameObject("TestPickup");
            var pickup = go.AddComponent<ItemPickup>();
            var item = ScriptableObject.CreateInstance<ItemSO>();
            item.itemName = "Magic Sword";

            pickup.Configure(item);

            Assert.AreEqual("Pick Up", pickup.InteractPrompt);
            Assert.AreEqual("Magic Sword", pickup.NameTag);

            Object.DestroyImmediate(go);
            Object.DestroyImmediate(item);
        }

        // ItemPickup null-guard: disabled component must not throw when Interact() is called
        // (InteractionSystem.GetComponentInParent returns disabled MonoBehaviours — HIGH-1 regression guard)
        // Note: Edit Mode tests do not run Awake() automatically, so we manually simulate the disabled state.
        [Test]
        public void ItemPickup_Interact_WhenDisabledDueToNullItem_DoesNotThrow()
        {
            var go = new GameObject("TestPickup");
            var pickup = go.AddComponent<ItemPickup>();
            // Manually disable to simulate Awake() disabling the component when _item is null.
            // In Edit Mode tests, Awake() lifecycle is not triggered by AddComponent.
            pickup.enabled = false;
            // _inventory is null (no InventorySystem in test scene) — Interact() must null-guard and not throw
            Assert.DoesNotThrow(() => pickup.Interact());
            Object.DestroyImmediate(go);
        }

        [Test]
        public void MoveItem_ValidIndices_SwapsItems()
        {
            var itemA = CreateTestItem("A");
            var itemB = CreateTestItem("B");
            var itemC = CreateTestItem("C");
            _inventory.AddItem(itemA);
            _inventory.AddItem(itemB);
            _inventory.AddItem(itemC);

            _inventory.MoveItem(0, 2);

            Assert.AreEqual(itemC, _inventory.Items[0].Item);
            Assert.AreEqual(itemB, _inventory.Items[1].Item);
            Assert.AreEqual(itemA, _inventory.Items[2].Item);
        }

        [Test]
        public void MoveItem_SameIndex_NoChange()
        {
            var itemA = CreateTestItem("A");
            _inventory.AddItem(itemA);

            _inventory.MoveItem(0, 0);

            Assert.AreEqual(1, _inventory.Count);
            Assert.AreEqual(itemA, _inventory.Items[0].Item);
        }

        [Test]
        public void MoveItem_OutOfBoundsFrom_LogsWarn_NoThrow()
        {
            _inventory.AddItem(CreateTestItem("A"));
            _inventory.AddItem(CreateTestItem("B"));

            Assert.DoesNotThrow(() => _inventory.MoveItem(-1, 0));
            Assert.AreEqual(2, _inventory.Count);
        }

        [Test]
        public void MoveItem_OutOfBoundsTo_LogsWarn_NoThrow()
        {
            _inventory.AddItem(CreateTestItem("A"));
            _inventory.AddItem(CreateTestItem("B"));

            Assert.DoesNotThrow(() => _inventory.MoveItem(0, 5));
            Assert.AreEqual(2, _inventory.Count);
        }

        [Test]
        public void RemoveItem_ValidIndex_RemovesAndReturnsItem()
        {
            var itemA = CreateTestItem("A");
            var itemB = CreateTestItem("B");
            var itemC = CreateTestItem("C");
            _inventory.AddItem(itemA);
            _inventory.AddItem(itemB);
            _inventory.AddItem(itemC);

            var removed = _inventory.RemoveItem(1);

            Assert.AreEqual(itemB, removed);
            Assert.AreEqual(2, _inventory.Count);
            Assert.AreEqual(itemA, _inventory.Items[0].Item);
            Assert.AreEqual(itemC, _inventory.Items[1].Item);
        }

        [Test]
        public void RemoveItem_OutOfBoundsIndex_ReturnsNull_NoThrow()
        {
            _inventory.AddItem(CreateTestItem("A"));
            _inventory.AddItem(CreateTestItem("B"));

            var result = _inventory.RemoveItem(5);

            Assert.IsNull(result);
            Assert.AreEqual(2, _inventory.Count);
        }

        [Test]
        public void RemoveItem_NegativeIndex_ReturnsNull_NoThrow()
        {
            _inventory.AddItem(CreateTestItem("A"));

            var result = _inventory.RemoveItem(-1);

            Assert.IsNull(result);
            Assert.AreEqual(1, _inventory.Count);
        }

        // ── Stacking tests (Story 4.10) ────────────────────────────────────

        [Test]
        public void AddItem_Stackable_TwoUnits_MergesIntoOneSlot()
        {
            var potion = CreateTestPotion(maxStacks: 10);

            _inventory.AddItem(potion);
            _inventory.AddItem(potion);

            Assert.AreEqual(1, _inventory.Count, "Two stackable potions should occupy one slot");
            Assert.AreEqual(2, _inventory.Items[0].Count);
            Assert.AreEqual(potion, _inventory.Items[0].Item);
        }

        [Test]
        public void AddItem_Stackable_AtMaxStacks_CreatesNewSlot()
        {
            var potion = CreateTestPotion(maxStacks: 2);

            _inventory.AddItem(potion); // slot 0, count 1
            _inventory.AddItem(potion); // slot 0, count 2 (full)
            _inventory.AddItem(potion); // slot 1, count 1 (overflow)

            Assert.AreEqual(2, _inventory.Count, "Third potion should open a new slot when first is full");
            Assert.AreEqual(2, _inventory.Items[0].Count);
            Assert.AreEqual(1, _inventory.Items[1].Count);
        }

        [Test]
        public void AddItem_NonStackable_TwoIdenticalItems_CreatesTwoSlots()
        {
            var item = CreateTestItem("Sword"); // maxStacks defaults to 1 → IsStackable = false

            _inventory.AddItem(item);
            _inventory.AddItem(item);

            Assert.AreEqual(2, _inventory.Count, "Non-stackable items should each occupy their own slot");
            Assert.AreEqual(1, _inventory.Items[0].Count);
            Assert.AreEqual(1, _inventory.Items[1].Count);
        }

        [Test]
        public void AddItem_Stackable_SlotCountStartsAtOne()
        {
            var potion = CreateTestPotion();

            _inventory.AddItem(potion);

            Assert.AreEqual(1, _inventory.Items[0].Count);
        }

        [Test]
        public void DecrementStack_CountAboveOne_DecrementsCount()
        {
            var potion = CreateTestPotion();
            _inventory.AddItem(potion);
            _inventory.AddItem(potion); // count = 2

            var result = _inventory.DecrementStack(0);

            Assert.AreEqual(potion, result);
            Assert.AreEqual(1, _inventory.Count, "Slot should remain");
            Assert.AreEqual(1, _inventory.Items[0].Count, "Count should be 1 after decrement");
        }

        [Test]
        public void DecrementStack_CountEqualsOne_RemovesSlot()
        {
            var potion = CreateTestPotion();
            _inventory.AddItem(potion); // count = 1

            var result = _inventory.DecrementStack(0);

            Assert.AreEqual(potion, result);
            Assert.AreEqual(0, _inventory.Count, "Slot should be removed when last unit is consumed");
        }

        [Test]
        public void DecrementStack_OutOfRangeIndex_ReturnsNull_NoThrow()
        {
            _inventory.AddItem(CreateTestItem());

            ItemSO result = null;
            Assert.DoesNotThrow(() => result = _inventory.DecrementStack(5));
            Assert.IsNull(result);
            Assert.AreEqual(1, _inventory.Count);
        }

        // ── SkillItemSO null guard: OnUse with no _skill assigned logs warning and does not throw ──

        [Test]
        public void SkillItemSO_OnUse_NullSkill_DoesNotThrow()
        {
            var skillItem = ScriptableObject.CreateInstance<SkillItemSO>();
            var go = new GameObject("Player");

            Assert.DoesNotThrow(() => skillItem.OnUse(go));

            Object.DestroyImmediate(skillItem);
            Object.DestroyImmediate(go);
        }

        // SkillItemSO null guard: OnUse on a GO without PlayerSkills component logs warning and does not throw
        [Test]
        public void SkillItemSO_OnUse_NoPlayerSkillsComponent_DoesNotThrow()
        {
            var skillItem = ScriptableObject.CreateInstance<SkillItemSO>();
            // Assign a non-null SkillSO via reflection so we reach the PlayerSkills null check
            var skill = ScriptableObject.CreateInstance<Game.Progression.SkillSO>();
            typeof(SkillItemSO)
                .GetField("_skill", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(skillItem, skill);

            var go = new GameObject("PlayerWithoutSkills"); // no PlayerSkills component

            Assert.DoesNotThrow(() => skillItem.OnUse(go));

            Object.DestroyImmediate(skillItem);
            Object.DestroyImmediate(skill);
            Object.DestroyImmediate(go);
        }

        // ── PotionItemSO tests (Story 4.10) ────────────────────────────────

        // PotionItemSO null guard: OnUse on a GO without PlayerHealth component logs warning and returns false
        [Test]
        public void PotionItemSO_OnUse_NoPlayerHealthComponent_ReturnsFalse()
        {
            var potion = ScriptableObject.CreateInstance<PotionItemSO>();
            var go = new GameObject("PlayerWithoutHealth");

            bool result = false;
            Assert.DoesNotThrow(() => result = potion.OnUse(go));
            Assert.IsFalse(result);

            Object.DestroyImmediate(potion);
            Object.DestroyImmediate(go);
        }

        // PotionItemSO dead guard: OnUse on a dead player returns false without calling Heal
        [Test]
        public void PotionItemSO_OnUse_DeadPlayer_ReturnsFalse()
        {
            var potion = ScriptableObject.CreateInstance<PotionItemSO>();
            var go = new GameObject("DeadPlayer");
            var health = go.AddComponent<PlayerHealth>();
            // PlayerHealth.IsDead is { get; private set; } — force via backing field
            typeof(PlayerHealth)
                .GetField("<IsDead>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(health, true);

            bool result = false;
            Assert.DoesNotThrow(() => result = potion.OnUse(go));
            Assert.IsFalse(result);

            Object.DestroyImmediate(potion);
            Object.DestroyImmediate(go);
        }

        // InventoryUI.UseItem null guard: out-of-range slot index logs warning and does not throw
        // Note: AddComponent in Edit Mode does not call Awake, so _input stays null.
        // UseItem does not touch _input, so this is safe. _inventorySystem is wired via reflection.
        [Test]
        public void InventoryUI_UseItem_OutOfRangeSlot_DoesNotThrow()
        {
            var uiGo = new GameObject("TestInventoryUI");
            var ui = uiGo.AddComponent<InventoryUI>();

            var invGo = new GameObject("TestInventory");
            var inv = invGo.AddComponent<InventorySystem>();
            typeof(InventoryUI)
                .GetField("_inventorySystem", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(ui, inv);

            Assert.DoesNotThrow(() => ui.UseItem(5));

            Object.DestroyImmediate(uiGo);
            Object.DestroyImmediate(invGo);
        }

        // InventoryUI.UseItem null guard: non-usable item logs warning and does not remove it
        [Test]
        public void InventoryUI_UseItem_NonUsableItem_DoesNotRemoveItem()
        {
            var uiGo = new GameObject("TestInventoryUI");
            var ui = uiGo.AddComponent<InventoryUI>();

            var invGo = new GameObject("TestInventory");
            var inv = invGo.AddComponent<InventorySystem>();
            typeof(InventoryUI)
                .GetField("_inventorySystem", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(ui, inv);

            var item = ScriptableObject.CreateInstance<ItemSO>();
            item.itemName = "Not Usable";
            inv.AddItem(item);

            Assert.DoesNotThrow(() => ui.UseItem(0));
            Assert.AreEqual(1, inv.Count); // item not consumed

            Object.DestroyImmediate(uiGo);
            Object.DestroyImmediate(invGo);
            Object.DestroyImmediate(item);
        }

        // ── CountOf / TryConsume (lockpick consumption) ──

        [Test]
        public void CountOf_SumsAcrossStacks()
        {
            var potion = CreateTestPotion(maxStacks: 2);
            for (int i = 0; i < 3; i++) _inventory.AddItem(potion); // 2 + 1 → two slots
            _inventory.AddItem(CreateTestItem("Other"));

            Assert.AreEqual(3, _inventory.Count); // two potion slots + "Other"
            Assert.AreEqual(3, _inventory.CountOf(potion));
        }

        [Test]
        public void CountOf_AbsentOrNull_ReturnsZero()
        {
            Assert.AreEqual(0, _inventory.CountOf(CreateTestItem()));
            Assert.AreEqual(0, _inventory.CountOf(null));
        }

        [Test]
        public void TryConsume_DecrementsOneUnit()
        {
            var potion = CreateTestPotion();
            for (int i = 0; i < 3; i++) _inventory.AddItem(potion);

            Assert.IsTrue(_inventory.TryConsume(potion));
            Assert.AreEqual(2, _inventory.CountOf(potion));
            Assert.AreEqual(1, _inventory.Count);
        }

        [Test]
        public void TryConsume_LastUnit_RemovesSlot()
        {
            var potion = CreateTestPotion();
            _inventory.AddItem(potion);

            Assert.IsTrue(_inventory.TryConsume(potion));
            Assert.AreEqual(0, _inventory.Count);
        }

        [Test]
        public void TryConsume_AbsentOrNull_ReturnsFalse()
        {
            _inventory.AddItem(CreateTestItem("Other"));

            Assert.IsFalse(_inventory.TryConsume(CreateTestItem()));
            Assert.IsFalse(_inventory.TryConsume(null));
            Assert.AreEqual(1, _inventory.Count);
        }

        // ── OnPlayerInventoryChanged channel ─────────────────────────────────

        private void WireChangedChannel()
        {
            var channel = ScriptableObject.CreateInstance<Game.Core.GameEventSO_Void>();
            _createdChannels.Add(channel);
            typeof(InventorySystem)
                .GetField("_onInventoryChanged", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(_inventory, channel);
            _raiseCount = 0;
            channel.AddListener(_ => _raiseCount++);
        }

        private int _raiseCount;
        private readonly List<Object> _createdChannels = new List<Object>();

        [TearDown]
        public void TearDownChannels()
        {
            foreach (var c in _createdChannels) Object.DestroyImmediate(c);
            _createdChannels.Clear();
        }

        [Test]
        public void Changed_RaisedByEveryMutation()
        {
            WireChangedChannel();
            var potion = CreateTestPotion();
            var key = CreateTestItem("Key");

            _inventory.AddItem(potion);      // new slot
            _inventory.AddItem(potion);      // stacked
            _inventory.AddItem(key);
            Assert.AreEqual(3, _raiseCount);

            _inventory.MoveItem(0, 1);
            _inventory.DecrementStack(1);    // potion 2 → 1
            _inventory.TryConsume(potion);   // last unit → slot removed
            _inventory.RemoveItem(0);
            Assert.AreEqual(7, _raiseCount);

            _inventory.RestoreSlots(new[] { ((ItemSO)key, 1) });
            Assert.AreEqual(8, _raiseCount);
        }

        [Test]
        public void Changed_NotRaisedOnFailedCalls()
        {
            WireChangedChannel();
            _inventory.AddItem(null);
            _inventory.RemoveItem(0);
            _inventory.DecrementStack(3);
            _inventory.MoveItem(0, 1);
            _inventory.TryConsume(CreateTestItem());
            Assert.AreEqual(0, _raiseCount);
        }

        [Test]
        public void Changed_NotRaisedOnSameSlotMove()
        {
            _inventory.AddItem(CreateTestItem());
            WireChangedChannel();
            _inventory.MoveItem(0, 0);
            Assert.AreEqual(0, _raiseCount);
        }

        [Test]
        public void Changed_NoChannel_MutationsStillWork()
        {
            var potion = CreateTestPotion();
            Assert.DoesNotThrow(() =>
            {
                _inventory.AddItem(potion);
                _inventory.DecrementStack(0);
                _inventory.RestoreSlots(null);
            });
            Assert.AreEqual(0, _inventory.Count);
        }

        [Test]
        public void SplitStack_InsertsTheNewStackRightAfter()
        {
            var onion = CreateTestPotion("Onion");
            var other = CreateTestItem("Dice");
            for (int i = 0; i < 5; i++) _inventory.AddItem(onion);
            _inventory.AddItem(other);
            WireChangedChannel();

            Assert.IsTrue(_inventory.SplitStack(0, 2));

            Assert.AreEqual(3, _inventory.Count);
            Assert.AreEqual(onion, _inventory.Items[0].Item);
            Assert.AreEqual(3, _inventory.Items[0].Count);
            Assert.AreEqual(onion, _inventory.Items[1].Item);
            Assert.AreEqual(2, _inventory.Items[1].Count);
            Assert.AreEqual(other, _inventory.Items[2].Item);
            Assert.AreEqual(1, _raiseCount);
        }

        [Test]
        public void SplitStack_RefusesZeroWholeStackAndBadIndex()
        {
            var onion = CreateTestPotion("Onion");
            for (int i = 0; i < 2; i++) _inventory.AddItem(onion);

            Assert.IsFalse(_inventory.SplitStack(0, 0));
            Assert.IsFalse(_inventory.SplitStack(0, 2));
            Assert.IsFalse(_inventory.SplitStack(1, 1));
            Assert.AreEqual(1, _inventory.Count);
            Assert.AreEqual(2, _inventory.Items[0].Count);
        }

        [Test]
        public void SplitStack_LaterPickupGoesToTheFirstStackWithRoom()
        {
            var onion = CreateTestPotion("Onion");
            for (int i = 0; i < 4; i++) _inventory.AddItem(onion);
            _inventory.SplitStack(0, 2);

            _inventory.AddItem(onion);

            Assert.AreEqual(3, _inventory.Items[0].Count);
            Assert.AreEqual(2, _inventory.Items[1].Count);
        }

        // ── spec-inventory-new-item-badge ──

        [Test]
        public void NewMark_AddItemMarks_ReturnItemDoesNot()
        {
            var found = CreateTestItem("Found");
            var returned = CreateTestItem("Returned");

            _inventory.AddItem(found);
            _inventory.ReturnItem(returned);

            Assert.IsTrue(_inventory.IsNew(found));
            Assert.IsFalse(_inventory.IsNew(returned));
            Assert.AreEqual(2, _inventory.Count, "ReturnItem adds like AddItem");
        }

        [Test]
        public void NewMark_MarkSeenClears_WithoutChangeEvent_AndStackingMarksAgain()
        {
            var onion = CreateTestPotion("Onion");
            _inventory.AddItems(onion, 2);
            Assert.IsTrue(_inventory.IsNew(onion), "AddItems marks too");
            WireChangedChannel();

            _inventory.MarkSeen(onion);
            Assert.IsFalse(_inventory.IsNew(onion));
            Assert.AreEqual(0, _raiseCount);

            _inventory.AddItem(onion);
            Assert.IsTrue(_inventory.IsNew(onion));
        }

        [Test]
        public void NewMark_SplitAndMoveKeepIt_LastUnitLeavingDropsIt()
        {
            var onion = CreateTestPotion("Onion");
            var stone = CreateTestItem("Stone");
            _inventory.AddItems(onion, 4);
            _inventory.AddItem(stone);
            _inventory.SplitStack(0, 2);   // onion ×2, onion ×2, stone
            _inventory.MoveItem(0, 2);     // stone, onion ×2, onion ×2
            Assert.IsTrue(_inventory.IsNew(onion));

            _inventory.RemoveItem(2);      // stone, onion ×2
            Assert.IsTrue(_inventory.IsNew(onion), "a stack is still held");
            _inventory.DecrementStack(1);
            Assert.IsTrue(_inventory.IsNew(onion), "one unit is still held");
            _inventory.DecrementStack(1);
            Assert.IsFalse(_inventory.IsNew(onion));
            _inventory.RemoveItem(0);
            Assert.IsFalse(_inventory.IsNew(stone));

            _inventory.ReturnItem(onion);
            Assert.IsFalse(_inventory.IsNew(onion), "a dropped mark doesn't come back with a return");
        }

        [Test]
        public void NewMark_RestoreSlotsClears_RestoreNewItemsKeepsOnlyHeldItems()
        {
            var held = CreateTestItem("Held");
            var gone = CreateTestItem("Gone");
            _inventory.AddItem(held);

            _inventory.RestoreSlots(new List<(ItemSO, int)> { (held, 1) });
            Assert.IsFalse(_inventory.IsNew(held));

            _inventory.RestoreNewItems(new[] { held, gone, null });
            Assert.IsTrue(_inventory.IsNew(held));
            Assert.IsFalse(_inventory.IsNew(gone));
        }
    }
}
