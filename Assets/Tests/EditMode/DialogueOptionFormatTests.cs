using System.Collections.Generic;
using Game.Dialogue;
using Game.Progression;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>Edit Mode tests for <see cref="DialogueOptionFormat"/> and <see cref="ChoiceDialogueNode.ChoiceSeenId"/>.</summary>
    public class DialogueOptionFormatTests
    {
        private readonly List<Object> _created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in _created)
                if (obj != null) Object.DestroyImmediate(obj);
            _created.Clear();
        }

        private T Node<T>(DialogueNode next = null) where T : DialogueNode
        {
            var node = ScriptableObject.CreateInstance<T>();
            node.nextNode = next;
            _created.Add(node);
            return node;
        }

        // ── Classify ──────────────────────────────────────────────────────────

        [Test]
        public void Classify_ChainToShop_IsTrade()
        {
            var start = Node<StartDialogueNode>(Node<TextDialogueNode>(Node<ShopDialogueNode>()));
            Assert.That(DialogueOptionFormat.Classify(start), Is.EqualTo(DialogueOptionTag.Trade));
        }

        [Test]
        public void Classify_ChainToTeach_IsTeach()
        {
            var start = Node<StartDialogueNode>(Node<TeachChoiceDialogueNode>());
            Assert.That(DialogueOptionFormat.Classify(start), Is.EqualTo(DialogueOptionTag.Teach));
        }

        [Test]
        public void Classify_StopsAtChoiceNode()
        {
            var start = Node<StartDialogueNode>(Node<ChoiceDialogueNode>(Node<ShopDialogueNode>()));
            Assert.That(DialogueOptionFormat.Classify(start), Is.EqualTo(DialogueOptionTag.None));
        }

        [Test]
        public void Classify_PlainChainAndNull_AreNone()
        {
            Assert.That(DialogueOptionFormat.Classify(Node<StartDialogueNode>(Node<TextDialogueNode>())), Is.EqualTo(DialogueOptionTag.None));
            Assert.That(DialogueOptionFormat.Classify(null), Is.EqualTo(DialogueOptionTag.None));
        }

        [Test]
        public void Classify_Loop_Terminates()
        {
            var a = Node<TextDialogueNode>();
            var b = Node<TextDialogueNode>(a);
            a.nextNode = b;
            Assert.That(DialogueOptionFormat.Classify(a), Is.EqualTo(DialogueOptionTag.None));
        }

        [Test]
        public void Classify_ShopPastStepLimit_IsNone()
        {
            DialogueNode node = Node<ShopDialogueNode>();
            for (int i = 0; i < DialogueOptionFormat.MAX_CLASSIFY_STEPS; i++)
                node = Node<TextDialogueNode>(node);
            Assert.That(DialogueOptionFormat.Classify(node), Is.EqualTo(DialogueOptionTag.None));
        }

        // ── Label / key / tag / state (Slate & Bone rows) ────────────────────

        [Test]
        public void Label_EscapesText_NoKeyNoTag()
        {
            Assert.That(DialogueOptionFormat.Label("Show me <b>wares</b>"), Is.EqualTo("<noparse>Show me <b>wares</b></noparse>"));
        }

        [Test]
        public void Label_RichSuffix_AppendedUnescaped()
        {
            string label = DialogueOptionFormat.Label("Train", " (<color=#D4887E>5g</color>)");
            Assert.That(label, Is.EqualTo("<noparse>Train</noparse> (<color=#D4887E>5g</color>)"));
        }

        [Test]
        public void Label_Null_IsEmptyNoparse()
        {
            Assert.That(DialogueOptionFormat.Label(null), Is.EqualTo("<noparse></noparse>"));
        }

        [TestCase(1, "1")]
        [TestCase(9, "9")]
        [TestCase(10, "0")]
        [TestCase(11, null)]
        [TestCase(0, null)]
        public void KeyLabel_KeysOneToNineThenZero_NoneAfter(int slot, string expected)
        {
            Assert.That(DialogueOptionFormat.KeyLabel(slot), Is.EqualTo(expected));
        }

        [Test]
        public void TagText_TradeTeach_NoneIsNull()
        {
            Assert.That(DialogueOptionFormat.TagText(DialogueOptionTag.Trade), Is.EqualTo("Trade"));
            Assert.That(DialogueOptionFormat.TagText(DialogueOptionTag.Teach), Is.EqualTo("Teach"));
            Assert.That(DialogueOptionFormat.TagText(DialogueOptionTag.None), Is.Null);
        }

        [TestCase(false, true, DialogueOptionState.Normal)]
        [TestCase(true, true, DialogueOptionState.Asked)]
        [TestCase(false, false, DialogueOptionState.Unavailable)]
        [TestCase(true, false, DialogueOptionState.Unavailable)]
        public void State_UnpickableWinsOverSeen(bool seen, bool pickable, DialogueOptionState expected)
        {
            Assert.That(DialogueOptionFormat.State(seen, pickable), Is.EqualTo(expected));
        }

        [Test]
        public void ShortfallHex_IsSlateDanger()
        {
            Assert.That(DialogueOptionFormat.ShortfallHex, Is.EqualTo("D4887E"));
            Assert.That(DialogueOptionFormat.GoldCostLabel(10, false), Is.EqualTo(" (<color=#D4887E>10g</color>)"));
        }

        // ── CostLabel ─────────────────────────────────────────────────────────

        [Test]
        public void CostLabel_OnlyShortGoldIsRed()
        {
            Assert.That(DialogueOptionFormat.CostLabel(new TeachChoiceOption(), TeachQuote.Stat(10, false, 10, 50), TeachCostShortfall.Gold),
                Is.EqualTo(" (10 LP, <color=#D4887E>50g</color>)"));
        }

        [Test]
        public void CostLabel_Affordable_HasNoColour()
        {
            Assert.That(DialogueOptionFormat.CostLabel(new TeachChoiceOption(), TeachQuote.Stat(2, false, 2, 0), TeachCostShortfall.None), Is.EqualTo(" (2 LP)"));
        }

        [Test]
        public void CostLabel_AtCap_IsEmpty() =>
            Assert.That(DialogueOptionFormat.CostLabel(new TeachChoiceOption(), TeachQuote.AtCap, TeachCostShortfall.None), Is.Empty);

        [Test]
        public void CostLabel_CutShortByTheCap_SaysWhatIsSold() =>
            Assert.That(DialogueOptionFormat.CostLabel(new TeachChoiceOption(), TeachQuote.Stat(3, true, 6, 75), TeachCostShortfall.Gold),
                Is.EqualTo(" (only +3, 6 LP, <color=#D4887E>75g</color>)"));

        // ── OrderUnseenFirst ──────────────────────────────────────────────────

        [Test]
        public void OrderUnseenFirst_IsStablePartition()
        {
            var items = new[] { "a*", "b", "c*", "d" };
            var ordered = DialogueOptionFormat.OrderUnseenFirst(items, s => s.EndsWith("*"));
            Assert.That(ordered, Is.EqualTo(new[] { "b", "d", "a*", "c*" }));
        }

        [Test]
        public void OrderUnseenFirst_Null_IsEmpty()
        {
            Assert.That(DialogueOptionFormat.OrderUnseenFirst<string>(null, _ => false), Is.Empty);
        }

        // ── ChoiceSeenId ──────────────────────────────────────────────────────

        [Test]
        public void ChoiceSeenId_NoNodeId_IsEmpty()
        {
            var node = Node<ChoiceDialogueNode>();
            var choice = new ChoiceOption();
            node.choices = new[] { choice };
            // A CreateInstance node is not an asset: its id is never synced.
            Assert.That(node.ChoiceSeenId(choice), Is.Empty);
        }

        [Test]
        public void ChoiceSeenId_IsNodeIdDotIndex_EmptyForForeignChoice()
        {
            var node = Node<ChoiceDialogueNode>();
            var first = new ChoiceOption();
            var second = new ChoiceOption();
            node.choices = new[] { first, second };
            var so = new UnityEditor.SerializedObject(node);
            so.FindProperty("_id").stringValue = "abc";
            so.ApplyModifiedPropertiesWithoutUndo();

            Assert.That(node.ChoiceSeenId(second), Is.EqualTo("abc.1"));
            Assert.That(node.ChoiceSeenId(new ChoiceOption()), Is.Empty);
        }
    }
}
