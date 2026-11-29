using System.Collections.Generic;
using Game.Core;
using Game.World;
using NUnit.Framework;

namespace Tests.EditMode
{
    /// <summary>Edit Mode tests for the pure legality rules <see cref="Ownership.IsIllegalInteraction"/> and <see cref="Ownership.IsLegalWindowOpen"/>.</summary>
    public class OwnershipTests
    {
        [Test]
        public void NoOwner_Legal()
        {
            Assert.IsFalse(Ownership.IsIllegalInteraction(false, false, false, false));
        }

        [Test]
        public void OwnerAlive_Illegal()
        {
            Assert.IsTrue(Ownership.IsIllegalInteraction(true, false, false, false));
        }

        [Test]
        public void OwnerKilled_Legal()
        {
            Assert.IsFalse(Ownership.IsIllegalInteraction(true, true, false, false));
        }

        [Test]
        public void OwnedDoorOpen_Legal()
        {
            // Closing an owned door is free.
            Assert.IsFalse(Ownership.IsIllegalInteraction(true, false, true, true));
        }

        [Test]
        public void OwnedDoorClosed_Illegal()
        {
            Assert.IsTrue(Ownership.IsIllegalInteraction(true, false, true, false));
        }

        [Test]
        public void NonDoorOpenFlag_Ignored()
        {
            Assert.IsTrue(Ownership.IsIllegalInteraction(true, false, false, true));
        }
        [Test]
        public void LockedDoor_LatchUsable_IsLegal()
        {
            // Inside the door, focusing the leaf acts as the latch: leaving from inside is never a theft.
            Assert.IsFalse(Ownership.IsIllegalInteraction(true, false, true, false, latchUsable: true));
        }

        [Test]
        public void LockedDoor_LatchNotUsable_IsStillTheft()
        {
            Assert.IsTrue(Ownership.IsIllegalInteraction(true, false, true, false, latchUsable: false));
        }

        [Test]
        public void NonDoor_LatchFlagIgnored()
        {
            Assert.IsTrue(Ownership.IsIllegalInteraction(true, false, false, false, latchUsable: true));
        }

        // ── Legal window (legal while / legal until) ──────────────────────────

        private readonly List<UnityEngine.Object> _facts = new List<UnityEngine.Object>();
        private readonly Dictionary<Fact, bool> _values = new Dictionary<Fact, bool>();

        private Fact MakeFact(bool value)
        {
            var fact = UnityEngine.ScriptableObject.CreateInstance<WorldFact>();
            _facts.Add(fact);
            _values[fact] = value;
            return fact;
        }

        private bool Get(Fact fact) => _values.TryGetValue(fact, out var v) && v;

        [TearDown]
        public void DestroyFacts()
        {
            foreach (var fact in _facts) if (fact != null) UnityEngine.Object.DestroyImmediate(fact);
            _facts.Clear();
            _values.Clear();
        }

        [Test]
        public void Window_StartedAndNotEnded_IsOpen()
        {
            Assert.IsTrue(Ownership.IsLegalWindowOpen(new[] { MakeFact(true) }, new[] { MakeFact(false), MakeFact(false) }, Get));
        }

        [Test]
        public void Window_AfterCompleted_IsClosed()
        {
            Assert.IsFalse(Ownership.IsLegalWindowOpen(new[] { MakeFact(true) }, new[] { MakeFact(true), MakeFact(false) }, Get));
        }

        [Test]
        public void Window_AfterFailed_IsClosed()
        {
            Assert.IsFalse(Ownership.IsLegalWindowOpen(new[] { MakeFact(true) }, new[] { MakeFact(false), MakeFact(true) }, Get));
        }

        [Test]
        public void Window_BeforeStart_IsClosed()
        {
            Assert.IsFalse(Ownership.IsLegalWindowOpen(new[] { MakeFact(false) }, new[] { MakeFact(false) }, Get));
        }

        [Test]
        public void Window_NeedsAllWhileFacts()
        {
            Assert.IsFalse(Ownership.IsLegalWindowOpen(new[] { MakeFact(true), MakeFact(false) }, null, Get));
            Assert.IsTrue(Ownership.IsLegalWindowOpen(new[] { MakeFact(true), MakeFact(true) }, null, Get));
        }

        [Test]
        public void Window_OnlyUntilList_OpenUntilAFactTurnsTrue()
        {
            Assert.IsTrue(Ownership.IsLegalWindowOpen(new Fact[0], new[] { MakeFact(false) }, Get));
            Assert.IsFalse(Ownership.IsLegalWindowOpen(new Fact[0], new[] { MakeFact(true) }, Get));
        }

        [Test]
        public void Window_BothListsEmpty_IsClosed()
        {
            Assert.IsFalse(Ownership.IsLegalWindowOpen(new Fact[0], new Fact[0], Get));
            Assert.IsFalse(Ownership.IsLegalWindowOpen(null, null, Get));
        }

        [Test]
        public void Window_EmptySlot_KeepsItClosed()
        {
            Assert.IsFalse(Ownership.IsLegalWindowOpen(new[] { MakeFact(true), null }, new[] { MakeFact(false) }, Get));
            Assert.IsFalse(Ownership.IsLegalWindowOpen(new[] { MakeFact(true) }, new Fact[] { null }, Get));
        }

        [Test]
        public void Window_NoFactReader_IsClosed()
        {
            Assert.IsFalse(Ownership.IsLegalWindowOpen(new[] { MakeFact(true) }, null, null));
        }

        [Test]
        public void OwnedInsideWindow_IsLegal()
        {
            Assert.IsFalse(Ownership.IsIllegalInteraction(true, false, false, false, legalWindow: true));
        }

        [Test]
        public void OwnedOutsideWindow_IsStillTheft()
        {
            Assert.IsTrue(Ownership.IsIllegalInteraction(true, false, false, false, legalWindow: false));
        }

        [Test]
        public void ClosedWindow_DoesNotOverrideOtherLegalRules()
        {
            Assert.IsFalse(Ownership.IsIllegalInteraction(true, true, false, false, legalWindow: false)); // owner killed
            Assert.IsFalse(Ownership.IsIllegalInteraction(true, false, true, true, legalWindow: false));  // open door
            Assert.IsFalse(Ownership.IsIllegalInteraction(true, false, true, false, true, false));        // latch
            Assert.IsFalse(Ownership.IsIllegalInteraction(false, false, false, false, legalWindow: false)); // unowned
        }
    }
}
