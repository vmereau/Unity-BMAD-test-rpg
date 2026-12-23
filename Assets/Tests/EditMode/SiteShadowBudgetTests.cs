using Game.World;
using NUnit.Framework;

namespace Tests.EditMode
{
    /// <summary>Which lamps cast shadows when the atlas can't hold them all.</summary>
    public class SiteShadowBudgetTests
    {
        private const float OUT = float.PositiveInfinity;
        private const int P = SiteShadowBudget.POINT_MAPS, S = SiteShadowBudget.SPOT_MAPS;

        private static bool[] Choose(float[] distances, int[] costs, int budget)
        {
            var wanted = new bool[distances.Length];
            SiteShadowBudget.Choose(distances, costs, budget, wanted);
            return wanted;
        }

        [Test]
        public void NearestLights_AreKept_UpToTheBudget() =>
            CollectionAssert.AreEqual(new[] { false, true, true, false }, Choose(new[] { 9f, -2f, 3f, 20f }, new[] { P, P, P, P }, 2 * P));

        [Test]
        public void ALightOutOfReach_IsNeverKept() =>
            CollectionAssert.AreEqual(new[] { false, true }, Choose(new[] { OUT, 5f }, new[] { P, P }, 10 * P));

        [Test]
        public void ALightThatDoesNotFit_LeavesRoomForASmallerOne() =>
            CollectionAssert.AreEqual(new[] { true, false, true }, Choose(new[] { 1f, 2f, 3f }, new[] { P, P, S }, P + S));

        [Test]
        public void EqualDistances_AreAllConsidered() =>
            CollectionAssert.AreEqual(new[] { true, true, true }, Choose(new[] { 4f, 4f, 4f }, new[] { S, S, S }, 3));

        [Test]
        public void ACastingLight_KeepsItsPlace_UntilAnotherIsNearerByTheHold()
        {
            float casting = SiteShadowBudget.RankDistance(12f, 5f, true, 30f, 2f);
            Assert.Less(casting, SiteShadowBudget.RankDistance(11f, 5f, false, 30f, 2f), "1 m nearer is not enough");
            Assert.Greater(casting, SiteShadowBudget.RankDistance(9.5f, 5f, false, 30f, 2f), "2.5 m nearer is");
        }

        [Test]
        public void TheReach_HoldsACastingLightALittleLonger()
        {
            Assert.AreEqual(OUT, SiteShadowBudget.RankDistance(36f, 5f, false, 30f, 2f));
            Assert.AreEqual(29f, SiteShadowBudget.RankDistance(36f, 5f, true, 30f, 2f), 0.001f);
            Assert.AreEqual(OUT, SiteShadowBudget.RankDistance(38f, 5f, true, 30f, 2f));
        }

        [Test]
        public void OldMarks_AreCleared()
        {
            var wanted = new[] { true };
            SiteShadowBudget.Choose(new[] { OUT }, new[] { P }, 40, wanted);
            Assert.IsFalse(wanted[0]);
        }
    }
}
