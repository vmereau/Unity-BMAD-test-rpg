using System.Linq;
using Game.Core;
using Game.Dialogue;
using Game.NPC;
using Game.Player;
using NUnit.Framework;
using UnityEditor;

namespace Tests.EditMode
{
    /// <summary>
    /// spec-arena-fights-5-trainer: the shipped data of the Arena Fighter Jean as trainer. He teaches the Kick (50 g),
    /// Fistfighting Beginner (50 g) and Expert (120 g), and +1 / +5 Strength on the default curve up to 40, only once the
    /// player has won his first arena fight. Before that he only brushes him off. Reads the real assets.
    /// </summary>
    public class ArenaTrainerJeanDataTests
    {
        private const string JEAN = "Assets/_Game/Data/NPCs/Jean/";
        private const string SKILLS = "Assets/_Game/Data/Skills/Combat/";
        private const string WON = "WorldFact_Arena_FirstWin"; // any arena win (spec-arena-fights-6-full-ladder)

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, path);
            return asset;
        }

        private static string[] Names(Fact[] facts) => (facts ?? new Fact[0]).Select(f => f != null ? f.name : "null").ToArray();

        private static TeachChoiceDialogueNode Choice() =>
            Load<TeachChoiceDialogueNode>(JEAN + "Teachings/Train/TeachChoice_Jean_Train.asset");

        [Test]
        public void TrainTopic_OpensOnHisRespect_AndLeadsToTheChoice()
        {
            // One fact, set by each way to earn it: Respect (any win), Beaten (he lost himself) or NoPit (Florian dead, no win).
            var memory = Load<NPCMemoryEntrySO>(JEAN + "Memories/Mem_Jean_Train.asset");
            CollectionAssert.AreEquivalent(new[] { "DialogueFact_Jean_Respect" }, Names(memory.unlockConditions));
            CollectionAssert.IsEmpty(Names(memory.invalidationConditions));

            var start = memory.effects.startdialog;
            Assert.IsNotNull(start);
            Assert.IsNull(start.dialogueFact, "repeatable");
            Assert.AreSame(Choice(), start.nextNode.nextNode, "start → intro → teach choice");
        }

        [Test]
        public void Skills_AreSoldAtTheirPrices()
        {
            var skills = Choice().choices.Where(c => c.teachingType == TeachingType.SkillBased).ToArray();
            Assert.AreEqual(3, skills.Length);
            Assert.AreEqual(50, skills.Single(c => c.skill.name == "Skill_Kick").goldCost);
            Assert.AreEqual(50, skills.Single(c => c.skill.name == "Skill_Fistfighting_Beginner").goldCost);
            Assert.AreEqual(120, skills.Single(c => c.skill.name == "Skill_Fistfighting_Expert").goldCost);

            foreach (var c in skills)
            {
                var skill = Load<Game.Progression.SkillSO>(SKILLS + c.skill.name + ".asset");
                Assert.AreEqual(skill.displayName, c.text, "label is the skill name, no cost");
            }
        }

        [Test]
        public void Strength_PlusOneAndPlusFive_DefaultCurve_CappedAtForty()
        {
            var stats = Choice().choices.Where(c => c.teachingType == TeachingType.StatBased).ToArray();
            CollectionAssert.AreEquivalent(new[] { 1, 5 }, stats.Select(c => c.statPoints).ToArray());
            foreach (var c in stats)
            {
                Assert.AreEqual(StatType.Strength, c.statToUpgrade);
                Assert.AreEqual(40, c.limitStat);
                Assert.IsNull(c.trainingCurveOverride, "default training curve");
                Assert.IsNull(c.skill);
                Assert.AreEqual(0, c.goldCost);
                Assert.AreEqual("+" + c.statPoints + " Strength", c.text);
                Assert.IsNotNull(c.denyNextNode, "capped choice needs an at-cap line");
            }
        }

        [Test]
        public void EveryAnswer_LoopsBackToTheChoice()
        {
            var choice = Choice();
            foreach (var c in choice.choices)
            {
                Assert.IsNotNull(c.confirmNextNode, c.text);
                Assert.AreSame(choice, c.confirmNextNode.nextNode, c.text + " confirm");
                if (c.denyNextNode != null) Assert.AreSame(choice, c.denyNextNode.nextNode, c.text + " deny");
            }
        }

        [Test]
        public void Greetings_BrushOffBeforeTheWin_RespectOnceAfter()
        {
            var greeting = Load<NPCMemoryEntrySO>(JEAN + "Memories/Mem_Jean_Greeting.asset");
            CollectionAssert.IsEmpty(Names(greeting.unlockConditions));
            CollectionAssert.AreEquivalent(new[] { WON, "KilledFact_Silas" }, Names(greeting.invalidationConditions));

            var respect = Load<NPCMemoryEntrySO>(JEAN + "Memories/Mem_Jean_Respect.asset");
            CollectionAssert.AreEquivalent(new[] { WON }, Names(respect.unlockConditions));
            var fact = respect.effects.startdialog.dialogueFact;
            Assert.IsNotNull(fact, "one-shot");
            Assert.AreEqual("Dialogue.Played.Jean_Respect", fact.ToString(), "own save key");
            CollectionAssert.AreEquivalent(new[] { fact.name, "WorldFact_Arena_Won_Jean" }, Names(respect.invalidationConditions));
        }

        [Test]
        public void NoPit_FlorianDeadWithoutAWin_OpensHisTeaching()
        {
            var memory = Load<NPCMemoryEntrySO>(JEAN + "Memories/Mem_Jean_NoPit.asset");
            Assert.That(Names(memory.unlockConditions), Has.Member("KilledFact_Silas"));
            Assert.That(Names(memory.invalidationConditions), Has.Member(WON), "a winner gets his Respect line instead");
            Assert.AreEqual("DialogueFact_Jean_Respect", memory.effects.startdialog.dialogueFact?.name);
        }

        [Test]
        public void Jean_OwnsEveryMemory_AndHasAKilledFact()
        {
            var npc = Load<NPCEntity>(JEAN + "NPC_Jean.asset");
            CollectionAssert.AreEquivalent(new[] { "Mem_Jean_Greeting", "Mem_Jean_Respect", "Mem_Jean_Train", "Mem_Jean_Fight", "Mem_Jean_NotReady",
                    "Mem_Jean_Champion", "Mem_Jean_Beaten", "Mem_Jean_NoPit" },
                npc.memories.Select(m => m.name).ToArray());
            Assert.AreEqual("KilledFact_Jean", new SerializedObject(npc).FindProperty("_killedFact").objectReferenceValue?.name);
        }
    }
}
