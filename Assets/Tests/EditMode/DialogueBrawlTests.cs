using Game.AI;
using Game.Dialogue;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>Edit Mode tests for <see cref="DialogueBrawl"/>: whose signal counts, and when the fight starts.</summary>
    public class DialogueBrawlTests
    {
        private DialogueSignalSO _own, _other;
        private GameObject _npc, _neighbour;

        [SetUp]
        public void SetUp()
        {
            _own = ScriptableObject.CreateInstance<DialogueSignalSO>();
            _other = ScriptableObject.CreateInstance<DialogueSignalSO>();
            _npc = new GameObject("npc");
            _neighbour = new GameObject("npc"); // same name on purpose
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_own);
            Object.DestroyImmediate(_other);
            Object.DestroyImmediate(_npc);
            Object.DestroyImmediate(_neighbour);
        }

        [Test]
        public void Accepts_OwnSignalInOwnConversation_True() =>
            Assert.IsTrue(DialogueBrawl.Accepts(_own, _own, _npc.transform, _npc.transform));

        [Test]
        public void Accepts_OtherSignal_False() =>
            Assert.IsFalse(DialogueBrawl.Accepts(_own, _other, _npc.transform, _npc.transform));

        [Test]
        public void Accepts_NamesakeTalking_False() =>
            Assert.IsFalse(DialogueBrawl.Accepts(_own, _own, _neighbour.transform, _npc.transform));

        [Test]
        public void Accepts_NobodyStaged_False() =>
            Assert.IsFalse(DialogueBrawl.Accepts(_own, _own, null, _npc.transform));

        [Test]
        public void Accepts_NoSignalAssigned_False() =>
            Assert.IsFalse(DialogueBrawl.Accepts(null, null, _npc.transform, _npc.transform));

        [Test]
        public void NextStep_DialogueOpen_Waits() =>
            Assert.AreEqual(DialogueBrawl.Step.Wait, DialogueBrawl.NextStep(dialogueClosed: false, inCombat: false));

        [Test]
        public void NextStep_DialogueOpenDuringAFight_StillWaits() =>
            Assert.AreEqual(DialogueBrawl.Step.Wait, DialogueBrawl.NextStep(dialogueClosed: false, inCombat: true));

        [Test]
        public void NextStep_DialogueClosed_Starts() =>
            Assert.AreEqual(DialogueBrawl.Step.Start, DialogueBrawl.NextStep(dialogueClosed: true, inCombat: false));

        [Test]
        public void NextStep_AlreadyFighting_Drops() =>
            Assert.AreEqual(DialogueBrawl.Step.Drop, DialogueBrawl.NextStep(dialogueClosed: true, inCombat: true));
    }
}
