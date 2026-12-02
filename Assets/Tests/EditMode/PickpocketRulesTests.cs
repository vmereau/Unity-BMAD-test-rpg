using Game.World;
using NUnit.Framework;

namespace Tests.EditMode
{
    /// <summary>Edit Mode tests for <see cref="PickpocketRules"/> (spec-pickpocket-core).</summary>
    public class PickpocketRulesTests
    {
        private readonly PocketLayer[] _steps = new PocketLayer[3];

        [TestCase(PickpocketTier.None, PocketLayer.Coins, false)]
        [TestCase(PickpocketTier.Beginner, PocketLayer.Coins, true)]
        [TestCase(PickpocketTier.Beginner, PocketLayer.Light, true)]
        [TestCase(PickpocketTier.Beginner, PocketLayer.Heavy, false)]
        [TestCase(PickpocketTier.Expert, PocketLayer.Heavy, true)]
        public void CanReach_ByTier(PickpocketTier tier, PocketLayer layer, bool expected) =>
            Assert.AreEqual(expected, PickpocketRules.CanReach(tier, layer));

        [Test]
        public void BuildSteps_SkipsEmptyAndUnreachableLayers()
        {
            Assert.AreEqual(2, PickpocketRules.BuildSteps(true, true, true, PickpocketTier.Beginner, _steps));
            Assert.AreEqual(PocketLayer.Coins, _steps[0]);
            Assert.AreEqual(PocketLayer.Light, _steps[1]);

            Assert.AreEqual(1, PickpocketRules.BuildSteps(false, true, false, PickpocketTier.Beginner, _steps));
            Assert.AreEqual(PocketLayer.Light, _steps[0]);

            Assert.AreEqual(0, PickpocketRules.BuildSteps(false, false, true, PickpocketTier.Beginner, _steps)); // only heavy left
            Assert.AreEqual(3, PickpocketRules.BuildSteps(true, true, true, PickpocketTier.Expert, _steps));
            Assert.AreEqual(0, PickpocketRules.BuildSteps(true, true, true, PickpocketTier.None, _steps));
        }

        // spec-npc-interaction-prompt-unify: the intent decides Hidden; then nothing reachable > too far > available.
        [TestCase(true, PickpocketTier.Beginner, PickpocketMarkState.Standing, false, false, 1.2f, 1, PickpocketPrompt.Available)]
        [TestCase(true, PickpocketTier.Expert, PickpocketMarkState.Walking, false, false, 1.5f, 2, PickpocketPrompt.Available)]   // reach edge
        [TestCase(true, PickpocketTier.Beginner, PickpocketMarkState.Standing, false, false, 2.5f, 1, PickpocketPrompt.TooFar)]
        [TestCase(true, PickpocketTier.Beginner, PickpocketMarkState.Standing, false, false, 1.2f, 0, PickpocketPrompt.NothingToSteal)]
        [TestCase(true, PickpocketTier.Beginner, PickpocketMarkState.Standing, false, false, 2.5f, 0, PickpocketPrompt.NothingToSteal)] // wins over too far
        [TestCase(true, PickpocketTier.Beginner, PickpocketMarkState.Asleep, false, false, 2.5f, 1, PickpocketPrompt.TooFar)]     // asleep: never Wake
        [TestCase(false, PickpocketTier.Beginner, PickpocketMarkState.Standing, false, false, 1.2f, 1, PickpocketPrompt.Hidden)]  // not sneaking
        [TestCase(true, PickpocketTier.None, PickpocketMarkState.Standing, false, false, 1.2f, 1, PickpocketPrompt.Hidden)]       // untrained
        [TestCase(true, PickpocketTier.Beginner, PickpocketMarkState.Alert, false, false, 1.2f, 1, PickpocketPrompt.Hidden)]      // alert mark
        [TestCase(true, PickpocketTier.Beginner, PickpocketMarkState.Standing, true, false, 1.2f, 1, PickpocketPrompt.Hidden)]    // suspicious
        [TestCase(true, PickpocketTier.Beginner, PickpocketMarkState.Standing, false, true, 1.2f, 1, PickpocketPrompt.Hidden)]    // seen
        [TestCase(true, PickpocketTier.Beginner, PickpocketMarkState.Alert, false, false, 2.5f, 0, PickpocketPrompt.Hidden)]      // no intent hides the reasons
        public void Evaluate_Prompt(bool sneaking, PickpocketTier tier, PickpocketMarkState state, bool suspicious, bool seen,
            float distance, int reachable, PickpocketPrompt expected) =>
            Assert.AreEqual(expected,
                PickpocketRules.Evaluate(sneaking, tier, state, suspicious, seen, distance, 1.5f, reachable));

        [Test]
        public void Difficulty_SubtractsDexterityAndExpertBonus_Clamped()
        {
            Assert.AreEqual(0.30f, PickpocketRules.Difficulty(0.35f, 10, 0.005f, PickpocketTier.Beginner, 0.15f), 0.0001f);
            Assert.AreEqual(0.15f, PickpocketRules.Difficulty(0.35f, 10, 0.005f, PickpocketTier.Expert, 0.15f), 0.0001f);
            Assert.AreEqual(0f, PickpocketRules.Difficulty(0.2f, 30, 0.005f, PickpocketTier.Expert, 0.15f));
            Assert.AreEqual(1f, PickpocketRules.Difficulty(1.5f, 0, 0.005f, PickpocketTier.Beginner, 0.15f));
            Assert.IsTrue(PickpocketRules.IsAutoSuccess(0f));
            Assert.IsFalse(PickpocketRules.IsAutoSuccess(0.01f));
        }

