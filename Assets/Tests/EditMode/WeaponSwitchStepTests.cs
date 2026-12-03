using System.Linq;
using Game.Animations;
using Game.Combat;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// Leg step under a standing sword draw / sheathe (spec-sword-drawn-animation-polish): the pure rule, the two baked
    /// clips and the Base states built by <c>Tools/Characters/Build Weapon Switch Step States</c>.
    /// </summary>
    public class WeaponSwitchStepTests
    {
        private const string CONTROLLER = "Assets/_Game/Art/Characters/Humanoids/Controllers/Humanoid_Template.controller";
        private const string FOLDER = "Assets/_Game/Art/Characters/Humanoids/Animations/Combat/one handed/sword and shield/";

        [Test]
        public void Rule_StandingStillWithAStanceWeapon_Steps() =>
            Assert.That(WeaponSwitchStepRule.ShouldStep(true, false, false, false, false), Is.True);

        [TestCase(false, false, false, false, false, TestName = "Rule_WeaponWithoutItsOwnStance_NoStep")]
        [TestCase(true, true, false, false, false, TestName = "Rule_Moving_NoStep")]
        [TestCase(true, false, true, false, false, TestName = "Rule_Airborne_NoStep")]
        [TestCase(true, false, false, true, false, TestName = "Rule_Sneaking_NoStep")]
        [TestCase(true, false, false, false, true, TestName = "Rule_Swimming_NoStep")]
        public void Rule_NoStep(bool ownStance, bool moving, bool airborne, bool sneaking, bool swimming) =>
            Assert.That(WeaponSwitchStepRule.ShouldStep(ownStance, moving, airborne, sneaking, swimming), Is.False);

        [TestCase("Sword Draw Step.anim", 20 / 30f)]
        [TestCase("Sword Sheathe Step.anim", 22 / 30f)]
        public void Clip_HumanoidWithFootGoals_NoLoopNoEvents(string file, float length)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(FOLDER + file);
            Assert.That(clip, Is.Not.Null, file);
            Assert.That(clip.length, Is.EqualTo(length).Within(0.005f));
            Assert.That(clip.isHumanMotion, Is.True);
            Assert.That(clip.isLooping, Is.False);
            Assert.That(AnimationUtility.GetAnimationEvents(clip), Is.Empty);
            var properties = AnimationUtility.GetCurveBindings(clip).Select(b => b.propertyName).ToArray();
            foreach (string goal in new[] { "RootT.y", "RootQ.w", "LeftFootT.y", "LeftFootQ.w", "RightFootT.y", "RightFootQ.w" })
                Assert.That(properties, Does.Contain(goal), $"{file}: {goal} (Foot IK follows the foot goals)");
        }

        // Both feet change place (the curves store the goal relative to the body, which turns 56 degrees: x is the axis that shows it).
        [TestCase("Sword Draw Step.anim")]
        [TestCase("Sword Sheathe Step.anim")]
        public void Clip_EndsOnADifferentStanceThanItStarts(string file)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(FOLDER + file);
            foreach (string foot in new[] { "LeftFootT.x", "RightFootT.x" })
            {
                var curve = AnimationUtility.GetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), foot));
                Assert.That(Mathf.Abs(curve.Evaluate(clip.length) - curve.Evaluate(0f)), Is.GreaterThan(0.1f), $"{file}: {foot} moves");
            }
        }

        [TestCase("DrawStep_State", "Sword Draw Step", HumanoidAnimationBridge.DRAW_STEP_PARAM)]
        [TestCase("SheatheStep_State", "Sword Sheathe Step", HumanoidAnimationBridge.SHEATHE_STEP_PARAM)]
        public void BaseState_FromLocomotionOnItsTrigger_FootIk_BackOnEndOrMove(string stateName, string clipName, string trigger)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(CONTROLLER);
            Assert.That(controller.parameters.Any(p => p.name == trigger && p.type == AnimatorControllerParameterType.Trigger), $"trigger {trigger}");
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState state = machine.states.Select(c => c.state).FirstOrDefault(s => s.name == stateName);
            AnimatorState locomotion = machine.states.Select(c => c.state).First(s => s.name == "LockOn Locomotion");
            Assert.That(state, Is.Not.Null, stateName);
            Assert.That(state.motion != null ? state.motion.name : null, Is.EqualTo(clipName));
            Assert.That(state.iKOnFeet, Is.True, "Foot IK: the feet follow the clip's goals");
            Assert.That(state.tag, Is.Empty, "no FullBody / Attack tag: the UpperBody draw arm stays on top");
            Assert.That(state.speedParameterActive && state.speedParameter == "WeaponSwitchSpeed", "runs at the switch speed");
            Assert.That(state.behaviours, Is.Empty);

            AnimatorStateTransition enter = locomotion.transitions.Single(t => t.destinationState == state);
            Assert.That(enter.hasExitTime, Is.False);
            Assert.That(enter.conditions.Single().parameter, Is.EqualTo(trigger));
            Assert.That(machine.anyStateTransitions.Any(t => t.destinationState == state), Is.False, "entered from locomotion only");

            AnimatorStateTransition crouch = state.transitions.Single(t => t.destinationState != locomotion);
            Assert.That(crouch.destinationState.name, Is.EqualTo("Stand To Sneak"), "sneak pressed during the step crouches at once");
            Assert.That(crouch.conditions.Single().parameter, Is.EqualTo("IsSneaking"));
            Assert.That(crouch.hasExitTime, Is.False);
            Assert.That(state.transitions.Count(t => t.hasExitTime && t.conditions.Length == 0), Is.EqualTo(1), "one exit at the end");
            var moves = state.transitions.Where(t => !t.hasExitTime && t.destinationState == locomotion).ToArray();
            Assert.That(moves.Length, Is.EqualTo(4), "moving ends the step at once");
            Assert.That(moves.Select(t => t.conditions.Single().parameter).OrderBy(p => p),
                Is.EqualTo(new[] { "VelocityX", "VelocityX", "VelocityZ", "VelocityZ" }));
        }
    }
}
