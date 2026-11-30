using System.Collections.Generic;
using System.Reflection;
using Game.Core;
using Game.Inventory;
using Game.World;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// Edit Mode tests for <see cref="ContainerPutFact"/>: set once when the player has stowed every listed good in its
    /// container (while the optional required fact is true), never for another container or a partial load.
    /// </summary>
    public class ContainerPutFactTests
    {
        private readonly List<Object> _cleanup = new List<Object>();
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        private static void Set(object target, string name, object value) =>
            target.GetType().GetField(name, Private).SetValue(target, value);

        private static void Call(object target, string method) =>
            target.GetType().GetMethod(method, Private).Invoke(target, null);

        private T Asset<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _cleanup.Add(asset);
            return asset;
        }

        private GameObject Go()
        {
            var go = new GameObject("ContainerPutTest");
            go.SetActive(false);
            _cleanup.Add(go);
            return go;
        }

        [TearDown]
        public void Cleanup()
        {
            typeof(WorldStateManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, null);
            foreach (var obj in _cleanup) if (obj != null) Object.DestroyImmediate(obj);
            _cleanup.Clear();
        }

        private int _writes;

        private ItemSO Item(int maxStacks = 10)
        {
            var item = Asset<ItemSO>();
            item.itemName = "Bundle";
            item.maxStacks = maxStacks;
            return item;
        }

        private static List<ContainerPutFact.RequiredItem> Need(ItemSO item, int count) =>
            new List<ContainerPutFact.RequiredItem> { new ContainerPutFact.RequiredItem { item = item, count = count } };

        private (WorldStateManager state, WorldFact fact, InventorySystem crate, ContainerPutFact listener,
            GameEventSO_ContainerItemPut put, ItemSO bundle) Build(int needed = 3)
        {
            var state = Go().AddComponent<WorldStateManager>();
            typeof(WorldStateManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, state);
            var factEvent = Asset<GameEventSO_Fact>();
            Set(state, "_onFactChanged", factEvent);
            _writes = 0;
            factEvent.AddListener(_ => _writes++);
            var fact = Asset<WorldFact>().Init("test.goods.stowed");
            var put = Asset<GameEventSO_ContainerItemPut>();
            var bundle = Item();

            var go = Go();
            var crate = go.AddComponent<InventorySystem>();
            var listener = go.AddComponent<ContainerPutFact>();
            Set(listener, "_onItemPut", put);
            Set(listener, "_fact", fact);
            Set(listener, "_items", Need(bundle, needed));
            Set(listener, "_inventory", crate);
            Call(listener, "OnEnable");
            return (state, fact, crate, listener, put, bundle);
        }

        private static void PutInto(InventorySystem target, GameEventSO_ContainerItemPut put, ItemSO item, int count)
        {
            target.AddItems(item, count);
            put.Raise(new ContainerItemPutData { targetInventory = target, item = item, count = count });
        }

        [Test]
        public void AllGoodsPut_SetsFactOnce()
        {
            var (state, fact, crate, _, put, bundle) = Build();
            PutInto(crate, put, bundle, 2);
            Assert.IsFalse(state.GetFact(fact), "two of three is not the run");
            PutInto(crate, put, bundle, 1);
            Assert.IsTrue(state.GetFact(fact));
        }

        [Test]
        public void PutIntoAnotherContainer_Ignored()
        {
            var (state, fact, _, _, put, bundle) = Build();
            var other = Go().AddComponent<InventorySystem>();
            PutInto(other, put, bundle, 3);
            Assert.IsFalse(state.GetFact(fact));
        }

        [Test]
        public void RequiredFactFalse_NotRecorded_ThenCountsOnNextPut()
        {
            var (state, fact, crate, listener, put, bundle) = Build();
            var night = Asset<WorldFact>().Init("test.night");
            Set(listener, "_requiredFact", night);

            PutInto(crate, put, bundle, 3); // by day: all in, but not recorded
            Assert.IsFalse(state.GetFact(fact));

            state.SetWorldEvent(night, true);
            crate.TryConsume(bundle);        // take one out...
            PutInto(crate, put, bundle, 1);  // ...and put it back at night
            Assert.IsTrue(state.GetFact(fact));
        }

        [Test]
        public void MissingRequiredFact_BlocksTheGate()
        {
            var (state, fact, crate, listener, put, bundle) = Build();
            var deleted = Asset<WorldFact>();
            Set(listener, "_requiredFact", deleted);
            Object.DestroyImmediate(deleted); // a Missing reference never loosens the gate
            PutInto(crate, put, bundle, 3);
            Assert.IsFalse(state.GetFact(fact));
        }

        [Test]
        public void ShouldRecord_NeedsUnsetRequiredAndAllGoods()
        {
            Assert.IsTrue(ContainerPutFact.ShouldRecord(false, true, true));
            Assert.IsFalse(ContainerPutFact.ShouldRecord(true, true, true));
            Assert.IsFalse(ContainerPutFact.ShouldRecord(false, false, true));
            Assert.IsFalse(ContainerPutFact.ShouldRecord(false, true, false));
        }

        [Test]
        public void HoldsAll_EveryCountMet()
        {
            var a = Item();
            var b = Item();
            var items = new List<ContainerPutFact.RequiredItem>
            {
                new ContainerPutFact.RequiredItem { item = a, count = 3 },
                new ContainerPutFact.RequiredItem { item = b, count = 1 }
            };
            var counts = new Dictionary<ItemSO, int> { [a] = 3, [b] = 1 };
            Assert.IsTrue(ContainerPutFact.HoldsAll(items, i => counts.TryGetValue(i, out int n) ? n : 0));
            counts[b] = 0;
            Assert.IsFalse(ContainerPutFact.HoldsAll(items, i => counts.TryGetValue(i, out int n) ? n : 0));
        }

        [Test]
        public void HoldsAll_EmptyOrBrokenList_NeverMatches()
        {
            Assert.IsFalse(ContainerPutFact.HoldsAll(new List<ContainerPutFact.RequiredItem>(), _ => 99));
            Assert.IsFalse(ContainerPutFact.HoldsAll(Need(null, 1), _ => 99));
            Assert.IsFalse(ContainerPutFact.HoldsAll(Need(Item(), 0), _ => 99));
            Assert.IsFalse(ContainerPutFact.HoldsAll(null, _ => 99));
        }

        [Test]
        public void UnlistedItemPut_NeverCounts_EvenWithTheGoodsIn()
        {
            var (state, fact, crate, _, put, bundle) = Build();
            crate.AddItems(bundle, 3); // already in (a save, or a put made while the gate was closed)
            PutInto(crate, put, Item(), 1);
            Assert.IsFalse(state.GetFact(fact), "a put of something else is not stowing the goods");
            PutInto(crate, put, bundle, 1);
            Assert.IsTrue(state.GetFact(fact));
        }

        [Test]
        public void AlreadySet_LaterPutsWriteNothing()
        {
            var (state, fact, crate, _, put, bundle) = Build();
            PutInto(crate, put, bundle, 3);
            Assert.AreEqual(1, _writes);
            PutInto(crate, put, bundle, 1);
            Assert.IsTrue(state.GetFact(fact));
            Assert.AreEqual(1, _writes, "the fact is written once");
        }

        [Test]
        public void Awake_WithoutItems_DisablesItself()
        {
            var go = Go();
            go.AddComponent<InventorySystem>();
            var listener = go.AddComponent<ContainerPutFact>();
            Set(listener, "_onItemPut", Asset<GameEventSO_ContainerItemPut>());
            Set(listener, "_fact", Asset<WorldFact>().Init("test.goods.stowed"));
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("ContainerPutFact"));
            Call(listener, "Awake"); // edit mode runs no Awake on activation: an empty item list is an authoring error
            Assert.IsFalse(listener.enabled);
        }

        [Test]
        public void IsListed_OnlyTheListedGoods()
        {
            var bundle = Item();
            Assert.IsTrue(ContainerPutFact.IsListed(Need(bundle, 3), bundle));
            Assert.IsFalse(ContainerPutFact.IsListed(Need(bundle, 3), Item()));
            Assert.IsFalse(ContainerPutFact.IsListed(Need(bundle, 3), null));
        }
    }
}
