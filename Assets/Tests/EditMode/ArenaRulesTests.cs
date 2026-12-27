using Game.Core;
using Game.World;
using NUnit.Framework;

namespace Tests.EditMode
{
    /// <summary>
    /// spec-arena-fights-4-one-fight: the pure rules of <see cref="ArenaMatch"/> (next fight, how a running fight ends,
    /// forfeit, the ring limit) and of <see cref="BareHandedFact"/> (no armor or helmet, nothing in the weapon or offhand slot).
    /// </summary>
    public class ArenaRulesTests
    {
        [Test]
        public void NextFight_FirstNotWon_ElseNone()
        {
            Assert.AreEqual(0, ArenaRules.NextFight(new[] { false, false, false }));
            Assert.AreEqual(1, ArenaRules.NextFight(new[] { true, false, false }));
            Assert.AreEqual(2, ArenaRules.NextFight(new[] { true, true, false }));
            Assert.AreEqual(-1, ArenaRules.NextFight(new[] { true, true, true }));
            Assert.AreEqual(-1, ArenaRules.NextFight(new bool[0]));
            Assert.AreEqual(-1, ArenaRules.NextFight(null));
        }

        [Test]
        public void CanResume_OnlyWhenTheSavedRungIsStillNext()
        {
            Assert.IsTrue(ArenaRules.CanResume(1, 1));
            Assert.IsFalse(ArenaRules.CanResume(1, 2), "the saved rung was won or its man died since");
            Assert.IsFalse(ArenaRules.CanResume(-1, 0), "the saved fight is not in the ladder");
            Assert.IsFalse(ArenaRules.CanResume(0, -1), "the chain is over");
            Assert.IsFalse(ArenaRules.CanResume(-1, -1));
        }

        [Test]
        public void TryReadSavedPhase_AcceptsOnlyPhasesPastTheSignUp()
        {
            Assert.IsTrue(ArenaRules.TryReadSavedPhase("SignedUp", out ArenaPhase phase));
            Assert.AreEqual(ArenaPhase.SignedUp, phase);
            Assert.IsTrue(ArenaRules.TryReadSavedPhase("Challenged", out phase));
            Assert.AreEqual(ArenaPhase.Challenged, phase);
            Assert.IsTrue(ArenaRules.TryReadSavedPhase("Fighting", out phase));
            Assert.AreEqual(ArenaPhase.Fighting, phase);
            Assert.IsFalse(ArenaRules.TryReadSavedPhase("Idle", out _));
            Assert.IsFalse(ArenaRules.TryReadSavedPhase("fighting", out _), "case-sensitive: we write the enum name");
            Assert.IsFalse(ArenaRules.TryReadSavedPhase("3", out _), "a number is not a saved name");
            Assert.IsFalse(ArenaRules.TryReadSavedPhase("Brawling", out _));
            Assert.IsFalse(ArenaRules.TryReadSavedPhase("SignedUp, Challenged", out _), "no enum lists");
            Assert.IsFalse(ArenaRules.TryReadSavedPhase(null, out _));
            Assert.IsFalse(ArenaRules.TryReadSavedPhase("", out _));
        }

        [Test]
        public void NextFight_SkipsDeadMen_ChainEndsWhenAllDone()
        {
            // spec-arena-fights-6-full-ladder: a man dead before his fight is skipped; the chain ends once every rung is
            // won or dead (the champion's death ends it too).
            var dead = new[] { false, true, false, false };
            Assert.AreEqual(0, ArenaRules.NextFight(new[] { false, false, false, false }, dead));
            Assert.AreEqual(2, ArenaRules.NextFight(new[] { true, false, false, false }, dead));
            Assert.AreEqual(3, ArenaRules.NextFight(new[] { true, false, true, false }, dead));
            Assert.AreEqual(-1, ArenaRules.NextFight(new[] { true, false, true, false }, new[] { false, true, false, true }),
                "the champion is dead");
            Assert.AreEqual(-1, ArenaRules.NextFight(new[] { true, true, true, true }, null));
            Assert.AreEqual(1, ArenaRules.NextFight(new[] { true, false }, new[] { false }), "a short dead array counts as alive");
        }

        [Test]
        public void IsReached_EveryEarlierRungWonOrDead()
        {
            var won = new[] { true, false, false, false };
            var dead = new[] { false, true, false, false };
            Assert.IsTrue(ArenaRules.IsReached(0, new[] { false, false, false, false }, null), "the first rung is always reached");
            Assert.IsTrue(ArenaRules.IsReached(1, won, dead));
            Assert.IsTrue(ArenaRules.IsReached(2, won, dead), "Gorm dead: Jean is next");
            Assert.IsFalse(ArenaRules.IsReached(3, won, dead), "Jean not beaten yet");
            Assert.IsFalse(ArenaRules.IsReached(4, won, dead), "out of range");
            Assert.IsFalse(ArenaRules.IsReached(-1, won, dead));
        }

