using System.Collections.Generic;
using System.Reflection;
using Game.Core;
using Game.Player;
using Game.World;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// Doors open away from whoever opens them, and the player's walk-up to doors and seats (spec-door-and-seat-walk-up).
    /// Edit Mode: Awake doesn't run, coroutines don't either, so the open side is read off the state, not the leaf.
    /// </summary>
    public class DoorSwingTests
    {
        private readonly List<Object> _cleanup = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _cleanup) if (o != null) Object.DestroyImmediate(o);
            _cleanup.Clear();
        }

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);

        // Hinge at the origin, a 1 m leaf along +X, 6 cm thick, turned by yaw.
        private (DoorInteractable door, Transform visual) MakeDoor(float yaw = 0f, float openAngle = 90f, float scaleX = 1f)
        {
            var go = new GameObject("Door");
            _cleanup.Add(go);
            go.transform.SetPositionAndRotation(new Vector3(5f, 1f, -3f), Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = new Vector3(scaleX, 1f, 1f);
            var visual = new GameObject("Visual").transform;
            visual.SetParent(go.transform, false);
            var box = visual.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0.5f, 1f, 0f);
            box.size = new Vector3(1f, 2f, 0.06f);
            var door = go.AddComponent<DoorInteractable>();
            Set(door, "_visual", visual);
            Set(door, "_openAngle", openAngle);
            return (door, visual);
        }

        [Test]
        public void Leaf_EndsAwayFromTheOpener_FromEitherSide(
            [Values(0f, 37f, 180f, 270f)] float yaw, [Values(90f, -90f)] float openAngle, [Values(1f, -1f)] float scaleX,
            [Values(1f, -1f)] float side)
        {
            var (door, _) = MakeDoor(yaw, openAngle, scaleX);
            Assert.IsTrue(door.TryGetSwing(out DoorSwing swing));
            Vector3 opener = door.transform.TransformPoint(new Vector3(0.6f, 0f, side));
            float angle = swing.AngleAwayFrom(opener, openAngle);
            Assert.AreEqual(90f, Mathf.Abs(angle), 0.01f);
            Assert.Less(Vector3.Dot(swing.MiddleAt(angle) - swing.MiddleAt(0f), swing.SideOf(opener)), -0.3f);
        }

        [Test]
        public void OneWayDoor_AlwaysOpensTheAuthoredWay()
        {
            foreach (float side in new[] { 1f, -1f })
            {
                var (door, _) = MakeDoor();
                Set(door, "_swingsBothWays", false);
                door.SetOpenImmediate(true, true);
                Assert.IsFalse(door.IsReversed);
                door.SetOpenImmediate(false);
                door.ToggleOpen(door.transform.TransformPoint(new Vector3(0.5f, 0f, side)));
                Assert.IsTrue(door.IsOpen);
                Assert.IsFalse(door.IsReversed);
            }
        }

        [Test]
        public void OpenedFromBothSides_OneIsReversed()
        {
            var (a, _) = MakeDoor();
            var (b, _) = MakeDoor();
            a.ToggleOpen(a.transform.TransformPoint(new Vector3(0.5f, 0f, 1f)));
            b.ToggleOpen(b.transform.TransformPoint(new Vector3(0.5f, 0f, -1f)));
            Assert.AreNotEqual(a.IsReversed, b.IsReversed);
        }

        [Test]
        public void SavedSide_ComesBack_AndAnOldSaveOpensTheAuthoredWay()
        {
            var (door, visual) = MakeDoor();
            door.SetOpenImmediate(true, true);
            var saveable = door.gameObject.AddComponent<SaveableObject>();
            ObjectSaveData data = saveable.Capture();
            Assert.IsTrue(data.isOpenReversed);
            door.SetOpenImmediate(false);
            saveable.Restore(data);
            Assert.IsTrue(door.IsOpen && door.IsReversed);
            Assert.Less(Quaternion.Angle(Quaternion.Euler(0f, -90f, 0f), visual.localRotation), 0.1f);

            saveable.Restore(new ObjectSaveData { isOpen = true });
            Assert.IsFalse(door.IsReversed);
            Assert.Less(Quaternion.Angle(Quaternion.Euler(0f, 90f, 0f), visual.localRotation), 0.1f);
        }

        [Test]
        public void Hand_IsByTheFreeEdge_OnTheOpenersFace([Values(1f, -1f)] float side)
        {
            var (door, _) = MakeDoor(25f);
            door.TryGetSwing(out DoorSwing swing);
            Vector3 opener = door.transform.TransformPoint(new Vector3(0.2f, 0f, 2f * side));
            Vector3 local = door.transform.InverseTransformPoint(swing.HandPoint(opener, 0.14f));
            Assert.AreEqual(0.86f, local.x, 0.001f);
            Assert.AreEqual(0.03f * side, local.z, 0.001f);
        }

        [Test]
        public void StandPoint_PutsTheHandOnTheLeaf([Values(true, false)] bool leftHand)
        {
            Vector3 hand = new Vector3(3f, 1f, 2f), side = Vector3.back; // he faces +Z, his right is +X
            Vector3 stand = PlayerDoorOpening.StandPoint(hand, side, leftHand, 0.42f, 0.22f);
            Assert.AreEqual(0.42f, hand.z - stand.z, 0.001f);
            Assert.AreEqual(leftHand ? -0.22f : 0.22f, hand.x - stand.x, 0.001f);
        }

        [Test]
        public void SittingDown_NeverSlidesFasterThanItsLimit([Values(0f, 0.48f, 1.2f, 3f)] float distance)
        {
            float time = PlayerSeating.SlideTime(distance, 1.3f, 1.5f);
            Assert.GreaterOrEqual(time, 1.3f);
            Assert.LessOrEqual(1.5f * distance / time, 1.5f + 0.001f);
        }
    }
}
