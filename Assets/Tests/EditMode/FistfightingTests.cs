using System.Linq;
using Game.AI;
using Game.Combat;
using Game.Inventory;
using Game.Player;
using Game.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Fistfighting tiers and the fourth hit (spec-arena-fights-2-fistfighting): FistfightingRules (tier, stamina, damage,
    /// combo length, punch speed), the config defaults, and the asset wiring (cross punch and uppercut events,
    /// Attack_4_State, the AttackSpeed parameter, the two skills).
    /// </summary>
    public class FistfightingTests
    {
        private const string CONTROLLER = "Assets/_Game/Art/Characters/Humanoids/Controllers/Humanoid_Template.controller";
        private const string CROSS = "Assets/_Game/Art/Characters/Humanoids/Animations/Combat/Unarmed/cross punch.fbx";
        private const string UPPERCUT = "Assets/_Game/Art/Characters/Humanoids/Animations/Combat/Unarmed/uppercut step.fbx";
        private const string BEGINNER = "Assets/_Game/Data/Skills/Combat/Skill_Fistfighting_Beginner.asset";
        private const string EXPERT = "Assets/_Game/Data/Skills/Combat/Skill_Fistfighting_Expert.asset";
        private const string CATALOG = "Assets/_Game/Data/Skills/SkillCatalog.asset";
        private const string CONFIG = "Assets/_Game/Data/Config/CombatConfig.asset";
        private const float EPS = 1e-4f;

        private CombatConfigSO _defaults;

        [SetUp]
        public void SetUp() => _defaults = ScriptableObject.CreateInstance<CombatConfigSO>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_defaults);

        // --- Tier ---

        [TestCase(false, false, FistTier.None)]
        [TestCase(true, false, FistTier.Beginner)]
        [TestCase(true, true, FistTier.Expert)]
        [TestCase(false, true, FistTier.Expert)]
        public void Tier_ExpertWinsOverBeginner(bool beginner, bool expert, FistTier tier) =>
            Assert.That(FistfightingRules.Tier(beginner, expert), Is.EqualTo(tier));

        [TestCase(FistTier.None, 1f, 0.75f)]
        [TestCase(FistTier.Beginner, 0.8f, 1.15f)]
        [TestCase(FistTier.Expert, 0.65f, 1.3f)]
        public void Tier_StaminaAndDamage(FistTier tier, float stamina, float damage)
        {
            Assert.That(FistfightingRules.StaminaMultiplier(_defaults, tier), Is.EqualTo(stamina).Within(EPS));
            Assert.That(FistfightingRules.DamageMultiplier(_defaults, tier), Is.EqualTo(damage).Within(EPS));
        }

        [Test]
        public void Tier_PunchCost_20_16_13()
        {
            float cost = _defaults.attackStaminaCost;
            Assert.That(cost * FistfightingRules.StaminaMultiplier(_defaults, FistTier.None), Is.EqualTo(20f).Within(EPS));
            Assert.That(cost * FistfightingRules.StaminaMultiplier(_defaults, FistTier.Beginner), Is.EqualTo(16f).Within(EPS));
            Assert.That(cost * FistfightingRules.StaminaMultiplier(_defaults, FistTier.Expert), Is.EqualTo(13f).Within(EPS));
        }

        [TestCase(FistTier.None, 3)]
        [TestCase(FistTier.Beginner, 3)]
        [TestCase(FistTier.Expert, 4)]
        public void ComboSteps_ExpertAddsTheCross(FistTier tier, int steps) =>
            Assert.That(FistfightingRules.ComboSteps(_defaults, tier), Is.EqualTo(steps));

        [Test]
        public void ComboSteps_NeverMoreThanTheAuthoredSteps()
        {
            _defaults.unarmedAttacks = _defaults.unarmedAttacks.Take(3).ToArray();
            Assert.That(FistfightingRules.ComboSteps(_defaults, FistTier.Expert), Is.EqualTo(3));
        }

        [Test]
        public void ComboSteps_NeverMoreThanTheAttackStates()
        {
            _defaults.unarmedAttacks = _defaults.unarmedAttacks.Concat(new[] { _defaults.unarmedAttacks[3] }).ToArray();
            _defaults.fistExpertComboSteps = 5;
            Assert.That(FistfightingRules.ComboSteps(_defaults, FistTier.Expert), Is.EqualTo(FistfightingRules.MAX_UNARMED_STATES));
        }

        [Test]
        public void NullConfig_Neutral()
        {
            Assert.That(FistfightingRules.StaminaMultiplier(null, FistTier.Expert), Is.EqualTo(1f));
            Assert.That(FistfightingRules.DamageMultiplier(null, FistTier.Expert), Is.EqualTo(1f));
            Assert.That(FistfightingRules.ComboSteps(null, FistTier.Expert), Is.EqualTo(1));
        }

        // --- Punch speed ---

        [TestCase(UnarmedSpeedMode.Off, PunchPhase.WindUp, 1f)]
        [TestCase(UnarmedSpeedMode.Off, PunchPhase.Strike, 1f)]
        [TestCase(UnarmedSpeedMode.Off, PunchPhase.Recovery, 1f)]
        [TestCase(UnarmedSpeedMode.Recovery, PunchPhase.WindUp, 1.3f)]
        [TestCase(UnarmedSpeedMode.Recovery, PunchPhase.Strike, 1f)]
        [TestCase(UnarmedSpeedMode.Recovery, PunchPhase.Recovery, 1.3f)]
        [TestCase(UnarmedSpeedMode.Clip, PunchPhase.WindUp, 1.12f)]
        [TestCase(UnarmedSpeedMode.Clip, PunchPhase.Strike, 1.12f)]
        [TestCase(UnarmedSpeedMode.Clip, PunchPhase.Recovery, 1.12f)]
        public void AttackSpeed_ByModeAndPhase(UnarmedSpeedMode mode, PunchPhase phase, float speed) =>
            Assert.That(FistfightingRules.AttackSpeed(mode, phase, 1.3f, 1.12f), Is.EqualTo(speed).Within(EPS));

        [Test]
        public void AttackSpeed_NeverStops() =>
            Assert.That(FistfightingRules.AttackSpeed(UnarmedSpeedMode.Clip, PunchPhase.Strike, 1f, 0f), Is.GreaterThan(0f));

        // --- Config ---

        [Test]
        public void ConfigDefaults_MatchTheSpec()
        {
            Assert.That(_defaults.fistBeginnerSkillId, Is.EqualTo("fistfighting_beginner"));
            Assert.That(_defaults.fistExpertSkillId, Is.EqualTo("fistfighting_expert"));
            Assert.That(_defaults.fistExpertComboSteps, Is.EqualTo(4));
            Assert.That(_defaults.unarmedSpeedMode, Is.EqualTo(UnarmedSpeedMode.Recovery));
            Assert.That(_defaults.unarmedRecoverySpeed, Is.EqualTo(1.3f).Within(EPS));
            UnarmedAttack cross = _defaults.unarmedAttacks[3];
            Assert.That(cross.hand, Is.EqualTo(WeaponHand.Right));
            Assert.That(cross.damageMultiplier, Is.EqualTo(2f).Within(EPS));
            Assert.That(cross.stanceMultiplier, Is.EqualTo(2.5f).Within(EPS));
            Assert.That(cross.step.UsesRootMotion, Is.True, "every unarmed step stays clip-driven");
            UnarmedAttack uppercut = _defaults.unarmedAttacks[2];
            Assert.That(uppercut.damageMultiplier, Is.EqualTo(1.5f).Within(EPS));
            Assert.That(uppercut.stanceMultiplier, Is.EqualTo(2f).Within(EPS));
        }

        [Test]
        public void ConfigAsset_HasTheFistfightingValues()
        {
            var c = AssetDatabase.LoadAssetAtPath<CombatConfigSO>(CONFIG);
            Assert.That(c, Is.Not.Null);
            Assert.That(c.fistUntrainedDamageMultiplier, Is.EqualTo(0.75f).Within(EPS));
            Assert.That(c.fistBeginnerStaminaMultiplier, Is.EqualTo(0.8f).Within(EPS));
            Assert.That(c.fistBeginnerDamageMultiplier, Is.EqualTo(1.15f).Within(EPS));
            Assert.That(c.fistExpertStaminaMultiplier, Is.EqualTo(0.65f).Within(EPS));
            Assert.That(c.fistExpertDamageMultiplier, Is.EqualTo(1.3f).Within(EPS));
            Assert.That(c.unarmedComboSteps, Is.EqualTo(3));
            Assert.That(c.unarmedSpeedMode, Is.EqualTo(UnarmedSpeedMode.Recovery), "Recovery shipped after the play test");
            Assert.That(c.unarmedRecoverySpeed, Is.EqualTo(1.3f).Within(EPS));
            Assert.That(FistfightingRules.ComboSteps(c, FistTier.Expert), Is.EqualTo(4));
            Assert.That(c.unarmedAttacks[3].hand, Is.EqualTo(WeaponHand.Right));
            Assert.That(c.unarmedAttacks[3].damageMultiplier, Is.EqualTo(2f).Within(EPS));
        }

        // --- Clips ---

        [Test]
        public void CrossPunch_RightHandHitWindowAndRecovery_NoComboWindow()
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(CROSS);
            Assert.That(importer, Is.Not.Null);
            Assert.That(importer.animationType, Is.EqualTo(ModelImporterAnimationType.Human));
            ModelImporterClipAnimation clip = importer.clipAnimations.Single();
            Assert.That(clip.lockRootPositionXZ, Is.False, "the player moves by the clip");
            Assert.That(clip.lockRootRotation && clip.lockRootHeightY, Is.True);
            Assert.That(clip.loopTime, Is.False);
            var on = clip.events.Single(e => e.functionName == "HitboxEnable");
            var off = clip.events.Single(e => e.functionName == "HitboxDisable");
            var close = clip.events.Single(e => e.functionName == "ComboWindowClose");
            Assert.That(on.stringParameter, Is.EqualTo("Unarmed"), "right hand, the NPC hitbox id");
            Assert.That(off.stringParameter, Is.EqualTo("Unarmed"));
            Assert.That(on.time, Is.LessThan(off.time));
            Assert.That(off.time, Is.LessThan(close.time));
            Assert.That(clip.events.Any(e => e.functionName == "ComboWindowOpen"), Is.False, "the finisher chains into nothing");
        }

        [Test]
        public void Uppercut_OpensItsComboWindowAtItsHitboxDisable()
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(UPPERCUT);
            var events = importer.clipAnimations.Single().events;
            var off = events.Single(e => e.functionName == "HitboxDisable");
            var open = events.Single(e => e.functionName == "ComboWindowOpen");
            var close = events.Single(e => e.functionName == "ComboWindowClose");
            Assert.That(open.time, Is.EqualTo(off.time).Within(EPS));
            Assert.That(open.time, Is.LessThan(close.time));
        }

        // --- Controller ---

        [Test]
        public void Controller_Attack4State_IsTheCrossPunch()
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(CONTROLLER);
            Assert.That(ac.parameters.Any(p => p.name == "Attack_4" && p.type == AnimatorControllerParameterType.Trigger));
            AnimatorStateMachine sm = ac.layers[0].stateMachine;
            AnimatorState state = sm.states.Select(s => s.state).Single(s => s.name == "Attack_4_State");
            Assert.That(state.motion, Is.Not.Null);
            Assert.That(state.motion.name, Is.EqualTo("cross punch"));
            Assert.That(state.iKOnFeet, Is.True, "Foot IK on like Attack_1..3");
            Assert.That(new SerializedObject(state.behaviours.OfType<SMB_AttackState>().Single()).FindProperty("attackIndex").intValue,
                Is.EqualTo(4));
            Assert.That(new SerializedObject(state.behaviours.OfType<SMB_EntityAttackState>().Single()).FindProperty("attackIndex").intValue,
                Is.EqualTo(4));
            AnimatorState uppercut = sm.states.Select(s => s.state).Single(s => s.name == "Attack_3_State");
            AnimatorStateTransition chain = uppercut.transitions.Single(t => t.destinationState == state);
            Assert.That(chain.conditions.Any(c => c.parameter == "Attack_4" && c.mode == AnimatorConditionMode.If));
            Assert.That(chain.hasFixedDuration, Is.True);
            Assert.That(chain.duration, Is.EqualTo(0.2f).Within(EPS), "the combo blend");
            Assert.That(chain.hasExitTime, Is.False);
            Assert.That(state.transitions.Any(t => t.hasExitTime && t.conditions.Length == 0));
            Assert.That(state.transitions.Any(t => t.conditions.Length == 1 && t.conditions[0].parameter == "AttackCancel"));
        }

        [Test]
        public void Controller_AttackStatesRunOnAttackSpeed_KickDoesNot()
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(CONTROLLER);
            AnimatorControllerParameter speed = ac.parameters.Single(p => p.name == "AttackSpeed");
            Assert.That(speed.type, Is.EqualTo(AnimatorControllerParameterType.Float));
            Assert.That(speed.defaultFloat, Is.EqualTo(1f).Within(EPS), "NPCs never write it");
            AnimatorState[] states = ac.layers[0].stateMachine.states.Select(s => s.state).ToArray();
            foreach (string name in new[] { "Attack_1_State", "Attack_2_State", "Attack_3_State", "Attack_4_State" })
            {
                AnimatorState state = states.Single(s => s.name == name);
                Assert.That(state.speedParameterActive, Is.True, name);
                Assert.That(state.speedParameter, Is.EqualTo("AttackSpeed"), name);
            }
            Assert.That(states.Single(s => s.name == "Kick_State").speedParameterActive, Is.False);
        }

        // --- Skills ---

        [Test]
        public void Skills_TwoTiersInTheCatalog()
        {
            var beginner = AssetDatabase.LoadAssetAtPath<SkillSO>(BEGINNER);
            var expert = AssetDatabase.LoadAssetAtPath<SkillSO>(EXPERT);
            var catalog = AssetDatabase.LoadAssetAtPath<SkillCatalogSO>(CATALOG);
            var config = AssetDatabase.LoadAssetAtPath<CombatConfigSO>(CONFIG);
            Assert.That(beginner, Is.Not.Null);
            Assert.That(expert, Is.Not.Null);
            Assert.That(beginner.skillId, Is.EqualTo(config.fistBeginnerSkillId));
            Assert.That(expert.skillId, Is.EqualTo(config.fistExpertSkillId));
            Assert.That(beginner.lpCost, Is.EqualTo(10));
            Assert.That(expert.lpCost, Is.EqualTo(20));
            Assert.That(beginner.statsRequirements.Single().statType, Is.EqualTo(StatType.Strength));
            Assert.That(beginner.statsRequirements.Single().value, Is.EqualTo(15));
            Assert.That(expert.statsRequirements.Single().value, Is.EqualTo(30));
            Assert.That(expert.skillRequirements, Does.Contain(beginner));
            Assert.That(beginner.line, Is.EqualTo("Combat"));
            Assert.That(catalog.skills, Does.Contain(beginner));
            Assert.That(catalog.skills, Does.Contain(expert));
        }
    }
}
