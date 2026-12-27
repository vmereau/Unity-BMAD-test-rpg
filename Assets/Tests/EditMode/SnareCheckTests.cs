using System.Collections.Generic;
using System.Reflection;
using Game.Core;
using Game.Inventory;
using Game.World;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary><see cref="SnareCheck"/> (spec-company-hunting-camp): one look, one fact, the catch into the bag.</summary>
    public class SnareCheckTests
    {
        private const BindingFlags PRIVATE = BindingFlags.Instance | BindingFlags.NonPublic;
        private readonly List<Object> _cleanup = new List<Object>();
        private WorldStateManager _state;
        private WorldFact _checked;
        private DialogueFact _accepted;
        private InventorySystem _bag;
        private ItemSO _hare;
        private GameObject _visual;
        private SnareCheck _snare;

        private static void Set(object target, string name, object value) => target.GetType().GetField(name, PRIVATE).SetValue(target, value);
        private static void Instance(WorldStateManager state) =>
            typeof(WorldStateManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, state);

        private T Asset<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _cleanup.Add(asset);
            return asset;
        }

        private GameObject Go(string name)
        {
            var go = new GameObject(name);
            _cleanup.Add(go);
            return go;
        }

        [SetUp]
        public void SetUp()
        {
            GameObject state = Go("State");
            state.SetActive(false);
            _state = state.AddComponent<WorldStateManager>();
            Set(_state, "_onFactChanged", Asset<GameEventSO_Fact>());
            Instance(_state);
            _checked = Asset<WorldFact>().Init("test.snare");
            _accepted = Asset<DialogueFact>().Init("test.accepted");
            _hare = Asset<ItemSO>();
            _hare.itemName = "Hare";
            _bag = Go("Bag").AddComponent<InventorySystem>();
            _visual = Go("Hare");
            _snare = Go("Snare").AddComponent<SnareCheck>();
            _snare.enabled = true;   // Awake doesn't run in edit mode
            Set(_snare, "_checkedFact", _checked);
            Set(_snare, "_allowedOnce", _accepted);
            Set(_snare, "_catch", _hare);
            Set(_snare, "_catchVisual", _visual);
            Set(_snare, "_inventory", _bag);
        }

        [TearDown]
        public void TearDown()
        {
            Instance(null);
            foreach (Object made in _cleanup) if (made != null) Object.DestroyImmediate(made);
            _cleanup.Clear();
        }

        [Test]
        public void NotAllowed_ShowsGreyedOutAndTakesNothing()
        {
            Assert.IsTrue(_snare.CanInteract);
            Assert.IsNotEmpty(_snare.DisabledReason);
            _snare.Interact();
            Assert.IsFalse(_state.GetFact(_checked));
            Assert.AreEqual(0, _bag.CountOf(_hare));
        }

        [Test]
        public void Allowed_TakesTheCatchOnce()
        {
            _state.SetDialoguePlayed(_accepted);
            Assert.IsEmpty(_snare.DisabledReason);
            _snare.Interact();
            _snare.Interact();
            Assert.IsTrue(_state.GetFact(_checked));
            Assert.AreEqual(1, _bag.CountOf(_hare));
            Assert.IsFalse(_visual.activeSelf);
            Assert.IsFalse(_snare.CanInteract);
        }

        [Test]
        public void NoBag_LeavesTheSnareUnchecked()
        {
            _state.SetDialoguePlayed(_accepted);
            Set(_snare, "_inventory", null);
            _snare.Interact();
            Assert.IsFalse(_state.GetFact(_checked));
            Assert.IsTrue(_visual.activeSelf);
        }

        [Test]
        public void EmptySnare_OnlySetsItsFact()
        {
            _state.SetDialoguePlayed(_accepted);
            Set(_snare, "_catch", null);
            Set(_snare, "_catchVisual", null);
            _snare.Interact();
            Assert.IsTrue(_state.GetFact(_checked));
            Assert.AreEqual(0, _bag.CountOf(_hare));
        }
    }
}