        [Test]
        public void IsReached_WonRungNeedsItsPurseClaimed()
        {
            // spec-arena-silas-dialogue-pass: Florian offers the next fight only once the last purse is paid.
            var won = new[] { true, false };
            var alive = new[] { false, false };
            Assert.IsFalse(ArenaRules.IsReached(1, won, alive, new[] { false, false }), "Ebb beaten, purse not claimed");
            Assert.IsTrue(ArenaRules.IsReached(1, won, alive, new[] { true, false }), "Ebb beaten and paid");
            Assert.IsTrue(ArenaRules.IsReached(1, won, alive, null), "no purse facts: as before");
            Assert.IsTrue(ArenaRules.IsReached(1, won, alive, new bool[0]), "a short paid array counts as paid");
            Assert.IsTrue(ArenaRules.IsReached(1, new[] { false, false }, new[] { true, false }, new[] { false, false }),
                "Ebb dead unbeaten: no purse to wait for");
            Assert.IsFalse(ArenaRules.IsReached(1, won, new[] { true, false }, new[] { false, false }),
                "beaten then killed: the purse can still be claimed, so it is waited for");
        }

        [Test]
        public void Evaluate_Order_DeadThenKnockoutThenLossThenForfeitThenDisengage()
        {
            // A dead fighter breaks the fight off even when it is also down (the stomp after the knockout: the win came first).
            Assert.AreEqual(ArenaEnding.BrokenOff, ArenaRules.Evaluate(true, true, false, false, true));
            Assert.AreEqual(ArenaEnding.Win, ArenaRules.Evaluate(false, true, true, true, false));
            Assert.AreEqual(ArenaEnding.Loss, ArenaRules.Evaluate(false, false, true, true, true));
            Assert.AreEqual(ArenaEnding.Forfeit, ArenaRules.Evaluate(false, false, false, true, true));
            Assert.AreEqual(ArenaEnding.BrokenOff, ArenaRules.Evaluate(false, false, false, false, false));
            Assert.AreEqual(ArenaEnding.Ongoing, ArenaRules.Evaluate(false, false, false, false, true));
        }

        [Test]
        public void IsForfeit_OutOfRing_DrawnWithWeapon_OrGearPutOn()
        {
            Assert.IsTrue(ArenaRules.IsForfeit(true, false, false, false));
            Assert.IsTrue(ArenaRules.IsForfeit(false, true, true, false));
            Assert.IsTrue(ArenaRules.IsForfeit(false, false, false, true), "armor, helmet, shield or torch put on mid-fight");
            Assert.IsFalse(ArenaRules.IsForfeit(false, true, false, false), "fists drawn are the fight");
            Assert.IsFalse(ArenaRules.IsForfeit(false, false, true, false), "a sheathed weapon is no forfeit");
            Assert.IsFalse(ArenaRules.IsForfeit(false, false, false, false));
        }

        [Test]
        public void IsOutOfRing_TooFar_OrStandingTooHigh_NotJumping()
        {
            Assert.IsFalse(ArenaRules.IsOutOfRing(6.9f, 0.5f, true, 7f, 0.9f));
            Assert.IsTrue(ArenaRules.IsOutOfRing(7.1f, 0f, true, 7f, 0.9f));
            Assert.IsTrue(ArenaRules.IsOutOfRing(7.1f, 0f, false, 7f, 0.9f), "jumping out still leaves the ring");
            Assert.IsTrue(ArenaRules.IsOutOfRing(2f, 1.2f, true, 7f, 0.9f), "standing on the lining");
            Assert.IsFalse(ArenaRules.IsOutOfRing(2f, 1.27f, false, 7f, 0.9f), "a jump inside the ring");
            Assert.IsFalse(ArenaRules.IsOutOfRing(7f, 0.9f, true, 7f, 0.9f), "the limit itself is inside");
        }

        [Test]
        public void CanStart_OnlyWithDialogueClosed_AndBothInRing()
        {
            Assert.IsTrue(ArenaRules.CanStart(true, true, true));
            Assert.IsFalse(ArenaRules.CanStart(false, true, true), "dialogue still open");
            Assert.IsFalse(ArenaRules.CanStart(true, false, true), "challenged outside: waits for the player to walk in");
            Assert.IsFalse(ArenaRules.CanStart(true, true, false), "the fighter is still walking to the ring");
        }

