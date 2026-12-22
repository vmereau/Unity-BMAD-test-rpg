using Game.World;
using NUnit.Framework;

namespace Tests.EditMode
{
    public class ClockHearthTests
    {
        [TestCase(6f, 0f)]      // the fire is only just being worked up
        [TestCase(6.25f, 0.5f)]
        [TestCase(6.5f, 1f)]
        [TestCase(12f, 1f)]
        [TestCase(20.5f, 1f)]
        [TestCase(20.75f, 0.5f)]
        [TestCase(21f, 0f)]     // banked when he goes to bed
        [TestCase(23f, 0f)]
        [TestCase(0f, 0f)]
        [TestCase(5.99f, 0f)]
        public void WorkLevel_FollowsTheWorkingHours(float hour, float expected)
        {
            Assert.That(ClockHearth.WorkLevel(hour, 6f, 21f, 0.5f), Is.EqualTo(expected).Within(0.001f));
        }

        [Test]
        public void WorkLevel_NoRamp_IsAHardSwitch()
        {
            Assert.That(ClockHearth.WorkLevel(6f, 6f, 21f, 0f), Is.EqualTo(1f));
            Assert.That(ClockHearth.WorkLevel(21f, 6f, 21f, 0f), Is.EqualTo(0f));
        }
    }
}
