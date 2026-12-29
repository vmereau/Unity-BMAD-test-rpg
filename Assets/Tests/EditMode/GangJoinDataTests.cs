using System.IO;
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
    /// The shipped gang join content (spec-faction-8-join-the-crew): Rocco's Crew faction data and reveal beats, the
    /// Company / gang exclusive pair, Rocco's ledger and its tagged quest, Ketch's pointer, Rocco's fine topic and the
    /// CompanyPaper migration (Company membership closes every gang offer). Asset-level: reads the real assets.
    /// </summary>
    public class GangJoinDataTests
    {
        private const string DATA = "Assets/_Game/Data/";
        private const string GANG = DATA + "Factions/Faction_Gang.asset";
        private const string COMPANY = DATA + "Factions/Faction_Company.asset";
        private const string CATALOG = DATA + "Factions/FactionCatalog.asset";
        private const string BRANN = DATA + "NPCs/StashOwner/";
        private const string LEDGER_MEMORY = BRANN + "Memories/Mem_StashOwner_Ledger.asset";
        private const string LEDGER_START = BRANN + "Dialogues/Ledger/Start_StashOwner_Ledger.asset";
        private const string LEDGER_CHOICE = BRANN + "Dialogues/Ledger/Choice_StashOwner_Ledger.asset";
        private const string FINE_MEMORY = BRANN + "Memories/Mem_StashOwner_Fine.asset";
        private const string POINTER = DATA + "NPCs/GangDoorman/Memories/Mem_GangDoorman_LedgerPointer.asset";
        private const string QUEST = DATA + "Quests/CrewLedger/Quest_CrewLedger.asset";
        private const string REWARD = DATA + "Rewards/PlayerReward_CrewLedger_Completed.asset";
        private const string ARMOR = DATA + "Items/Armor_GangLeathers.asset";
        private const string HEARD = DATA + "Facts/DialogueFact_StashOwner_Ledger_Heard.asset";
        private const string JOINED = DATA + "Facts/DialogueFact_StashOwner_Ledger_Joined.asset";
        private const string REFUSED = DATA + "Facts/DialogueFact_StashOwner_Smuggling_Refused.asset";
        private const string COMPANY_MEMBER = DATA + "Facts/Factions/FactionMemberFact_Company.asset";
        private const string GANG_MEMBER = DATA + "Facts/Factions/FactionMemberFact_Gang.asset";
        private const string AUDIENCE_JOINED = DATA + "Facts/DialogueFact_Warden_Audience_Joined.asset";

        private static readonly string[] s_gateQuests = { "CompanyPaper", "GatePayment", "GangNightRun" };

        private static readonly string[] s_revealFacts =
        {
            "DialogueFact_StashOwner_Paper_Accepted", "QuestFact_SmugglersTunnel_Started",
            "WorldFact_GangStash_TallyTaken", "WorldFact_Smuggling_DockTallyTaken"
        };

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, path);
            return asset;
        }

        [Test]
        public void Gang_HiddenUntilRevealed_CarrierWithArmor_BrannAuthority()
        {
            var gang = Load<FactionSO>(GANG);
            Assert.AreEqual("gang", gang.FactionId);
            Assert.AreEqual("Rocco's Crew", gang.factionName);
            Assert.IsFalse(gang.KnownFromStart);
            CollectionAssert.AreEquivalent(s_revealFacts, gang.RevealFacts.Select(f => f.name));
            Assert.AreEqual(FactionStanding.Neutral, gang.InitialStanding);

            Assert.AreEqual(1, gang.Ranks.Count, "no rank above Carrier in story 8");
            var carrier = gang.FirstRootRank;
            Assert.AreEqual("carrier", carrier.rankId);
            Assert.AreEqual("Carrier", carrier.title);
            CollectionAssert.AreEqual(new[] { Load<ItemSO>(ARMOR) }, carrier.armor);

            Assert.AreEqual("NPC_StashOwner", gang.AuthorityNpc != null ? gang.AuthorityNpc.name : null);
            Assert.AreEqual(40, gang.FineFor(1));
            Assert.AreEqual(60, gang.FineFor(2));
            Assert.IsNotNull(gang.BrushOffBarks);
            Assert.IsNull(gang.Emblem, "no emblem art yet");
        }

        [Test]
        public void Gang_Lore_TwoOpen_CarriersOnJoin()
        {
            var lore = Load<FactionSO>(GANG).Lore;
            Assert.AreEqual(3, lore.Count);
            Assert.IsNull(lore[0].unlockFact);
            Assert.IsNull(lore[1].unlockFact);
            Assert.AreEqual("Carriers", lore[2].title);
            Assert.AreSame(Load<DialogueFact>(JOINED), lore[2].unlockFact, "a stored fact, never a faction fact");
        }

        [Test]
        public void Catalog_ListsGang_ExclusiveWithCompany_NoShunning()
        {
            var catalog = Load<FactionCatalogSO>(CATALOG);
            var gang = Load<FactionSO>(GANG);
            var company = Load<FactionSO>(COMPANY);
            Assert.That(catalog.Factions, Has.Member(gang));
            Assert.IsTrue(catalog.IsExclusive(company, gang, _ => false));
            Assert.IsTrue(catalog.IsExclusive(gang, company, _ => false));
            Assert.IsFalse(catalog.Shuns(company, gang, _ => false));
            Assert.IsFalse(catalog.Shuns(gang, company, _ => false));
            Assert.IsFalse(catalog.AreHostile(company, gang, _ => false));
        }

        [TestCase(BRANN + "NPC_StashOwner.asset")]
        [TestCase(DATA + "NPCs/GangDoorman/NPC_GangDoorman.asset")]
        public void GangNpcs_ServeAndFightForTheGang(string path)
        {
            // spec-faction-9-close-slice-1: the combat faction drives the tier, so a Carrier gets Friendly gang NPCs.
            var npc = Load<NPCEntity>(path);
            Assert.AreSame(Load<FactionSO>(GANG), npc.ServiceFaction);
            Assert.AreSame(Load<FactionSO>(GANG), npc.Faction);
        }

        [Test]
        public void GangCombatLists_MirrorTheWorkers()
        {
            var gang = Load<FactionSO>(GANG);
            var bandits = Load<FactionSO>(DATA + "Factions/Faction_Bandits.asset");
            var monsters = Load<FactionSO>(DATA + "Factions/Faction_Monsters.asset");
            var company = Load<FactionSO>(COMPANY);
            Assert.IsTrue(gang.IsHostileTo(bandits) && gang.IsHostileTo(monsters));
            Assert.IsTrue(bandits.IsHostileTo(gang) && monsters.IsHostileTo(gang));
            Assert.IsFalse(gang.IsHostileTo(company) || company.IsHostileTo(gang));
        }

        [Test]
        public void LedgerMemory_GatedOnTheChain_ClosedOnJoinOrFailed()
        {
            var memory = Load<NPCMemoryEntrySO>(LEDGER_MEMORY);
            var gate = memory.unlockConditions.Cast<QuestFact>().ToList();
            CollectionAssert.AreEquivalent(s_gateQuests, gate.Select(f => f.Quest.questId));
            Assert.IsTrue(gate.All(f => f.QuestState == QuestState.IsCompleted));

            var quest = Load<QuestSO>(QUEST);
            Assert.That(memory.invalidationConditions, Has.Member(Load<DialogueFact>(JOINED)));
            Assert.IsTrue(memory.invalidationConditions.OfType<QuestFact>()
                .Any(f => f.Quest == quest && f.QuestState == QuestState.IsFailed), "closed chain / Brann dead / betrayal");

            var start = Load<StartDialogueNode>(LEDGER_START);
            Assert.AreSame(start, memory.effects.startdialog);
            Assert.IsNull(start.dialogueFact, "the ledger offer is repeatable");
            Assert.AreEqual(ShunnedAccess.Hidden, start.shunnedAccess, "hidden while shunned: the fine comes first");
        }

        [Test]
        public void LedgerChoice_AcceptJoinsTheGang_BackOutOnlyHears()
        {
            var choices = Load<ChoiceDialogueNode>(LEDGER_CHOICE).choices;
            var heard = Load<DialogueFact>(HEARD);
            Assert.AreEqual(2, choices.Length);

            var accept = choices[0];
            Assert.AreSame(heard, accept.dialogueFact, "start fact first: the quest starts before it completes");
            CollectionAssert.AreEqual(new[] { Load<DialogueFact>(JOINED) }, accept.extraFacts);
            Assert.AreEqual(1, accept.factionActs.Length);
            Assert.AreEqual(FactionActKind.Join, accept.factionActs[0].kind);
            Assert.AreSame(Load<FactionSO>(GANG), accept.factionActs[0].faction);
            Assert.IsNull(FactionAct.Problem(accept.factionActs[0], Load<FactionCatalogSO>(CATALOG)), "V28-clean act");

            var backOut = choices[1];
            Assert.AreSame(heard, backOut.dialogueFact);
            Assert.IsEmpty(backOut.extraFacts);
            Assert.IsEmpty(backOut.factionActs);
        }

        [Test]
        public void Quest_TaggedJoinChain_FailsOnBrannOrBetrayal_RewardGivesTheArmor()
        {
            var quest = Load<QuestSO>(QUEST);
            Assert.AreEqual("CrewLedger", quest.questId);
            Assert.AreSame(Load<FactionSO>(GANG), quest.joinChainOf);
            Assert.IsNotEmpty(quest.joinChainClosedEntry);
            Assert.AreSame(Load<DialogueFact>(HEARD), quest.startPart.fact);
            Assert.AreSame(Load<DialogueFact>(JOINED), quest.completedParts.Single().fact);
            CollectionAssert.AreEquivalent(
                new[] { "KilledFact_StashOwner", "DialogueFact_Warden_Smuggling_Reported",
                        "DialogueFact_Warden_Smuggling_ReportedAll", "DialogueFact_StashOwner_Smuggling_Refused" },
                quest.failedParts.Select(p => p.fact.name));

            var reward = Load<PlayerRewardSO>(REWARD);
            Assert.AreEqual(RewardFactType.Quest, reward.FactType);
            Assert.AreSame(quest, reward.QuestFact.Quest);
            Assert.AreEqual(QuestState.IsCompleted, reward.QuestFact.QuestState);
            Assert.AreSame(Load<ItemSO>(ARMOR), reward.ItemRewards.Single().item);
            Assert.IsEmpty(reward.FactionActs, "the join is on the choice, not the reward");
        }

        [Test]
        public void KetchPointer_SameGate_OneShot_ClosedOnHeardOrFailed()
        {
            var pointer = Load<NPCMemoryEntrySO>(POINTER);
            CollectionAssert.AreEquivalent(Load<NPCMemoryEntrySO>(LEDGER_MEMORY).unlockConditions, pointer.unlockConditions);
            var start = pointer.effects.startdialog;
            Assert.IsNotNull(start.dialogueFact, "one-shot");
            Assert.That(pointer.invalidationConditions, Has.Member(start.dialogueFact));
            Assert.That(pointer.invalidationConditions, Has.Member(Load<DialogueFact>(HEARD)));
            var quest = Load<QuestSO>(QUEST);
            Assert.IsTrue(pointer.invalidationConditions.OfType<QuestFact>()
                .Any(f => f.Quest == quest && f.QuestState == QuestState.IsFailed));
        }

        [Test]
        public void BrannFineTopic_PaysTheGangFine()
        {
            var start = Load<NPCMemoryEntrySO>(FINE_MEMORY).effects.startdialog;
            Assert.AreEqual(ShunnedAccess.FineTopic, start.shunnedAccess);
            var choice = start.nextNode as ChoiceDialogueNode;
            Assert.IsNotNull(choice);
            var pay = choice.choices[0].factionActs.Single();
            Assert.AreEqual(FactionActKind.PayFine, pay.kind);
            Assert.AreSame(Load<FactionSO>(GANG), pay.faction);
        }

        [Test]
        public void Migration_CompanyMembershipClosesEveryGangOffer()
        {
            var member = Load<FactionMemberFact>(COMPANY_MEMBER);
            Assert.AreSame(Load<FactionSO>(COMPANY), member.Faction);
            var refused = Load<DialogueFact>(REFUSED);

            int memories = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:NPCMemoryEntrySO", new[] { BRANN + "Memories" }))
            {
                var memory = AssetDatabase.LoadAssetAtPath<NPCMemoryEntrySO>(AssetDatabase.GUIDToAssetPath(guid));
                if (!memory.invalidationConditions.Contains(refused)) continue;
                memories++;
                Assert.That(memory.invalidationConditions, Has.Member(member), memory.name);
            }
            Assert.AreEqual(15, memories, "the gang offers the SmugglersTunnel betrayal closes (+ WardenSide, story 9)");

            foreach (var id in s_gateQuests)
            {
                var quest = Load<QuestSO>($"{DATA}Quests/{id}/Quest_{id}.asset");
                Assert.IsTrue(quest.failedParts.Any(p => p.fact == refused), id + " keeps the betrayal rule");
                // Story 9 moved the membership part onto the latch fact (Brossard's accept, set with the membership): one entry.
                Assert.IsTrue(quest.failedParts.Any(p => p.fact == Load<DialogueFact>(AUDIENCE_JOINED) && !string.IsNullOrEmpty(p.entry)), id);
            }
        }

        // spec-faction-9-close-slice-1: leaving the Company never reopens Rocco's work (latched on Brossard's accept fact).
        [Test]
        public void Latch_EveryCompanyMemberClosingAlsoReadsTheStoredJoin()
        {
            var member = Load<FactionMemberFact>(COMPANY_MEMBER);
            var joined = Load<DialogueFact>(AUDIENCE_JOINED);
            int memories = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:NPCMemoryEntrySO", new[] { DATA.TrimEnd('/') }))
            {
                var memory = AssetDatabase.LoadAssetAtPath<NPCMemoryEntrySO>(AssetDatabase.GUIDToAssetPath(guid));
                if (!memory.invalidationConditions.Contains(member)) continue;
                memories++;
                Assert.That(memory.invalidationConditions, Has.Member(joined), memory.name);
            }
            Assert.AreEqual(20, memories, "Rocco's 15 + Ketch's pointer + WardenSide + Hobb's runner idea + Hobb's and Conti's weapon rule, nowhere else");

            foreach (var id in s_gateQuests)
            {
                var quest = Load<QuestSO>($"{DATA}Quests/{id}/Quest_{id}.asset");
                Assert.IsFalse(quest.failedParts.Any(p => p.fact == member), id + ": the live member part would show a second entry");
                Assert.IsTrue(quest.failedParts.Any(p => p.fact == joined && !string.IsNullOrEmpty(p.entry)), id);
            }
        }

        [TestCase(DATA + "NPCs/Warden/Memories/Mem_Warden_GateAllNamed.asset")]
        [TestCase(DATA + "NPCs/Warden/Memories/Mem_Warden_GateRoute.asset")]
        public void VossReportChoices_HiddenFromGangMembers(string path)
        {
            var gangMember = Load<FactionMemberFact>(GANG_MEMBER);
            Assert.AreSame(Load<FactionSO>(GANG), gangMember.Faction);
            Assert.That(Load<NPCMemoryEntrySO>(path).invalidationConditions, Has.Member(gangMember));
        }

        [Test]
        public void BrannWardenSide_HiddenFromGangMembers_WithYouUnchanged()
        {
            var choice = Load<ChoiceDialogueNode>(BRANN + "Dialogues/RunSide/Choice_StashOwner_RunSide.asset");
            var undecided = Load<NPCMemoryEntrySO>(BRANN + "Memories/Mem_StashOwner_GateUndecided.asset");
            var wardenSide = Load<NPCMemoryEntrySO>(BRANN + "Memories/Mem_StashOwner_WardenSide.asset");
            Assert.AreSame(undecided, choice.choices.Single(c => c.text == "I'm with you.").requiredMemory);
            Assert.AreSame(wardenSide, choice.choices.Single(c => c.text == "I'm with the Warden.").requiredMemory);
            CollectionAssert.AreEqual(undecided.unlockConditions, wardenSide.unlockConditions);
            CollectionAssert.IsSubsetOf(undecided.invalidationConditions, wardenSide.invalidationConditions);
            Assert.That(wardenSide.invalidationConditions, Has.Member(Load<FactionMemberFact>(GANG_MEMBER)));
            Assert.That(Load<NPCEntity>(BRANN + "NPC_StashOwner.asset").memories, Has.Member(wardenSide));
        }

        [Test]
        public void GangBasementAndCrates_LegalWindowsCloseForAnEverRunner()
        {
            // RA_GangBasement, SmugglersTunnel/BasementCrate and GangRun/DropCrate: the three legal windows that list the betrayal.
            string scene = File.ReadAllText("Assets/_Game/Scenes/StartingTown.unity");
            string refused = AssetDatabase.AssetPathToGUID(REFUSED);
            string joined = AssetDatabase.AssetPathToGUID(AUDIENCE_JOINED);
            var lists = scene.Split(new[] { "_legalUntil:" }, System.StringSplitOptions.None).Skip(1)
                .Select(chunk => string.Join("\n", chunk.Split('\n').Skip(1).TakeWhile(l => l.TrimStart().StartsWith("- {"))))
                .Where(list => list.Contains(refused)).ToList();
            Assert.AreEqual(3, lists.Count);
            foreach (var list in lists) StringAssert.Contains(joined, list);
        }

        [TestCase(LEDGER_MEMORY)]
        [TestCase(POINTER)]
        public void LedgerAndPointer_AlsoClosedByCompanyMembership(string path)
        {
            // Defense beside the closed join chain: a save holding a Company membership from before the pair existed.
            Assert.That(Load<NPCMemoryEntrySO>(path).invalidationConditions, Has.Member(Load<FactionMemberFact>(COMPANY_MEMBER)));
        }

        // CAP-5: quests in progress keep working while the gang shuns the player (Rocco / Ketch serve it now).
        [TestCase("StashOwner/Dialogues/Paper/Start_StashOwner_Paper", "CompanyPaper")]
        [TestCase("StashOwner/Dialogues/GateReport/Start_StashOwner_GateReport_Clean", "GatePayment")]
        [TestCase("StashOwner/Dialogues/GateReport/Start_StashOwner_GateReport_Short", "GatePayment")]
        [TestCase("StashOwner/Dialogues/EmilDead/Start_StashOwner_EmilDead", "GatePayment")]
        [TestCase("StashOwner/Dialogues/RunReport/Start_StashOwner_RunReport", "GangNightRun")]
        [TestCase("StashOwner/Dialogues/RunReport/Start_StashOwner_RunReport_Voss", "GangNightRun")]
        [TestCase("StashOwner/Dialogues/Tunnel/Start_StashOwner_Tunnel", "SmugglersTunnel")]
        [TestCase("StashOwner/Dialogues/RunSide/Start_StashOwner_RunSide", "SmugglersTunnel")]
        [TestCase("StashOwner/Dialogues/VennSentYou/Start_StashOwner_VennSentYou", "TitheBarnShortfall")]
        [TestCase("GangDoorman/Dialogues/Run/Start_GangDoorman_Run", "GangNightRun")]
        [TestCase("GangDoorman/Dialogues/Smuggling/Start_GangDoorman_Smuggling", "SmugglersTunnel")]
        public void QuestHandIns_KeptWhileShunned(string node, string questId)
        {
            var start = Load<StartDialogueNode>($"{DATA}NPCs/{node}.asset");
            Assert.AreEqual(ShunnedAccess.QuestInProgress, start.shunnedAccess);
            Assert.AreEqual(questId, start.shunnedQuest != null ? start.shunnedQuest.questId : null);
        }

        [Test]
        public void Armor_NeverInAShopStock()
        {
            var armor = Load<ArmorSO>(ARMOR);
            Assert.AreEqual("Reinforced Work Clothes", armor.itemName);
            string guid = AssetDatabase.AssetPathToGUID(ARMOR);
            foreach (var path in Directory.GetFiles("Assets/_Game", "*.*", SearchOption.AllDirectories)
                         .Where(p => p.EndsWith(".unity") || p.EndsWith(".prefab")))
                Assert.IsFalse(File.ReadAllText(path).Contains(guid), $"{path} references the gang armor");
            foreach (var factionGuid in AssetDatabase.FindAssets("t:FactionSO"))
            {
                var faction = AssetDatabase.LoadAssetAtPath<FactionSO>(AssetDatabase.GUIDToAssetPath(factionGuid));
                foreach (var rank in faction.Ranks)
                    Assert.That(rank.stock, Has.No.Member(armor), $"{faction.name} rank {rank.rankId} stocks the gang armor");
            }
        }
    }
}
