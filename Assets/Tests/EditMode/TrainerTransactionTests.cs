using System.Reflection;
using System.Text.RegularExpressions;
using Game.Dialogue;
using Game.Economy;
using Game.Player;
using Game.Progression;
using Game.UI;
using Game.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tests.EditMode
{
    /// <summary>
    /// Trainer purchases through the real <see cref="DialogueSystem"/> (no UI): the price shown is the price paid, and a
    /// purchase that can't be fully paid spends nothing.
    /// </summary>
    public class TrainerTransactionTests
    {
        private GameObject _go;
        private DialogueSystem _dialogue;
        private PlayerStats _stats;
        private GoldSystem _gold;
        private LearningPointSystem _lp;
        private PlayerSkills _skills;
        private ProgressionConfigSO _config;
        private StatTrainingCurveSO _curve;
        private SkillSO _skill;

        // Types DialogueSystem doesn't know: without a UI, reaching one logs its type name and closes.
        private class ConfirmNode : DialogueNode { }
        private class DenyNode : DialogueNode { }
        private DialogueNode _confirm, _deny;

        [SetUp]
        public void SetUp()
        {
            _curve = ScriptableObject.CreateInstance<StatTrainingCurveSO>();
            _curve.bands = new[]
            {
                new StatTrainingBand(0, 1, 0), new StatTrainingBand(15, 1, 15), new StatTrainingBand(25, 2, 25),
            };
            _config = ScriptableObject.CreateInstance<ProgressionConfigSO>();
            _config.statTrainingCurve = _curve;
            _skill = ScriptableObject.CreateInstance<SkillSO>();
            Set(_skill, "_skillId", "test_skill");
            Set(_skill, "_lpCost", 10);
            _confirm = ScriptableObject.CreateInstance<ConfirmNode>();
            _deny = ScriptableObject.CreateInstance<DenyNode>();

            // Inactive: the components' Awake / OnEnable (which expect wired assets) never run.
            _go = new GameObject("TrainerTransactionTestGO");
            _go.SetActive(false);
            _stats = _go.AddComponent<PlayerStats>();
            _gold = _go.AddComponent<GoldSystem>();
            _lp = _go.AddComponent<LearningPointSystem>();
            _skills = _go.AddComponent<PlayerSkills>();
            _dialogue = _go.AddComponent<DialogueSystem>();
            Set(_skills, "_lpSystem", _lp);
            Set(_skills, "_playerStats", _stats);
            Set(_dialogue, "_playerStats", _stats);
            Set(_dialogue, "_goldSystem", _gold);
            Set(_dialogue, "_lpSystem", _lp);
            Set(_dialogue, "_playerSkills", _skills);
            Set(_dialogue, "_progressionConfig", _config);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
            Object.DestroyImmediate(_config);
            Object.DestroyImmediate(_curve);
            Object.DestroyImmediate(_skill);
            Object.DestroyImmediate(_confirm);
            Object.DestroyImmediate(_deny);
        }

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);

        private void Given(int strength, int lp, int gold)
        {
            _stats.RestoreBaseStats(strength, 10, 10, 10);
            _lp.RestoreLP(lp);
            if (gold > 0) _gold.Add(gold);
        }

        private static TeachChoiceOption Strength(int points, int cap = 0) => new()
        {
            text = $"+{points} Strength", teachingType = TeachingType.StatBased,
            statToUpgrade = StatType.Strength, statPoints = points, limitStat = cap,
        };

        private TeachChoiceOption Skill(int gold) => new() { text = "Skill", teachingType = TeachingType.SkillBased, skill = _skill, goldCost = gold };

        private string Label(TeachChoiceOption choice)
        {
            TeachQuote quote = _dialogue.GetTeachQuote(choice);
            return DialogueOptionFormat.CostLabel(choice, quote, _dialogue.GetTeachCostShortfall(choice, quote));
        }

        private void AssertState(int strength, int lp, int gold) =>
            Assert.That((_stats.GetBaseStat(StatType.Strength), _lp.CurrentLP, _gold.Gold), Is.EqualTo((strength, lp, gold)));

        private static void ExpectNode(string type) => LogAssert.Expect(LogType.Warning, new Regex($"'{type}'"));

        private static void ExpectRefusal() => LogAssert.Expect(LogType.Error, new Regex("nothing spent"));

        // ── Stats ─────────────────────────────────────────────────────────────

        [Test]
        public void PriceFollowsTheStat_AfterEachPurchase()
        {
            Given(strength: 14, lp: 5, gold: 40);
            TeachChoiceOption choice = Strength(1, 30);

            Assert.That(Label(choice), Is.EqualTo(" (1 LP)"));
            _dialogue.ApplyTeachChoice(choice);
            AssertState(15, 4, 40);

            Assert.That(Label(choice), Is.EqualTo(" (1 LP, 15g)"));
            _dialogue.ApplyTeachChoice(choice);
            AssertState(16, 3, 25);
        }

        [Test]
        public void ExactFunds_AreEnough()
        {
            Given(strength: 13, lp: 5, gold: 45);
            TeachChoiceOption choice = Strength(5);
            Assert.That(_dialogue.CanAffordTeachChoice(choice), Is.True);
            _dialogue.ApplyTeachChoice(choice);
            AssertState(18, 0, 0);
        }

        [Test]
        public void NearTheCap_SellsOnlyThePointsLeft()
        {
            Given(strength: 27, lp: 10, gold: 100);
            TeachChoiceOption choice = Strength(5, 30);
            Assert.That(Label(choice), Is.EqualTo(" (only +3, 6 LP, 75g)"));
            _dialogue.ApplyTeachChoice(choice);
            AssertState(30, 4, 25);
        }

        [Test]
        public void AtTheCap_StaysClickableWithNothingToPay()
        {
            Given(strength: 30, lp: 0, gold: 0);
            TeachChoiceOption choice = Strength(1, 30);
            Assert.That(_dialogue.CanAffordTeachChoice(choice), Is.True);
            Assert.That(Label(choice), Is.Empty);
            _dialogue.ApplyTeachChoice(choice);
            AssertState(30, 0, 0);
        }

        [Test]
        public void ShortOnLp_SpendsNoGold()
        {
            Given(strength: 25, lp: 1, gold: 100);
            TeachChoiceOption choice = Strength(1);
            Assert.That(_dialogue.GetTeachCostShortfall(choice), Is.EqualTo(TeachCostShortfall.LearningPoints));
            ExpectRefusal();
            _dialogue.ApplyTeachChoice(choice);
            AssertState(25, 1, 100);
        }

        [Test]
        public void ShortOnGold_SpendsNoLp()
        {
            Given(strength: 25, lp: 10, gold: 24);
            TeachChoiceOption choice = Strength(1);
            Assert.That(_dialogue.GetTeachCostShortfall(choice), Is.EqualTo(TeachCostShortfall.Gold));
            ExpectRefusal();
            _dialogue.ApplyTeachChoice(choice);
            AssertState(25, 10, 24);
        }

        [Test]
        public void Override_PricesItsOwnChoiceOnly()
        {
            Given(strength: 25, lp: 10, gold: 0);
            var noGold = ScriptableObject.CreateInstance<StatTrainingCurveSO>();
            try
            {
                noGold.bands = new[] { new StatTrainingBand(0, 1, 0) };
                TeachChoiceOption special = Strength(1, 40);
                special.trainingCurveOverride = noGold;

                Assert.That(Label(special), Is.EqualTo(" (1 LP)"));
                Assert.That(_dialogue.CanAffordTeachChoice(Strength(1)), Is.False, "other choices keep the default curve");
                _dialogue.ApplyTeachChoice(special);
                AssertState(26, 9, 0);
            }
            finally { Object.DestroyImmediate(noGold); }
        }

        [Test]
        public void EquipmentBonus_DoesNotChangeThePrice()
        {
            Given(strength: 14, lp: 5, gold: 0);
            _stats.ApplyEquipmentBonuses(20, 0, 0, 0, default);
            Assert.That(Label(Strength(1, 30)), Is.EqualTo(" (1 LP)"));
        }

        [Test]
        public void NoCurve_TrainingIsUnavailable()
        {
            Given(strength: 10, lp: 10, gold: 100);
            _config.statTrainingCurve = null;
            TeachChoiceOption choice = Strength(1);
            LogAssert.Expect(LogType.Error, new Regex("no usable training curve"));
            Assert.That(_dialogue.CanAffordTeachChoice(choice), Is.False);
            LogAssert.Expect(LogType.Error, new Regex("no usable training curve"));
            _dialogue.ApplyTeachChoice(choice);
            AssertState(10, 10, 100);
        }

        [TestCase(29, nameof(ConfirmNode), 30)]
        [TestCase(30, nameof(DenyNode), 30)]
        public void Purchase_PlaysConfirm_AndTheCapPlaysDeny(int strength, string node, int after)
        {
            Given(strength, lp: 2, gold: 25);
            TeachChoiceOption choice = Strength(1, 30);
            choice.confirmNextNode = _confirm;
            choice.denyNextNode = _deny;

            ExpectNode(node);
            _dialogue.ApplyTeachChoice(choice);
            bool bought = after > strength;
            AssertState(after, bought ? 0 : 2, bought ? 0 : 25);
        }

        [Test]
        public void Defense_CantBeTrained()
        {
            Given(strength: 10, lp: 10, gold: 100);
            TeachChoiceOption choice = Strength(1);
            choice.statToUpgrade = StatType.Defense;
            LogAssert.Expect(LogType.Error, new Regex("trains Defense"));
            _dialogue.ApplyTeachChoice(choice);
            AssertState(10, 10, 100);
        }

        [Test]
        public void StatChoice_IgnoresALeftoverSkill()
        {
            Given(strength: 10, lp: 20, gold: 100);
            TeachChoiceOption choice = Strength(1);
            choice.skill = _skill;
            choice.goldCost = 50;
            Assert.That(Label(choice), Is.EqualTo(" (1 LP)"));
            _dialogue.ApplyTeachChoice(choice);
            Assert.That(_skills.HasSkill("test_skill"), Is.False);
            AssertState(11, 19, 100);
        }

        // ── Skills ────────────────────────────────────────────────────────────

        [Test]
        public void Skill_PaysItsOwnPrice()
        {
            Given(strength: 10, lp: 12, gold: 60);
            TeachChoiceOption choice = Skill(50);
            Assert.That(Label(choice), Is.EqualTo(" (10 LP, 50g)"));
            _dialogue.ApplyTeachChoice(choice);
            Assert.That(_skills.HasSkill("test_skill"), Is.True);
            AssertState(10, 2, 10);
        }

        [Test]
        public void Skill_ShortOnLp_SpendsNoGold()
        {
            Given(strength: 10, lp: 9, gold: 60);
            ExpectRefusal();
            _dialogue.ApplyTeachChoice(Skill(50));
            Assert.That(_skills.HasSkill("test_skill"), Is.False);
            AssertState(10, 9, 60);
        }

        [Test]
        public void Skill_AlreadyLearned_SpendsNothing()
        {
            Given(strength: 10, lp: 20, gold: 60);
            _skills.GrantSkillSilently(_skill);
            _dialogue.ApplyTeachChoice(Skill(50));
            AssertState(10, 20, 60);
        }

        [Test]
        public void Skill_MissingItsPrerequisite_IsUnavailable_AndNamesIt()
        {
            Given(strength: 10, lp: 20, gold: 60);
            var beginner = ScriptableObject.CreateInstance<SkillSO>();
            try
            {
                Set(beginner, "_skillId", "beginner");
                Set(beginner, "_displayName", "Beginner");
                Set(_skill, "_skillRequirements", new System.Collections.Generic.List<SkillSO> { beginner });
                TeachChoiceOption choice = Skill(50);

                Assert.That(_dialogue.GetTeachCostShortfall(choice), Is.EqualTo(TeachCostShortfall.Skills));
                Assert.That(Label(choice), Is.EqualTo(" (10 LP, 50g, <color=#D4887E>Beginner</color>)"));
                ExpectRefusal();
                _dialogue.ApplyTeachChoice(choice);
                AssertState(10, 20, 60);

                _skills.GrantSkillSilently(beginner);
                Assert.That(Label(choice), Is.EqualTo(" (10 LP, 50g)"));
                _dialogue.ApplyTeachChoice(choice);
                AssertState(10, 10, 10);
            }
            finally { Object.DestroyImmediate(beginner); }
        }

        [Test]
        public void SkillChoice_WithNoSkill_SellsNothing()
        {
            Given(strength: 10, lp: 20, gold: 60);
            LogAssert.Expect(LogType.Error, new Regex("no skill assigned"));
            _dialogue.ApplyTeachChoice(new TeachChoiceOption { text = "Empty", teachingType = TeachingType.SkillBased });
            AssertState(10, 20, 60);
        }
    }
}
