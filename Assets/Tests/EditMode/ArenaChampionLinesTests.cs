using System.Linq;
using Game.Core;
using Game.Dialogue;
using Game.NPC;
using NUnit.Framework;
using UnityEditor;

namespace Tests.EditMode
{
    /// <summary>
    /// spec-arena-fights-8-champion-lines: once Cesare is beaten, camp NPCs (Hobb, Aldo, Jean, then Gregor, Cesare and Nando)
    /// have a one-shot topic about the new champion; Nando's depends on whether the player gave him his fee back. Reads the
    /// real assets.
    /// </summary>
    public class ArenaChampionLinesTests
    {
        private const string NPCS = "Assets/_Game/Data/NPCs/";
        private const string WON = "WorldFact_Arena_Won_Cassius";

        // npc folder, topic variant ("" or a suffix), unlock facts besides the win
        private static readonly (string npc, string variant, string[] alsoNeeds)[] Speakers =
        {
            ("TentMate", "", new string[0]), ("Cook", "", new[] { "DialogueFact_Cook_Intro_Done" }),
            ("Jean", "", new[] { "DialogueFact_Jean_Respect" }), ("Gorm", "", new string[0]), ("Cassius", "", new string[0]),
            ("Ebb", "_Repaid", new[] { "DialogueFact_Ebb_Repaid" }), ("Ebb", "_ToldOff", new[] { "DialogueFact_Ebb_ToldOff" }),
        };

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, path);
            return asset;
        }

        private static string[] Names(Fact[] facts) => (facts ?? new Fact[0]).Select(f => f != null ? f.name : "null").ToArray();

        [Test]
        public void AtLeastThreeNpcs_HaveAChampionTopic()
        {
            int speakers = AssetDatabase.FindAssets("t:NPCEntity", new[] { NPCS.TrimEnd('/') })
                .Select(g => AssetDatabase.LoadAssetAtPath<NPCEntity>(AssetDatabase.GUIDToAssetPath(g)))
                .Count(e => e != null && e.memories != null
                    && e.memories.Any(m => m != null && m.name.Contains("_Champion") && Names(m.unlockConditions).Contains(WON)));
            Assert.GreaterOrEqual(speakers, 3, "NPCs with a line about the new champion");
        }

        [Test]
        public void ChampionTopic_UnlocksOnTheWin_AndPlaysOnce()
        {
            foreach (var (npc, variant, alsoNeeds) in Speakers)
            {
                var memory = Load<NPCMemoryEntrySO>(NPCS + $"{npc}/Memories/Mem_{npc}_Champion{variant}.asset");
                CollectionAssert.AreEquivalent(new[] { WON }.Concat(alsoNeeds).ToArray(), Names(memory.unlockConditions), npc);

                var start = memory.effects.startdialog;
                Assert.IsNotNull(start, npc);
                Assert.IsNotNull(start.dialogueFact, npc);
                Assert.AreEqual($"DialogueFact_{npc}_Champion", start.dialogueFact.name, npc);
                CollectionAssert.AreEquivalent(new[] { start.dialogueFact.name }, Names(memory.invalidationConditions), npc);

                var entity = Load<NPCEntity>(NPCS + $"{npc}/NPC_{npc}.asset");
                CollectionAssert.Contains(entity.memories, memory, npc);
            }
        }

        [Test]
        public void ChampionLines_EndAndFollowTheWritingRules()
        {
            foreach (var (npc, variant, _) in Speakers)
            {
                var start = Load<StartDialogueNode>(NPCS + $"{npc}/Dialogues/Champion/Start_{npc}_Champion{variant}.asset");
                AssertWritten(start, npc);
                DialogueNode node = start.nextNode;
                Assert.IsNotNull(node, npc);
                for (int guard = 0; node != null; node = node.nextNode, guard++)
                {
                    Assert.Less(guard, 10, npc + ": chain does not end");
                    Assert.IsInstanceOf<TextDialogueNode>(node, npc);
                    AssertWritten(node, npc);
                }
            }
        }

        [Test]
        public void Ebb_SaysOneOfTwoLines_ByHisFeeAnswer()
        {
            var repaid = Load<NPCMemoryEntrySO>(NPCS + "Ebb/Memories/Mem_Ebb_Champion_Repaid.asset");
            var toldOff = Load<NPCMemoryEntrySO>(NPCS + "Ebb/Memories/Mem_Ebb_Champion_ToldOff.asset");
            // one shared heard-fact: hearing either version closes both
            Assert.AreSame(repaid.effects.startdialog.dialogueFact, toldOff.effects.startdialog.dialogueFact);
            Assert.AreNotEqual(repaid.effects.startdialog.nextNode.text, toldOff.effects.startdialog.nextNode.text);
        }

        private static void AssertWritten(DialogueNode node, string npc)
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(node.text), node.name);
            Assert.LessOrEqual(node.text.Length, 300, node.name);
            StringAssert.DoesNotContain("\u2014", node.text, node.name);
            string id = new SerializedObject(node).FindProperty("_id").stringValue;
            Assert.AreEqual(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(node)), id, npc + ": node id is not its GUID");
        }
    }
}
