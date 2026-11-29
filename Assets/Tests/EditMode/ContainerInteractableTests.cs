using System.Collections.Generic;
using System.Reflection;
using Game.Core;
using Game.Inventory;
using Game.World;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>Edit Mode tests for <see cref="ContainerInteractable"/>: the open request carries the authored take-only flag.</summary>
    public class ContainerInteractableTests
    {
        private readonly List<Object> _cleanup = new List<Object>();
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [TearDown]
        public void Cleanup()
        {
            foreach (var obj in _cleanup) if (obj != null) Object.DestroyImmediate(obj);
            _cleanup.Clear();
        }

        private ContainerOpenRequestData OpenOnce(bool takeOnly)
        {
            var evt = ScriptableObject.CreateInstance<GameEventSO_ContainerOpenRequest>();
            _cleanup.Add(evt);
            var go = new GameObject("ContainerInteractableTest");
            go.SetActive(false);
            _cleanup.Add(go);
            var inventory = go.AddComponent<InventorySystem>();
            var container = go.AddComponent<ContainerInteractable>();
            typeof(ContainerInteractable).GetField("_onContainerOpenRequested", Private).SetValue(container, evt);
            typeof(ContainerInteractable).GetField("_takeOnly", Private).SetValue(container, takeOnly);
            typeof(ContainerInteractable).GetMethod("Awake", Private).Invoke(container, null);

            ContainerOpenRequestData received = default;
            int raised = 0;
            evt.AddListener(data => { received = data; raised++; });
            container.Interact();

            Assert.AreEqual(1, raised);
            Assert.AreSame(inventory, received.containerInventory);
            return received;
        }

        [Test]
        public void Default_RequestsFullTakeAndPut()
        {
            Assert.IsFalse(OpenOnce(false).takeOnly);
        }

        [Test]
        public void TakeOnly_RequestsTakeOnlyWindow()
        {
            Assert.IsTrue(OpenOnce(true).takeOnly);
        }
    }
}
