using Game.AI;
using Game.Combat;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Edit Mode tests for the fighter tools and tiers (spec-arena-fights-3-fighter-ai): kick on a held guard, pressing a target
/// that backs off or heals, the fists-only fourth combo step, the tools' defaults and the three tier styles.
/// </summary>
public class FighterAiTests
{
    private const string STYLES = "Assets/_Game/Data/Entities/CombatStyles/";
    private const string FIGHTER = "Assets/_Game/Data/NPCs/SandboxFighter/NPC_SandboxFighter.asset";

    // AttackRange 1.8 + ring margin 1.2 → ring 3.0; approach beyond 4.5.
    private static CombatTacticsInput Input(float distance, bool press, float circleElapsed = 0f, bool hasToken = false,
        bool tokenAvailable = true, bool attackReady = true) => new CombatTacticsInput
    {
        Distance = distance,
        AttackRange = 1.8f,
        RingMargin = 1.2f,
        ApproachMargin = 1.5f,
        BackOffFraction = 0.6f,
        Aggression = 0.5f,
        CircleElapsed = circleElapsed,
        CircleTime = 2f,
        HasToken = hasToken,
        TokenAvailable = tokenAvailable,
        AttackReady = attackReady,
        Press = press,
    };

    // --- Kick on a held guard ---

    [Test]
    public void WantsKick_GuardHeldLongEnough_Kicks() =>
        Assert.IsTrue(FighterRules.WantsKick(1.5f, 1.5f, true, 0.79f, 0.8f));

    [Test]
    public void WantsKick_GuardTapped_NoKick() =>
        Assert.IsFalse(FighterRules.WantsKick(1.5f, 1.4f, true, 0f, 1f));

    [Test]
    public void WantsKick_StyleWithoutKick_NeverKicks() =>
        Assert.IsFalse(FighterRules.WantsKick(0f, 10f, true, 0f, 1f));

    [Test]
    public void WantsKick_KickNotReady_NoKick() =>
        Assert.IsFalse(FighterRules.WantsKick(1.5f, 3f, false, 0f, 1f));

    [Test]
    public void WantsKick_RollFails_NoKick() =>
        Assert.IsFalse(FighterRules.WantsKick(1.5f, 3f, true, 0.8f, 0.8f));

    [Test]
    public void GuardHeld_GrowsWhileGuarding_ResetsWhenDropped()
    {
        float held = FighterRules.AdvanceGuardHeld(1f, true, 0.5f);
        Assert.AreEqual(1.5f, held, 0.0001f);
        Assert.AreEqual(0f, FighterRules.AdvanceGuardHeld(held, false, 0.5f));
    }

    // --- Backing off ---

    [Test]
    public void OpeningSpeed_TargetMovingAway_IsPositive()
    {
        // Entity at the origin, target 2 m ahead on +Z steps 0.1 m further in 0.1 s → 1 m/s away.
        float speed = FighterRules.OpeningSpeed(Vector3.zero, new Vector3(0f, 0f, 2f), new Vector3(0f, 0f, 2.1f), 0.1f);
        Assert.AreEqual(1f, speed, 0.0001f);
    }

    [Test]
    public void OpeningSpeed_TargetSidestepping_IsZero()
    {
        // A 0.1 m sidestep at 2 m opens the distance by ~0.005 m: 0.05 m/s, far below any retreat speed.
        float speed = FighterRules.OpeningSpeed(Vector3.zero, new Vector3(0f, 0f, 2f), new Vector3(0.1f, 0f, 2f), 0.1f);
        Assert.AreEqual(0f, speed, 0.1f);
    }

    [Test]
    public void OpeningSpeed_EntityBackingOff_DoesNotCountAsTargetRetreat()
    {
        // The target stands still: the entity's own move never makes it a retreat.
        Vector3 target = new Vector3(0f, 0f, 2f);
        Assert.AreEqual(0f, FighterRules.OpeningSpeed(new Vector3(0f, 0f, -0.5f), target, target, 0.1f), 0.0001f);
    }

    [Test]
    public void OpeningSpeed_ZeroDeltaTime_IsZero() =>
        Assert.AreEqual(0f, FighterRules.OpeningSpeed(Vector3.zero, Vector3.forward, Vector3.forward * 2f, 0f));

    [Test]
    public void SmoothSpeed_MovesTowardTheRawSpeed()
    {
        float s = FighterRules.SmoothSpeed(0f, 2f, 0.05f);
        Assert.Greater(s, 0f);
        Assert.Less(s, 2f);
    }

