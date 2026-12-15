using Game.Dialogue;
using Game.Player;
using Game.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>Pricing of base stat training (<see cref="StatTraining"/>) and the shipped curves and trainer data.</summary>
    public class StatTrainingTests
    {
        private const string CONFIG = "Assets/_Game/Data/Config/";
        private const string NPCS = "Assets/_Game/Data/NPCs/";

        private StatTrainingCurveSO _curve;

        [SetUp]
        public void SetUp() => _curve = Curve(
            new StatTrainingBand(0, 1, 0), new StatTrainingBand(15, 1, 15), new StatTrainingBand(25, 2, 25),
            new StatTrainingBand(40, 3, 40), new StatTrainingBand(60, 4, 60));

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_curve);

        private static StatTrainingCurveSO Curve(params StatTrainingBand[] bands)
        {
            var curve = ScriptableObject.CreateInstance<StatTrainingCurveSO>();
            curve.bands = bands;
            return curve;
        }

        private static void AssertPrice(TeachQuote quote, int points, int lp, int gold)
        {
            Assert.That(quote.IsValid, Is.True);
            Assert.That(quote.IsAtCap, Is.False);
            Assert.That((quote.Points, quote.Lp, quote.Gold), Is.EqualTo((points, lp, gold)));
        }

        // ── Quote ─────────────────────────────────────────────────────────────

        [TestCase(10, 1, 0)]
        [TestCase(14, 1, 0)]
        [TestCase(15, 1, 15)]
        [TestCase(24, 1, 15)]
        [TestCase(25, 2, 25)]
        [TestCase(39, 2, 25)]
        [TestCase(40, 3, 40)]
        [TestCase(59, 3, 40)]
        [TestCase(60, 4, 60)]
        [TestCase(70, 4, 60)]
        public void OnePoint_IsPricedByItsBand(int stat, int lp, int gold) =>
            AssertPrice(StatTraining.Quote(_curve, stat, 1, 0), 1, lp, gold);

        [Test]
        public void FivePoints_CrossingABand_SumEachPoint() =>
            AssertPrice(StatTraining.Quote(_curve, 13, 5, 0), 5, 5, 45);

        [Test]
        public void FivePoints_CostTheSameAsFiveSinglePoints()
        {
            for (int stat = 0; stat <= 80; stat++)
            {
                int lp = 0, gold = 0;
                for (int i = 0; i < 5; i++)
                {
                    TeachQuote single = StatTraining.Quote(_curve, stat + i, 1, 0);
                    lp += single.Lp;
                    gold += single.Gold;
                }
                AssertPrice(StatTraining.Quote(_curve, stat, 5, 0), 5, lp, gold);
            }
        }

        [Test]
        public void PastTheCap_SellsOnlyThePointsLeft()
        {
            TeachQuote quote = StatTraining.Quote(_curve, 27, 5, 30);
            AssertPrice(quote, 3, 6, 75);
            Assert.That(quote.IsReduced, Is.True);
        }

        [Test]
        public void ReachingTheCapExactly_IsNotReduced()
        {
            TeachQuote quote = StatTraining.Quote(_curve, 25, 5, 30);
            AssertPrice(quote, 5, 10, 125);
            Assert.That(quote.IsReduced, Is.False);
        }

        [TestCase(30)]
        [TestCase(34)]
        public void AtOrOverTheCap_SellsNothing(int stat)
        {
            TeachQuote quote = StatTraining.Quote(_curve, stat, 5, 30);
            Assert.That(quote.IsValid && quote.IsAtCap, Is.True);
            Assert.That((quote.Points, quote.Lp, quote.Gold), Is.EqualTo((0, 0, 0)));
        }

        [Test]
        public void MissingOrEmptyCurve_IsInvalid()
        {
            Assert.That(StatTraining.Quote(null, 10, 1, 0).IsValid, Is.False);
            _curve.bands = new StatTrainingBand[0];
            Assert.That(StatTraining.Quote(_curve, 10, 1, 0).IsValid, Is.False);
            _curve.bands = null;
            Assert.That(StatTraining.Quote(_curve, 10, 1, 0).IsValid, Is.False);
        }

        [Test]
        public void TrainingAlwaysCostsLp_EvenWhenAuthoredAtZero()
        {
            _curve.bands = new[] { new StatTrainingBand(0, 0, 0) };
            AssertPrice(StatTraining.Quote(_curve, 39, 1, 40), 1, 1, 0);
        }

        [Test]
        public void BelowTheLowestBand_UsesTheLowest_WhateverTheOrder()
        {
            _curve.bands = new[] { new StatTrainingBand(30, 3, 30), new StatTrainingBand(10, 1, 5), new StatTrainingBand(20, 2, 20) };
            AssertPrice(StatTraining.Quote(_curve, 4, 1, 0), 1, 1, 5);
            AssertPrice(StatTraining.Quote(_curve, 25, 1, 0), 1, 2, 20);
            AssertPrice(StatTraining.Quote(_curve, 30, 1, 0), 1, 3, 30);
        }

        // ── Shipped data ──────────────────────────────────────────────────────

        private static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.That(asset, Is.Not.Null, path);
            return asset;
        }

        [Test]
        public void ProgressionConfig_HoldsTheAgreedDefaultCurve()
        {
            var config = Load<ProgressionConfigSO>(CONFIG + "ProgressionConfig.asset");
            Assert.That(config.statTrainingCurve, Is.Not.Null);
            Assert.That(config.statTrainingCurve.bands, Is.EqualTo(_curve.bands));
        }

        [Test]
        public void PlayerPrefab_DialogueSystem_HasTheProgressionConfig()
        {
            var player = Load<GameObject>("Assets/_Game/Prefabs/Player/Player.prefab");
            var dialogue = new SerializedObject(player.GetComponentInChildren<Game.World.DialogueSystem>(true));
            Assert.That(dialogue.FindProperty("_progressionConfig").objectReferenceValue,
                Is.EqualTo(Load<ProgressionConfigSO>(CONFIG + "ProgressionConfig.asset")));
        }

        [TestCase("BlackSmith/Teachings/Training/TeachChoice_Blacksmith_Training.asset", StatType.Strength)]
        [TestCase("Cook/Teachings/Teach/TeachChoice_Cook_Teach.asset", StatType.Dexterity)]
        public void RealTrainers_UseTheDefaultCurve_UpToThirty(string path, StatType stat)
        {
            int rows = 0;
            foreach (TeachChoiceOption choice in Load<TeachChoiceDialogueNode>(NPCS + path).choices)
            {
                if (choice.teachingType != TeachingType.StatBased) continue;
                rows++;
                Assert.That(choice.statToUpgrade, Is.EqualTo(stat));
                Assert.That(choice.trainingCurveOverride, Is.Null);
                Assert.That(choice.limitStat, Is.EqualTo(30));
                Assert.That(choice.denyNextNode, Is.Not.Null);
            }
            Assert.That(rows, Is.EqualTo(1));
        }

        [Test]
        public void SandboxTrainer_KeepsItsFlatTestPrice()
        {
            int rows = 0;
            foreach (TeachChoiceOption choice in
                     Load<TeachChoiceDialogueNode>(NPCS + "SandboxTrainer/Teachings/Train/TeachChoice_SandboxTrainer_Train.asset").choices)
            {
                if (choice.teachingType != TeachingType.StatBased) continue;
                rows++;
                foreach (int stat in new[] { 10, 30, 70 })
                    AssertPrice(StatTraining.Quote(choice.trainingCurveOverride, stat, choice.statPoints, choice.limitStat),
                        choice.statPoints, choice.statPoints, choice.statPoints * 10);
            }
            Assert.That(rows, Is.EqualTo(8));
        }
    }
}
