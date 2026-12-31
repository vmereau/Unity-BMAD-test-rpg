using System.Collections.Generic;
using Game.World;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    public class PassOpeningRulesTests
    {
        [TestCase(true, false, true, true, true, PassStart.Over)]
        [TestCase(false, true, false, false, false, PassStart.Over, TestName = "OldSaveWithArrivalDone_NeverPlays")]
        [TestCase(false, false, false, false, false, PassStart.NewGame)]
        [TestCase(false, false, true, false, false, PassStart.Evening)]
        [TestCase(false, false, true, true, false, PassStart.RollCall)]
        [TestCase(false, false, true, true, true, PassStart.March)]
        public void StartAt(bool over, bool arrival, bool begun, bool morning, bool rollCall, PassStart expected) =>
            Assert.AreEqual(expected, PassOpeningRules.StartAt(over, arrival, begun, morning, rollCall));

        [TestCase(19, false)]
        [TestCase(23, false)]
        [TestCase(0, false)]
        [TestCase(4, false)]
        [TestCase(5, true)]
        [TestCase(18, true)]
        public void IsMorning(int hour, bool expected) => Assert.AreEqual(expected, PassOpeningRules.IsMorning(hour, 5, 19));

        [TestCase(false, true, true, 999f, false)]
        [TestCase(true, false, false, 10f, false)]
        [TestCase(true, true, false, 0f, true)]
        [TestCase(true, false, true, 0f, true)]
        [TestCase(true, false, false, 150f, true)]
        public void OfferReady(bool met, bool ate, bool fought, float since, bool expected) =>
            Assert.AreEqual(expected, PassOpeningRules.OfferReady(met, ate, fought, since, 150f));

        [TestCase(5f, 40f, 20f, false, true)]
        [TestCase(30f, 50f, 20f, false, false)]
        [TestCase(30f, 5f, 40f, false, true, TestName = "PlayerAhead_TheWorkerFollows")]
        [TestCase(30f, 0f, 1f, true, false, TestName = "AtTheEdge_HeWaitsForThePlayer")]
        public void WorkerGoesOn(float distance, float playerToEdge, float workerToEdge, bool last, bool expected) =>
            Assert.AreEqual(expected, PassOpeningRules.WorkerGoesOn(distance, 9f, playerToEdge, workerToEdge, last));

        [TestCase(false, 2f, 3, 3, MarchStep.Walking)]
        [TestCase(true, 30f, 1, 3, MarchStep.WaitForPlayer)]
        [TestCase(true, 30f, 6, 3, MarchStep.Advance, TestName = "PlayerAhead_TheConvoyFollows")]
        [TestCase(true, 5f, 3, 3, MarchStep.Advance)]
        [TestCase(true, 5f, 9, 9, MarchStep.AtTheGate)]
        public void March(bool arrived, float distance, int playerPoint, int point, MarchStep expected) =>
            Assert.AreEqual(expected, PassOpeningRules.March(arrived, distance, 18f, playerPoint, point, 9));

        [Test]
        public void Nearest_IgnoresHeight()
        {
            var lane = new List<Vector3> { new Vector3(0f, 60f, 0f), new Vector3(20f, 0f, 0f) };
            Assert.AreEqual(1, PassOpeningRules.Nearest(lane, new Vector3(15f, 60f, 0f)));
            Assert.AreEqual(-1, PassOpeningRules.Nearest(new List<Vector3>(), Vector3.zero));
        }

        [Test]
        public void Leap_StartsAndEndsOnTheStones()
        {
            Vector3 a = new Vector3(0f, 60f, 4f), b = new Vector3(0f, 59.8f, 0f);
            Assert.AreEqual(a, PassOpeningRules.Leap(a, b, 1f, 0f));
            Assert.AreEqual(b, PassOpeningRules.Leap(a, b, 1f, 1f));
            Assert.AreEqual(60.9f, PassOpeningRules.Leap(a, b, 1f, 0.5f).y, 0.001f);
        }
    }
}
