using System.Collections.Generic;
using System.Reflection;
using Game.Core;
using Game.Dialogue;
using Game.Inventory;
using Game.UI;
using Game.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tests.EditMode
{
    /// <summary>
    /// Edit Mode tests for <see cref="ChoiceOption.closesDialogue"/> (spec-arena-ready-closes-dialogue): a choice with no
    /// next node closes the conversation once applied (facts, signal) instead of returning to the topic list.
    /// </summary>
    public class DialogueChoiceCloseTests
    {
        private const BindingFlags PRIVATE = BindingFlags.NonPublic | BindingFlags.Instance;
        private static readonly FieldInfo s_instance =
            typeof(WorldStateManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
        private static readonly FieldInfo s_isOpen =
            typeof(DialogueSystem).GetField("<IsOpen>k__BackingField", PRIVATE);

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

        // An open dialogue (IsOpen true, a DialogueUI to close) with a signal channel counting raises.
        private (WorldStateManager state, DialogueSystem dialogue, List<DialogueSignalData> signals) BuildOpen()
        {
            var stateGo = new GameObject("CloseState");
            _cleanup.Add(stateGo);
            var state = stateGo.AddComponent<WorldStateManager>();
            s_instance.SetValue(null, state);

            var player = new GameObject("ClosePlayer");
            _cleanup.Add(player);
            var bag = player.AddComponent<InventorySystem>();
            var dialogue = player.AddComponent<DialogueSystem>();
            typeof(DialogueSystem).GetField("_playerInventory", PRIVATE).SetValue(dialogue, bag);

            var uiGo = new GameObject("CloseDialogueUI");
            _cleanup.Add(uiGo);
            typeof(DialogueSystem).GetField("_dialogueUI", PRIVATE).SetValue(dialogue, uiGo.AddComponent<DialogueUI>());

            var channel = Asset<GameEventSO_DialogueSignal>();
            var signals = new List<DialogueSignalData>();
            channel.AddListener(signals.Add);
            typeof(DialogueSystem).GetField("_onDialogueSignal", PRIVATE).SetValue(dialogue, channel);

            s_isOpen.SetValue(dialogue, true);
            return (state, dialogue, signals);
        }

        [Test]
        public void EndsConversation_OnlyWithTheFlagAndNoNextNode()
        {
            var next = Asset<TextDialogueNode>();
            Assert.IsTrue(new ChoiceOption { closesDialogue = true }.EndsConversation);
            Assert.IsFalse(new ChoiceOption { closesDialogue = false }.EndsConversation);
            Assert.IsFalse(new ChoiceOption { closesDialogue = true, nextNode = next }.EndsConversation,
                "a next node wins over the flag");
        }

        [Test]
        public void CloseChoice_AppliesFactAndSignal_ThenCloses()
        {
            var (state, dialogue, signals) = BuildOpen();
            var fact = Asset<DialogueFact>().Init("test.ready");
            var signal = Asset<DialogueSignalSO>();
            // The fight topic in progress: its played state is recorded before Close() clears the context.
            var topic = Asset<StartDialogueNode>();
            var topicFact = Asset<DialogueFact>().Init("test.fight.topic");
            topic.dialogueFact = topicFact;
            typeof(DialogueSystem).GetField("_currentStartNode", PRIVATE).SetValue(dialogue, topic);

            Assert.IsTrue(dialogue.SelectChoice(new ChoiceOption
            {
                text = "Ready.", closesDialogue = true, dialogueFact = fact, signal = signal
            }));

            Assert.IsTrue(state.IsDialoguePlayed(fact));
            Assert.IsTrue(state.IsDialoguePlayed(topicFact), "the topic is recorded before the close");
            Assert.AreEqual(1, signals.Count);
            Assert.AreSame(signal, signals[0].signal);
            Assert.IsFalse(dialogue.IsOpen, "the conversation closed");
        }

        [Test]
        public void RegularChoice_NoNextNode_StaysOpen()
        {
            var (_, dialogue, _) = BuildOpen();

            Assert.IsTrue(dialogue.SelectChoice(new ChoiceOption { text = "Not yet." }));

            Assert.IsTrue(dialogue.IsOpen, "back to the topic list, still talking");
        }

        [Test]
        public void RefusedCloseChoice_AppliesNothing_StaysOpen()
        {
            var (state, dialogue, signals) = BuildOpen();
            var fact = Asset<DialogueFact>().Init("test.ready");
            var slips = Asset<ItemSO>();
            slips.itemName = "Slips";
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("doesn't have it"));

            Assert.IsFalse(dialogue.SelectChoice(new ChoiceOption
            {
                text = "Ready.", closesDialogue = true, requiredItem = slips, dialogueFact = fact,
                signal = Asset<DialogueSignalSO>()
            }));

            Assert.IsFalse(state.IsDialoguePlayed(fact));
            Assert.AreEqual(0, signals.Count);
            Assert.IsTrue(dialogue.IsOpen);
        }
    }
}
