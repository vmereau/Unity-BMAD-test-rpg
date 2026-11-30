using System.Collections.Generic;
using System.Reflection;
using Game.Core;
using Game.World;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// Edit Mode tests for <see cref="RestrictedArea"/>'s legal window through <see cref="RestrictedArea.IsRestrictedNow"/>
    /// with a real <see cref="WorldStateManager"/> (no clock = always inside the hours, so only the window decides).
    /// </summary>
    public class RestrictedAreaLegalWindowTests
    {
        private readonly List<Object> _cleanup = new List<Object>();
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly FieldInfo s_instance =
            typeof(WorldStateManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);

        private static void Set(object target, string name, object value) =>
            target.GetType().GetField(name, Private).SetValue(target, value);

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

        [TearDown]
        public void Cleanup()
        {
            s_instance.SetValue(null, null);
            foreach (var obj in _cleanup) if (obj != null) Object.DestroyImmediate(obj);
            _cleanup.Clear();
        }

        private (WorldStateManager state, RestrictedArea area, WorldFact accepted, WorldFact reported) Build()
        {
            var state = Go("State").AddComponent<WorldStateManager>();
            s_instance.SetValue(null, state);
            Set(state, "_onFactChanged", Asset<GameEventSO_Fact>());
            var accepted = Asset<WorldFact>().Init("test.run.accepted");
            var reported = Asset<WorldFact>().Init("test.reported");
            var area = Go("RA_Test").AddComponent<RestrictedArea>();
            Set(area, "_legalWhile", new Fact[] { accepted });
            Set(area, "_legalUntil", new Fact[] { reported });
            return (state, area, accepted, reported);
        }

        [Test]
        public void WindowOpensOnLegalWhile_ClosesOnLegalUntil()
        {
            var (state, area, accepted, reported) = Build();
            Assert.IsTrue(area.IsRestrictedNow, "before the run: trespass");
            state.SetWorldEvent(accepted, true);
            Assert.IsFalse(area.IsRestrictedNow, "run accepted: the player may be there");
            state.SetWorldEvent(reported, true);
            Assert.IsTrue(area.IsRestrictedNow, "sided with the Company: trespass again");
        }

        [Test]
        public void NoWindow_BehavesAsBefore()
        {
            var (_, area, _, _) = Build();
            Set(area, "_legalWhile", new Fact[0]);
            Set(area, "_legalUntil", new Fact[0]);
            Assert.IsTrue(area.IsRestrictedNow);
        }

        [Test]
        public void EmptySlot_KeepsTheWindowClosed()
        {
            var (state, area, accepted, _) = Build();
            Set(area, "_legalWhile", new Fact[] { accepted, null });
            state.SetWorldEvent(accepted, true);
            Assert.IsTrue(area.IsRestrictedNow);
        }

        [Test]
        public void WithoutWorldState_StaysRestricted()
        {
            var (_, area, _, _) = Build();
            s_instance.SetValue(null, null);
            Assert.IsTrue(area.IsRestrictedNow);
        }
    }
}
