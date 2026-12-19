using Game.AI;
using Game.Combat;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// Witnessed-murder fight (spec-murder-fight): the pure rules (roles, promotion, settling, downing, the executioner),
    /// and the data it reads (styles, config, the StartingTown wiring).
    /// </summary>
    public class MurderFightRulesTests
    {
        private const string SCENE = "Assets/_Game/Scenes/StartingTown.unity";
        private const string STYLES = "Assets/_Game/Data/Entities/CombatStyles/";

        // ── Classify ──

        [Test]
        public void PersonalFriend_StaysOut()
        {
            Assert.AreEqual(MurderRole.Out, MurderFightRules.Classify(true, false, false, true, false));
            Assert.AreEqual(MurderRole.Out, MurderFightRules.Classify(true, false, false, false, true));
        }

        [Test]
        public void HostileToPlayer_OrEnemyOfVictim_StaysOut()
        {
            Assert.AreEqual(MurderRole.Out, MurderFightRules.Classify(false, true, false, true, false));
            Assert.AreEqual(MurderRole.Out, MurderFightRules.Classify(false, false, true, true, false));
        }

        [Test]
        public void TrainedFighter_Fights()
        {
            Assert.AreEqual(MurderRole.Fight, MurderFightRules.Classify(false, false, false, true, false));
        }

        [Test]
        public void UntrainedOrUnable_Flees()
        {
            Assert.AreEqual(MurderRole.Flee, MurderFightRules.Classify(false, false, false, true, true));
            Assert.AreEqual(MurderRole.Flee, MurderFightRules.Classify(false, false, false, false, false));
        }

        [Test]
        public void OnlyFightAndFlee_Report()
        {
            Assert.IsTrue(MurderFightRules.Reports(MurderRole.Fight));
            Assert.IsTrue(MurderFightRules.Reports(MurderRole.Flee));
            Assert.IsFalse(MurderFightRules.Reports(MurderRole.Out));
        }

        // ── Hit by the player ──

        [Test]
        public void FleerHit_FightsBack_UnlessItCannotFight()
        {
            Assert.AreEqual(MurderRole.Fight, MurderFightRules.OnHitByPlayer(MurderRole.Flee, true));
            Assert.AreEqual(MurderRole.Flee, MurderFightRules.OnHitByPlayer(MurderRole.Flee, false));
            Assert.AreEqual(MurderRole.Fight, MurderFightRules.OnHitByPlayer(MurderRole.Fight, true));
            Assert.AreEqual(MurderRole.Out, MurderFightRules.OnHitByPlayer(MurderRole.Out, true));
        }

        // ── Settling ──

        [Test]
        public void Settle_PendingWhileDownedOrHunted()
        {
            Assert.AreEqual(MurderOutcome.Pending, MurderFightRules.Settle(true, false, true));
            Assert.AreEqual(MurderOutcome.Pending, MurderFightRules.Settle(false, true, true));
            Assert.AreEqual(MurderOutcome.Pending, MurderFightRules.Settle(false, true, false));
        }

        [Test]
        public void Settle_FinalWithALivingWitness_ElseNoCrime()
        {
            Assert.AreEqual(MurderOutcome.Final, MurderFightRules.Settle(false, false, true));
            Assert.AreEqual(MurderOutcome.NoCrime, MurderFightRules.Settle(false, false, false));
        }

        // ── Downing and execution ──

        [Test]
        public void ReportingWitnessBlow_DownsForExecution_NotInWater()
        {
            Assert.IsTrue(MurderFightRules.ShouldDownForExecution(true, true, false));
            Assert.IsFalse(MurderFightRules.ShouldDownForExecution(true, true, true));
            Assert.IsFalse(MurderFightRules.ShouldDownForExecution(true, false, false));
            Assert.IsFalse(MurderFightRules.ShouldDownForExecution(false, true, false));
        }

        [Test]
        public void Downed_Order_TimeoutThenWaitThenAssignThenRecover()
        {
            Assert.AreEqual(ExecutionStep.Die, MurderFightRules.Downed(true, true, true, 30f, 30f));
            Assert.AreEqual(ExecutionStep.Wait, MurderFightRules.Downed(true, true, true, 1f, 30f));
            Assert.AreEqual(ExecutionStep.Assign, MurderFightRules.Downed(false, true, true, 1f, 30f));
            Assert.AreEqual(ExecutionStep.Wait, MurderFightRules.Downed(false, false, true, 1f, 30f));
            Assert.AreEqual(ExecutionStep.Recover, MurderFightRules.Downed(false, false, false, 1f, 30f));
        }

        [Test]
        public void RoleNames_RoundTrip()
        {
            Assert.AreEqual(MurderRole.Fight, MurderFightRules.ParseRole(MurderFightRules.RoleName(MurderRole.Fight)));
            Assert.AreEqual(MurderRole.Flee, MurderFightRules.ParseRole(MurderFightRules.RoleName(MurderRole.Flee)));
            // Out never saves as a fighter (it would come back fighting to the death).
            Assert.AreEqual(MurderRole.Out, MurderFightRules.ParseRole(MurderFightRules.RoleName(MurderRole.Out)));
            Assert.AreEqual(MurderRole.Out, MurderFightRules.ParseRole("Watch"));
            Assert.AreEqual(MurderRole.Out, MurderFightRules.ParseRole(null));
        }

        // ── Data ──

        [Test]
        public void OnlyTheUntrainedStyle_FleesALethalFight()
        {
            Assert.IsTrue(AssetDatabase.LoadAssetAtPath<CombatStyleSO>(STYLES + "CombatStyle_Untrained.asset").fleesLethalFight);
            Assert.IsFalse(AssetDatabase.LoadAssetAtPath<CombatStyleSO>(STYLES + "CombatStyle_Trained.asset").fleesLethalFight);
            Assert.IsFalse(AssetDatabase.LoadAssetAtPath<CombatStyleSO>(STYLES + "CombatStyle_Expert.asset").fleesLethalFight);
        }

        [Test]
        public void CombatConfig_HasTheMurderLines()
        {
            var config = AssetDatabase.LoadAssetAtPath<CombatConfigSO>("Assets/_Game/Data/Config/CombatConfig.asset");
            Assert.IsNotNull(config);
            Assert.Greater(config.murderFleeDistance, 0f);
            Assert.Greater(config.murderExecutionTimeout, 0f);
            Assert.IsNotNull(config.murderAlertBarks);
            Assert.IsNotNull(config.murderFleeBarks);
            Assert.IsNotNull(config.murderExecuteBarks);
            Assert.Greater(config.murderAlertBarks.Count, 0);
            Assert.Greater(config.murderFleeBarks.Count, 0);
            Assert.Greater(config.murderExecuteBarks.Count, 0);
        }

        [Test]
        public void StartingTown_HasItsMurderFight()
        {
            string yaml = System.IO.File.ReadAllText(SCENE);
            string script = AssetDatabase.AssetPathToGUID("Assets/_Game/Scripts/AI/MurderFight.cs");
            string config = AssetDatabase.AssetPathToGUID("Assets/_Game/Data/Config/CombatConfig.asset");
            StringAssert.Contains($"m_Script: {{fileID: 11500000, guid: {script}, type: 3}}", yaml);
            StringAssert.Contains($"_combatConfig: {{fileID: 11400000, guid: {config}, type: 2}}", yaml);
        }
    }
}
