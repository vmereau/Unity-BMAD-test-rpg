using Game.World;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>The hours, the clock jumps and the swing of <see cref="ClockDoors"/> (the tithe barn's cart doors).</summary>
    public class ClockDoorsTests
    {
        [TestCase(5.99f, false)]
        [TestCase(6f, true)]
        [TestCase(12f, true)]
        [TestCase(19.99f, true)]
        [TestCase(20f, false)]
        [TestCase(0f, false)]
        public void DayDoors_OpenFromTheFirstHourToTheLast(float hour, bool open) =>
            Assert.AreEqual(open, ClockDoors.ShouldBeOpen(hour, 6f, 20f));

        [TestCase(23f, true)]
        [TestCase(1f, true)]
        [TestCase(4f, false)]
        [TestCase(12f, false)]
        [TestCase(22f, true)]
        public void HoursMayRunOverMidnight(float hour, bool open) =>
            Assert.AreEqual(open, ClockDoors.ShouldBeOpen(hour, 22f, 4f));

        [Test]
        public void EqualHours_MeanAlwaysOpen()
        {
            Assert.IsTrue(ClockDoors.ShouldBeOpen(0f, 6f, 6f));
            Assert.IsTrue(ClockDoors.ShouldBeOpen(13f, 6f, 6f));
        }

        [Test]
        public void AJump_IsTheFirstFrame_ALoadBackwards_OrASleep()
        {
            Assert.IsTrue(ClockDoors.Jumped(double.NaN, 100d));
            Assert.IsTrue(ClockDoors.Jumped(5000d, 100d));
            Assert.IsTrue(ClockDoors.Jumped(0d, 8d * 3600d));
            Assert.IsFalse(ClockDoors.Jumped(1000d, 1001d));
            Assert.IsFalse(ClockDoors.Jumped(1000d, 1000d));
        }

        [Test]
        public void ABody_TouchesABox_WithinItsRadius_AndOnlyAtItsHeight()
        {
            var centre = new Vector3(0f, 1f, -4.2f);
            var size = new Vector3(4.2f, 1.8f, 0.9f);
            Assert.IsTrue(ClockDoors.Touches(new Vector3(0f, 0f, -4.2f), centre, size), "in the doorway");
            Assert.IsTrue(ClockDoors.Touches(new Vector3(0f, 0f, -4.9f), centre, size), "a shoulder in it");
            Assert.IsFalse(ClockDoors.Touches(new Vector3(0f, 0f, -5.6f), centre, size), "the barn guard's post");
            Assert.IsFalse(ClockDoors.Touches(new Vector3(0f, 3f, -4.2f), centre, size), "on the loft over it");
        }

        [Test]
        public void ALeaf_SwingsFromShutToItsOpenYaw_EitherWay()
        {
            Assert.AreEqual(0f, ClockDoors.YawAt(0f, 170f), 0.001f);
            Assert.AreEqual(170f, ClockDoors.YawAt(1f, 170f), 0.001f);
            Assert.AreEqual(-85f, ClockDoors.YawAt(0.5f, -170f), 0.001f);
        }
    }
}
