using System.Reflection;
using Game.Player;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// Steep ground under the real body (spec-player-steep-slope-slide): PlayerController's own fall and move, driven frame by
    /// frame over boxes. A player who jumps whenever he can doesn't get up a slope over the limit, and stairs, ledges and the
    /// foot of a cliff still hold him.
    /// </summary>
    public class SlopeSlideTests
    {
        private const BindingFlags PRIVATE = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly Vector3 Far = new(3000f, 500f, 3000f); // away from whatever scene is open
        private static readonly MethodInfo Gravity = typeof(PlayerController).GetMethod("ApplyGravity", PRIVATE);
        private static readonly MethodInfo Move = typeof(PlayerController).GetMethod("MoveBody", PRIVATE);

        private GameObject _player, _world;
        private CharacterController _body;
        private PlayerController _controller;
        private PlayerConfigSO _config;
        private SlopeSlide _slope;
        private int _jumps;
        private float _step, _highestJump;

        [SetUp]
        public void SetUp()
        {
            _world = new GameObject("World_Test");
            _config = ScriptableObject.CreateInstance<PlayerConfigSO>();
            _player = new GameObject("Player_Test");
            _body = _player.AddComponent<CharacterController>();
            _body.height = 1.7f;
            _body.radius = 0.3f;
            _body.center = new Vector3(0f, 0.9f, 0f);
            _body.stepOffset = 0.3f;
            _body.slopeLimit = 45f;
            _body.skinWidth = 0.08f;
            _controller = _player.AddComponent<PlayerController>();
            typeof(PlayerController).GetField("_characterController", PRIVATE).SetValue(_controller, _body);
            typeof(PlayerController).GetField("_config", PRIVATE).SetValue(_controller, _config);
            _slope = (SlopeSlide)typeof(PlayerController).GetField("_slope", PRIVATE).GetValue(_controller);
            _controller.runInEditMode = true; // or Unity sends it no contacts
            ReleaseInput();
            _jumps = 0;
            _step = 1f / 60f;
            _highestJump = float.MinValue;
            AddBox(new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 20f), 0f); // flat floor, top at 0
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_player);
            Object.DestroyImmediate(_world);
            Object.DestroyImmediate(_config);
        }

        // Its OnEnable ran too: OnDisable would Destroy the input asset, which edit mode refuses with an error.
        private void ReleaseInput()
        {
            FieldInfo field = typeof(PlayerController).GetField("_input", PRIVATE);
            if (field.GetValue(_controller) is not InputSystem_Actions input) return;
            input.Player.Disable();
            Object.DestroyImmediate(input.asset);
            field.SetValue(_controller, null);
        }

        private void AddBox(Vector3 centre, Vector3 size, float tilt)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.SetParent(_world.transform);
            box.transform.SetPositionAndRotation(Far + centre, Quaternion.Euler(0f, 0f, tilt));
            box.transform.localScale = size;
        }

        // A face that rises towards +x from the floor at x 0; negative degrees: towards -x.
        private void AddFace(float degrees)
        {
            Quaternion turn = Quaternion.Euler(0f, 0f, degrees);
            Vector3 along = turn * (degrees > 0f ? Vector3.right : Vector3.left);
            AddBox(along * 20f - turn * Vector3.up * 0.5f, new Vector3(44f, 1f, 20f), degrees);
        }

        private void Place(Vector3 position)
        {
            _body.enabled = false;
            _player.transform.position = Far + position;
            _body.enabled = true;
            Physics.SyncTransforms();
        }

        private Vector3 Position => _player.transform.position - Far;

        private void Walk(Vector3 velocity, int frames, bool jumps = false)
        {
            for (int i = 0; i < frames; i++)
            {
                if (jumps && _body.isGrounded && !_slope.IsSliding)
                {
                    typeof(PlayerController).GetField("_verticalVelocity", PRIVATE).SetValue(_controller, _config.jumpForce);
                    _slope.NotifyJump();
                    _jumps++;
                    _highestJump = Mathf.Max(_highestJump, Position.y);
                }
                Gravity.Invoke(_controller, new object[] { _step });
                Move.Invoke(_controller, new object[] { velocity, _step });
            }
        }

        [Test]
        public void JumpingUpASteepFace_GetsNowhere([Values(50f, 60f, 75f, 86f)] float degrees, [Values(3f, 6f)] float speed,
            [Values(30, 60, 300)] int fps)
        {
            _step = 1f / fps;
            AddFace(degrees);
            Place(new Vector3(-2f, 0.05f, 0f));
            float highest = 0f;
            for (float time = 0f; time < 12f; time += _step)
            {
                float zigzag = (int)(time / 0.75f) % 2 == 0 ? speed : -speed;
                Walk(new Vector3(speed, 0f, time < 6f ? 0f : zigzag).normalized * speed, 1, jumps: true);
                highest = Mathf.Max(highest, Position.y);
            }
            Assert.Greater(_jumps, 1, "he does jump at its foot");
            Assert.Less(_highestJump, 0.6f, "never from the face itself");
            Assert.Less(highest, 3.5f, "one jump up the face, then down again");
        }

        [Test]
        public void OnASteepFace_HeSlidesToItsFoot_AndCanJumpThere([Values(50f, 65f, 80f)] float degrees)
        {
            AddFace(degrees);
            float rise = 8f;
            Place(new Vector3(rise / Mathf.Tan(degrees * Mathf.Deg2Rad) - 0.4f, rise + 0.3f, 0f));
            Walk(Vector3.right * 6f, 60);
            Assert.IsTrue(_slope.IsSliding);
            Walk(Vector3.right * 6f, 600);
            Assert.Less(Position.y, 0.5f);
            Assert.IsFalse(_slope.IsSliding, "the floor holds him, the face beside him doesn't matter");
            Walk(Vector3.right * 6f, 5, jumps: true);
            Assert.Greater(_jumps, 0);
        }

        [Test]
        public void AGentleSlope_IsWalkedAndJumpedAsBefore()
        {
            AddFace(40f);
            Place(new Vector3(-1f, 0.05f, 0f));
            for (int i = 0; i < 240; i++)
            {
                Walk(Vector3.right * 3f, 1, jumps: i > 120);
                Assert.IsFalse(_slope.IsSliding);
            }
            Assert.Greater(Position.y, 4f);
            Assert.Greater(_highestJump, 1f, "he jumps on the slope");
        }

        [Test]
        public void DuringASlide_InputOnlySteersSideways([Values(-6f, 0f, 6f)] float alongTheFall)
        {
            AddFace(60f);
            Place(new Vector3(8f / Mathf.Tan(60f * Mathf.Deg2Rad) - 0.4f, 8.3f, 0f));
            Walk(Vector3.zero, 30);
            Assert.IsTrue(_slope.IsSliding);
            float face = Position.x * Mathf.Tan(60f * Mathf.Deg2Rad) - Position.y, height = Position.y;
            Walk(new Vector3(alongTheFall, 0f, 6f), 30);
            Assert.Less(Position.y, height - 0.3f, "down");
            Assert.AreEqual(_config.slideSteerSpeed * 0.5f, Position.z, 0.1f, "sideways at the steering speed");
            Assert.AreEqual(face, Position.x * Mathf.Tan(60f * Mathf.Deg2Rad) - Position.y, 0.15f, "he keeps to the face");
        }

        [Test]
        public void AFallOntoASteepFace_GoesOnDownIt_WithoutAJump()
        {
            AddFace(60f);
            Place(new Vector3(6f / Mathf.Tan(60f * Mathf.Deg2Rad) - 0.4f, 9f, 0f)); // nearly 3 m over the face
            for (int i = 0; i < 120 && !_slope.IsSliding; i++) Walk(Vector3.zero, 1, jumps: _body.isGrounded);
            Assert.IsTrue(_slope.IsSliding);
            Assert.AreEqual(0, _jumps, "no grace on landing");
            float height = Position.y;
            Walk(Vector3.zero, 6);
            Assert.Greater((height - Position.y) / (6f * _step), 3f, "the fall's speed isn't lost");
        }

        [Test]
        public void ATeleport_EndsTheSlide()
        {
            AddFace(60f);
            Place(new Vector3(8f / Mathf.Tan(60f * Mathf.Deg2Rad) - 0.4f, 8.3f, 0f));
            Walk(Vector3.zero, 60);
            Assert.IsTrue(_slope.IsSliding);
            _controller.ResetVerticalVelocity(); // a load, a seat, a ladder
            Assert.IsFalse(_slope.IsSliding);
        }

        [Test]
        public void WhileSliding_NoJump_NoFootsteps_AndTheDodgeKeyDoesNothing()
        {
            CursorLockMode cursor = Cursor.lockState;
            Cursor.lockState = CursorLockMode.Locked; // a free cursor closes the same gates
            var go = new GameObject("Player_Gates");
            try
            {
                var state = go.AddComponent<PlayerStateManager>();
                Assert.IsTrue(state.CanJump() && state.CanDodge() && !state.SuppressFootsteps, "on good ground");
                state.SetSliding(true);
                Assert.IsFalse(state.CanJump());
                Assert.IsFalse(state.CanDodge());
                Assert.IsFalse(state.CanExecute());
                Assert.IsTrue(state.SuppressFootsteps);

                var dodge = go.AddComponent<Game.Combat.DodgeController>(); // its own list of gates: past them it would need its stamina
                typeof(Game.Combat.DodgeController).GetField("_stateManager", PRIVATE).SetValue(dodge, state);
                typeof(Game.Combat.DodgeController).GetMethod("OnDodgeStarted", PRIVATE)
                    .Invoke(dodge, new object[] { default(UnityEngine.InputSystem.InputAction.CallbackContext) });
                Assert.IsFalse(state.IsDodging);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Cursor.lockState = cursor;
            }
        }

        [Test]
        public void Stairs_NeverSlide()
        {
            for (int i = 0; i < 10; i++) AddBox(new Vector3(1.15f + i * 0.3f, 0.125f * (i + 1), 0f), new Vector3(0.3f, 0.25f * (i + 1), 4f), 0f);
            Place(new Vector3(0f, 0.05f, 0f));
            for (int i = 0; i < 80; i++)
            {
                Walk(Vector3.right * 3f, 1);
                Assert.IsFalse(_slope.IsSliding, $"at {Position}");
            }
            Assert.Greater(Position.y, 2f);
        }

        [Test]
        public void HangingOnALedgesEdge_HeStandsAndJumps()
        {
            AddBox(new Vector3(2f, 0.5f, 0f), new Vector3(2f, 1f, 4f), 0f); // top 1, edge at x 1
            Place(new Vector3(0.75f, 1.1f, 0f));                            // his middle is past the edge
            Walk(Vector3.zero, 20);
            Assert.IsFalse(_slope.IsSliding);
            Assert.Greater(Position.y, 0.5f, "the edge holds him");
            Walk(Vector3.right * 3f, 1, jumps: true);
            Assert.AreEqual(1, _jumps);
        }

        [Test]
        public void BetweenTwoSteepFaces_HeIsNotTrapped()
        {
            _world.transform.GetChild(0).position += Vector3.down * 50f; // no floor
            AddFace(60f);
            AddFace(-60f);
            Place(new Vector3(0f, 1.5f, 0f));
            Walk(Vector3.zero, 120);
            Assert.IsFalse(_slope.IsSliding);
            Walk(Vector3.right * 3f, 10, jumps: true);
            Assert.Greater(_jumps, 0);
        }

        [Test]
        public void ASteepBumpShorterThanTheDelay_IsNoSlide()
        {
            _slope.BeginMove(45f);
            _slope.AddContact(Quaternion.Euler(0f, 0f, 60f) * Vector3.up, Far, null);
            _slope.EndMove(true, Vector3.down, Far, _config.slideDelay * 0.5f, _config);
            Assert.IsFalse(_slope.IsSliding);
            _slope.NotifyJump();
            _slope.EndMove(true, Vector3.down, Far, _step, _config);
            Assert.IsTrue(_slope.IsSliding, "no grace after a jump");
            _slope.Reset();
            Assert.IsFalse(_slope.IsSliding);
        }

        [Test]
        public void RollingOntoASteepFace_GivesNoGrace()
        {
            _slope.AddTimeOffFeet(_config.slideDelay);
            _slope.BeginMove(45f);
            _slope.AddContact(Quaternion.Euler(0f, 0f, 60f) * Vector3.up, Far, null);
            _slope.EndMove(true, Vector3.down, Far, _step, _config);
            Assert.IsTrue(_slope.IsSliding);
        }

        [Test]
        public void HeldWhileSliding_HeStandsAgain()
        {
            _slope.NotifyJump();
            Vector3 steep = Quaternion.Euler(0f, 0f, 60f) * Vector3.up;
            for (int i = 0; i < 60; i++)
            {
                if (i == 5) Assert.IsTrue(_slope.IsSliding);
                _slope.BeginMove(45f);
                _slope.AddContact(steep, Far, null);
                _slope.EndMove(true, Vector3.down, Far, _step, _config);
            }
            Assert.IsFalse(_slope.IsSliding, "he got nowhere for a second");
        }
    }
}
