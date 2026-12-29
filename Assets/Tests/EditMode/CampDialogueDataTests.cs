using System.Linq;
using Game.Core;
using Game.Dialogue;
using Game.NPC;
using Game.Quest;
using Game.World;
using NUnit.Framework;
using UnityEditor;

namespace Tests.EditMode
{
    /// <summary>spec-playtest-2026-12-24-dialogues: the shipped topics, their conditions and the quest that follows them. Reads the real assets.</summary>
    public class CampDialogueDataTests
    {
        private const string DATA = "Assets/_Game/Data/";
        private const string OSGAR = DATA + "NPCs/WarehouseManager/Memories/Mem_WarehouseManager_";

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, path);
            return asset;
        }

        // A fact with no id shares its key with every other one that has none.
        [Test]
        public void DialogueFacts_HaveAnIdOfTheirOwn()
        {
            DialogueFact[] facts = AssetDatabase.FindAssets("t:DialogueFact", new[] { "Assets/_Game" })
                .Select(g => AssetDatabase.LoadAssetAtPath<DialogueFact>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            Assert.IsNotEmpty(facts);
            var blank = UnityEngine.ScriptableObject.CreateInstance<DialogueFact>();
            string empty = blank.ToString();
            UnityEngine.Object.DestroyImmediate(blank);
            CollectionAssert.IsEmpty(facts.Where(f => f.ToString() == empty).Select(f => f.name));
            CollectionAssert.IsEmpty(facts.GroupBy(f => f.ToString()).Where(g => g.Count() > 1).Select(g => g.Key));
        }

        [Test]
        public void WhileTheySpar_EachManHasHisOwnTrainingAnswer()
        {
            SparPair spar = Load<ArenaSparSO>(DATA + "Arena/ArenaSpar_Area1.asset").pairs[0];
            Assert.AreEqual("Start_Ebb_Training", spar.Training(0).name);
            Assert.AreEqual("Start_Gorm_Training", spar.Training(1).name);
            for (int i = 0; i < 2; i++)
            {
                Assert.IsNotNull(spar.Training(i).nextNode, spar.Training(i).name);
                Assert.IsNull(spar.Training(i).dialogueFact, "said every time");
            }
        }

        // Sent by Brossard, the player always gets one answer from Basile, and either one ends the quest's first step.
        [Test]
        public void Osgar_AnswersWhetherHeTrustsThePlayerOrNot()
        {
            var trusted = Load<NPCMemoryEntrySO>(OSGAR + "Cellar.asset");
            var refused = Load<NPCMemoryEntrySO>(OSGAR + "CellarRefused.asset");
            StartDialogueNode key = trusted.effects.startdialog, no = refused.effects.startdialog;
            Assert.AreEqual(key.text, no.text);
            Fact trust = Load<Fact>(DATA + "Facts/DialogueFact_WarehouseManager_Inventory_Clean.asset");
            CollectionAssert.Contains(trusted.unlockConditions, trust);
            CollectionAssert.Contains(refused.invalidationConditions, trust);
            CollectionAssert.Contains(refused.invalidationConditions, no.dialogueFact);

            var quest = Load<QuestSO>(DATA + "Quests/WarehouseCellar/Quest_WarehouseCellar.asset");
            var first = quest.steps[0].parts.Single().fact as CountFact;
            Assert.IsNotNull(first);
            Assert.AreEqual(1, first.Needed);
            // The third answer: the refusal he keeps for a player who lied about the crates.
            var liar = Load<Fact>(DATA + "Facts/DialogueFact_WarehouseManager_Cellar_RefusedLiar.asset");
            CollectionAssert.AreEquivalent(new[] { key.dialogueFact, no.dialogueFact, liar }, first.Facts);
        }

        [Test]
        public void Wilf_IsThreatenedWithTheWarden_OnlyByAMemberOfTheCompany()
        {
            var bunk = Load<ChoiceDialogueNode>(DATA + "NPCs/NightGuard/Dialogues/Bunk/Choice_NightGuard_Bunk.asset");
            ChoiceOption warden = bunk.choices.Single(c => c.nextNode != null && c.nextNode.name == "Text_NightGuard_Bunk_Warden");
            Assert.IsNotNull(warden.requiredMemory);
            CollectionAssert.AreEqual(new[] { "FactionMemberFact_Company" }, warden.requiredMemory.unlockConditions.Select(f => f.name));
            ChoiceOption barn = bunk.choices.Single(c => c.nextNode != null && c.nextNode.name == "Text_NightGuard_Bunk_Barn");
            CollectionAssert.IsEmpty(bunk.choices.Where(c => c != warden && c != barn && c.requiredMemory != null).Select(c => c.text), "the others stay open to everyone");
        }

        // The barn is robbed on the round he skips: a threat only while Tellier still looks for his thief.
        [Test]
        public void Wilf_IsBlackmailedOverTheBarn_WhilePellLooksForHisThief()
        {
            var bunk = Load<ChoiceDialogueNode>(DATA + "NPCs/NightGuard/Dialogues/Bunk/Choice_NightGuard_Bunk.asset");
            ChoiceOption barn = bunk.choices.Single(c => c.nextNode != null && c.nextNode.name == "Text_NightGuard_Bunk_Barn");
            CollectionAssert.AreEqual(new[] { "QuestFact_TitheBarnShortfall_Started" }, barn.requiredMemory.unlockConditions.Select(f => f.name));
            CollectionAssert.AreEquivalent(new[] { "QuestFact_TitheBarnShortfall_Completed", "QuestFact_TitheBarnShortfall_Failed", "KilledFact_FarmReeve" },
                barn.requiredMemory.invalidationConditions.Select(f => f.name));
            Assert.AreEqual("DialogueFact_NightGuard_Bunk_Left", barn.dialogueFact.name);
            CollectionAssert.AreEqual(new[] { "DialogueFact_NightGuard_Bunk_Dealt" }, barn.extraFacts.Select(f => f.name));
        }
    }
}
