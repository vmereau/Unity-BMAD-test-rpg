using System.Collections.Generic;
using System.Reflection;
using Game.AI;
using Game.Core;
using Game.Inventory;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>"N of these facts" (CountFact), and the NPC who gives what he carries when a line plays (DialogueHandover).</summary>
    public class CountFactTests
    {
        private const BindingFlags PRIVATE = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly FieldInfo s_instance = typeof(WorldStateManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
        private static readonly FieldInfo s_player = typeof(TargetRegistry).GetField("<Player>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);

        private readonly List<Object> _cleanup = new List<Object>();
        private WorldStateManager _world;
        private GameEventSO_Fact _changed;
        private DialogueFact _a, _b, _c;

        private T Asset<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _cleanup.Add(asset);
            return asset;
        }

        private GameObject Go(string name)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            _cleanup.Add(go);
            return go;
        }

        [SetUp]
        public void SetUp()
        {
            Assert.IsNotNull(s_instance);
            Assert.IsNotNull(s_player);
            _world = Go("World").AddComponent<WorldStateManager>();
            s_instance.SetValue(null, _world);
            _changed = Asset<GameEventSO_Fact>();
            typeof(WorldStateManager).GetField("_onFactChanged", PRIVATE).SetValue(_world, _changed);
            _a = Asset<DialogueFact>().Init("test.count.a");
            _b = Asset<DialogueFact>().Init("test.count.b");
            _c = Asset<DialogueFact>().Init("test.count.c");
        }

        [TearDown]
        public void TearDown()
        {
            s_player.SetValue(null, null);
            s_instance.SetValue(null, null);
            foreach (Object o in _cleanup) if (o != null) Object.DestroyImmediate(o);
            _cleanup.Clear();
        }

        [Test]
        public void True_OnceEnoughAreTrue()
        {
            CountFact two = Asset<CountFact>().Init(2, _a, _b, _c);
            Assert.IsFalse(_world.GetFact(two));
            _world.SetFact(_c, true);
            Assert.IsFalse(_world.GetFact(two));
            _world.SetFact(_c, true);
            Assert.IsFalse(_world.GetFact(two), "the same one again is no second one");
            _world.SetFact(_a, true);
            Assert.IsTrue(_world.GetFact(two));
            _world.SetFact(_a, false);
            Assert.IsFalse(_world.GetFact(two));
        }

        [Test]
        public void SameFactTwice_CountsOnce()
        {
            CountFact two = Asset<CountFact>().Init(2, _a, _a, _b);
            _world.SetFact(_a, true);
            Assert.IsFalse(_world.GetFact(two));
            StringAssert.Contains("twice", two.Problem());
        }

        [Test]
        public void Problem_NamesWhatCanNeverBeTrue()
        {
            Assert.IsNull(Asset<CountFact>().Init(2, _a, _b).Problem());
            StringAssert.Contains("never true", Asset<CountFact>().Init(3, _a, _b).Problem());
            StringAssert.Contains("empty", Asset<CountFact>().Init(1, _a, null).Problem());
            StringAssert.Contains("another count", Asset<CountFact>().Init(1, Asset<CountFact>().Init(1, _a), _b).Problem());
        }

        [Test]
        public void Handover_MovesTheOneHeCarries_AndOnlyThat()
        {
            ItemSO purse = Asset<ItemSO>();
            purse.name = purse.itemName = "Purse";
            GameObject player = Go("Player");
            var bag = player.AddComponent<InventorySystem>();
            s_player.SetValue(null, player.AddComponent<FactionMember>());
            GameObject npc = Go("Harl");
            var his = npc.AddComponent<InventorySystem>();
            var handover = npc.AddComponent<DialogueHandover>();
            typeof(DialogueHandover).GetField("_facts", PRIVATE).SetValue(handover, new[] { _a, _b });
            typeof(DialogueHandover).GetField("_item", PRIVATE).SetValue(handover, purse);
            typeof(DialogueHandover).GetField("_onFactChanged", PRIVATE).SetValue(handover, _changed);
            typeof(DialogueHandover).GetField("_inventory", PRIVATE).SetValue(handover, his);
            typeof(DialogueHandover).GetMethod("OnEnable", PRIVATE).Invoke(handover, null);
            his.AddItem(purse);

            _world.SetFact(_c, true);
            Assert.AreEqual(0, bag.CountOf(purse), "another fact");
            _world.SetFact(_b, true);
            Assert.AreEqual(1, bag.CountOf(purse));
            Assert.AreEqual(0, his.CountOf(purse));
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            _world.SetFact(_a, true);
            Assert.AreEqual(1, bag.CountOf(purse), "he has no second one to give");
        }
    }
}
