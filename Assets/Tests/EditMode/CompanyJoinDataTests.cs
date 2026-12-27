using System.Linq;
using Game.Core;
using Game.Dialogue;
using Game.Factions;
using Game.Inventory;
using Game.NPC;
using Game.Progression;
using Game.Quest;
using NUnit.Framework;
using UnityEditor;

namespace Tests.EditMode
{
    /// <summary>
    /// The shipped Company join content (spec-faction-7-join-the-company): the Company's faction data, Brossard's audience
    /// gate and its join choice, the tagged quest and the entry armor reward. Asset-level: reads the real assets.
    /// </summary>
    public class CompanyJoinDataTests
    {
        private const string COMPANY = "Assets/_Game/Data/Factions/Faction_Company.asset";
        private const string WARDEN = "Assets/_Game/Data/NPCs/Warden/";
        private const string AUDIENCE_MEMORY = WARDEN + "Memories/Mem_Warden_Audience.asset";
        private const string AUDIENCE_START = WARDEN + "Dialogues/Audience/Start_Warden_Audience.asset";
        private const string AUDIENCE_CHOICE = WARDEN + "Dialogues/Audience/Choice_Warden_Audience.asset";
        private const string QUEST = "Assets/_Game/Data/Quests/CompanyAudience/Quest_CompanyAudience.asset";
        private const string REWARD = "Assets/_Game/Data/Rewards/PlayerReward_CompanyAudience_Completed.asset";
        private const string ARMOR = "Assets/_Game/Data/Items/Armor_CompanyGrunt.asset";
        private const string HEARD = "Assets/_Game/Data/Facts/DialogueFact_Warden_Audience_Heard.asset";
        private const string JOINED = "Assets/_Game/Data/Facts/DialogueFact_Warden_Audience_Joined.asset";

