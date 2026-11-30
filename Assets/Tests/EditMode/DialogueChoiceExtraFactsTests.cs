using System.Collections.Generic;
using System.Reflection;
using Game.Core;
using Game.Dialogue;
using Game.Inventory;
using Game.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tests.EditMode
{
    /// <summary>
    /// Edit Mode tests for <see cref="ChoiceOption.extraFacts"/>: recorded with the choice's dialogueFact when
    /// <see cref="DialogueSystem.SelectChoice"/> applies it, empty slots skipped, nothing recorded on a refused choice.
    /// </summary>
    public class DialogueChoiceExtraFactsTests
    {
        private const BindingFlags PRIVATE = BindingFlags.NonPublic | BindingFlags.Instance;
        private static readonly FieldInfo s_instance =
            typeof(WorldStateManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);

        private readonly List<Object> _cleanup = new List<Object>();

        private T Asset<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _cleanup.Add(asset);
            return asset;
        }

        [TearDown]
        public void Cleanup()
        {
            s_instance.SetValue(null, null);
            foreach (var obj in _cleanup) if (obj != null) Object.DestroyImmediate(obj);
            _cleanup.Clear();
        }

        private (WorldStateManager state, DialogueSystem dialogue) Build()
        {
            var stateGo = new GameObject("ExtraFactsState");
            _cleanup.Add(stateGo);
            var state = stateGo.AddComponent<WorldStateManager>();
            s_instance.SetValue(null, state);

            var player = new GameObject("ExtraFactsPlayer");
            _cleanup.Add(player);
            var bag = player.AddComponent<InventorySystem>();
            var dialogue = player.AddComponent<DialogueSystem>();
            typeof(DialogueSystem).GetField("_playerInventory", PRIVATE).SetValue(dialogue, bag);
            return (state, dialogue);
        }

        [Test]
        public void SelectChoice_RecordsDialogueFactAndExtraFacts()
        {
            var (state, dialogue) = Build();
            var accepted = Asset<DialogueFact>().Init("test.run.accepted");
            var named = Asset<DialogueFact>().Init("test.ketch.named");

            Assert.IsTrue(dialogue.SelectChoice(new ChoiceOption
            {
                text = "I'll carry it.", dialogueFact = accepted, extraFacts = new[] { named }
            }));

            Assert.IsTrue(state.IsDialoguePlayed(accepted));
            Assert.IsTrue(state.IsDialoguePlayed(named));
        }

        [Test]
        public void SelectChoice_EmptySlot_SkippedWithWarning()
        {
            var (state, dialogue) = Build();
            var named = Asset<DialogueFact>().Init("test.ketch.named");
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("empty extra fact slot"));

            Assert.IsTrue(dialogue.SelectChoice(new ChoiceOption { text = "Yes", extraFacts = new[] { null, named } }));

            Assert.IsTrue(state.IsDialoguePlayed(named), "the slot after the empty one still counts");
        }

        [Test]
        public void SelectChoice_RepeatedFacts_WrittenOnce()
        {
            var (state, dialogue) = Build();
            var played = Asset<GameEventSO_DialogueFact>();
            typeof(WorldStateManager).GetField("_onDialoguePlayed", PRIVATE).SetValue(state, played);
            int writes = 0;
            played.AddListener(_ => writes++);
            var accepted = Asset<DialogueFact>().Init("test.run.accepted");
            var named = Asset<DialogueFact>().Init("test.ketch.named");

            Assert.IsTrue(dialogue.SelectChoice(new ChoiceOption
            {
                text = "I'll carry it.", dialogueFact = accepted, extraFacts = new[] { accepted, named, named }
            }));

            Assert.AreEqual(2, writes, "each fact is written once: a repeat would pay a dialogue reward again");
            Assert.IsTrue(state.IsDialoguePlayed(named));
        }

        [Test]
        public void SelectChoice_NoExtraFacts_BehavesAsBefore()
        {
            var (state, dialogue) = Build();
            var fact = Asset<DialogueFact>().Init("test.plain");

            Assert.IsTrue(dialogue.SelectChoice(new ChoiceOption { text = "Yes", dialogueFact = fact, extraFacts = null }));

            Assert.IsTrue(state.IsDialoguePlayed(fact));
        }

        [Test]
        public void RefusedChoice_RecordsNothing()
        {
            var (state, dialogue) = Build();
            var accepted = Asset<DialogueFact>().Init("test.run.accepted");
            var named = Asset<DialogueFact>().Init("test.ketch.named");
            var slips = Asset<ItemSO>();
            slips.itemName = "Slips";
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("doesn't have it"));

            Assert.IsFalse(dialogue.SelectChoice(new ChoiceOption
            {
                text = "Here", requiredItem = slips, dialogueFact = accepted, extraFacts = new[] { named }
            }));

            Assert.IsFalse(state.IsDialoguePlayed(accepted));
            Assert.IsFalse(state.IsDialoguePlayed(named));
        }
    }
}
