using System.Linq;
using System.Reflection;
using Game.AI;
using Game.Combat;
using Game.Inventory;
using Game.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// The kick (spec-arena-fights-1-kick): KickRules by hit result, the stance it does through a guard, the config
    /// defaults and step, the stamina drain, and the asset wiring (clip events, Kick_State, foot hitboxes, skill).
    /// </summary>
    public class KickTests
    {
        private const string CONTROLLER = "Assets/_Game/Art/Characters/Humanoids/Controllers/Humanoid_Template.controller";
        private const string CLIP = "Assets/_Game/Art/Characters/Humanoids/Animations/Combat/Unarmed/thrust kick.fbx";
        private const string PLAYER = "Assets/_Game/Prefabs/Player/Player.prefab";
        private const string NPC = "Assets/_Game/Prefabs/Entities/Humanoids/NPC_base Variant.prefab";
        private const string SKILL = "Assets/_Game/Data/Skills/Combat/Skill_Kick.asset";
        private const string CATALOG = "Assets/_Game/Data/Skills/SkillCatalog.asset";
        private const string CONFIG = "Assets/_Game/Data/Config/CombatConfig.asset";
        private const string INPUT = "Assets/_Game/InputSystem_Actions.inputactions";

        // --- KickRules ---

        [Test]
        public void Landed_DealsHealthStanceAndDrain()
        {
            KickOutcome k = KickRules.Resolve(HitResult.NotBlocked);
            Assert.That(k.DealsHealthDamage && k.DealsStanceDamage && k.DrainsStamina, Is.True);
            Assert.That(k.Parried, Is.False);
        }

        [Test]
        public void RegularBlock_NoHealth_FullStanceAndDrain()
        {
            KickOutcome k = KickRules.Resolve(HitResult.Blocked);
            Assert.That(k.DealsHealthDamage, Is.False);
            Assert.That(k.DealsStanceDamage && k.DrainsStamina, Is.True);
            Assert.That(k.Parried, Is.False);
        }

        [Test]
        public void PerfectBlock_Parries_NothingElse()
        {
            KickOutcome k = KickRules.Resolve(HitResult.PerfectBlock);
            Assert.That(k.Parried, Is.True);
            Assert.That(k.DealsHealthDamage || k.DealsStanceDamage || k.DrainsStamina, Is.False);
        }

        [Test]
        public void Dodged_DoesNothing()
        {
            KickOutcome k = KickRules.Resolve(HitResult.Dodged);
            Assert.That(k.Parried || k.DealsHealthDamage || k.DealsStanceDamage || k.DrainsStamina, Is.False);
        }

        // --- Stance through a guard (full amount, can knock down; NPC max 100, threshold 0.5) ---

        [Test]
        public void TwoKicksOnAGuard_StaggerThenKnockDown()
        {
            var config = ScriptableObject.CreateInstance<CombatConfigSO>();
            try
            {
                StanceResult first = StanceMath.Apply(100f, 100f, 0.5f, config.kickStanceDamage, true);
                Assert.That(first.Reaction, Is.EqualTo(StanceReaction.Stagger));
                Assert.That(first.Stance, Is.EqualTo(40f).Within(0.001f));
                StanceResult second = StanceMath.Apply(first.Stance, 100f, 0.5f, config.kickStanceDamage, true);
                Assert.That(second.Reaction, Is.EqualTo(StanceReaction.KnockDown));
            }
            finally { Object.DestroyImmediate(config); }
        }

        // --- Config ---

        [Test]
        public void ConfigDefaults_MatchTheSpec()
        {
            var c = ScriptableObject.CreateInstance<CombatConfigSO>();
            try
            {
                Assert.That(c.kickSkillId, Is.EqualTo("kick"));
                Assert.That(c.kickStaminaCost, Is.EqualTo(35f));
                Assert.That(c.kickDamageMultiplier, Is.EqualTo(1f));
                Assert.That(c.kickStanceDamage, Is.EqualTo(60f));
                Assert.That(c.kickStaminaDrain, Is.EqualTo(30f));
                Assert.That(c.kickCooldown, Is.EqualTo(3f));
                Assert.That(c.kickStep.UsesRootMotion, Is.True);
            }
            finally { Object.DestroyImmediate(c); }
        }

        [Test]
        public void KickIndex_ResolvesTheKickStep_WhateverTheWeapon()
        {
            var c = ScriptableObject.CreateInstance<CombatConfigSO>();
            var sword = ScriptableObject.CreateInstance<SwordSO>();
            try
            {
                Assert.That(c.ResolveAttackStep(null, CombatConfigSO.KICK_ATTACK_INDEX), Is.EqualTo(c.kickStep));
                Assert.That(c.ResolveAttackStep(sword, CombatConfigSO.KICK_ATTACK_INDEX), Is.EqualTo(c.kickStep));
            }
            finally
            {
                Object.DestroyImmediate(c);
                Object.DestroyImmediate(sword);
            }
        }

        [Test]
        public void ConfigAsset_HasKickValues()
        {
            var c = AssetDatabase.LoadAssetAtPath<CombatConfigSO>(CONFIG);
            Assert.That(c, Is.Not.Null);
            Assert.That(c.kickSkillId, Is.EqualTo("kick"));
            Assert.That(c.kickStanceDamage, Is.GreaterThan(0f));
            Assert.That(c.kickStaminaCost, Is.GreaterThan(0f));
        }

        // --- Cooldown ---

        [Test]
        public void Cooldown_NoKickYet_Ready()
        {
            Assert.That(KickRules.CooldownRemaining(5f, float.NegativeInfinity, 3f), Is.EqualTo(0f));
        }

        [Test]
        public void Cooldown_CountsFromTheKickStart()
        {
            Assert.That(KickRules.CooldownRemaining(11f, 10f, 3f), Is.EqualTo(2f).Within(0.0001f));
            Assert.That(KickRules.CooldownRemaining(13f, 10f, 3f), Is.EqualTo(0f));
            Assert.That(KickRules.CooldownRemaining(20f, 10f, 3f), Is.EqualTo(0f));
        }

        // --- Stamina drain ---

        [Test]
        public void Drain_TakesWhatIsLeft_NeverFails()
        {
            var config = ScriptableObject.CreateInstance<CombatConfigSO>();
            config.baseStaminaPool = 100f;
            var go = new GameObject("KickDrainTest");
            try
            {
                var stamina = go.AddComponent<StaminaSystem>();
                typeof(StaminaSystem).GetField("_config", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(stamina, config);
                typeof(StaminaSystem).GetField("_currentStamina", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(stamina, 20f);
                Assert.That(stamina.Drain(30f), Is.EqualTo(20f));
                Assert.That(stamina.CurrentStamina, Is.EqualTo(0f));
                Assert.That(stamina.Drain(30f), Is.EqualTo(0f));
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(config);
            }
        }

        // --- Asset wiring ---

        [Test]
        public void Clip_HasKickHitWindowAndRecovery_NoComboWindow()
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(CLIP);
            Assert.That(importer, Is.Not.Null);
            var events = importer.clipAnimations[0].events;
            var on = events.Single(e => e.functionName == "HitboxEnable");
            var off = events.Single(e => e.functionName == "HitboxDisable");
            var close = events.Single(e => e.functionName == "ComboWindowClose");
            Assert.That(on.stringParameter, Is.EqualTo(EntityMeleeAttacker.KICK_HITBOX_ID));
            Assert.That(off.stringParameter, Is.EqualTo(EntityMeleeAttacker.KICK_HITBOX_ID));
            Assert.That(on.time, Is.LessThan(off.time));
            Assert.That(off.time, Is.LessThan(close.time));
            Assert.That(events.Any(e => e.functionName == "ComboWindowOpen"), Is.False);
        }

        [Test]
        public void Controller_KickState_IsAnAttackStateWithBothSmbs()
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(CONTROLLER);
            Assert.That(ac.parameters.Any(p => p.name == "Kick" && p.type == AnimatorControllerParameterType.Trigger));
            var state = ac.layers[0].stateMachine.states.Select(s => s.state).Single(s => s.name == "Kick_State");
            Assert.That(state.tag, Is.EqualTo("Attack"));
            Assert.That(state.motion, Is.Not.Null);
            var player = state.behaviours.OfType<SMB_AttackState>().Single();
            var npc = state.behaviours.OfType<SMB_EntityAttackState>().Single();
            Assert.That(new SerializedObject(player).FindProperty("attackIndex").intValue, Is.EqualTo(CombatConfigSO.KICK_ATTACK_INDEX));
            Assert.That(new SerializedObject(npc).FindProperty("attackIndex").intValue, Is.EqualTo(CombatConfigSO.KICK_ATTACK_INDEX));
            var entry = ac.layers[0].stateMachine.anyStateTransitions.Single(t => t.destinationState == state);
            Assert.That(entry.conditions.Any(c => c.parameter == "Kick" && c.mode == AnimatorConditionMode.If));
            Assert.That(entry.canTransitionToSelf, Is.True, "Q in the kick's recovery kicks again");
            // Same exits as Attack_N: block, recovery restart into Attack_1, move cancel, and the exit time.
            Assert.That(state.transitions.Any(t => t.conditions.Any(c => c.parameter == "IsBlocking")));
            Assert.That(state.transitions.Any(t => t.destinationState != null && t.destinationState.name == "Attack_1_State" &&
                t.conditions.Any(c => c.parameter == "AttackCancel") && t.conditions.Any(c => c.parameter == "Attack_1")));
            Assert.That(state.transitions.Any(t => t.conditions.Length == 1 && t.conditions[0].parameter == "AttackCancel"));
            Assert.That(state.transitions.Any(t => t.hasExitTime && t.conditions.Length == 0));
        }

        [Test]
        public void Player_HasAFootKickHitbox()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(PLAYER);
            var combat = player.GetComponent<PlayerCombat>();
            var kick = new SerializedObject(combat).FindProperty("_kickHitbox").objectReferenceValue as GameObject;
            Assert.That(kick, Is.Not.Null);
            Assert.That(kick.GetComponent<WeaponHitbox>(), Is.Not.Null);
            Assert.That(kick.transform.parent.name, Does.Contain("RightFoot"));
        }

        [Test]
        public void Npc_HasTheKickHitboxAndConfig()
        {
            var npc = AssetDatabase.LoadAssetAtPath<GameObject>(NPC);
            var attacker = npc.GetComponent<EntityMeleeAttacker>();
            var entry = attacker.Hitboxes.Single(h => h.Id == EntityMeleeAttacker.KICK_HITBOX_ID);
            Assert.That(entry.Hitbox, Is.Not.Null);
            Assert.That(entry.Hitbox.transform.parent.name, Does.Contain("RightFoot"));
            Assert.That(new SerializedObject(attacker).FindProperty("_combatConfig").objectReferenceValue, Is.Not.Null);
        }

        [Test]
        public void Input_KickIsBoundToQ()
        {
            // Both copies: the .inputactions asset and the JSON embedded in the generated class (what runs).
            var file = UnityEngine.InputSystem.InputActionAsset.FromJson(System.IO.File.ReadAllText(INPUT));
            try { Assert.That(file.FindAction("Player/Kick", throwIfNotFound: true).bindings.Any(b => b.path == "<Keyboard>/q")); }
            finally { Object.DestroyImmediate(file); }
            var runtime = new InputSystem_Actions(); // its Dispose uses Destroy (play mode only): free the asset by hand
            try { Assert.That(runtime.Player.Kick.bindings.Any(b => b.path == "<Keyboard>/q")); }
            finally { Object.DestroyImmediate(runtime.asset); }
        }

        [Test]
        public void Skill_IsInTheCatalog()
        {
            var skill = AssetDatabase.LoadAssetAtPath<SkillSO>(SKILL);
            var catalog = AssetDatabase.LoadAssetAtPath<SkillCatalogSO>(CATALOG);
            var config = AssetDatabase.LoadAssetAtPath<CombatConfigSO>(CONFIG);
            Assert.That(skill, Is.Not.Null);
            Assert.That(skill.skillId, Is.EqualTo(config.kickSkillId));
            Assert.That(skill.lpCost, Is.EqualTo(10));
            Assert.That(catalog.skills, Does.Contain(skill));
        }
    }
}
