using System.Collections.Generic;
using System.Linq;
using Game.AI;
using Game.Animations;
using Game.Editor.Characters;
using Game.NPC;
using Game.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// Routine activities (spec-npc-activities-seats): serialized enum values, the pure rules, the activity catalog, seat
    /// occupancy, the Base-layer states the clip builder writes and the controller and props as built.
    /// </summary>
    public class NpcActivityTests
    {
        private const string CONTROLLER_PATH = "Assets/_Game/Art/Characters/Humanoids/Controllers/Humanoid_Template.controller";
        private const string CATALOG_PATH = "Assets/_Game/Data/Config/NpcActivityCatalog.asset";

        private readonly List<Object> _created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
        }

        // --- Serialized enums: append only ---

        [Test]
        public void NpcActivity_ValuesAreAppendOnly()
        {
            Assert.AreEqual(0, (int)NpcActivity.Stand);
            Assert.AreEqual(1, (int)NpcActivity.Patrol);
            Assert.AreEqual(2, (int)NpcActivity.Sleep);
            Assert.AreEqual(3, (int)NpcActivity.Work);
            Assert.AreEqual(4, (int)NpcActivity.Sit);
            Assert.AreEqual(5, (int)NpcActivity.Talk);
        }

        [Test]
        public void NpcWorkKind_ValuesAreAppendOnly()
        {
            Assert.AreEqual(0, (int)NpcWorkKind.Chop);
            Assert.AreEqual(1, (int)NpcWorkKind.Mine);
            Assert.AreEqual(2, (int)NpcWorkKind.Harvest);
        }

        // --- Rules ---

        [Test]
        public void CanWork_WaitsForTheTurnAndTheFacing_KeepsARunningClip()
        {
            Assert.IsTrue(NpcActivityRules.CanWork(false, false, 10f, 15f));
            Assert.IsFalse(NpcActivityRules.CanWork(false, false, 20f, 15f));
            Assert.IsFalse(NpcActivityRules.CanWork(false, true, 0f, 15f));
            Assert.IsTrue(NpcActivityRules.CanWork(false, false, -15f, 15f));
            Assert.IsTrue(NpcActivityRules.CanWork(true, true, 90f, 15f), "a playing clip is never cut by a small turn");
        }

        [Test]
        public void SpeakerIndex_PassesTheWordRoundTheGroup()
        {
            Assert.AreEqual(-1, NpcActivityRules.SpeakerIndex(5f, 7f, 1), "alone = no talk");
            Assert.AreEqual(0, NpcActivityRules.SpeakerIndex(0f, 7f, 3));
            Assert.AreEqual(0, NpcActivityRules.SpeakerIndex(6.9f, 7f, 3));
            Assert.AreEqual(1, NpcActivityRules.SpeakerIndex(7f, 7f, 3));
            Assert.AreEqual(2, NpcActivityRules.SpeakerIndex(14f, 7f, 3));
            Assert.AreEqual(0, NpcActivityRules.SpeakerIndex(21f, 7f, 3));
            Assert.AreEqual(0, NpcActivityRules.SpeakerIndex(-3f, 7f, 2), "negative time clamps");
            Assert.AreEqual(0, NpcActivityRules.SpeakerIndex(50f, 0f, 2), "no turn length = first member keeps the word");
        }

        [Test]
        public void PickGesture_NeverRepeatsTheLastOne_WhenThereIsAnother()
        {
            var names = new[] { "A", "B" };
            for (float roll = 0f; roll < 1f; roll += 0.1f)
                Assert.AreEqual("B", NpcActivityRules.PickGesture(names, "A", roll));
            Assert.AreEqual("A", NpcActivityRules.PickGesture(new[] { "A" }, "A", 0.5f), "only one: repeat it");
            Assert.IsNull(NpcActivityRules.PickGesture(new[] { "", null }, null, 0.5f));
            Assert.IsNull(NpcActivityRules.PickGesture(null, null, 0.5f));
            Assert.AreEqual("C", NpcActivityRules.PickGesture(new[] { "A", "B", "C" }, null, 0.999f));
            Assert.AreEqual("C", NpcActivityRules.PickGesture(new[] { "A", "B", "C" }, null, 1f), "roll 1 stays in range");
        }

        [Test]
        public void FacingToGroup_IsFlatTowardTheMiddle()
        {
            Vector3 dir = NpcActivityRules.FacingToGroup(Vector3.zero,
                new[] { new Vector3(2f, 1f, 2f), new Vector3(2f, -1f, -2f) });
            Assert.That(Vector3.Distance(dir, Vector3.right), Is.LessThan(1e-4f));
            Assert.AreEqual(Vector3.zero, NpcActivityRules.FacingToGroup(Vector3.zero, new Vector3[0]));
            Assert.AreEqual(Vector3.zero, NpcActivityRules.FacingToGroup(Vector3.one, new[] { Vector3.one }));
        }

        // --- Catalog ---

        [Test]
        public void Catalog_TryGetWork_FindsTheEntryOfTheKind()
        {
            var catalog = ScriptableObject.CreateInstance<NpcActivityCatalogSO>();
            _created.Add(catalog);
            catalog.work = new[]
            {
                new NpcActivityCatalogSO.WorkEntry { kind = NpcWorkKind.Mine, stateName = "Activity_mine" },
                new NpcActivityCatalogSO.WorkEntry { kind = NpcWorkKind.Chop, stateName = "Activity_chop" },
            };
            Assert.IsTrue(catalog.TryGetWork(NpcWorkKind.Chop, out var chop));
            Assert.AreEqual("Activity_chop", chop.stateName);
            Assert.IsFalse(catalog.TryGetWork(NpcWorkKind.Harvest, out _));
        }

        [Test]
        public void CatalogAsset_EveryKindAndGestureHasAControllerState()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<NpcActivityCatalogSO>(CATALOG_PATH);
            Assert.That(catalog, Is.Not.Null, CATALOG_PATH);
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(CONTROLLER_PATH);
            var baseStates = controller.layers[0].stateMachine.states.Select(c => c.state.name).ToHashSet();
            var upperStates = controller.layers[1].stateMachine.states.Select(c => c.state.name).ToHashSet();

            foreach (NpcWorkKind kind in new[] { NpcWorkKind.Chop, NpcWorkKind.Mine, NpcWorkKind.Harvest })
            {
                Assert.IsTrue(catalog.TryGetWork(kind, out var entry), $"no entry for {kind}");
                Assert.That(baseStates, Does.Contain(entry.stateName), $"{kind}");
                if (entry.heldProp != null)
                    Assert.That(entry.heldProp.GetComponentsInChildren<Collider>(true), Is.Empty,
                        $"{entry.heldProp.name}: a held prop must not collide");
            }
            Assert.That(catalog.speakerGestures, Is.Not.Empty);
            Assert.That(catalog.listenerGestures, Is.Not.Empty);
            foreach (string gesture in catalog.speakerGestures.Concat(catalog.listenerGestures))
                Assert.That(upperStates, Does.Contain(gesture));
        }

        // --- Seat ---

        private Seat NewSeat(bool anchors = true)
        {
            var go = new GameObject("Seat");
            _created.Add(go);
            var seat = go.AddComponent<Seat>();
            if (!anchors) return seat;
            var approach = new GameObject("Approach").transform;
            approach.SetParent(go.transform);
            var anchor = new GameObject("SitAnchor").transform;
            anchor.SetParent(go.transform);
            var so = new SerializedObject(seat);
            so.FindProperty("_approach").objectReferenceValue = approach;
            so.FindProperty("_sitAnchor").objectReferenceValue = anchor;
            so.ApplyModifiedPropertiesWithoutUndo();
            return seat;
        }

        private GameObject NewSitter(string name)
        {
            var go = new GameObject(name);
            _created.Add(go);
            return go;
        }

        [Test]
        public void Seat_OneSitterAtATime_ReleaseOnlyByTheHolder()
        {
            Seat seat = NewSeat();
            GameObject a = NewSitter("A"), b = NewSitter("B");
            Assert.IsTrue(seat.CanInteract);
            Assert.IsTrue(seat.TryOccupy(a));
            Assert.IsTrue(seat.TryOccupy(a), "the holder may claim again");
            Assert.IsFalse(seat.TryOccupy(b));
            Assert.IsFalse(seat.CanInteract, "taken: no prompt");
            seat.Release(b);
            Assert.AreSame(a, seat.Occupant, "a stranger can't free it");
            seat.Release(a);
            Assert.IsNull(seat.Occupant);
            Assert.IsTrue(seat.TryOccupy(b));
        }

        [Test]
        public void Seat_WithoutAnchors_IsNotUsable()
        {
            Seat seat = NewSeat(anchors: false);
            Assert.IsFalse(seat.IsUsable);
            Assert.IsFalse(seat.CanInteract);
            Assert.IsFalse(seat.TryOccupy(NewSitter("A")));
            Assert.IsFalse(seat.TryOccupy(null));
        }

        [TestCase("Seat_Bench", 2)]
        [TestCase("Seat_Log", 2)]
        [TestCase("Seat_Stool", 1)]
        public void SeatPrefabs_OnePlacePerSitter_OnTheInteractableLayer(string name, int places)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Prefabs/World/Seats/{name}.prefab");
            Assert.That(prefab, Is.Not.Null, name);
            Seat[] seats = prefab.GetComponentsInChildren<Seat>();
            Assert.AreEqual(places, seats.Length);
            foreach (Seat seat in seats)
            {
                Assert.IsTrue(seat.IsUsable, seat.name);
                Assert.AreEqual(LayerMask.NameToLayer("Interactable"), seat.gameObject.layer, seat.name);
                Assert.IsTrue(seat.GetComponent<BoxCollider>().isTrigger, seat.name);
                Assert.That(seat.SitState, Does.StartWith(NpcActivityCatalogSO.STATE_PREFIX));
            }
        }

        // --- Clip builder ---

        private AnimationClip NewClip(string name)
        {
            var clip = new AnimationClip { name = name };
            clip.SetCurve("", typeof(Transform), "localPosition.x", AnimationCurve.Linear(0f, 0f, 1f, 1f));
            _created.Add(clip);
            return clip;
        }

        [Test]
        public void BuildStates_ReplacesOnlyActivityStates_FullBodyLoopingExitOnInActivity()
        {
            var controller = new AnimatorController();
            _created.Add(controller);
            controller.AddLayer("Base Layer");
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            machine.AddState(ActivityClipBuilder.REST_STATE);
            machine.AddState("Keep");
            machine.AddState("Activity_old");

            ActivityClipBuilder.BuildStates(controller, new[] { NewClip("work a"), NewClip("sit b") },
                new Dictionary<string, float> { { "work a", 0.65f } });

            Assert.That(controller.parameters.Select(p => p.name), Does.Contain(HumanoidAnimationBridge.IN_ACTIVITY_PARAM));
            var names = machine.states.Select(c => c.state.name).ToList();
            Assert.That(names, Is.EquivalentTo(new[] { ActivityClipBuilder.REST_STATE, "Keep", "Activity_work a", "Activity_sit b" }));

            AnimatorState work = machine.states.Select(c => c.state).First(s => s.name == "Activity_work a");
            Assert.AreEqual(UpperBodyWeight.FULL_BODY_TAG, work.tag);
            Assert.AreEqual(0.65f, work.speed, 1e-5f);
            Assert.IsFalse(work.writeDefaultValues);
            Assert.AreEqual(1, work.transitions.Length);
            AnimatorStateTransition exit = work.transitions[0];
            Assert.AreEqual(ActivityClipBuilder.REST_STATE, exit.destinationState.name);
            Assert.IsFalse(exit.hasExitTime);
            Assert.AreEqual(AnimatorConditionMode.IfNot, exit.conditions.Single().mode);
            Assert.AreEqual(HumanoidAnimationBridge.IN_ACTIVITY_PARAM, exit.conditions.Single().parameter);

            // A second build keeps one InActivity parameter and the same states.
            ActivityClipBuilder.BuildStates(controller, new[] { NewClip("work a") });
            Assert.AreEqual(1, controller.parameters.Count(p => p.name == HumanoidAnimationBridge.IN_ACTIVITY_PARAM));
            Assert.AreEqual(3, machine.states.Length);
        }

        [Test]
        public void Controller_HoldsTheBuiltActivityStates_LoopingClips()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(CONTROLLER_PATH);
            var states = controller.layers[0].stateMachine.states.Select(c => c.state)
                .Where(s => s.name.StartsWith(NpcActivityCatalogSO.STATE_PREFIX)).ToList();
            Assert.That(states.Select(s => s.name), Is.SupersetOf(new[]
            {
                "Activity_sit idle relaxed", "Activity_sit idle upright", "Activity_work chop wood",
                "Activity_work pickaxe mining", "Activity_work harvest pick ground",
            }));
            foreach (AnimatorState state in states)
            {
                var clip = state.motion as AnimationClip;
                Assert.That(clip, Is.Not.Null, state.name);
                Assert.IsTrue(clip.isLooping, $"{state.name} must loop");
                Assert.AreEqual(UpperBodyWeight.FULL_BODY_TAG, state.tag, state.name);
            }
        }

        [Test]
        public void ToolPrefabs_HaveNoCollider()
        {
            foreach (string name in new[] { "Tool_Axe", "Tool_Pickaxe" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Prefabs/World/Tools/{name}.prefab");
                Assert.That(prefab, Is.Not.Null, name);
                Assert.That(prefab.GetComponentsInChildren<Collider>(true), Is.Empty, name);
                Assert.That(prefab.GetComponentInChildren<MeshFilter>().sharedMesh, Is.Not.Null, name);
            }
        }
    }
}