    [Test]
    public void Retreat_GrowsAboveTheSpeed_ResetsBelow()
    {
        float elapsed = FighterRules.AdvanceRetreat(0.3f, 1.3f, 1.2f, 0.2f);
        Assert.AreEqual(0.5f, elapsed, 0.0001f);
        Assert.AreEqual(0f, FighterRules.AdvanceRetreat(elapsed, 1.1f, 1.2f, 0.2f));
    }

    [Test]
    public void WantsPress_BackedOffLongEnough_Presses() =>
        Assert.IsTrue(FighterRules.WantsPress(true, 0.5f, 0.5f, false, false));

    [Test]
    public void WantsPress_BackedOffTooShort_NoPress() =>
        Assert.IsFalse(FighterRules.WantsPress(true, 0.4f, 0.5f, false, false));

    [Test]
    public void WantsPress_RetreatTimeZero_StillNeedsARetreat() =>
        Assert.IsFalse(FighterRules.WantsPress(true, 0f, 0f, false, false));

    [Test]
    public void WantsPress_Healing_Presses() =>
        Assert.IsTrue(FighterRules.WantsPress(false, 0f, 0.5f, true, true));

    [Test]
    public void WantsPress_FlagsOff_NeverPresses() =>
        Assert.IsFalse(FighterRules.WantsPress(false, 5f, 0.5f, false, true));

    // --- Press in the tactical decision ---

    [Test]
    public void Decide_Press_AttacksWithoutCircleTime() =>
        Assert.AreEqual(CombatAction.Attack, CombatTacticsRules.Decide(Input(3f, press: true), 0.99f));

    [Test]
    public void Decide_Press_AttacksBeyondTheRing() =>
        Assert.AreEqual(CombatAction.Attack, CombatTacticsRules.Decide(Input(8f, press: true), 0.99f));

    [Test]
    public void Decide_PressWithoutFreeToken_UsualDecision() =>
        Assert.AreEqual(CombatAction.Approach, CombatTacticsRules.Decide(Input(8f, press: true, tokenAvailable: false), 0f));

    [Test]
    public void Decide_PressNotReady_UsualDecision() =>
        Assert.AreEqual(CombatAction.Circle, CombatTacticsRules.Decide(Input(3f, press: true, attackReady: false), 0f));

    [Test]
    public void Decide_NoPress_CirclesBeforeCircleTime() =>
        Assert.AreEqual(CombatAction.Circle, CombatTacticsRules.Decide(Input(3f, press: false), 0f));

    // --- Fourth step: fists only ---

    [Test]
    public void ComboCap_Unarmed_KeepsFour() => Assert.AreEqual(4, AttackComboPlan.MaxSteps(4, false));

    [Test]
    public void ComboCap_Armed_CapsAtThree() => Assert.AreEqual(3, AttackComboPlan.MaxSteps(4, true));

    [Test]
    public void ComboCap_Armed_ShorterDriverUnchanged() => Assert.AreEqual(1, AttackComboPlan.MaxSteps(1, true));

    [Test]
    public void ComboPlan_FourHitsWithFourSteps_AdvancesToFour()
    {
        var plan = new AttackComboPlan();
        plan.Begin(4, AttackComboPlan.MaxSteps(4, false));
        int last = 0;
        while (plan.TryAdvance(out int next)) last = next;
        Assert.AreEqual(4, last);
    }

    private class FourStepDriver : Game.Animations.AIAnimationDriver
    {
        public override int MaxComboSteps => 4;
    }

    [Test]
    public void BeginAttack_FourHits_Unarmed_PlaysFour_Armed_PlaysThree()
    {
        LogAssert.ignoreFailingMessages = true;
        var go = new GameObject("Fighter");
        var weapon = ScriptableObject.CreateInstance<Game.Inventory.SwordSO>();
        try
        {
            var attacker = go.AddComponent<EntityMeleeAttacker>();
            var driver = go.AddComponent<FourStepDriver>();
            var so = new SerializedObject(attacker);
            so.FindProperty("_animationDriver").objectReferenceValue = driver;
            so.ApplyModifiedPropertiesWithoutUndo();

            attacker.BeginAttack(10f, 4);
            Assert.AreEqual(4, attacker.ComboHits, "fists");

            attacker.SetWieldedWeapon(weapon);
            attacker.BeginAttack(10f, 4);
            Assert.AreEqual(3, attacker.ComboHits, "armed");
        }
        finally
        {
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(weapon);
            LogAssert.ignoreFailingMessages = false;
        }
    }

