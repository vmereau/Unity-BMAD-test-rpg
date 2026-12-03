using Game.Animations;
using Game.Inventory;
using NUnit.Framework;

namespace Tests.EditMode
{
    /// <summary><see cref="OffhandArmRule"/> — weight of the LeftArm layer and the torch fist (spec-sword-shield-take-combo).</summary>
    public class OffhandArmRuleTests
    {
        [Test]
        public void Target_NoPose_IsZero() =>
            Assert.That(OffhandArmRule.Target(OffhandArmPose.None, false, false, false), Is.EqualTo(0f));

        [Test]
        public void Target_TorchInIdleOrLocomotion_IsOne() =>
            Assert.That(OffhandArmRule.Target(OffhandArmPose.TorchHold, false, false, false), Is.EqualTo(1f));

        [Test]
        public void Target_TorchInAttackOrFullBodyState_IsZero() =>
            Assert.That(OffhandArmRule.Target(OffhandArmPose.TorchHold, true, false, false), Is.EqualTo(0f));

        [Test]
        public void Target_TorchInUpperBodyAction_IsZero() =>
            Assert.That(OffhandArmRule.Target(OffhandArmPose.TorchHold, false, true, false), Is.EqualTo(0f),
                "block / draw / sheathe / drink play the clip's left arm");

        [Test]
        public void Target_TorchWhileDown_IsZero() =>
            Assert.That(OffhandArmRule.Target(OffhandArmPose.TorchHold, false, false, true), Is.EqualTo(0f));

        [Test]
        public void LeftHand_Torch_IsFist() =>
            Assert.That(OffhandArmRule.LeftHand(OffhandArmPose.TorchHold, HandPose.ShieldHold), Is.EqualTo(HandPose.Fist));

        [Test]
        public void LeftHand_NoPose_KeepsResolvedPose() =>
            Assert.That(OffhandArmRule.LeftHand(OffhandArmPose.None, HandPose.ShieldHold), Is.EqualTo(HandPose.ShieldHold));

        // spec-sword-drawn-animation-polish: the shield's low ready follows the torch's rule and keeps the shield fingers.
        [TestCase(false, false, false, 1f)]
        [TestCase(true, false, false, 0f)]  // attack / full-body state
        [TestCase(false, true, false, 0f)]  // block, draw / sheathe, drink
        [TestCase(false, false, true, 0f)]  // down
        public void Target_ShieldLowReady(bool fullBody, bool upperAction, bool down, float expected) =>
            Assert.That(OffhandArmRule.Target(OffhandArmPose.ShieldLowReady, fullBody, upperAction, down), Is.EqualTo(expected));

        [Test]
        public void Effective_ShieldLowReady_OnlyOverTheWeaponsOwnStance()
        {
            Assert.That(OffhandArmRule.Effective(OffhandArmPose.ShieldLowReady, true), Is.EqualTo(OffhandArmPose.ShieldLowReady));
            Assert.That(OffhandArmRule.Effective(OffhandArmPose.ShieldLowReady, false), Is.EqualTo(OffhandArmPose.None), "axe / carry pose");
            Assert.That(OffhandArmRule.Effective(OffhandArmPose.TorchHold, false), Is.EqualTo(OffhandArmPose.TorchHold), "the torch is held everywhere");
        }

        [Test]
        public void LeftHand_ShieldLowReady_KeepsShieldHold() =>
            Assert.That(OffhandArmRule.LeftHand(OffhandArmPose.ShieldLowReady, HandPose.ShieldHold), Is.EqualTo(HandPose.ShieldHold));

        [Test]
        public void ResolveOffhandArmPose_ShieldOnlyWhileInHand()
        {
            Assert.That(EquipmentVisuals.ResolveOffhandArmPose(OffhandArmPose.ShieldLowReady, false, false, true, true),
                Is.EqualTo(OffhandArmPose.ShieldLowReady));
            Assert.That(EquipmentVisuals.ResolveOffhandArmPose(OffhandArmPose.ShieldLowReady, false, false, true, false),
                Is.EqualTo(OffhandArmPose.None), "on the back: sheathed or fists");
        }
    }
}