        private static readonly string[] s_gateQuests = { "ManagersBottle", "WarehouseInventory", "WarehouseCellar", "TitheBarnShortfall" };

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, path);
            return asset;
        }

        [Test]
        public void Company_KnownFromStart_RunnerWithArmor_VossAuthority()
        {
            var company = Load<FactionSO>(COMPANY);
            Assert.IsTrue(company.KnownFromStart);
            var runner = company.FirstRootRank;
            Assert.IsNotNull(runner);
            Assert.AreEqual("runner", runner.rankId);
            Assert.AreEqual("Runner", runner.title);
            Assert.AreEqual(1, company.Ranks.Count, "no rank above Runner in story 7");
            CollectionAssert.AreEqual(new[] { Load<ItemSO>(ARMOR) }, runner.armor);
            Assert.AreEqual("NPC_Warden", company.AuthorityNpc != null ? company.AuthorityNpc.name : null);
            Assert.AreEqual(50, company.FineFor(1));
            Assert.IsNull(company.Emblem, "no emblem art yet: the well stays empty");
        }

        [Test]
        public void Company_Lore_TwoOpen_RunnersOnJoin()
        {
            var lore = Load<FactionSO>(COMPANY).Lore;
            Assert.AreEqual(3, lore.Count);
            Assert.IsNull(lore[0].unlockFact);
            Assert.IsNull(lore[1].unlockFact);
            Assert.AreEqual("Runners", lore[2].title);
            Assert.AreSame(Load<DialogueFact>(JOINED), lore[2].unlockFact, "a stored fact, never a faction fact");
        }

        [Test]
        public void AudienceMemory_GatedOnTheFourQuests_ClosedOnJoinOrClosedChain()
        {
            var memory = Load<NPCMemoryEntrySO>(AUDIENCE_MEMORY);
            var gate = memory.unlockConditions.Cast<QuestFact>().ToList();
            CollectionAssert.AreEquivalent(s_gateQuests, gate.Select(f => f.Quest.questId));
            Assert.IsTrue(gate.All(f => f.QuestState == QuestState.IsCompleted));

            var quest = Load<QuestSO>(QUEST);
            Assert.That(memory.invalidationConditions, Has.Member(Load<DialogueFact>(JOINED)));
            Assert.IsTrue(memory.invalidationConditions.OfType<QuestFact>()
                .Any(f => f.Quest == quest && f.QuestState == QuestState.IsFailed), "V29: closed chain hides the offer");

            var start = Load<StartDialogueNode>(AUDIENCE_START);
            Assert.AreSame(start, memory.effects.startdialog);
            Assert.IsNull(start.dialogueFact, "the audience is repeatable");
            Assert.AreEqual(ShunnedAccess.Hidden, start.shunnedAccess, "hidden while shunned: the fine comes first");
        }

        [TestCase("Assets/_Game/Data/NPCs/FarmReeve/Memories/Mem_FarmReeve_AudiencePointer.asset")]
        [TestCase("Assets/_Game/Data/NPCs/WarehouseManager/Memories/Mem_WarehouseManager_AudiencePointer.asset")]
        public void PointerMemory_SameGate_OneShot_ClosedOnHeardOrFailed(string path)
        {
            var pointer = Load<NPCMemoryEntrySO>(path);
            var audience = Load<NPCMemoryEntrySO>(AUDIENCE_MEMORY);
            CollectionAssert.AreEquivalent(audience.unlockConditions, pointer.unlockConditions);

            var start = pointer.effects.startdialog;
            Assert.IsNotNull(start.dialogueFact, "one-shot");
            Assert.That(pointer.invalidationConditions, Has.Member(start.dialogueFact));
            Assert.That(pointer.invalidationConditions, Has.Member(Load<DialogueFact>(HEARD)));
            var quest = Load<QuestSO>(QUEST);
            Assert.IsTrue(pointer.invalidationConditions.OfType<QuestFact>()
                .Any(f => f.Quest == quest && f.QuestState == QuestState.IsFailed), "never sends the player to a dead Warden");
        }

        // spec-faction-9-close-slice-1: a failed gate quest fails the audience, and Brossard says so once.
        [Test]
        public void Quest_FailsWhenAGateQuestFails()
        {
            var quest = Load<QuestSO>(QUEST);
            foreach (var id in s_gateQuests)
                Assert.IsTrue(quest.failedParts.Any(p => p.fact is QuestFact f && f.Quest != null && f.Quest.questId == id &&
                    f.QuestState == QuestState.IsFailed && !string.IsNullOrEmpty(p.entry)), id);
        }

        [Test]
        public void AudienceClosed_OneShotVossLine_OnAFailedAudience_NeverForACarrier()
        {
            var memory = Load<NPCMemoryEntrySO>(WARDEN + "Memories/Mem_Warden_AudienceClosed.asset");
            var start = memory.effects.startdialog;
            Assert.IsNotNull(start);
            Assert.IsNotNull(start.dialogueFact, "one-shot");
            Assert.IsNotEmpty(start.Id);
            Assert.IsInstanceOf<TextDialogueNode>(start.nextNode);
            Assert.IsNull(start.nextNode.nextNode);
            Assert.IsNotEmpty(start.nextNode.Id);
            Assert.IsFalse(start.nextNode.text.Contains("—"), "no em-dash in dialogue");
            Assert.LessOrEqual(start.nextNode.text.Length, 300, "fits one node");

            var unlock = memory.unlockConditions.Single() as QuestFact;
            Assert.IsNotNull(unlock);
            Assert.AreSame(Load<QuestSO>(QUEST), unlock.Quest);
            Assert.AreEqual(QuestState.IsFailed, unlock.QuestState);
            Assert.That(memory.invalidationConditions, Has.Member(start.dialogueFact));
            Assert.That(memory.invalidationConditions,
                Has.Member(Load<DialogueFact>("Assets/_Game/Data/Facts/DialogueFact_StashOwner_Ledger_Joined.asset")));
            Assert.That(Load<NPCEntity>(WARDEN + "NPC_Warden.asset").memories, Has.Member(memory));
        }

        [Test]
        public void AudienceChoice_AcceptJoinsTheCompany_BackOutOnlyHears()
        {
            var choices = Load<ChoiceDialogueNode>(AUDIENCE_CHOICE).choices;
            var heard = Load<DialogueFact>(HEARD);
            var joined = Load<DialogueFact>(JOINED);
            Assert.AreEqual(2, choices.Length);

            var accept = choices[0];
            Assert.AreSame(heard, accept.dialogueFact, "start fact first: the quest starts before it completes");
            CollectionAssert.AreEqual(new[] { joined }, accept.extraFacts);
            Assert.AreEqual(1, accept.factionActs.Length);
            Assert.AreEqual(FactionActKind.Join, accept.factionActs[0].kind);
            Assert.AreSame(Load<FactionSO>(COMPANY), accept.factionActs[0].faction);
            Assert.IsNull(FactionAct.Problem(accept.factionActs[0],
                Load<FactionCatalogSO>("Assets/_Game/Data/Factions/FactionCatalog.asset")), "V28-clean act");

            var backOut = choices[1];
            Assert.AreSame(heard, backOut.dialogueFact);
            Assert.IsEmpty(backOut.extraFacts);
            Assert.IsEmpty(backOut.factionActs);
        }

        [Test]
        public void Quest_TaggedJoinChain_RewardGivesTheArmor()
        {
            var quest = Load<QuestSO>(QUEST);
            Assert.AreEqual("CompanyAudience", quest.questId);
            Assert.AreSame(Load<FactionSO>(COMPANY), quest.joinChainOf);
            Assert.IsNotEmpty(quest.joinChainClosedEntry);
            Assert.AreSame(Load<DialogueFact>(HEARD), quest.startPart.fact);
            Assert.AreSame(Load<DialogueFact>(JOINED), quest.completedParts.Single().fact);

            var reward = Load<PlayerRewardSO>(REWARD);
            Assert.AreEqual(RewardFactType.Quest, reward.FactType);
            Assert.AreSame(quest, reward.QuestFact.Quest);
            Assert.AreEqual(QuestState.IsCompleted, reward.QuestFact.QuestState);
            Assert.AreSame(Load<ItemSO>(ARMOR), reward.ItemRewards.Single().item);
            Assert.IsEmpty(reward.FactionActs, "the join is on the choice, not the reward");
        }
    }
}