    // --- Data ---

    [Test]
    public void NewStyle_ToolsOffByDefault()
    {
        var style = ScriptableObject.CreateInstance<CombatStyleSO>();
        try
        {
            Assert.AreEqual(0f, style.kickGuardTime);
            Assert.IsFalse(style.pressRetreatingTarget);
            Assert.IsFalse(style.pressHealingTarget);
        }
        finally { Object.DestroyImmediate(style); }
    }

    [Test]
    public void GuardAndBanditStyles_HaveNoFighterTools()
    {
        foreach (string name in new[] { "CombatStyle_CompanyGuard", "CombatStyle_Bandit" })
        {
            var style = AssetDatabase.LoadAssetAtPath<CombatStyleSO>(STYLES + name + ".asset");
            Assert.IsNotNull(style, name);
            Assert.AreEqual(0f, style.kickGuardTime, name);
            Assert.IsFalse(style.pressRetreatingTarget || style.pressHealingTarget, name);
        }
    }

    [Test]
    public void UntrainedTier_NoTools_RareBlocks()
    {
        var s = AssetDatabase.LoadAssetAtPath<CombatStyleSO>(STYLES + "CombatStyle_Untrained.asset");
        Assert.IsNotNull(s);
        Assert.AreEqual(0f, s.kickGuardTime);
        Assert.IsFalse(s.pressRetreatingTarget || s.pressHealingTarget);
        Assert.AreEqual(0f, s.drinkHealthThreshold);
        Assert.AreEqual(0f, s.perfectBlockChance);
        Assert.LessOrEqual(s.blockChance, 0.1f);
        var trained = AssetDatabase.LoadAssetAtPath<CombatStyleSO>(STYLES + "CombatStyle_Trained.asset");
        Assert.Greater(s.aggression, trained.aggression, "wild: more aggressive than Trained");
        Assert.Less(s.circleTimeMax, trained.circleTimeMin, "short circling");
    }

    [Test]
    public void TrainedTier_BlocksDrinksKicks_NoPress()
    {
        var s = AssetDatabase.LoadAssetAtPath<CombatStyleSO>(STYLES + "CombatStyle_Trained.asset");
        Assert.IsNotNull(s);
        Assert.AreEqual(0.5f, s.blockChance, 0.0001f);
        Assert.Greater(s.perfectBlockChance, 0f);
        Assert.AreEqual(0.35f, s.drinkHealthThreshold, 0.0001f);
        Assert.AreEqual(2f, s.kickGuardTime, 0.0001f);
        Assert.AreEqual(0.5f, s.kickChance, 0.0001f);
        Assert.IsFalse(s.pressRetreatingTarget || s.pressHealingTarget);
    }

    [Test]
    public void ExpertTier_AllTools_FasterKickThanTrained()
    {
        var s = AssetDatabase.LoadAssetAtPath<CombatStyleSO>(STYLES + "CombatStyle_Expert.asset");
        var trained = AssetDatabase.LoadAssetAtPath<CombatStyleSO>(STYLES + "CombatStyle_Trained.asset");
        Assert.IsNotNull(s);
        Assert.AreEqual(0.45f, s.blockChance, 0.0001f);
        Assert.Greater(s.perfectBlockChance, trained.perfectBlockChance);
        Assert.AreEqual(0.4f, s.drinkHealthThreshold, 0.0001f);
        Assert.AreEqual(1.5f, s.kickGuardTime, 0.0001f);
        Assert.AreEqual(0.8f, s.kickChance, 0.0001f);
        Assert.IsTrue(s.pressRetreatingTarget && s.pressHealingTarget);
    }

    [Test]
    public void SandboxFighter_CommittedOnExpert()
    {
        var fighter = AssetDatabase.LoadMainAssetAtPath(FIGHTER);
        Assert.IsNotNull(fighter);
        var style = new SerializedObject(fighter).FindProperty("_combatStyle").objectReferenceValue;
        Assert.IsNotNull(style);
        Assert.AreEqual("CombatStyle_Expert", style.name, "committed on Expert (the dev menu changes it while testing)");
    }

    // --- Tells ---

    [Test]
    public void PlayerCombat_ShowsCombatTells() =>
        Assert.IsTrue(typeof(ICombatTells).IsAssignableFrom(typeof(PlayerCombat)));
}