        private static SparSituation Spar(System.Action<Box> change = null)
        {
            // Both men held, on their marks and free, the ring open, the player away.
            var box = new Box { S = new SparSituation { Open = true, MenHeld = true, MenFree = true, MenAtMarks = true } };
            change?.Invoke(box);
            return box.S;
        }

        private sealed class Box { public SparSituation S; }

        private static SparSituation Bout(System.Action<Box> change = null) => Spar(b =>
        {
            b.S.Fighting = true;
            b.S.MenFree = b.S.MenAtMarks = false;
            change?.Invoke(b);
        });

        [Test]
        public void Spar_WalksIn_Fights_Rests_AndStartsAgain()
        {
            Assert.AreEqual(SparStep.Stay, ArenaRules.NextSparStep(SparPhase.Off, Spar()));
            Assert.AreEqual(SparStep.Stay, ArenaRules.NextSparStep(SparPhase.Gathering, Spar(b => b.S.MenAtMarks = false)));
            Assert.AreEqual(SparStep.StartBout, ArenaRules.NextSparStep(SparPhase.Gathering, Spar()));
            Assert.AreEqual(SparStep.Stay, ArenaRules.NextSparStep(SparPhase.Bout, Bout()));
            Assert.AreEqual(SparStep.EndBout, ArenaRules.NextSparStep(SparPhase.Bout, Bout(b => b.S.TimeUp = true)));
            Assert.AreEqual(SparStep.EndBout, ArenaRules.NextSparStep(SparPhase.Bout, Bout(b => b.S.Drifted = true)));
            Assert.AreEqual(SparStep.EndBout, ArenaRules.NextSparStep(SparPhase.Bout, Bout(b => b.S.Fighting = false)), "one gave up");
            Assert.AreEqual(SparStep.Stay, ArenaRules.NextSparStep(SparPhase.Rest, Spar()));
            Assert.AreEqual(SparStep.StartBout, ArenaRules.NextSparStep(SparPhase.Rest, Spar(b => b.S.TimeUp = true)));
        }

        [Test]
        public void Spar_PlayerInTheRing_EndsTheBout_AndHoldsTheNext()
        {
            Assert.AreEqual(SparStep.EndBout, ArenaRules.NextSparStep(SparPhase.Bout, Bout(b => b.S.PlayerInRing = true)));
            Assert.AreEqual(SparStep.Stay, ArenaRules.NextSparStep(SparPhase.Rest, Spar(b => { b.S.TimeUp = true; b.S.PlayerAround = true; })));
            Assert.AreEqual(SparStep.Stay, ArenaRules.NextSparStep(SparPhase.Gathering, Spar(b => { b.S.TimeUp = true; b.S.PlayerAround = true; })),
                "on their marks: they wait for him to go");
        }

        [Test]
        public void Spar_WaitsForAManTalkingOrRecovering()
        {
            Assert.AreEqual(SparStep.Stay, ArenaRules.NextSparStep(SparPhase.Rest, Spar(b => { b.S.TimeUp = true; b.S.MenFree = false; })));
            Assert.AreEqual(SparStep.Stay, ArenaRules.NextSparStep(SparPhase.Gathering,
                Spar(b => { b.S.TimeUp = true; b.S.MenFree = false; b.S.MenAtMarks = false; })));
        }

        [Test]
        public void Spar_IsGivenUp_WhenTheRingOrAManIsTaken()
        {
            foreach (SparPhase phase in new[] { SparPhase.Gathering, SparPhase.Bout, SparPhase.Rest })
            {
                Assert.AreEqual(SparStep.Release, ArenaRules.NextSparStep(phase, Bout(b => b.S.Open = false)), "hours over: " + phase);
                Assert.AreEqual(SparStep.Release, ArenaRules.NextSparStep(phase, Bout(b => b.S.MenHeld = false)), "taken: " + phase);
                Assert.AreEqual(SparStep.Release, ArenaRules.NextSparStep(phase, Bout(b => b.S.Broken = true)), "in a real fight: " + phase);
            }
            Assert.AreEqual(SparStep.Release, ArenaRules.NextSparStep(SparPhase.Gathering,
                Spar(b => { b.S.TimeUp = true; b.S.MenAtMarks = false; })), "can't get there");
        }

        [Test]
        public void BareHanded_NoArmorNoWeapon()
        {
            Assert.IsTrue(BareHandedRules.IsTrue(false, false));
            Assert.IsFalse(BareHandedRules.IsTrue(true, false), "armor or helmet, work clothes too");
            Assert.IsFalse(BareHandedRules.IsTrue(false, true), "weapon or offhand (bow, shield, torch)");
        }
    }
}
