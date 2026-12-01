using System.Collections.Generic;
using Game.Core;
using Game.Inventory;
using Game.NPC;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// <see cref="NpcLacksItemFact"/> (spec-pickpocket-npc-lacks-item-fact): the pure rule, the misconfiguration text
    /// shared with Quest Explorer V19, and the unloaded-NPC fallback.
    /// </summary>
    public class NpcLacksItemFactTests
    {
        private readonly List<Object> _created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in _created)
                if (obj != null) Object.DestroyImmediate(obj);
            _created.Clear();
        }

        private T Create<T>() where T : ScriptableObject
        {
            var obj = ScriptableObject.CreateInstance<T>();
            _created.Add(obj);
            return obj;
        }

        [Test]
        public void Rule_LoadedNpcWithoutItem_IsTrue() => Assert.IsTrue(NpcLacksItemFactRules.IsTrue(true, 0));

        [Test]
        public void Rule_LoadedNpcHoldingItem_IsFalse() => Assert.IsFalse(NpcLacksItemFactRules.IsTrue(true, 1));

        [Test]
        public void Rule_NpcNotLoaded_IsFalse() => Assert.IsFalse(NpcLacksItemFactRules.IsTrue(false, 0));

        [Test]
        public void Problem_MissingNpcOrItem_IsReported()
        {
            var npc = Create<NPCEntity>();
            var item = Create<ItemSO>();
            StringAssert.Contains("no NPC", NpcLacksItemFact.Problem(null, item));
            StringAssert.Contains("no item", NpcLacksItemFact.Problem(npc, null));
            Assert.IsNull(NpcLacksItemFact.Problem(npc, item));
        }

        [Test]
        public void Problem_EquipableItem_IsReported()
        {
            var torch = Create<TorchSO>();
            StringAssert.Contains("equipable", NpcLacksItemFact.Problem(Create<NPCEntity>(), torch));
        }

        // ── FirstActiveRegistry (the PersistentID NPC lookup) ─────────────────

        private sealed class Box { public bool Alive = true; }

        [Test]
        public void Registry_FirstRegisteredAnswers_DuplicateReported()
        {
            var registry = new FirstActiveRegistry<string, Box>();
            Box a = new Box(), b = new Box();
            Assert.IsTrue(registry.Add("Ketch", a));
            Assert.IsFalse(registry.Add("Ketch", b)); // duplicate
            Assert.IsTrue(registry.TryGetFirst("Ketch", x => x.Alive, out var first));
            Assert.AreSame(a, first);
        }

        [Test]
        public void Registry_FirstRemoved_NextTakesOver()
        {
            var registry = new FirstActiveRegistry<string, Box>();
            Box oldKetch = new Box(), newKetch = new Box();
            registry.Add("Ketch", oldKetch);
            registry.Add("Ketch", newKetch); // reload: new instance enabled before the old one is disabled
            registry.Remove("Ketch", oldKetch);
            Assert.IsTrue(registry.TryGetFirst("Ketch", x => x.Alive, out var first));
            Assert.AreSame(newKetch, first);
        }

        [Test]
        public void Registry_DeadEntryPruned_LastRemovedIsGone()
        {
            var registry = new FirstActiveRegistry<string, Box>();
            Box a = new Box { Alive = false }, b = new Box();
            registry.Add("Ketch", a);
            registry.Add("Ketch", b);
            Assert.IsTrue(registry.TryGetFirst("Ketch", x => x.Alive, out var first));
            Assert.AreSame(b, first);
            registry.Remove("Ketch", b);
            Assert.IsFalse(registry.TryGetFirst("Ketch", x => x.Alive, out _));
        }

        [Test]
        public void Registry_Clear_ForgetsEverything()
        {
            var registry = new FirstActiveRegistry<string, Box>();
            registry.Add("Ketch", new Box());
            registry.Clear();
            Assert.IsFalse(registry.TryGetFirst("Ketch", x => x.Alive, out _));
        }

        [Test]
        public void IsTrueNow_NpcNotInAnyScene_IsFalse()
        {
            var fact = Create<NpcLacksItemFact>().Init(Create<NPCEntity>(), Create<ItemSO>());
            Assert.IsFalse(fact.IsTrueNow());
        }
    }
}
