using Game.World;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>Edit Mode tests for the pure DoorNavRules (spec-npc-door-traversal).</summary>
    public class DoorNavRulesTests
    {
        private const int DOOR = 3, LOCKED = 4, KEY1 = 5;

        [Test]
        public void LinkArea_Unlocked_IsTheDoorArea_WhateverTheKey()
        {
            Assert.AreEqual(DOOR, DoorNavRules.LinkArea(false, KEY1, DOOR, LOCKED));
            Assert.AreEqual(DOOR, DoorNavRules.LinkArea(false, -1, DOOR, LOCKED));
        }

        [Test]
        public void LinkArea_LockedWithKey_IsTheKeysArea()
        {
            Assert.AreEqual(KEY1, DoorNavRules.LinkArea(true, KEY1, DOOR, LOCKED));
        }

        [Test]
        public void LinkArea_LockedWithoutKeyArea_IsLockedDoor()
        {
            // A lockpick-only lock, or a key past the eight slots: no NPC passes.
            Assert.AreEqual(LOCKED, DoorNavRules.LinkArea(true, -1, DOOR, LOCKED));
        }

        [Test]
        public void WithoutDoorAreas_ClearsOnlyTheDoorRange()
        {
            int mask = DoorNavRules.WithoutDoorAreas(-1, DOOR, 10);
            for (int area = 0; area < 32; area++)
            {
                bool expected = area < 3 || area > 12;
                Assert.AreEqual(expected, (mask & (1 << area)) != 0, $"area {area}");
            }
            Assert.AreEqual(-8185, mask, "the Entity_base agent mask");
        }

        [Test]
        public void With_AddsTheArea_AndIgnoresOutOfRange()
        {
            int mask = DoorNavRules.WithoutDoorAreas(-1, DOOR, 10);
            Assert.AreNotEqual(0, DoorNavRules.With(mask, KEY1) & (1 << KEY1));
            Assert.AreEqual(mask, DoorNavRules.With(mask, -1));
            Assert.AreEqual(mask, DoorNavRules.With(mask, 32));
        }

        [TestCase(false, false, true)]
        [TestCase(false, true, true)]
        [TestCase(true, true, true)]
        [TestCase(true, false, false)]
        public void CanPass_OnlyLockedWithoutKey_Blocks(bool locked, bool hasKey, bool expected)
        {
            Assert.AreEqual(expected, DoorNavRules.CanPass(locked, hasKey));
        }

        [Test]
        public void Restore_FoundClosedAndLocked_ClosesAndRelocks()
        {
            DoorNavRules.RestoreActions(false, true, true, false, out bool close, out bool relock);
            Assert.IsTrue(close);
            Assert.IsTrue(relock);
        }

        [Test]
        public void Restore_FoundOpen_LeavesItOpen()
        {
            DoorNavRules.RestoreActions(true, false, true, false, out bool close, out bool relock);
            Assert.IsFalse(close);
            Assert.IsFalse(relock);
        }

        [Test]
        public void Restore_FoundClosedUnlocked_ClosesWithoutLocking()
        {
            DoorNavRules.RestoreActions(false, false, true, false, out bool close, out bool relock);
            Assert.IsTrue(close);
            Assert.IsFalse(relock);
        }

        [Test]
        public void Restore_AlreadyAsFound_DoesNothing()
        {
            // e.g. something else already closed and locked it
            DoorNavRules.RestoreActions(false, true, false, true, out bool close, out bool relock);
            Assert.IsFalse(close);
            Assert.IsFalse(relock);
        }

        [Test]
        public void LeafWidthAxis_PicksTheLongerHorizontalSide()
        {
            Assert.AreEqual(Vector3.right, DoorNavRules.LeafWidthAxis(new Vector3(1.1f, 1.92f, 0.15f), out float w1));
            Assert.AreEqual(1.1f, w1, 1e-5f);
            // Simple door: the leaf's collider runs along its Visual's local Z
            Assert.AreEqual(Vector3.forward, DoorNavRules.LeafWidthAxis(new Vector3(0.18f, 2.38f, 1.05f), out float w2));
            Assert.AreEqual(1.05f, w2, 1e-5f);
        }
    }
}
