using System.Collections.Generic;
using System.Reflection;
using Game.Editor.Characters;
using Game.Player;
using Game.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// Ladders (spec-climbable-ladders-arrival-towers): the pure rules, one climb from end to end on a bare ladder, and the
    /// climb states of the humanoid controller.
    /// </summary>
    public class LadderRulesTests
    {
        private const string CONTROLLER_PATH = "Assets/_Game/Art/Characters/Humanoids/Controllers/Humanoid_Template.controller";
        private const float TOP = 7f, GAP = 2f, STEP = 0.02f;

        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
            ActiveLadders().RemoveAll(l => l == null);
        }

        private static List<LadderRules.Climber> On(params (float height, int direction)[] climbers)
        {
            var list = new List<LadderRules.Climber>();
            foreach ((float height, int direction) in climbers) list.Add(new LadderRules.Climber(height, direction));
            return list;
        }

        // --- Rules ---

        [Test]
        public void LoopPhase_FollowsTheHeight_BothWays()
        {
            Assert.AreEqual(0f, LadderRules.LoopPhase(3.3f, 3.3f, 0.5f), 1e-4f, "at its start where the step-off starts, whatever the ladder");
            Assert.AreEqual(0.5f, LadderRules.LoopPhase(2.55f, 3.3f, 0.5f), 1e-4f);
            Assert.AreEqual(LadderRules.LoopPhase(0.1f, 3.3f, 0.5f), LadderRules.LoopPhase(2.1f, 3.3f, 0.5f), 1e-4f);
            Assert.AreEqual(0f, LadderRules.LoopPhase(1f, 3.3f, 0f), "no loop height = held, not a division by zero");
        }

        [Test]
        public void TopClip_FollowsTheLastMetres_ThenTheStep()
        {
            const float top = 5f, approach = 1.5f, share = 0.6f;
            Assert.AreEqual(0f, LadderRules.TopClipTime(2f, top, 0f, approach, share), 1e-4f);
            Assert.AreEqual(0f, LadderRules.TopClipTime(3.5f, top, 0f, approach, share), 1e-4f);
            Assert.AreEqual(0.3f, LadderRules.TopClipTime(4.25f, top, 0f, approach, share), 1e-4f);
            Assert.AreEqual(0.6f, LadderRules.TopClipTime(top, top, 0f, approach, share), 1e-4f);
            Assert.AreEqual(0.6f, LadderRules.TopClipTime(top, top, 0.0001f, approach, share), 1e-3f, "no jump where the step takes over");
            Assert.AreEqual(1f, LadderRules.TopClipTime(top, top, 1f, approach, share), 1e-4f);
        }

        [Test]
        public void TopStep_RisesBeforeItGoesForward()
        {
            LadderRules.TopStep(0f, out float rise, out float forward);
            Assert.AreEqual(0f, rise);
            Assert.AreEqual(0f, forward);
            LadderRules.TopStep(0.3f, out rise, out forward);
            Assert.Greater(rise, 0f);
            Assert.AreEqual(0f, forward, 1e-4f);
            LadderRules.TopStep(1f, out rise, out forward);
            Assert.AreEqual(1f, rise);
            Assert.AreEqual(1f, forward);
        }

        [TestCase(0f, LadderEnd.Foot)]
        [TestCase(3f, LadderEnd.Foot)]
        [TestCase(8f, LadderEnd.Top)]
        public void NearestEnd_SplitsAtTheMiddle(float height, LadderEnd expected) =>
            Assert.AreEqual(expected, LadderRules.NearestEnd(height, 8f));

        [Test]
        public void AnEmptyLadder_TakesAnyone()
        {
            Assert.IsTrue(LadderRules.CanGetOn(LadderEnd.Foot, false, TOP, GAP, On()));
            Assert.IsTrue(LadderRules.CanGetOn(LadderEnd.Top, true, TOP, GAP, On()));
        }

        [Test]
        public void ATakenEnd_RefusesEveryone()
        {
            Assert.IsFalse(LadderRules.CanGetOn(LadderEnd.Foot, true, TOP, GAP, On((1f, 1))));
            Assert.IsFalse(LadderRules.CanGetOn(LadderEnd.Top, true, TOP, GAP, On((6f, -1))));
            Assert.IsTrue(LadderRules.CanGetOn(LadderEnd.Top, true, TOP, GAP, On((1f, -1))), "the other end is free");
        }

        [Test]
        public void AnNpc_FollowsAClimber_ButDoesNotFaceOne()
        {
            Assert.IsTrue(LadderRules.CanGetOn(LadderEnd.Foot, false, TOP, GAP, On((3f, 1))));
            Assert.IsFalse(LadderRules.CanGetOn(LadderEnd.Foot, false, TOP, GAP, On((5f, -1))));
            Assert.IsTrue(LadderRules.CanGetOn(LadderEnd.Foot, true, TOP, GAP, On((5f, -1))), "the player may try");
        }

        [Test]
        public void Advance_StopsShortOfTheNextClimber_AndNeverPasses()
        {
            Assert.AreEqual(1.5f, LadderRules.Advance(1f, 0.5f, GAP, On((5f, 1))), 1e-4f);
            Assert.AreEqual(3f, LadderRules.Advance(2.9f, 0.5f, GAP, On((5f, 1))), 1e-4f);
            Assert.AreEqual(3f, LadderRules.Advance(3.1f, -0.5f, GAP, On((1f, 1))), 1e-4f);
            Assert.AreEqual(4f, LadderRules.Advance(4f, 0.5f, GAP, On((5f, 1))), 1e-4f, "too close already: stays");
            Assert.AreEqual(3.5f, LadderRules.Advance(4f, -0.5f, GAP, On((5f, 1))), 1e-4f, "and may move away");
        }

        [Test]
        public void ShouldGoBack_OnlyAgainstAnOpposedClimber_AfterTheWait()
        {
            Assert.IsFalse(LadderRules.ShouldGoBack(2f, 1, 0.5f, 1f, On((4f, -1))), "not stuck for long enough");
            Assert.IsTrue(LadderRules.ShouldGoBack(2f, 1, 1f, 1f, On((4f, -1))));
            Assert.IsFalse(LadderRules.ShouldGoBack(2f, 1, 9f, 1f, On((4f, 1))), "queues behind its own way");
            Assert.IsFalse(LadderRules.ShouldGoBack(2f, 1, 9f, 1f, On((4f, 1), (6.5f, -1))), "the nearest one decides");
        }

        [Test]
        public void ShouldGoBack_AgainstThePlayerHangingStill()
        {
            var parked = new List<LadderRules.Climber> { new LadderRules.Climber(4f, 1, true) };
            Assert.IsTrue(LadderRules.ShouldGoBack(2f, 1, 1f, 1f, parked), "he may stay there for good");
            Assert.IsFalse(LadderRules.ShouldGoBack(2f, 1, 0.5f, 1f, parked));
            Assert.IsFalse(LadderRules.ShouldGoBack(6f, 1, 9f, 1f, parked), "he is not ahead");
        }

        // --- One climb ---

        private Ladder MakeLadder(float height)
        {
            var config = ScriptableObject.CreateInstance<LadderConfigSO>();
            _created.Add(config);
            var go = new GameObject("Ladder") { hideFlags = HideFlags.DontSave };
            _created.Add(go);
            go.transform.position = new Vector3(0f, 5000f, 700f);
            var ladder = go.AddComponent<Ladder>();
            var so = new SerializedObject(ladder);
            so.FindProperty("_height").floatValue = height;
            so.FindProperty("_config").objectReferenceValue = config;
            so.ApplyModifiedPropertiesWithoutUndo();
            return ladder;
        }

        private Transform MakeBody(Vector3 at)
        {
            var body = new GameObject("Body") { hideFlags = HideFlags.DontSave };
            _created.Add(body);
            body.transform.position = at;
            return body.transform;
        }

        private static void Run(LadderClimb climb, float input, float seconds)
        {
            for (float t = 0f; t < seconds && !climb.IsFinished; t += STEP) climb.Tick(input, STEP);
        }

        [Test]
        public void AClimbUp_EndsOnTheDeck()
        {
            Ladder ladder = MakeLadder(4f);
            var climb = new LadderClimb(ladder, MakeBody(ladder.FootStand), true, LadderEnd.Foot);
            Run(climb, 1f, 20f);
            Assert.IsTrue(climb.IsFinished);
            Assert.AreEqual(LadderEnd.Top, climb.FinishedAt);
            Assert.Less(Vector3.Distance(ladder.TopStand, climb.Position), 0.01f);
            Assert.AreEqual(ladder.transform.position.y + 4f, climb.Position.y, 0.01f);
            climb.End();
        }

        [Test]
        public void AClimbDown_EndsOnTheFloor()
        {
            Ladder ladder = MakeLadder(4f);
            var climb = new LadderClimb(ladder, MakeBody(ladder.TopStand), true, LadderEnd.Top);
            Run(climb, -1f, 20f);
            Assert.IsTrue(climb.IsFinished);
            Assert.AreEqual(LadderEnd.Foot, climb.FinishedAt);
            Assert.AreEqual(ladder.transform.position.y, climb.Position.y, 0.01f);
            climb.End();
        }

        [Test]
        public void WithoutInput_AClimberHangsWhereItIs()
        {
            Ladder ladder = MakeLadder(6f);
            var climb = new LadderClimb(ladder, MakeBody(ladder.FootStand), true, LadderEnd.Foot);
            Run(climb, 1f, 2f);
            float height = climb.Height;
            Assert.Greater(height, 0.5f);
            Run(climb, 0f, 2f);
            Assert.AreEqual(height, climb.Height);
            Assert.IsTrue(climb.CanLetGo);
            climb.End();
        }

        [Test]
        public void TwoClimbers_KeepTheirGap_AndAnEndedClimbFreesTheLadder()
        {
            Ladder ladder = MakeLadder(8f);
            var first = new LadderClimb(ladder, MakeBody(ladder.FootStand), true, LadderEnd.Foot);
            Assert.IsFalse(ladder.CanGetOn(LadderEnd.Foot, false));
            Run(first, 1f, 3f);
            Assert.IsTrue(ladder.CanGetOn(LadderEnd.Foot, false));
            var second = new LadderClimb(ladder, MakeBody(ladder.FootStand), false, LadderEnd.Foot);
            Run(second, 1f, 6f);
            Assert.LessOrEqual(second.Height, first.Height - ladder.Config.climberGap + 0.001f);
            Assert.Greater(second.StuckSeconds, 1f);
            Assert.IsFalse(second.ShouldGoBack(), "the one ahead goes the same way");
            Run(first, -1f, 1f);
            Assert.IsTrue(second.ShouldGoBack(), "the one ahead turned round");
            second.End();
            first.End();
            Assert.IsTrue(ladder.CanGetOn(LadderEnd.Foot, false));
        }

        [Test]
        public void GettingOnFromTheTop_KeepsTheGap_ToAnNpcComingUp()
        {
            Ladder ladder = MakeLadder(8f);
            var npc = new LadderClimb(ladder, MakeBody(ladder.FootStand), false, LadderEnd.Foot);
            for (float t = 0f; t < 20f && npc.Height < ladder.TopHeight - 2.2f; t += STEP) npc.Tick(1f, STEP);
            Assert.IsTrue(ladder.CanGetOn(LadderEnd.Top, true));
            var player = new LadderClimb(ladder, MakeBody(ladder.TopStand), true, LadderEnd.Top);
            for (float t = 0f; t < 3f; t += STEP) { npc.Tick(1f, STEP); player.Tick(0f, STEP); }
            Assert.LessOrEqual(npc.Height, player.Height - ladder.Config.climberGap + 0.001f);
            Assert.IsTrue(player.IsAboveAnother());
            Assert.IsFalse(npc.IsAboveAnother());
            Assert.IsTrue(npc.ShouldGoBack(), "the player hangs still in its way");
            npc.End();
            player.End();
        }

        [Test]
        public void GettingOnFromFarAway_TakesLonger()
        {
            Ladder ladder = MakeLadder(6f);
            var near = new LadderClimb(ladder, MakeBody(ladder.FootStand), true, LadderEnd.Foot);
            Run(near, 0f, ladder.Config.mountTime + STEP * 2f);
            Assert.IsTrue(near.CanLetGo, "on the rungs");
            near.End();
            var far = new LadderClimb(ladder, MakeBody(ladder.FootStand + Vector3.right * 3f), true, LadderEnd.Foot);
            Run(far, 0f, ladder.Config.mountTime + STEP * 2f);
            Assert.IsFalse(far.CanLetGo, "still on its way");
            far.End();
        }

        // --- Walking up to it ---

        private const float WALK_SPEED = 3f, TURN_SPEED = 400f;

        // A body that does what the walk says, as PlayerController.Drive does. Returns the state it ended in.
        private static LadderApproach.State Walk(LadderApproach walk, Transform body, float seconds, bool stuck = false,
            System.Action<Vector3> eachFrame = null)
        {
            var state = LadderApproach.State.Walking;
            for (float t = 0f; t < seconds; t += STEP)
            {
                state = walk.Tick(body.position, body.forward, STEP);
                if (state == LadderApproach.State.Arrived || state == LadderApproach.State.Blocked) return state;
                body.rotation = Quaternion.RotateTowards(body.rotation, Quaternion.LookRotation(walk.Facing), TURN_SPEED * STEP);
                if (!stuck) body.position += walk.Direction * Mathf.Min(WALK_SPEED * STEP, walk.StepLimit);
                eachFrame?.Invoke(body.position);
            }
            return state;
        }

        [Test]
        public void WalkingUp_EndsAtTheRungs_FacingThem()
        {
            Ladder ladder = MakeLadder(6f);
            Vector3 start = ladder.PointAt(0f, 0f);
            Transform body = MakeBody(start + new Vector3(2f, 0f, -0.5f));
            var walk = new LadderApproach(ladder, LadderEnd.Foot, new[] { start });
            Assert.AreEqual(LadderApproach.State.Arrived, Walk(walk, body, 5f));
            Assert.LessOrEqual(Vector3.Distance(start, body.position), ladder.Config.walkUpArriveDistance + 0.001f);
            Assert.LessOrEqual(Vector3.Angle(body.forward, ladder.ClimbRotation * Vector3.forward), ladder.Config.walkUpFacingAngle + 0.01f);
        }

        [Test]
        public void WalkingUp_TurnsOnTheSpot_WhenAlreadyThere()
        {
            Ladder ladder = MakeLadder(6f);
            Vector3 start = ladder.PointAt(0f, 0f);
            Transform body = MakeBody(start);
            body.rotation = ladder.ClimbRotation * Quaternion.Euler(0f, 90f, 0f);
            var walk = new LadderApproach(ladder, LadderEnd.Foot, new[] { start });
            Assert.AreEqual(LadderApproach.State.Turning, walk.Tick(body.position, body.forward, STEP));
            Assert.AreEqual(Vector3.zero, walk.Direction);
            Assert.AreEqual(LadderApproach.State.Arrived, Walk(walk, body, 5f));
            Assert.AreEqual(start, body.position);
            Assert.LessOrEqual(Vector3.Angle(body.forward, ladder.ClimbRotation * Vector3.forward), ladder.Config.walkUpFacingAngle + 0.01f);
        }

        [Test]
        public void WalkingUp_InPlaceAndFacing_ArrivesAtOnce()
        {
            Ladder ladder = MakeLadder(6f);
            Vector3 start = ladder.PointAt(0f, 0f);
            var walk = new LadderApproach(ladder, LadderEnd.Foot, new[] { start });
            Assert.AreEqual(LadderApproach.State.Arrived, walk.Tick(start, ladder.ClimbRotation * Vector3.forward, STEP));
        }

        [Test]
        public void WalkingUp_FollowsItsCorners_RoundAHatch()
        {
            Ladder ladder = MakeLadder(6f);
            Vector3 start = ladder.TopStand, corner = start + new Vector3(1.5f, 0f, -0.2f);
            Transform body = MakeBody(corner + new Vector3(0f, 0f, -2f));
            var walk = new LadderApproach(ladder, LadderEnd.Top, new[] { corner, start });
            float closest = float.MaxValue, before = LadderApproach.Length(body.position, new[] { corner, start });
            Assert.AreEqual(3.51f, before, 0.02f);
            Assert.AreEqual(LadderApproach.State.Arrived, Walk(walk, body, 5f, false,
                at => closest = Mathf.Min(closest, Vector3.Distance(at, corner))));
            Assert.LessOrEqual(closest, ladder.Config.walkUpArriveDistance + 0.001f, "cut the corner");
        }

        [Test]
        public void WalkingUp_HeldUp_IsBlocked()
        {
            Ladder ladder = MakeLadder(6f);
            Vector3 start = ladder.PointAt(0f, 0f);
            Transform body = MakeBody(start + Vector3.right * 2f);
            var walk = new LadderApproach(ladder, LadderEnd.Foot, new[] { start });
            Assert.AreEqual(LadderApproach.State.Blocked, Walk(walk, body, 5f, true));
        }

        [Test]
        public void WalkingUp_ScrapingAlongTooSlowly_IsBlockedInTheEnd()
        {
            Ladder ladder = MakeLadder(6f);
            Vector3 start = ladder.PointAt(0f, 0f);
            Transform body = MakeBody(start + Vector3.right * 4.5f);
            var walk = new LadderApproach(ladder, LadderEnd.Foot, new[] { start });
            var state = LadderApproach.State.Walking;
            float t = 0f;
            for (; t < 30f && state == LadderApproach.State.Walking; t += STEP)
            {
                state = walk.Tick(body.position, body.forward, STEP);
                body.position += walk.Direction * (0.3f * STEP); // always some progress
            }
            Assert.AreEqual(LadderApproach.State.Blocked, state);
            Assert.AreEqual(ladder.Config.walkUpLongestTime, t, 0.1f);
        }

        [Test]
        public void WalkingUp_ATurnThatCannotEnd_StillGetsOn()
        {
            Ladder ladder = MakeLadder(6f);
            Vector3 start = ladder.PointAt(0f, 0f);
            var walk = new LadderApproach(ladder, LadderEnd.Foot, new[] { start });
            var state = LadderApproach.State.Turning;
            for (float t = 0f; t < ladder.Config.walkUpBlockedTime + 0.1f; t += STEP) state = walk.Tick(start, Vector3.right, STEP);
            Assert.AreEqual(LadderApproach.State.Arrived, state);
        }

        [Test]
        public void WalkingUp_TheStickHeldAtThePress_CancelsOnlyOnceMovedAgain()
        {
            Vector2 diagonal = new Vector2(1f, 1f).normalized, held = Vector2.one;
            Assert.IsFalse(PlayerClimbing.IsNewMove(diagonal, ref held), "still held");
            Assert.IsFalse(PlayerClimbing.IsNewMove(Vector2.up, ref held), "one of the two keys let go first");
            Assert.IsTrue(PlayerClimbing.IsNewMove(diagonal, ref held), "a key added");
            Assert.IsTrue(PlayerClimbing.IsNewMove(-diagonal, ref held), "the other way");
            Assert.IsFalse(PlayerClimbing.IsNewMove(Vector2.zero, ref held));
            Assert.IsTrue(PlayerClimbing.IsNewMove(Vector2.up, ref held), "let go, then moved");
        }

        // --- Chasing ---

        [Test]
        public void AChaserThatCannotClimb_WaitsAtItsOwnEnd()
        {
            Ladder ladder = MakeLadder(8f);
            ActiveLadders().Add(ladder); // OnEnable doesn't run in Edit Mode
            Transform wolf = MakeBody(ladder.FootStand + Vector3.right * 6f);
            Transform target = MakeBody(ladder.FootStand);
            var climb = new LadderClimb(ladder, target, true, LadderEnd.Foot);
            Run(climb, 1f, 3f);
            target.position = climb.Position;
            Assert.AreEqual(ladder.FootStand, Ladder.ChasePoint(target, wolf, null), "target climbing");
            climb.End();
            Assert.AreEqual(ladder.FootStand, Ladder.ChasePoint(ladder.TopStand, wolf, null), "target on the deck");
            Vector3 onTheGround = ladder.FootStand + Vector3.right * 2f;
            Assert.AreEqual(onTheGround, Ladder.ChasePoint(onTheGround, wolf, null), "target on its own level");
            Vector3 farUp = ladder.TopStand + Vector3.right * 30f;
            Assert.AreEqual(farUp, Ladder.ChasePoint(farUp, wolf, null), "high up, but not at this ladder");
        }

        private static List<Ladder> ActiveLadders() =>
            (List<Ladder>)typeof(Ladder).GetField("_active", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);

        // --- The player ---

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);

        private (PlayerClimbing climbing, PlayerStateManager state, CharacterController controller) ClimbingPlayer(Ladder ladder)
        {
            Transform player = MakeBody(ladder.FootStand);
            PlayerStateManager state = player.gameObject.AddComponent<PlayerStateManager>(); // RequireComponent adds the rest
            var controller = player.GetComponent<CharacterController>();
            var climbing = player.gameObject.AddComponent<PlayerClimbing>();
            Set(climbing, "_stateManager", state);
            Set(climbing, "_characterController", controller);
            Set(climbing, "_climb", new LadderClimb(ladder, player, true, LadderEnd.Foot));
            controller.enabled = false;
            state.SetClimbing(true);
            return (climbing, state, controller);
        }

        [Test]
        public void LettingGo_FreesTheLadder_AndGivesTheControllerBack()
        {
            Ladder ladder = MakeLadder(6f);
            var (climbing, state, controller) = ClimbingPlayer(ladder);
            Assert.IsFalse(ladder.CanGetOn(LadderEnd.Foot, false));
            climbing.LetGo(false);
            Assert.IsFalse(state.IsClimbing);
            Assert.IsTrue(controller.enabled);
            Assert.IsNull(climbing.CurrentLadder);
            Assert.IsTrue(ladder.CanGetOn(LadderEnd.Foot, false));
        }

        [Test]
        public void ALadderDestroyedUnderThePlayer_StillLetsHimGo()
        {
            Ladder ladder = MakeLadder(6f);
            var (climbing, state, controller) = ClimbingPlayer(ladder);
            Object.DestroyImmediate(ladder.gameObject); // region unloaded, or reloaded by a load
            climbing.LetGo(true);
            Assert.IsFalse(state.IsClimbing, "a destroyed ladder left the player climbing for good");
            Assert.IsTrue(controller.enabled);
        }

        // --- Controller ---

        [Test]
        public void TheHumanoidController_HasBothClimbStates_DrivenByTime()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(CONTROLLER_PATH);
            Assert.IsNotNull(controller);
            foreach (string name in new[] { "Climb_Ladder", "Climb_Top" })
            {
                AnimatorState state = null;
                foreach (ChildAnimatorState child in controller.layers[0].stateMachine.states)
                    if (child.state.name == name) state = child.state;
                Assert.IsNotNull(state, $"{name}: run Tools/Characters/Build Climb Clips");
                Assert.IsNotNull(state.motion, name);
                Assert.IsTrue(state.timeParameterActive, $"{name}: the ladder's height decides the pose");
                Assert.AreEqual("FullBody", state.tag, name);
            }
        }

        [Test]
        public void TheLadderArea_IsOffForMonsters_AndOnForHumanoids()
        {
            int area = UnityEngine.AI.NavMesh.GetAreaFromName(Ladder.NAV_AREA);
            Assert.GreaterOrEqual(area, 0);
            var monster = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Entities/Entity_base.prefab");
            Assert.AreEqual(0, monster.GetComponent<UnityEngine.AI.NavMeshAgent>().areaMask & (1 << area));
            var npc = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Entities/Humanoids/NPC_base Variant.prefab");
            Assert.IsNotNull(npc.GetComponent<NpcLadderUser>());
        }
    }
}
