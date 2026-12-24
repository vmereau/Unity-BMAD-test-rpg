using System.Reflection;
using Game.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// The way out of a hollow (non-convex) mesh collider (spec-playtest-2026-12-24-fixes): PhysX's overlap recovery holds a
    /// CharacterController pushed into one, so PlayerController lets him walk back to where he last stood clear, or puts him there.
    /// </summary>
    public class PlayerWedgeTests
    {
        private static readonly Vector3 Far = new(3000f, 500f, 3000f); // away from whatever scene is open
        private const float STEP = 3f / 60f;
        private const string RACK = "Assets/Hivemind/HouseForge_01/HDRP (Default)/Art/Prefabs/Props/SM_FoodStorage_01a.prefab";
        private static readonly MethodInfo Release =
            typeof(PlayerController).GetMethod("ReleaseWhenWedged", BindingFlags.Instance | BindingFlags.NonPublic);

        private GameObject _player, _prop, _floor;
        private CharacterController _body;
        private PlayerController _controller;

        [SetUp]
        public void SetUp()
        {
            _player = new GameObject("Player_Test");
            _player.transform.position = Far;
            _body = _player.AddComponent<CharacterController>();
            _body.height = 1.7f;
            _body.radius = 0.3f;
            _body.center = new Vector3(0f, 0.9f, 0f);
            _body.stepOffset = 0.3f;
            _body.skinWidth = 0.08f;
            _controller = _player.AddComponent<PlayerController>();
            typeof(PlayerController).GetField("_characterController", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_controller, _body);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_player);
            Object.DestroyImmediate(_prop);
            Object.DestroyImmediate(_floor);
        }

        private void AddFloor()
        {
            _floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _floor.transform.position = Far + new Vector3(0f, -0.5f, 0f);
            _floor.transform.localScale = new Vector3(40f, 1f, 40f);
        }

        // The rack of note 23: its pack collider is a hollow shell.
        private void AddRack()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RACK);
            if (prefab == null) Assert.Ignore($"The pack is not in this checkout: {RACK}");
            _prop = Object.Instantiate(prefab, Far, Quaternion.identity);
            AddFloor();
            Physics.SyncTransforms();
        }

        private void AddBox(bool hollow, Vector3 centre, float thickness = 1f)
        {
            _prop = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _prop.transform.position = Far + centre;
            _prop.transform.localScale = new Vector3(thickness, 2f, thickness < 1f ? 4f : 1f);
            if (hollow)
            {
                Mesh mesh = _prop.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(_prop.GetComponent<BoxCollider>());
                var shell = _prop.AddComponent<MeshCollider>();
                shell.sharedMesh = mesh;
                shell.convex = false;
            }
            Physics.SyncTransforms();
        }

        private void Place(Vector3 position)
        {
            _body.enabled = false;
            _player.transform.position = position;
            _body.enabled = true;
            _body.enableOverlapRecovery = true;
        }

        private void Walk(Vector3 direction, int frames, bool fix = true)
        {
            for (int i = 0; i < frames; i++)
            {
                _body.Move(direction * STEP + Vector3.down * 0.03f);
                if (fix) Release.Invoke(_controller, new object[] { direction, true, 1f / 60f });
            }
        }

        private static Vector3 Direction(float degrees) => Quaternion.Euler(0f, degrees, 0f) * Vector3.forward;

        // Held = no direction gets him half a metre away.
        private bool IsHeld(bool fix)
        {
            Vector3 from = _player.transform.position;
            for (int i = 0; i < 8; i++)
            {
                Walk(Direction(i * 45f), 45, fix);
                Vector3 gone = _player.transform.position - from;
                gone.y = 0f;
                if (gone.magnitude > 0.5f) return false;
            }
            return true;
        }

        private int HeldAfterWanderingRoundTheRack(bool fix)
        {
            var random = new System.Random(23);
            int held = 0;
            for (int run = 0; run < 60; run++)
            {
                typeof(PlayerController).GetField("_clearSpot", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_controller, null);
                Place(Far + Direction((float)random.NextDouble() * 360f) * 2.5f + Vector3.up * 0.1f);
                for (int leg = 0; leg < 5; leg++)
                {
                    Vector3 toRack = Far - _player.transform.position;
                    toRack.y = 0f;
                    Walk(Quaternion.Euler(0f, (float)random.NextDouble() * 120f - 60f, 0f) * toRack.normalized, 50, fix);
                }
                if (IsHeld(fix)) held++;
            }
            return held;
        }

        [Test]
        public void RoundTheFoodRack_HeIsNeverHeld()
        {
            AddRack();
            Assert.Greater(HeldAfterWanderingRoundTheRack(fix: false), 0, "the trap is still there without the fix: else this test proves nothing");
            Assert.AreEqual(0, HeldAfterWanderingRoundTheRack(fix: true));
        }

        // Note 23's own spot, 0.33 m above the rack's origin. Loaded there he knows no way back; else he does.
        [Test]
        public void AtTheSpotOfTheNote_HeGetsOut([Values(true, false)] bool knowsTheWay, [Values(0f, 45f, 90f, 135f)] float first)
        {
            AddRack();
            var spot = new Vector3(2.3468f, 0.33f, 0.2895f);
            _floor.transform.position += Vector3.up * spot.y;
            Physics.SyncTransforms();
            if (knowsTheWay)
            {
                Place(Far + spot + new Vector3(1.2f, 0.1f, 0f));
                Walk(Vector3.right, 20);
            }
            Place(Far + spot);
            Vector3 from = _player.transform.position;
            for (int i = 0; i < 4; i++)
            {
                Walk(Direction(first + i * 90f), 60);
                if (Vector3.Distance(_player.transform.position, from) > 1f) return;
            }
            Assert.Fail($"held, {Vector3.Distance(_player.transform.position, from):F2} m from the spot");
        }

        [Test]
        public void NudgedIntoAThinHollowWall_HeDoesNotWalkThroughIt([Values(0.02f, 0.05f, 0.1f, 0.2f)] float inside)
        {
            AddFloor();
            AddBox(hollow: true, new Vector3(1.4f, 1f, 0f), thickness: 0.2f);
            Walk(Vector3.right, 10); // he comes from the clear side
            Place(Far + new Vector3(1f + inside, 0.08f, 0f));
            Walk(Vector3.right, 120);
            Assert.Less(_player.transform.position.x - Far.x, 1.4f, "the wall holds");
            Assert.IsTrue(_body.enableOverlapRecovery);
        }

        [Test]
        public void InsideAProp_PushingDeeper_HeStillGetsOut()
        {
            AddFloor();
            AddBox(hollow: true, new Vector3(2f, 1f, 0f));
            Walk(Vector3.right, 10);
            Place(Far + new Vector3(1.75f, 0.08f, 0f)); // in the hollow, against its near face
            Walk(Vector3.right, 60);
            Assert.IsFalse(IsHeld(fix: true));
        }

        [Test]
        public void AgainstAWall_NothingChanges([Values(true, false)] bool hollow)
        {
            AddFloor();
            AddBox(hollow, new Vector3(1.2f, 0.9f, 0f));
            Walk(Vector3.right, 90);
            Assert.IsTrue(_body.enableOverlapRecovery);
            Assert.AreEqual(0.32f, _player.transform.position.x - Far.x, 0.06f, "he stays at the wall");
        }

        [Test]
        public void InASolidProp_TheRecoveryStaysOn()
        {
            AddBox(hollow: false, new Vector3(-0.35f, 0.9f, 0f));
            Walk(Vector3.left, 30);
            Assert.IsTrue(_body.enableOverlapRecovery, "solid colliders push him out by themselves");
        }
    }
}
