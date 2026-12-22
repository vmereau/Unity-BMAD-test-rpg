using System.Collections.Generic;
using System.Reflection;
using Game.AI;
using Game.Core;
using Game.Inventory;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// <see cref="HasItemFact"/> (spec-carried-quest-item-fact): carried, handed over, and the change event
    /// <see cref="WorldStateManager"/> raises when the item comes or goes.
    /// </summary>
    public class HasItemFactTests
    {
        private const BindingFlags PRIVATE = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly FieldInfo s_instance =
            typeof(WorldStateManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
        private static readonly PropertyInfo s_player = typeof(TargetRegistry).GetProperty("Player");
        private static readonly MethodInfo s_poll = typeof(WorldStateManager).GetMethod("RaiseCarriedItemChanges", PRIVATE);

        private readonly List<Object> _cleanup = new List<Object>();
        private readonly List<FactData> _changes = new List<FactData>();
        private WorldStateManager _world;
        private InventorySystem _bag;
        private ItemSO _tally;
        private DialogueFact _given;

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
            _changes.Clear();
            _world = Go("World").AddComponent<WorldStateManager>();
            s_instance.SetValue(null, _world);
            var changed = Asset<GameEventSO_Fact>();
            changed.AddListener(d => _changes.Add(d));
            typeof(WorldStateManager).GetField("_onFactChanged", PRIVATE).SetValue(_world, changed);

            GameObject player = Go("Player");
            _bag = player.AddComponent<InventorySystem>();
            s_player.SetValue(null, player.AddComponent<FactionMember>());

            _tally = Asset<ItemSO>();
            _tally.name = "Item_Tally";
            _tally.itemName = "Tally";
            _tally.maxStacks = 5;
            _given = Asset<DialogueFact>().Init("test.tally.given");
        }

        [TearDown]
        public void TearDown()
        {
            s_player.SetValue(null, null);
            s_instance.SetValue(null, null);
            foreach (Object o in _cleanup) if (o != null) Object.DestroyImmediate(o);
            _cleanup.Clear();
        }

        private HasItemFact Fact(int count = 1) => Asset<HasItemFact>().Init(_tally, count, _given);
        private void Poll() => s_poll.Invoke(_world, null);

        [Test]
        public void TrueOnlyWhileCarried()
        {
            HasItemFact fact = Fact();
            Assert.IsFalse(_world.GetFact(fact));
            _bag.AddItem(_tally);
            Assert.IsTrue(_world.GetFact(fact));
            _bag.TryConsume(_tally);
            Assert.IsFalse(_world.GetFact(fact));
        }

        [Test]
        public void FewerThanTheCount_IsFalse()
        {
            HasItemFact fact = Fact(2);
            _bag.AddItem(_tally);
            Assert.IsFalse(_world.GetFact(fact));
            _bag.AddItem(_tally);
            Assert.IsTrue(_world.GetFact(fact));
        }

        [Test]
        public void HandedOver_StaysTrue()
        {
            _world.SetFact(_given, true);
            Assert.IsTrue(_world.GetFact(Fact()));
        }

        [Test]
        public void NoPlayer_IsFalse()
        {
            _bag.AddItem(_tally);
            s_player.SetValue(null, null);
            Assert.IsFalse(_world.GetFact(Fact()));
        }

        [Test]
        public void ComesAndGoes_RaisesOneChangeEach()
        {
            HasItemFact fact = Fact();
            _world.GetFact(fact);
            Poll();
            Assert.AreEqual(0, _changes.Count);

            _bag.AddItem(_tally);
            _world.GetFact(fact); // a reader looking first must not hide the change
            Poll();
            Poll();
            Assert.AreEqual(1, _changes.Count);
            Assert.IsTrue(_changes[0].value);

            _bag.TryConsume(_tally);
            Poll();
            Assert.AreEqual(2, _changes.Count);
            Assert.IsFalse(_changes[1].value);
        }

        [Test]
        public void ConsumedThenHandedOver_IsNoChange()
        {
            _bag.AddItem(_tally);
            HasItemFact fact = Fact();
            _world.GetFact(fact);
            _bag.TryConsume(_tally);
            _world.SetFact(_given, true);
            _changes.Clear();
            Poll();
            Assert.AreEqual(0, _changes.Count);
            Assert.IsTrue(_world.GetFact(fact));
        }

        [Test]
        public void AfterARestore_CarryingItIsNoNews()
        {
            HasItemFact fact = Fact();
            _world.GetFact(fact);
            _world.RestoreFacts(null);
            _bag.AddItem(_tally);
            _world.GetFact(fact); // the quest reseed reads it
            Poll();
            Assert.AreEqual(0, _changes.Count);
        }

        [Test]
        public void CantBeWritten()
        {
            HasItemFact fact = Fact();
            _world.SetFact(fact, true);
            Assert.IsFalse(_world.GetFact(fact));
            Assert.IsFalse(_world.CaptureFacts().ContainsKey(fact.ToString()));
        }

        [Test]
        public void Problem_NoItemOrComputedAlternative_IsReported()
        {
            StringAssert.Contains("no item", Asset<HasItemFact>().Init(null).Problem());
            StringAssert.Contains("computed", Asset<HasItemFact>().Init(_tally, 1, Asset<ElapsedFact>()).Problem());
            StringAssert.Contains("empty", Asset<HasItemFact>().Init(_tally, 1, (Game.Core.Fact)null).Problem());
            Assert.IsNull(Fact().Problem());
        }
    }
}
