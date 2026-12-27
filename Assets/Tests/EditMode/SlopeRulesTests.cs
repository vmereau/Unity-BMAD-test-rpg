using Game.Player;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    public class SlopeRulesTests
    {
        private const float LIMIT = 45f;
        private const float GRAVITY = 9.81f;

        // Ground at this angle that falls away towards +x.
        private static Vector3 Slope(float degrees) => Quaternion.Euler(0f, 0f, -degrees) * Vector3.up;

        [TestCase(0f, true)]
        [TestCase(44f, true)]
        [TestCase(46f, false)]
        [TestCase(86f, false)]
        [TestCase(95f, false)]
        public void IsWalkable_UpToTheLimit(float degrees, bool walkable) =>
            Assert.AreEqual(walkable, SlopeRules.IsWalkable(Slope(degrees), LIMIT));

        [Test]
        public void IsWalkable_NoSurface_IsNot() => Assert.IsFalse(SlopeRules.IsWalkable(Vector3.zero, LIMIT));

        [Test]
        public void IsWalkable_TwoFacesThatHoldHim_TheirSumIs() =>
            Assert.IsTrue(SlopeRules.IsWalkable(Slope(60f) + Slope(-60f), LIMIT));

        [Test]
        public void Downhill_FollowsTheSurfaceDown()
        {
            Vector3 down = SlopeRules.Downhill(Slope(60f));
            Assert.AreEqual(1f, down.magnitude, 0.001f);
            Assert.AreEqual(Mathf.Cos(60f * Mathf.Deg2Rad), down.x, 0.001f);
            Assert.AreEqual(-Mathf.Sin(60f * Mathf.Deg2Rad), down.y, 0.001f);
        }

        [Test]
        public void Acceleration_NothingAtTheLimit_NearlyAFallOnACliff()
        {
            Assert.AreEqual(0f, SlopeRules.Acceleration(Slope(LIMIT), LIMIT, GRAVITY), 0.001f);
            Assert.AreEqual(0f, SlopeRules.Acceleration(Slope(20f), LIMIT, GRAVITY), 0.001f, "never uphill");
            float steep = SlopeRules.Acceleration(Slope(60f), LIMIT, GRAVITY);
            Assert.Greater(steep, 0f);
            Assert.Greater(SlopeRules.Acceleration(Slope(80f), LIMIT, GRAVITY), steep);
            Assert.AreEqual(GRAVITY, SlopeRules.Acceleration(Slope(90f), LIMIT, GRAVITY), 0.001f);
        }

        [Test]
        public void Sideways_NeitherUpNorDownTheSlope([Values(-3f, 0f, 3f)] float alongTheFall)
        {
            Vector3 sideways = SlopeRules.Sideways(new Vector3(alongTheFall, 0f, 2f), Slope(60f));
            Assert.AreEqual(0f, Vector3.Distance(new Vector3(0f, 0f, 2f), sideways), 0.001f);
        }
    }
}
