using Game.AI;
using NUnit.Framework;

namespace Tests.EditMode
{
    /// <summary>
    /// <see cref="EntityBrain.IsSoloFight"/>: a solo brawl (scripted beat) is closed to defenders only while its target is
    /// still the brain's current target (spec-arrival-solo-beating).
    /// </summary>
    public class EntityBrainSoloFightTests
    {
        [Test]
        public void SameTarget_IsSolo()
        {
            object victim = new object();
            Assert.IsTrue(EntityBrain.IsSoloFight(victim, victim));
        }

        [Test]
        public void DifferentTarget_IsNotSolo()
        {
            // The Warden beating Fabien retargets the player who hit him: colleagues defend him again.
            Assert.IsFalse(EntityBrain.IsSoloFight(new object(), new object()));
        }

        [Test]
        public void NoSoloTarget_IsNotSolo()
        {
            Assert.IsFalse(EntityBrain.IsSoloFight(null, new object()));
            Assert.IsFalse(EntityBrain.IsSoloFight(null, null));
        }

        [Test]
        public void TargetCleared_IsNotSolo()
        {
            Assert.IsFalse(EntityBrain.IsSoloFight(new object(), null));
        }
    }
}
