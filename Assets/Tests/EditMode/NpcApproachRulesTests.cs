using Game.AI;
using NUnit.Framework;

namespace Tests.EditMode
{
    /// <summary>
    /// Edit Mode tests for the pure NpcApproachRules used by NpcApproachTalk (an NPC walking up to the player once).
    /// </summary>
    public class NpcApproachRulesTests
    {
        private static bool Approach(bool conditionMet = true, bool played = false, bool armed = true, bool cursorLocked = true,
            bool playerUp = true, bool playerFighting = false, bool npcFree = true, bool hostile = false, bool inRadius = true,
            bool seen = true) =>
            NpcApproachRules.ShouldApproach(conditionMet, played, armed, cursorLocked, playerUp, playerFighting, npcFree,
                hostile, inRadius, seen);

        [Test] public void ShouldApproach_AllGatesPass_True() => Assert.IsTrue(Approach());
        [Test] public void ShouldApproach_ConditionFalse_False() => Assert.IsFalse(Approach(conditionMet: false));
        [Test] public void ShouldApproach_AlreadyPlayed_False() => Assert.IsFalse(Approach(played: true));
        [Test] public void ShouldApproach_NotRearmed_False() => Assert.IsFalse(Approach(armed: false));
        [Test] public void ShouldApproach_MenuOpen_False() => Assert.IsFalse(Approach(cursorLocked: false));
        [Test] public void ShouldApproach_PlayerDown_False() => Assert.IsFalse(Approach(playerUp: false));
        [Test] public void ShouldApproach_PlayerInAFight_False() => Assert.IsFalse(Approach(playerFighting: true));
        [Test] public void ShouldApproach_NpcBusyOrDown_False() => Assert.IsFalse(Approach(npcFree: false));
        [Test] public void ShouldApproach_Hostile_False() => Assert.IsFalse(Approach(hostile: true));
        [Test] public void ShouldApproach_OutOfRadius_False() => Assert.IsFalse(Approach(inRadius: false));
        [Test] public void ShouldApproach_NotSeen_False() => Assert.IsFalse(Approach(seen: false));

        [Test] public void IsInRadius_Inside_True() => Assert.IsTrue(NpcApproachRules.IsInRadius(7.9f, 0.5f, 8f, 3f));
        [Test] public void IsInRadius_OnTheEdge_True() => Assert.IsTrue(NpcApproachRules.IsInRadius(8f, -3f, 8f, 3f));
        [Test] public void IsInRadius_TooFar_False() => Assert.IsFalse(NpcApproachRules.IsInRadius(8.1f, 0f, 8f, 3f));
        [Test] public void IsInRadius_FloorAbove_False() => Assert.IsFalse(NpcApproachRules.IsInRadius(2f, 3.5f, 8f, 3f));
        [Test] public void GivesUpWaiting_BeforeTimeout_False() => Assert.IsFalse(NpcApproachRules.GivesUpWaiting(19.9f, 20f));
        [Test] public void GivesUpWaiting_AtTimeout_True() => Assert.IsTrue(NpcApproachRules.GivesUpWaiting(20f, 20f));
        [Test] public void IsInRadius_FloorBelow_False() => Assert.IsFalse(NpcApproachRules.IsInRadius(2f, -3.5f, 8f, 3f));
    }
}
