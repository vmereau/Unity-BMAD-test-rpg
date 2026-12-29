using System.Linq;
using Game.Core;
using Game.Dialogue;
using Game.NPC;
using Game.Progression;
using Game.World;
using NUnit.Framework;
using UnityEditor;

namespace Tests.EditMode
{
    /// <summary>
    /// spec-arena-fights-4-one-fight: the shipped data of the first arena fight (Florian signs the player up for a fee of 10,
    /// Nando is challenged once the player is signed up and bare-handed, Florian pays 25 once after a win). Reads the real assets.
    /// </summary>
    public class ArenaFightEbbDataTests
    {
        private const string DATA = "Assets/_Game/Data/";
        private const string ARENA = DATA + "Arena/";
        private const string SILAS = DATA + "NPCs/Silas/";
        private const string EBB = DATA + "NPCs/Ebb/";

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, path);
            return asset;
        }

        private static string[] Names(Fact[] facts) => (facts ?? new Fact[0]).Select(f => f != null ? f.name : "null").ToArray();

        [Test]
        public void Fight_IsValid_AndPointsAtEbb()
        {
            var fight = Load<ArenaFightSO>(ARENA + "ArenaFight_Ebb.asset");
            Assert.IsNull(fight.Problem());
            Assert.AreEqual("NPC_Ebb", fight.fighter.name);
            Assert.AreEqual("WorldFact_Arena_Won_Ebb", fight.wonFact.name);

            var window = Load<HourWindowFact>(ARENA + "HourWindowFact_Arena_19_23.asset");
            Assert.AreEqual(19, window.StartHour);
            Assert.AreEqual(23, window.EndHour);
        }

        [Test]
        public void SignUp_CostsTen_RaisesTheFightsSignal_OnlyInTheWindow()
        {
            var fight = Load<ArenaFightSO>(ARENA + "ArenaFight_Ebb.asset");
            var choice = Load<ChoiceDialogueNode>(SILAS + "Dialogues/SignUp_Ebb/Choice_Silas_SignUp_Ebb.asset");
            var pay = choice.choices.Single(c => c.signal != null);
            Assert.AreEqual(10, pay.goldCost);
            Assert.AreSame(fight.signUpSignal, pay.signal);

            var memory = Load<NPCMemoryEntrySO>(SILAS + "Memories/Mem_Silas_SignUp_Ebb.asset");
            CollectionAssert.AreEquivalent(new[] { "HourWindowFact_Arena_19_23", "ArenaRungReachedFact_Ebb", "DialogueFact_Silas_Introduced" },
                Names(memory.unlockConditions));
            CollectionAssert.AreEquivalent(
                new[] { "WorldFact_Arena_SignedUp", "WorldFact_Arena_Won_Ebb", "KilledFact_Ebb", "DialogueFact_Silas_SignUp_Ebb_Paid" },
                Names(memory.invalidationConditions));
        }

        [Test]
        public void Challenge_NeedsSignedUpAndBareHanded_ElseNotReady()
        {
            var fight = Load<ArenaFightSO>(ARENA + "ArenaFight_Ebb.asset");
            var choice = Load<ChoiceDialogueNode>(EBB + "Dialogues/Fight/Choice_Ebb_Fight.asset");
            Assert.AreSame(fight.challengeSignal, choice.choices.Single(c => c.signal != null).signal);
            Assert.IsTrue(choice.choices.All(c => c.goldCost == 0));

            var fightMemory = Load<NPCMemoryEntrySO>(EBB + "Memories/Mem_Ebb_Fight.asset");
            CollectionAssert.AreEquivalent(new[] { "WorldFact_Arena_SignedUp_Ebb", "BareHandedFact_Player" },
                Names(fightMemory.unlockConditions));

            var notReady = Load<NPCMemoryEntrySO>(EBB + "Memories/Mem_Ebb_NotReady.asset");
            CollectionAssert.AreEquivalent(new[] { "WorldFact_Arena_SignedUp_Ebb" }, Names(notReady.unlockConditions));
            CollectionAssert.AreEquivalent(new[] { "BareHandedFact_Player" }, Names(notReady.invalidationConditions));
        }

        [Test]
        public void Purse_PaysTwentyFive_Once_AfterTheWin()
        {
            var start = Load<StartDialogueNode>(SILAS + "Dialogues/Purse_Ebb/Start_Silas_Purse_Ebb.asset");
            Assert.IsNotNull(start.dialogueFact, "one-shot topic");

            var memory = Load<NPCMemoryEntrySO>(SILAS + "Memories/Mem_Silas_Purse_Ebb.asset");
            CollectionAssert.AreEquivalent(new[] { "WorldFact_Arena_Won_Ebb" }, Names(memory.unlockConditions));
            CollectionAssert.AreEquivalent(new[] { start.dialogueFact.name }, Names(memory.invalidationConditions));

            var reward = Load<PlayerRewardSO>(DATA + "Rewards/PlayerReward_Arena_Purse_Ebb.asset");
            Assert.AreSame(start.dialogueFact, reward.DialogueFact);
            Assert.AreEqual(25, reward.GoldReward);
        }
    }
}