        [Test]
        public void NoticeAndTwitch_NeverPastTwoSeconds_TellComesFirst()
        {
            float notice = PickpocketRules.NoticeTime(0f, 2f, 0.7f);
            Assert.AreEqual(2f, notice, 0.0001f);
            Assert.AreEqual(0.7f, PickpocketRules.NoticeTime(1f, 2f, 0.7f), 0.0001f);
            Assert.AreEqual(1.7f, PickpocketRules.TwitchTime(notice, PickpocketTier.Beginner, 0.3f, 0.5f), 0.0001f);
            Assert.AreEqual(1.5f, PickpocketRules.TwitchTime(notice, PickpocketTier.Expert, 0.3f, 0.5f), 0.0001f);
            Assert.AreEqual(0f, PickpocketRules.TwitchTime(0.2f, PickpocketTier.Expert, 0.3f, 0.5f));
        }

        [Test]
        public void StepsReached_ByHoldTime_ExpertFaster()
        {
            float beginner = PickpocketRules.StepTime(PickpocketTier.Beginner, 0.45f, 1.5f);
            float expert = PickpocketRules.StepTime(PickpocketTier.Expert, 0.45f, 1.5f);
            var both = new[] { PocketLayer.Coins, PocketLayer.Light, PocketLayer.Heavy };
            Assert.AreEqual(0, PickpocketRules.StepsReached(0.44f, beginner, both, 2));
            Assert.AreEqual(1, PickpocketRules.StepsReached(0.45f, beginner, both, 2));
            Assert.AreEqual(2, PickpocketRules.StepsReached(1.9f, beginner, both, 2)); // capped at the step count
            Assert.AreEqual(3, PickpocketRules.StepsReached(0.9f, expert, both, 3));
        }

        [Test]
        public void StepsReached_LayerKeepsItsDepthWhenCoinsAreGone()
        {
            // Purse already emptied: the light layer still sits two steps deep (no layer-by-layer shortcut).
            var lightOnly = new[] { PocketLayer.Light, PocketLayer.Coins, PocketLayer.Coins };
            Assert.AreEqual(0, PickpocketRules.StepsReached(0.6f, 0.45f, lightOnly, 1));
            Assert.AreEqual(1, PickpocketRules.StepsReached(0.9f, 0.45f, lightOnly, 1));
            Assert.AreEqual(1.35f, PickpocketRules.ReachTime(PocketLayer.Heavy, 0.45f), 0.0001f);
        }

        [TestCase(0.3f, true, 1.6f, 0, false, PickpocketOutcome.Abort)]   // released before the coins
        [TestCase(1.0f, true, 1.6f, 2, false, PickpocketOutcome.Take)]
        [TestCase(1.0f, false, 1.6f, 2, false, PickpocketOutcome.Ongoing)]
        [TestCase(1.6f, false, 1.6f, 2, false, PickpocketOutcome.Caught)]  // held up to the notice
        [TestCase(1.7f, true, 1.6f, 2, false, PickpocketOutcome.Caught)]   // released on the frame past the notice
        [TestCase(0.5f, false, 1.6f, 1, true, PickpocketOutcome.Caught)]   // the mark turned and saw
        [TestCase(0.5f, true, 1.6f, 1, true, PickpocketOutcome.Caught)]
        public void Resolve_Outcomes(float hold, bool released, float notice, int steps, bool seen, PickpocketOutcome expected) =>
            Assert.AreEqual(expected, PickpocketRules.Resolve(hold, released, notice, steps, seen));

        [Test]
        public void AdvanceHold_StopsOnTheTwitchForOneFrame()
        {
            Assert.AreEqual(1.3f, PickpocketRules.AdvanceHold(1.0f, 0.5f, false, 1.3f), 0.0001f); // long frame: held at the twitch
            Assert.AreEqual(1.8f, PickpocketRules.AdvanceHold(1.3f, 0.5f, true, 1.3f), 0.0001f);  // next frame moves on
            Assert.AreEqual(0.6f, PickpocketRules.AdvanceHold(0.5f, 0.1f, false, 1.3f), 0.0001f);
        }

        [Test]
        public void FormatTaken_PurseThenItems()
        {
            var key = UnityEngine.ScriptableObject.CreateInstance<Game.Inventory.ItemSO>();
            key.itemName = "Rusty key";
            var bread = UnityEngine.ScriptableObject.CreateInstance<Game.Inventory.ItemSO>();
            bread.itemName = "Bread";
            var taken = new System.Collections.Generic.List<(Game.Inventory.ItemSO, int)> { (key, 1), (bread, 2) };
            Assert.AreEqual("12 coins, Rusty key, Bread ×2", Game.Player.PlayerPickpocket.FormatTaken(taken, 12));
            Assert.AreEqual("1 coin", Game.Player.PlayerPickpocket.FormatTaken(
                new System.Collections.Generic.List<(Game.Inventory.ItemSO, int)>(), 1));
            UnityEngine.Object.DestroyImmediate(key);
            UnityEngine.Object.DestroyImmediate(bread);
        }
    }
}
