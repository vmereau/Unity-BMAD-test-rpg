using System.Text;
using Game.Editor.Characters;
using NUnit.Framework;

namespace Tests.EditMode
{
    /// <summary>The climb clips as saved, on the player's rig: hands and feet on the ladder (spec-ladder-climb-contacts).</summary>
    public class LadderClipTests
    {
        [Test]
        public void HandsAndFeet_StayOnTheLadder()
        {
            var report = new StringBuilder();
            (float contact, float slide, float seam, float handOver) = ClimbClipBuilder.Measure(report);
            Assert.Less(contact, 0.02f, "off its rung, stringer or deck\n" + report);
            Assert.Less(slide, 0.02f, "slides while it holds\n" + report);
            Assert.Less(seam, 0.005f, "the loop's end doesn't meet its start\n" + report);
            Assert.Less(handOver, 0.02f, "the step-off clip doesn't start in the loop's pose\n" + report);
        }
    }
}
