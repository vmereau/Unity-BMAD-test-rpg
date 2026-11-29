using System.Collections.Generic;
using System.Reflection;
using Game.Core;
using Game.Inventory;
using Game.Progression;
using Game.UI;
using Game.World;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>Edit Mode tests for <see cref="ContainerOpenFact"/>: set once on the container's real open, never otherwise.</summary>
    public class ContainerOpenFactTests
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
            var go = new GameObject("ContainerOpenTest");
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

        private (WorldStateManager state, WorldFact fact, ContainerInteractable container, ContainerOpenFact listener, int[] writes) Build()
        {
            var state = Go().AddComponent<WorldStateManager>();
            typeof(WorldStateManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, state);
            var factEvent = Asset<GameEventSO_Fact>();
            Set(state, "_onFactChanged", factEvent);
            var writes = new int[1];
            factEvent.AddListener(_ => writes[0]++);
            var fact = Asset<WorldFact>().Init("test.crate1checked");

            var go = Go();
            go.AddComponent<InventorySystem>();
            var container = go.AddComponent<ContainerInteractable>();
            var listener = go.AddComponent<ContainerOpenFact>();
            Set(listener, "_fact", fact);
            Set(listener, "_container", container);
            Call(listener, "OnEnable");
            return (state, fact, container, listener, writes);
        }

        [Test]
        public void FirstOpenSetsFactOnce()
        {
            var (state, fact, container, _, writes) = Build();
            Assert.IsFalse(state.GetFact(fact));
            container.NotifyOpened();
            container.NotifyOpened();
            Assert.IsTrue(state.GetFact(fact));
            Assert.AreEqual(1, writes[0]);
        }

        [Test]
        public void FailedLockpick_ThroughContainerSystem_LeavesFactFalse()
        {
            var (state, fact, container, _, writes) = Build();
            var playerGo = Go();
            var playerInventory = playerGo.AddComponent<InventorySystem>();
            var skills = playerGo.AddComponent<PlayerSkills>();
            var system = playerGo.AddComponent<ContainerSystem>();
            Set(system, "_containerUI", Go().AddComponent<ContainerUI>());
            Set(system, "_playerInventory", playerInventory);
            Set(system, "_playerSkills", skills);
            Set(system, "_lockpickItem", Asset<ItemSO>()); // none carried → MissingLockpick

            typeof(ContainerSystem).GetMethod("HandleContainerOpenRequested", Private).Invoke(system, new object[]
            {
                new ContainerOpenRequestData { containerInventory = container.GetComponent<InventorySystem>(), isLocked = true, container = container }
            });

            Assert.IsFalse(state.GetFact(fact));
            Assert.AreEqual(0, writes[0]);
        }

        [Test]
        public void ShouldRecord_NeedsFactUnsetAndRequiredTrue()
        {
            Assert.IsTrue(ContainerOpenFact.ShouldRecord(false, true));
            Assert.IsFalse(ContainerOpenFact.ShouldRecord(true, true));
            Assert.IsFalse(ContainerOpenFact.ShouldRecord(false, false));
            Assert.IsFalse(ContainerOpenFact.ShouldRecord(true, false));
        }

        [Test]
        public void RequiredFactFalse_OpenNotRecorded_ThenCountsOnceTrue()
        {
            var (state, fact, container, listener, writes) = Build();
            var started = Asset<WorldFact>().Init("test.quest.started");
            Set(listener, "_requiredFact", started);

            container.NotifyOpened(); // before the quest: ignored, not remembered
            Assert.IsFalse(state.GetFact(fact));
            Assert.AreEqual(0, writes[0]);

            state.SetWorldEvent(started, true);
            container.NotifyOpened();
            container.NotifyOpened();
            Assert.IsTrue(state.GetFact(fact));
            Assert.AreEqual(2, writes[0]); // the started fact, then the crate fact once
        }

        [Test]
        public void MissingRequiredFact_BlocksTheGate()
        {
            var (state, fact, container, listener, _) = Build();
            var deleted = Asset<WorldFact>();
            Set(listener, "_requiredFact", deleted);
            Object.DestroyImmediate(deleted); // the slot now points at a destroyed asset, like a Missing reference
            container.NotifyOpened();
            Assert.IsFalse(state.GetFact(fact));
        }

        [Test]
        public void DisabledListener_IgnoresOpen()
        {
            var (state, fact, container, listener, _) = Build();
            Call(listener, "OnDisable");
            container.NotifyOpened();
            Assert.IsFalse(state.GetFact(fact));
        }
    }
}
