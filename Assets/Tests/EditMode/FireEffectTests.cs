using Game.World;
using NUnit.Framework;

namespace Tests.EditMode
{
    public class FireEffectTests
    {
        [TestCase(true, 9f, 6.75f, 100f, true)]     // a worked hearth, 10 m away
        [TestCase(true, 4.5f, 6.75f, 100f, false)]  // banked to embers: light, no flame
        [TestCase(false, 9f, 0f, 100f, false)]      // a night fire by day
        [TestCase(true, 0f, 0f, 100f, false)]       // the first instant of dusk
        [TestCase(true, 9f, 0f, 3600f, true)]       // on the cull distance
        [TestCase(true, 9f, 0f, 3601f, false)]
        public void ShouldBurn_FollowsTheLightAndTheDistance(bool lit, float intensity, float min, float sqrDistance, bool expected)
        {
            Assert.That(FireEffect.ShouldBurn(lit, intensity, min, sqrDistance, 60f), Is.EqualTo(expected));
        }

        [Test]
        public void ShouldBurn_WithoutALight_AlwaysBurnsNearby() =>
            Assert.That(FireEffect.ShouldBurn(true, float.MaxValue, 0f, 1f, 60f), Is.True);
    }
}
