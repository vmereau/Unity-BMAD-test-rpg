using System.Linq;
using Game.Core;
using Game.Dialogue;
using Game.NPC;
using Game.Progression;
using Game.Quest;
using Game.World;
using NUnit.Framework;
using UnityEditor;

namespace Tests.EditMode
{
    /// <summary>
    /// spec-arena-fights-6-full-ladder: the shipped Area 1 ladder (Nando, Gregor, Jean, then the champion Cesare). Each rung
    /// is offered by Florian once the rung is reached, costs its fee, pays its purse once after the win, and has its own quest
    /// (started by the paid sign-up, completed by the win, failed by the man's or Florian's death) paying its XP once. A dead
    /// man gets Florian's one-shot line instead. Reads the real assets.
    /// </summary>
    public class ArenaLadderDataTests
    {
        private const string DATA = "Assets/_Game/Data/";
        private const string ARENA = DATA + "Arena/";
        private const string SILAS = DATA + "NPCs/Silas/";

        private static readonly (string man, int fee, int purse, int xp)[] Rungs =
        {
            ("Ebb", 10, 25, 50), ("Gorm", 20, 50, 100), ("Jean", 30, 80, 150), ("Cassius", 50, 150, 250),
        };

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, path);
            return asset;
        }

        private static string[] Names(Fact[] facts) => (facts ?? new Fact[0]).Select(f => f != null ? f.name : "null").ToArray();

        [Test]
        public void Ladder_IsValid_InOrder()
        {
            var ladder = Load<ArenaLadderSO>(ARENA + "ArenaLadder_Area1.asset");
            Assert.IsNull(ladder.Problem());
            CollectionAssert.AreEqual(Rungs.Select(r => "ArenaFight_" + r.man).ToArray(), ladder.fights.Select(f => f.name).ToArray());
            foreach (var fight in ladder.fights)
            {
                Assert.AreEqual("WorldFact_Arena_SignedUp_" + fight.fighter.name.Substring(4), fight.signedUpFact.name);
                Assert.IsNotNull(fight.DeadFact, fight.name);
            }
        }

        [Test]
        public void Spar_IsValid_TheFightersThenTwoWorkers_InsideTheRing()
        {
            var ladder = Load<ArenaLadderSO>(ARENA + "ArenaLadder_Area1.asset");
            Assert.IsNotNull(ladder.spar);
            Assert.IsNull(ladder.spar.Problem());
            Assert.IsNotNull(ladder.spar.onTimeSkipped);
            CollectionAssert.AreEqual(new[] { "NPC_Ebb", "NPC_Gorm", "NPC_CampWorker_Quarry", "NPC_CampWorker_Field" },
                ladder.spar.pairs.SelectMany(p => new[] { p.firstFighter.name, p.secondFighter.name }).ToArray(),
                "never Jean: he must stay free to be talked to and to train the player");
            Assert.LessOrEqual(ladder.spar.maxDrift, 5.5f, "the ring's floor circle: past it they stand against the lining");
        }

        [Test]
        public void ReachedFacts_PointAtTheirRung()
        {
            foreach (var (man, _, _, _) in Rungs)
            {
                var reached = Load<ArenaRungReachedFact>(ARENA + "ArenaRungReachedFact_" + man + ".asset");
                Assert.IsNull(reached.Problem(), man);
            }
        }

        [Test]
        public void SignUp_CostsTheFee_SetsThePaidFact_OnlyOnceReached()
        {
            foreach (var (man, fee, _, _) in Rungs)
            {
                var fight = Load<ArenaFightSO>(ARENA + "ArenaFight_" + man + ".asset");
                var choice = Load<ChoiceDialogueNode>(SILAS + $"Dialogues/SignUp_{man}/Choice_Silas_SignUp_{man}.asset");
                var pay = choice.choices.Single(c => c.signal != null);
                Assert.AreEqual(fee, pay.goldCost, man);
                Assert.AreSame(fight.signUpSignal, pay.signal, man);
                Assert.AreEqual($"DialogueFact_Silas_SignUp_{man}_Paid", pay.dialogueFact != null ? pay.dialogueFact.name : null, man);

                var memory = Load<NPCMemoryEntrySO>(SILAS + $"Memories/Mem_Silas_SignUp_{man}.asset");
                CollectionAssert.AreEquivalent(
                    new[] { "HourWindowFact_Arena_19_23", "ArenaRungReachedFact_" + man, "DialogueFact_Silas_Introduced" },
                    Names(memory.unlockConditions), man);
                CollectionAssert.AreEquivalent(
                    new[] { "WorldFact_Arena_SignedUp", "WorldFact_Arena_Won_" + man, "KilledFact_" + man, $"DialogueFact_Silas_SignUp_{man}_Paid" },
                    Names(memory.invalidationConditions), man);
            }
        }

        [Test]
        public void SignUpAgain_SameFeeSignalAndFact_OnlyAfterTheFirstPay()
        {
            foreach (var (man, fee, _, _) in Rungs)
            {
                var first = Load<ChoiceDialogueNode>(SILAS + $"Dialogues/SignUp_{man}/Choice_Silas_SignUp_{man}.asset").choices.Single(c => c.signal != null);
                var again = Load<ChoiceDialogueNode>(SILAS + $"Dialogues/SignUpAgain_{man}/Choice_Silas_SignUpAgain_{man}.asset").choices.Single(c => c.signal != null);
                Assert.AreEqual(fee, again.goldCost, man);
                Assert.AreSame(first.signal, again.signal, man);
                Assert.AreSame(first.dialogueFact, again.dialogueFact, man);

                var firstMemory = Load<NPCMemoryEntrySO>(SILAS + $"Memories/Mem_Silas_SignUp_{man}.asset");
                var memory = Load<NPCMemoryEntrySO>(SILAS + $"Memories/Mem_Silas_SignUpAgain_{man}.asset");
                CollectionAssert.AreEquivalent(Names(firstMemory.unlockConditions).Append($"DialogueFact_Silas_SignUp_{man}_Paid").ToArray(),
                    Names(memory.unlockConditions), man);
                CollectionAssert.AreEquivalent(new[] { "WorldFact_Arena_SignedUp", "WorldFact_Arena_Won_" + man, "KilledFact_" + man },
                    Names(memory.invalidationConditions), man);
                Assert.That(Load<NPCEntity>(SILAS + "NPC_Silas.asset").memories, Has.Member(memory), man);
            }
        }

        [Test]
        public void FighterTopics_GatedOnTheirOwnSignUp()
        {
            foreach (var (man, _, _, _) in Rungs)
            {
                string dir = DATA + "NPCs/" + man + "/Memories/";
                CollectionAssert.AreEquivalent(new[] { "WorldFact_Arena_SignedUp_" + man, "BareHandedFact_Player" },
                    Names(Load<NPCMemoryEntrySO>(dir + $"Mem_{man}_Fight.asset").unlockConditions), man);
                var notReady = Load<NPCMemoryEntrySO>(dir + $"Mem_{man}_NotReady.asset");
                CollectionAssert.AreEquivalent(new[] { "WorldFact_Arena_SignedUp_" + man }, Names(notReady.unlockConditions), man);
                CollectionAssert.AreEquivalent(new[] { "BareHandedFact_Player" }, Names(notReady.invalidationConditions), man);
            }
        }

        [Test]
        public void FightChoice_Ready_ClosesTheDialogue_NotYet_DoesNot()
        {
            // spec-arena-ready-closes-dialogue: the fight starts only once the dialogue is closed.
            foreach (var (man, _, _, _) in Rungs)
            {
                var node = Load<ChoiceDialogueNode>(DATA + $"NPCs/{man}/Dialogues/Fight/Choice_{man}_Fight.asset");
                Assert.AreEqual(1, node.choices.Count(c => c.signal != null), man + ": one challenge choice");
                var ready = node.choices.Single(c => c.signal != null);
                Assert.IsTrue(ready.EndsConversation, man);
                Assert.IsTrue(node.choices.Where(c => c != ready).All(c => !c.EndsConversation), man);
            }
        }

        [Test]
        public void Greeting_ReplyRecordsTheIntroduction_TopicStaysRepeatable()
        {
            // spec-arena-silas-dialogue-pass: "I want to fight." waits for the reply; "Who are you?" can be asked again.
            var start = Load<StartDialogueNode>(SILAS + "Dialogues/Greeting/Start_Silas_Greeting.asset");
            Assert.IsNull(start.dialogueFact, "a start-node fact would hide the topic once played");
            var intro = start.nextNode as ChoiceDialogueNode;
            Assert.IsNotNull(intro, "the greeting ends on a choice");
            Assert.AreEqual(1, intro.choices.Length);
            Assert.AreEqual("DialogueFact_Silas_Introduced", intro.choices[0].dialogueFact != null ? intro.choices[0].dialogueFact.name : null);
            Assert.IsNull(intro.choices[0].nextNode);
            Assert.IsFalse(intro.choices[0].closesDialogue, "the reply returns to the list, where \"I want to fight.\" now shows");
        }

        [Test]
        public void Purse_PaidOnce_AfterTheWin()
        {
            foreach (var (man, _, purse, _) in Rungs)
            {
                var start = Load<StartDialogueNode>(SILAS + $"Dialogues/Purse_{man}/Start_Silas_Purse_{man}.asset");
                Assert.IsNotNull(start.dialogueFact, man);
                var memory = Load<NPCMemoryEntrySO>(SILAS + $"Memories/Mem_Silas_Purse_{man}.asset");
                CollectionAssert.AreEquivalent(new[] { "WorldFact_Arena_Won_" + man }, Names(memory.unlockConditions), man);
                CollectionAssert.AreEquivalent(new[] { start.dialogueFact.name }, Names(memory.invalidationConditions), man);
                var reward = Load<PlayerRewardSO>(DATA + $"Rewards/PlayerReward_Arena_Purse_{man}.asset");
                Assert.AreSame(start.dialogueFact, reward.DialogueFact, man);
                // The next rung waits for this purse (spec-arena-silas-dialogue-pass).
                Assert.AreSame(start.dialogueFact, Load<ArenaFightSO>(ARENA + "ArenaFight_" + man + ".asset").purseFact, man);
                Assert.AreEqual(purse, reward.GoldReward, man);
            }
        }

        [Test]
        public void DeadMan_GetsSilasLine_Once_OnlyWhenReached()
        {
            foreach (var (man, _, _, _) in Rungs)
            {
                var start = Load<StartDialogueNode>(SILAS + $"Dialogues/Dead_{man}/Start_Silas_Dead_{man}.asset");
                Assert.IsNotNull(start.dialogueFact, man);
                var memory = Load<NPCMemoryEntrySO>(SILAS + $"Memories/Mem_Silas_Dead_{man}.asset");
                CollectionAssert.AreEquivalent(new[] { "ArenaRungReachedFact_" + man, "KilledFact_" + man },
                    Names(memory.unlockConditions), man);
                CollectionAssert.AreEquivalent(new[] { "WorldFact_Arena_Won_" + man, start.dialogueFact.name },
                    Names(memory.invalidationConditions), man);
            }
        }

        [Test]
        public void Quest_PerFight_StartsOnPay_CompletesOnWin_FailsOnDeath_PaysXpOnce()
        {
            foreach (var (man, _, _, xp) in Rungs)
            {
                string id = "Arena" + man;
                var quest = Load<QuestSO>(DATA + $"Quests/{id}/Quest_{id}.asset");
                Assert.AreEqual(id, quest.questId);
                Assert.AreEqual("Florian", quest.giver);
                Assert.AreEqual($"DialogueFact_Silas_SignUp_{man}_Paid", quest.startPart.fact.name, man);
                CollectionAssert.AreEqual(new[] { "WorldFact_Arena_Won_" + man }, quest.completedParts.Select(p => p.fact.name).ToArray());
                CollectionAssert.AreEquivalent(new[] { "KilledFact_" + man, "KilledFact_Silas" },
                    quest.failedParts.Select(p => p.fact.name).ToArray(), man);
                Assert.IsTrue(quest.steps == null || quest.steps.Count == 0, man);

                var reward = Load<PlayerRewardSO>(DATA + $"Rewards/PlayerReward_{id}_Completed.asset");
                Assert.AreEqual(RewardFactType.Quest, reward.FactType);
                Assert.AreSame(quest, reward.QuestFact.Quest, man);
                Assert.AreEqual(QuestState.IsCompleted, reward.QuestFact.QuestState, man);
                Assert.AreEqual(xp, reward.XpReward, man);
            }
        }
    }
}
