using Game.World;
using NUnit.Framework;

namespace Tests.EditMode
{
    public class BuriedLightTests
    {
        [TestCase(-0.2f, true)]   // in the tunnel
        [TestCase(2.3f, true)]    // near the top of its rooms
        [TestCase(3.9f, false)]   // in the house above
        public void Burns_OnlyWhileTheEyeCanBeInItsRooms(float eye, bool burns) =>
            Assert.AreEqual(burns, BuriedLight.InSight(eye, 1f, 1.4f));

        [Test]
        public void WithAFloor_IsOutOnTheLevelBelowToo()
        {
            Assert.IsTrue(BuriedLight.InSight(1.7f, 2f, 7f, 3.2f));
            Assert.IsFalse(BuriedLight.InSight(-5f, 2f, 7f, 3.2f));
            Assert.IsFalse(BuriedLight.InSight(12f, 2f, 7f, 3.2f));
        }
    }
}
