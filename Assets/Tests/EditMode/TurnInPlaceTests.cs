using System.Linq;
using Game.Animations;
using Game.Dialogue;
using Game.Editor.Characters;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>Turn in place (spec-dialogue-turn-in-place): clip choice, amount, clip time, and the built states and set.</summary>
    public class TurnInPlaceTests
    {
        private const string CONTROLLER_PATH = "Assets/_Game/Art/Characters/Humanoids/Controllers/Humanoid_Template.controller";

        private TurnInPlaceSetSO _set;

        [SetUp]
        public void SetUp()
        {
            _set = ScriptableObject.CreateInstance<TurnInPlaceSetSO>();
            _set.minAngle = 10f;
            // Same order as the builder: the larger clip first.
            _set.turns = new[] { -176f, -90f, 175f, 104f }
                .Select(angle => new TurnInPlaceSetSO.Turn { clip = new AnimationClip(), angle = angle }).ToArray();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (TurnInPlaceSetSO.Turn turn in _set.turns)
                if (turn != null) Object.DestroyImmediate(turn.clip);
            Object.DestroyImmediate(_set);
        }

        private static TurnInPlaceSetSO BuiltSet =>
            AssetDatabase.LoadAssetAtPath<TurnInPlaceSetSO>(TurnInPlaceBuilder.SET_PATH);

        // ── Which clip ────────────────────────────────────────────────────────

        [TestCase(0f, -1)]
        [TestCase(9f, -1)] // already facing
        [TestCase(-9f, -1)]
        [TestCase(45f, 3)]
        [TestCase(-45f, 1)]
        [TestCase(90f, 3)]
        [TestCase(-90f, 1)]
        [TestCase(-99f, 1)] // stretched by minAngle at most
        [TestCase(-101f, 0)]
        [TestCase(113f, 3)]
        [TestCase(115f, 2)]
        [TestCase(180f, 2)]
        [TestCase(-180f, 0)] // past the largest clip: still that one
        public void Pick_TakesTheSmallestClipThatReaches_OnTheRightSide(float angle, int expected)
            => Assert.That(TurnInPlaceRules.Pick(_set, angle), Is.EqualTo(expected));

        [Test]
        public void Pick_WithoutAClipOnThatSide_OrASet_IsNone()
        {
            _set.turns = new[] { _set.turns[1], null, new TurnInPlaceSetSO.Turn { angle = 90f } };
            Assert.That(TurnInPlaceRules.Pick(_set, 90f), Is.EqualTo(-1), "no clip to the right");
            Assert.That(TurnInPlaceRules.Pick(_set, -90f), Is.EqualTo(0));
            Assert.That(TurnInPlaceRules.Pick(null, 90f), Is.EqualTo(-1));
        }

        [TestCase(95f, 90f, 90f)] // the root never turns further than the feet
        [TestCase(-180f, -176f, -176f)]
        [TestCase(45f, 90f, 45f)]
        [TestCase(-45f, -90f, -45f)]
        public void Reach_StopsAtTheClipsOwnAngle(float angle, float clipAngle, float expected)
            => Assert.That(TurnInPlaceRules.Reach(angle, clipAngle), Is.EqualTo(expected));

        [TestCase(30f, false, 10f)]
        [TestCase(30f, true, 30f)]
        [TestCase(0f, true, 10f)] // never under the smallest turn there is
        public void StartAngle_IsLargerForAGoalThatMoves(float trackAngle, bool tracking, float expected)
        {
            _set.trackAngle = trackAngle;
            Assert.That(TurnInPlaceRules.StartAngle(_set, tracking), Is.EqualTo(expected));
        }

        // ── How much of it, and where in it ───────────────────────────────────

        [TestCase(45f, 90f, 0.5f)]
        [TestCase(-45f, -90f, 0.5f)]
        [TestCase(99f, 90f, 1f)]
        [TestCase(45f, 0f, 0f)]
        public void Amount_IsTheShareOfTheClip(float angle, float clipAngle, float expected)
            => Assert.That(TurnInPlaceRules.Amount(angle, clipAngle), Is.EqualTo(expected).Within(1e-4f));

        [Test]
        public void NextTime_IsTheTimeTheAnimatorShowsThisFrame()
        {
            Assert.That(TurnInPlaceRules.NextTime(0.5f, 2f, 1f, 0.1f), Is.EqualTo(0.55f).Within(1e-4f));
            Assert.That(TurnInPlaceRules.NextTime(0.5f, 2f, 2f, 0.1f), Is.EqualTo(0.6f).Within(1e-4f));
            Assert.That(TurnInPlaceRules.NextTime(0.99f, 1f, 1f, 0.1f), Is.EqualTo(1f));
            Assert.That(TurnInPlaceRules.NextTime(0f, 0f, 1f, 0.1f), Is.EqualTo(1f));
        }

        // ── Built assets ──────────────────────────────────────────────────────

        [Test]
        public void BuiltSet_HasBothSides_AndItsProgressGoesFromNothingToAll()
        {
            TurnInPlaceSetSO set = BuiltSet;
            Assert.That(set, Is.Not.Null, TurnInPlaceBuilder.SET_PATH);
            foreach (float angle in new[] { 45f, -45f, 90f, -90f, 180f, -180f })
                Assert.That(TurnInPlaceRules.Pick(set, angle), Is.GreaterThanOrEqualTo(0), $"a clip for {angle}°");
            foreach (TurnInPlaceSetSO.Turn turn in set.turns)
            {
                Assert.That(turn.clip.isHumanMotion, Is.True, turn.clip.name);
                Assert.That(turn.clip.isLooping, Is.False, turn.clip.name);
                Assert.That(turn.progress.Evaluate(0f), Is.EqualTo(0f).Within(0.01f), turn.clip.name);
                Assert.That(turn.progress.Evaluate(1f), Is.EqualTo(1f).Within(0.01f), turn.clip.name);
                for (float t = 0.05f; t <= 1f; t += 0.05f)
                    Assert.That(turn.progress.Evaluate(t), Is.GreaterThanOrEqualTo(turn.progress.Evaluate(t - 0.05f) - 0.01f),
                        $"{turn.clip.name} turns back at {t:F2}");
            }
        }

        /// <summary>The set comes from the NPC itself: turns outside a conversation must not depend on one having been staged.</summary>
        [Test]
        public void EveryNpc_InheritsTheSet()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TurnInPlaceBuilder.NPC_PREFAB_PATH);
            var driver = new SerializedObject(prefab.GetComponent<HumanoidAIAnimationDriver>());
            Assert.That(driver.FindProperty("_turnSet").objectReferenceValue, Is.SameAs(BuiltSet));
        }

        /// <summary>Root rotation baked into the pose = the feet swing with the body; "Original" = they creep in each blend.</summary>
        [Test]
        public void TurnClips_LeaveTheirYawToTheRoot_AndStandLikeTheIdle()
        {
            foreach (TurnInPlaceSetSO.Turn turn in BuiltSet.turns)
            {
                AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(turn.clip);
                Assert.That(settings.loopBlendOrientation, Is.False, turn.clip.name);
                Assert.That(settings.keepOriginalOrientation, Is.False, turn.clip.name);
                Assert.That(settings.loopBlendPositionXZ, Is.True, turn.clip.name);
            }
        }

        [Test]
        public void EveryTurn_HasItsState_ThatEndsByItself_AndLeavesForAFight()
        {
            TurnInPlaceSetSO set = BuiltSet;
            var states = TurnStates(Base()).ToDictionary(s => s.name);
            Assert.That(states.Count, Is.EqualTo(4));
            Assert.That(set.turns.Length, Is.EqualTo(4));
            foreach (TurnInPlaceSetSO.Turn turn in set.turns)
            {
                AnimatorState state = states[TurnInPlaceSetSO.STATE_PREFIX + turn.clip.name];
                var tree = (BlendTree)state.motion;
                Assert.That(tree.blendParameter, Is.EqualTo(HumanoidAnimationBridge.TURN_AMOUNT_PARAM));
                Assert.That(tree.children.Length, Is.EqualTo(2));
                Assert.That(tree.children[1].motion, Is.SameAs(turn.clip));
                Assert.That(tree.children[0].motion.averageDuration, Is.EqualTo(turn.clip.length).Within(1e-3f), "played in step");
                Assert.That(state.speedParameterActive && state.speedParameter == HumanoidAnimationBridge.TURN_SPEED_PARAM, Is.True);
                Assert.That(state.iKOnFeet, Is.True);
                Assert.That(state.tag, Is.Empty, "a FullBody tag would drop the torch arm and block the gestures");
                Assert.That(state.transitions.Any(t => t.hasExitTime && t.conditions.Length == 0 && Mathf.Approximately(t.exitTime, 1f)),
                    Is.True, "ends by itself, with its last step");
                Assert.That(state.transitions.Any(t => !t.hasExitTime
                    && t.conditions.Any(c => c.parameter == "IsInCombat" && c.mode == AnimatorConditionMode.If)), Is.True, "leaves for a fight");
                Assert.That(state.transitions.All(t => t.destinationState.name == "LockOn Locomotion"), Is.True);
                Assert.That(state.transitions.All(t => t.interruptionSource != TransitionInterruptionSource.None), Is.True);
            }
        }

        /// <summary>The player shares this controller: only <c>PlayTurn</c> (NPC driver) may enter a turn.</summary>
        [Test]
        public void NothingInTheController_EntersATurn()
        {
            AnimatorStateMachine machine = Base();
            AnimatorState[] turns = TurnStates(machine);
            Assert.That(turns, Is.Not.Empty);
            var targets = machine.states.SelectMany(s => s.state.transitions).Concat(machine.anyStateTransitions).Select(t => t.destinationState);
            Assert.That(targets.Intersect(turns), Is.Empty);
            Assert.That(turns, Has.No.Member(machine.defaultState));
        }

        [Test]
        public void ADriverWithoutTurnClips_LeavesTheTurnToTheCaller()
        {
            var monster = new GameObject("monster");
            monster.SetActive(false); // no bridge set up: the base answer only
            AIAnimationDriver driver = monster.AddComponent<MonsterAnimationDriver>();
            Assert.That(driver.TryTurnInPlace(90f, false, out float yaw), Is.False);
            Assert.That(yaw, Is.Zero);
            Object.DestroyImmediate(monster);
        }

        // ── Playing a turn (real controller, stepped by hand) ─────────────────

        private const float DT = 1f / 60f;

        private sealed class Npc : System.IDisposable
        {
            public readonly Animator Animator;
            public readonly HumanoidAnimationBridge Bridge;
            public readonly TurnInPlacePlayer Player;
            public int Frame = 100;
            public float Yaw;
            private readonly GameObject _root;

            public Npc(RuntimeAnimatorController controller)
            {
                _root = new GameObject("npc");
                Animator = _root.AddComponent<Animator>();
                Animator.avatar = AssetDatabase.LoadAllAssetsAtPath("Assets/_Game/Art/Characters/Humanoids/Animations/Idle.fbx").OfType<Avatar>().First();
                Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                Animator.applyRootMotion = false;
                Animator.runtimeAnimatorController = controller;
                Bridge = _root.AddComponent<HumanoidAnimationBridge>();
                _ = Bridge.Animator; // resolves it
                Animator.SetBool("IsGrounded", true);
                for (int i = 0; i < 30; i++) Animator.Update(DT);
                Player = new TurnInPlacePlayer(Bridge, _root.transform, BuiltSet);
            }

            /// <summary>One frame: the brain asks (or not), the driver ticks, the Animator evaluates.</summary>
            public bool Step(float wanted, bool ask = true, float walkSpeed = 0f, bool tracking = false)
            {
                Frame++;
                float yaw = 0f;
                bool handled = ask && Player.Request(wanted - Yaw, tracking, walkSpeed, DT, Frame, out yaw);
                Yaw += yaw;
                Player.Tick(Frame);
                Animator.Update(DT);
                return handled;
            }

            public bool InTurn => TurnInPlaceTurnHashes.Contains(Animator.GetCurrentAnimatorStateInfo(0).shortNameHash)
                                  || Animator.IsInTransition(0) && TurnInPlaceTurnHashes.Contains(Animator.GetNextAnimatorStateInfo(0).shortNameHash);

            private static int[] TurnInPlaceTurnHashes => BuiltSet.turns.Select(t => t.StateHash).ToArray();

            public void Dispose() => Object.DestroyImmediate(_root);
        }

        private static AnimatorController Controller => AssetDatabase.LoadAssetAtPath<AnimatorController>(CONTROLLER_PATH);

        [TestCase(45f)]
        [TestCase(-45f)]
        [TestCase(90f)]
        [TestCase(-97f)]
        [TestCase(135f)]
        [TestCase(180f)]
        [TestCase(-180f)]
        public void ATurn_EndsFacingThePlayer_BackInLocomotion(float angle)
        {
            using var npc = new Npc(Controller);
            for (int i = 0; i < 180; i++) Assert.That(npc.Step(angle), Is.True);
            Assert.That(Mathf.Abs(angle - npc.Yaw), Is.LessThan(BuiltSet.minAngle));
            Assert.That(npc.InTurn, Is.False);
            Assert.That(npc.Bridge.IsBaseLocomotion, Is.True);
        }

        [Test]
        public void ATurnNobodyAsksForAnyMore_StopsWhereItIs_ButOutlivesOneMissedFrame()
        {
            using var npc = new Npc(Controller);
            for (int i = 0; i < 30; i++) npc.Step(180f);
            npc.Step(180f, ask: false);
            npc.Step(180f);
            Assert.That(npc.InTurn && !npc.Animator.IsInTransition(0), Is.True, "one missed frame");
            float yaw = npc.Yaw;
            for (int i = 0; i < 30; i++) npc.Step(180f, ask: false);
            Assert.That(npc.Yaw, Is.EqualTo(yaw));
            Assert.That(npc.InTurn, Is.False);
        }

        [TestCase(1f)]
        [TestCase(-1f)]
        public void ATrackedPlayer_IsFollowedOnlyPastTheTrackAngle(float side)
        {
            using var npc = new Npc(Controller);
            float near = BuiltSet.trackAngle - 1f, far = BuiltSet.trackAngle + 5f;
            for (int i = 0; i < 60; i++) Assert.That(npc.Step(side * near, tracking: true), Is.True, "handled: the caller must not turn it");
            Assert.That(npc.Yaw, Is.Zero);
            Assert.That(npc.InTurn, Is.False);
            for (int i = 0; i < 120; i++) npc.Step(side * far, tracking: true);
            Assert.That(npc.Yaw, Is.EqualTo(side * far).Within(0.5f), "then all the way");
        }

        [TestCase(1)] // just asked for
        [TestCase(5)] // blending in
        [TestCase(30)]
        public void AnEndedTurn_StopsThere_ThenTheNextGoalGetsItsOwn(int frames)
        {
            using var npc = new Npc(Controller);
            for (int i = 0; i < frames; i++) npc.Step(180f);
            float yaw = npc.Yaw;
            npc.Player.End();
            npc.Step(-120f);
            Assert.That(npc.Yaw, Is.EqualTo(yaw), "waits for the blend out");
            for (int i = 0; i < 240; i++)
            {
                npc.Step(-120f);
                Assert.That(npc.Yaw, Is.LessThanOrEqualTo(yaw + 1e-3f), "never on towards the old goal");
            }
            Assert.That(npc.Yaw, Is.EqualTo(-120f).Within(BuiltSet.minAngle));
            Assert.That(npc.InTurn, Is.False);
        }

        [Test]
        public void ATurnEndedInTheFrameItStarted_NeverPlays()
        {
            using var npc = new Npc(Controller);
            npc.Player.Request(180f, false, 0f, DT, npc.Frame, out _);
            Assert.That(npc.Player.IsTurning, Is.True);
            npc.Player.End(); // before the Animator evaluates
            Assert.That(npc.Player.IsTurning, Is.False);
            for (int i = 0; i < 30; i++)
            {
                npc.Step(0f, ask: false);
                Assert.That(npc.InTurn, Is.False, "frame " + i);
            }
            Assert.That(npc.Bridge.IsBaseLocomotion, Is.True);
        }

        [Test]
        public void EndingNothing_IsHarmless()
        {
            using var npc = new Npc(Controller);
            npc.Player.End();
            for (int i = 0; i < 120; i++) npc.Step(90f);
            npc.Player.End();
            Assert.That(npc.Yaw, Is.EqualTo(90f).Within(0.5f));
        }

        [TestCase(2)] // blending in
        [TestCase(40)]
        public void AStagger_TakesTheBodyAtOnce_AndTheRootStops(int frames)
        {
            using var npc = new Npc(Controller);
            for (int i = 0; i < frames; i++) npc.Step(180f);
            float yaw = npc.Yaw;
            npc.Player.Cut(npc.Frame);
            npc.Bridge.PlayStagger(0);
            for (int i = 0; i < 2; i++) npc.Step(180f);
            Assert.That(npc.Bridge.IsBaseFullBody, Is.True, "in the stagger two frames later");
            Assert.That(npc.Yaw, Is.EqualTo(yaw));
        }

        [Test]
        public void AFight_IsLeftToTheCaller()
        {
            using var npc = new Npc(Controller);
            npc.Animator.SetBool("IsInCombat", true);
            npc.Animator.Update(DT);
            Assert.That(npc.Step(180f), Is.False);
            Assert.That(npc.InTurn, Is.False);
        }

        [Test]
        public void AWalkingNpc_StopsFirst_ButIsNotHeldForEver()
        {
            using var npc = new Npc(Controller);
            for (int i = 0; i < 30; i++) Assert.That(npc.Step(90f, walkSpeed: 1f), Is.True);
            Assert.That(npc.InTurn, Is.False);
            for (int i = 0; i < 60; i++) npc.Step(90f, walkSpeed: 1f); // pushed around by the others
            Assert.That(npc.InTurn, Is.True);
        }

        [Test]
        public void AControllerWithoutTheTurns_LeavesTheTurnToTheCaller_WithOneWarning()
        {
            var bare = new AnimatorController();
            bare.AddLayer("Base Layer");
            bare.AddParameter("IsInCombat", AnimatorControllerParameterType.Bool);
            bare.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            bare.layers[0].stateMachine.AddState("LockOn Locomotion");
            using (var npc = new Npc(bare))
            {
                UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Build Turn In Place"));
                for (int i = 0; i < 5; i++) Assert.That(npc.Step(i == 0 ? 5f : 90f), Is.False);
            }
            UnityEngine.TestTools.LogAssert.NoUnexpectedReceived();
            Object.DestroyImmediate(bare);
        }

        private static AnimatorStateMachine Base() =>
            AssetDatabase.LoadAssetAtPath<AnimatorController>(CONTROLLER_PATH).layers[0].stateMachine;

        private static AnimatorState[] TurnStates(AnimatorStateMachine machine) =>
            machine.states.Select(c => c.state).Where(s => s.name.StartsWith(TurnInPlaceSetSO.STATE_PREFIX)).ToArray();
    }
}
