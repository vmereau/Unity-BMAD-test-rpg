using NUnit.Framework;
using Game.Inventory;
using Game.World;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// Edit-mode tests for interaction system logic.
    ///
    /// InteractionSystem is a MonoBehaviour and cannot be driven in edit mode (no scene). Its pure
    /// logic — focus-change detection, prompt verb/name resolution, outline layer-bit math and color
    /// selection — lives in the static <see cref="InteractionFocus"/> class, which these tests call
    /// directly. The only remaining mirror is <see cref="IsPromptCandidate"/>: the CanInteract gate is
    /// still inline in InteractionSystem.Update().
    /// </summary>
    public class InteractionSystemTests
    {
        private class StubInteractable : IInteractable
        {
            private readonly string _prompt;
            private readonly string _name;
            public StubInteractable(string prompt = "Test Prompt", bool canInteract = true, string name = "")
            {
                _prompt = prompt;
                _name = name;
                CanInteract = canInteract;
            }
            public string InteractPrompt => _prompt;
            public string NameTag => _name;
            public bool CanInteract { get; }
            public void Interact() { }
        }

        // Mirrors InteractionSystem.Update() prompt-candidate gate (skip when !CanInteract)
        private bool IsPromptCandidate(IInteractable interactable) =>
            interactable != null && interactable.CanInteract;

        private static bool TargetChanged(IInteractable previous, IInteractable next) =>
            InteractionFocus.HasFocusChanged(previous, "", "", false, "", next, "", "", false, "");

        // ── Crosshair color tests ──────────────────────────────────────────────

        [Test]
        public void Crosshair_NoInteractable_UsesDefaultColor()
        {
            Color color = InteractionFocus.SelectCrosshairColor(false, Color.white, Color.yellow);
            Assert.AreEqual(Color.white, color);
        }

        [Test]
        public void Crosshair_WithInteractable_UsesHighlightColor()
        {
            Color color = InteractionFocus.SelectCrosshairColor(true, Color.white, Color.yellow);
            Assert.AreEqual(Color.yellow, color);
        }

        [Test]
        public void Crosshair_CustomColors_AreRespected()
        {
            Color customDefault = Color.gray;
            Color customHighlight = Color.green;
            Assert.AreEqual(customHighlight, InteractionFocus.SelectCrosshairColor(true, customDefault, customHighlight));
            Assert.AreEqual(customDefault, InteractionFocus.SelectCrosshairColor(false, customDefault, customHighlight));
        }

        // ── Prompt resolution tests ───────────────────────────────────────────

        [Test]
        public void Prompt_NoInteractable_ReturnsEmpty()
        {
            Assert.AreEqual("", InteractionFocus.ResolveVerb(null));
        }

        [Test]
        public void Prompt_WithInteractable_ReturnsPromptText()
        {
            Assert.AreEqual("Test Prompt", InteractionFocus.ResolveVerb(new StubInteractable("Test Prompt")));
        }

        [Test]
        public void Prompt_CustomText_IsPreserved()
        {
            var stub = new StubInteractable("Press E to open chest");
            Assert.AreEqual("Press E to open chest", InteractionFocus.ResolveVerb(stub));
        }

        [Test]
        public void ResolveVerb_Null_ReturnsEmpty()
        {
            Assert.AreEqual("", InteractionFocus.ResolveVerb(null));
        }

        [Test]
        public void ResolveVerb_NullPrompt_ReturnsEmpty()
        {
            Assert.AreEqual("", InteractionFocus.ResolveVerb(new StubInteractable(prompt: null)));
        }

        [Test]
        public void ResolveName_ReturnsNameTag()
        {
            Assert.AreEqual("Health Potion", InteractionFocus.ResolveName(new StubInteractable(name: "Health Potion")));
        }

        // ── Focus-change detection (target and in-place verb/name changes) ────

        [Test]
        public void StateChange_NullToNull_NoChange()
        {
            Assert.IsFalse(TargetChanged(null, null));
        }

        [Test]
        public void StateChange_NullToInteractable_Changed()
        {
            Assert.IsTrue(TargetChanged(null, new StubInteractable()));
        }

        [Test]
        public void StateChange_InteractableToNull_Changed()
        {
            Assert.IsTrue(TargetChanged(new StubInteractable(), null));
        }

        [Test]
        public void StateChange_SameReference_NoChange()
        {
            var stub = new StubInteractable();
            Assert.IsFalse(TargetChanged(stub, stub));
        }

        [Test]
        public void StateChange_DifferentReferences_Changed()
        {
            Assert.IsTrue(TargetChanged(new StubInteractable("A"), new StubInteractable("B")));
        }

        [Test]
        public void FocusChange_SameTargetVerbChanged_Changed()
        {
            // e.g. a door's lock prompt changing after it is unlocked while focused
            var stub = new StubInteractable();
            Assert.IsTrue(InteractionFocus.HasFocusChanged(stub, "", "Spider", false, "", stub, "Loot", "Spider", false, ""));
        }

        [Test]
        public void FocusChange_SameTargetNameChanged_Changed()
        {
            var stub = new StubInteractable();
            Assert.IsTrue(InteractionFocus.HasFocusChanged(stub, "Pick Up", "A", false, "", stub, "Pick Up", "B", false, ""));
        }

        [Test]
        public void FocusChange_SameTargetSameText_NoChange()
        {
            var stub = new StubInteractable();
            Assert.IsFalse(InteractionFocus.HasFocusChanged(stub, "Pick Up", "Potion", false, "", stub, "Pick Up", "Potion", false, ""));
        }

        [Test]
        public void FocusChange_SameTargetIllegalChanged_Changed()
        {
            // e.g. the owner of a focused object dies → prompt and outline turn back to normal
            var stub = new StubInteractable();
            Assert.IsTrue(InteractionFocus.HasFocusChanged(stub, "Steal", "Potion", true, "", stub, "Steal", "Potion", false, ""));
        }

        [Test]
        public void FocusChange_SameTargetSameIllegal_NoChange()
        {
            var stub = new StubInteractable();
            Assert.IsFalse(InteractionFocus.HasFocusChanged(stub, "Open", "Chest", true, "", stub, "Open", "Chest", true, ""));
        }

        [Test]
        public void FocusChange_SameTargetDisabledReasonChanged_Changed()
        {
            // e.g. a sneaking player steps into pickpocket reach: same verb, the "Too far from target" reason goes
            var stub = new StubInteractable();
            Assert.IsTrue(InteractionFocus.HasFocusChanged(stub, "Pickpocket", "Fabien", false, "Too far from target",
                                                           stub, "Pickpocket", "Fabien", true, ""));
            Assert.IsTrue(InteractionFocus.HasFocusChanged(stub, "Pickpocket", "Fabien", false, "Too far from target",
                                                           stub, "Pickpocket", "Fabien", false, ""));
        }

        // ── Liveness ───────────────────────────────────────────────────────────

        [Test]
        public void IsAlive_Null_False()
        {
            Assert.IsFalse(InteractionFocus.IsAlive(null));
        }

        [Test]
        public void IsAlive_PlainObject_True()
        {
            Assert.IsTrue(InteractionFocus.IsAlive(new StubInteractable()));
        }

        [Test]
        public void IsAlive_DestroyedComponent_False()
        {
            // Unity fake-null: the interface ref stays non-null after Destroy — the double-pickup guard relies on this.
            var go = new GameObject("IsAliveTest");
            IInteractable pickup = go.AddComponent<ItemPickup>();
            Assert.IsTrue(InteractionFocus.IsAlive(pickup));
            Object.DestroyImmediate(go);
            Assert.IsNotNull(pickup);
            Assert.IsFalse(InteractionFocus.IsAlive(pickup));
        }

        // ── Outline layer bits ─────────────────────────────────────────────────

        [Test]
        public void WithLayer_SetsBit_PreservesOthers()
        {
            Assert.AreEqual(0b101u | 0b010u, InteractionFocus.WithLayer(0b101u, 0b010u));
        }

        [Test]
        public void WithoutLayer_ClearsBit_PreservesOthers()
        {
            Assert.AreEqual(0b101u, InteractionFocus.WithoutLayer(0b111u, 0b010u));
        }

        [Test]
        public void WithLayer_Idempotent()
        {
            uint once = InteractionFocus.WithLayer(1u, 2u);
            Assert.AreEqual(once, InteractionFocus.WithLayer(once, 2u));
        }

        // ── Outline color ──────────────────────────────────────────────────────

        [Test]
        public void OutlineColor_NoOverride_UsesDefault()
        {
            Assert.AreEqual(Color.yellow, InteractionFocus.ResolveOutlineColor(false, Color.red, Color.yellow));
        }

        [Test]
        public void OutlineColor_Override_UsesOverride()
        {
            Assert.AreEqual(Color.red, InteractionFocus.ResolveOutlineColor(true, Color.red, Color.yellow));
        }

        // ── CanInteract gate tests ─────────────────────────────────────────────

        [Test]
        public void Gate_CanInteractTrue_IsPromptCandidate()
        {
            Assert.IsTrue(IsPromptCandidate(new StubInteractable("Talk", canInteract: true)));
        }

        [Test]
        public void Gate_CanInteractFalse_IsNotPromptCandidate()
        {
            Assert.IsFalse(IsPromptCandidate(new StubInteractable("Talk", canInteract: false)));
        }

        [Test]
        public void Gate_NullCandidate_IsNotPromptCandidate()
        {
            Assert.IsFalse(IsPromptCandidate(null));
        }

        [Test]
        public void Gate_DefaultStub_IsInteractable()
        {
            // Regression guard: existing stubs must default to interactable so prior tests stay valid.
            Assert.IsTrue(new StubInteractable().CanInteract);
        }

        // ── IInteractable interface contract ──────────────────────────────────

        [Test]
        public void Interact_DoesNotThrow()
        {
            var stub = new StubInteractable();
            Assert.DoesNotThrow(() => stub.Interact());
        }

        [Test]
        public void OutlineColor_Illegal_WinsOverOverride()
        {
            Assert.AreEqual(Color.magenta, InteractionFocus.ResolveOutlineColor(true, Color.magenta, true, Color.red, Color.yellow));
        }

        [Test]
        public void OutlineColor_Legal_FallsBackToOverrideRule()
        {
            Assert.AreEqual(Color.red, InteractionFocus.ResolveOutlineColor(false, Color.magenta, true, Color.red, Color.yellow));
            Assert.AreEqual(Color.yellow, InteractionFocus.ResolveOutlineColor(false, Color.magenta, false, Color.red, Color.yellow));
        }

        // ── Occlusion probe ────────────────────────────────────────────────────

        [Test]
        public void OcclusionProbe_InitialOverlap_SkipsProbe()
        {
            Assert.AreEqual(0f, InteractionFocus.OcclusionProbeLength(0f, 3f, 0.05f));
        }

        [Test]
        public void OcclusionProbe_NormalHit_StopsShortOfPoint()
        {
            Assert.AreEqual(2.95f, InteractionFocus.OcclusionProbeLength(2.5f, 3f, 0.05f), 1e-5f);
        }

        [Test]
        public void OcclusionProbe_PointCloserThanBackoff_ClampsToZero()
        {
            Assert.AreEqual(0f, InteractionFocus.OcclusionProbeLength(0.01f, 0.02f, 0.05f));
        }

        [Test]
        public void ReachStartDistance_PlayerAhead_IsProjectionOnRay()
        {
            // Camera 4.5 m behind and 1 m to the side of the head, looking forward: start 4.5 m along the ray.
            float d = InteractionFocus.ReachStartDistance(new Vector3(1f, 0f, -4.5f), Vector3.forward, Vector3.zero);
            Assert.AreEqual(4.5f, d, 0.001f);
        }

        [Test]
        public void ReachStartDistance_PlayerBehindCamera_IsZero()
        {
            float d = InteractionFocus.ReachStartDistance(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, -2f));
            Assert.AreEqual(0f, d);
        }

        [Test]
        public void ReachStartDistance_UnnormalizedDirection_SameResult()
        {
            float d = InteractionFocus.ReachStartDistance(Vector3.zero, new Vector3(0f, 0f, 10f), new Vector3(0f, 0f, 3f));
            Assert.AreEqual(3f, d, 0.001f);
        }

        // ── Closed doors occlude (spec-closed-door-blocks-focus) ───────────────

        [Test]
        public void DoorBlocksCandidate_OnlyAClosedDoorHidingSomethingElse()
        {
            Assert.IsTrue(InteractionFocus.DoorBlocksCandidate(false, false, false));
            Assert.IsFalse(InteractionFocus.DoorBlocksCandidate(true, false, false), "open door");
            Assert.IsFalse(InteractionFocus.DoorBlocksCandidate(false, true, false), "the door itself");
            Assert.IsFalse(InteractionFocus.DoorBlocksCandidate(false, false, true), "the door's own latch");
        }

        // Probe from Origin along +Z; the door leaf is a 0.1 m slab at z 2, far from anything in the open scene.
        private static readonly Vector3 Origin = new Vector3(5000f, 1f, 0f);
        private const int InteractableLayer = 8;
        private static readonly LayerMask ProbeMask = 1 << InteractableLayer;
        private readonly System.Collections.Generic.List<GameObject> _spawned = new System.Collections.Generic.List<GameObject>();

        [TearDown]
        public void DestroySpawned()
        {
            foreach (var go in _spawned) if (go != null) Object.DestroyImmediate(go);
            _spawned.Clear();
        }

        private GameObject SpawnBox(string name, Vector3 offset, Vector3 size)
        {
            var go = new GameObject(name) { layer = InteractableLayer };
            go.transform.position = Origin + offset;
            go.AddComponent<BoxCollider>().size = size;
            _spawned.Add(go);
            return go;
        }

        // Door root with the leaf collider on a child, as on Door Base (collider on Visual).
        private DoorInteractable SpawnDoor(float z)
        {
            var root = new GameObject("TestDoor") { layer = InteractableLayer };
            root.transform.position = Origin + new Vector3(0f, 0f, z);
            _spawned.Add(root);
            var leaf = new GameObject("Visual") { layer = InteractableLayer };
            leaf.transform.SetParent(root.transform, false);
            leaf.AddComponent<BoxCollider>().size = new Vector3(1f, 2f, 0.1f);
            return root.AddComponent<DoorInteractable>();
        }

        private static bool Behind(IInteractable candidate, float length)
        {
            Physics.SyncTransforms();
            return InteractionSystem.IsBehindClosedDoor(Origin, Vector3.forward, length, ProbeMask, candidate,
                                                        new RaycastHit[8]);
        }

        [Test]
        public void IsBehindClosedDoor_ClosedDoorHidesItemBehind_OpenDoorDoesNot()
        {
            DoorInteractable door = SpawnDoor(2f);
            var item = SpawnBox("Item", new Vector3(0f, 0f, 2.5f), Vector3.one * 0.2f).AddComponent<InteractableObject>();

            Assert.IsTrue(Behind(item, 2.35f), "closed door hides the item");
            door.SetOpenImmediate(true);
            Assert.IsFalse(Behind(item, 2.35f), "open door hides nothing");
        }

        [Test]
        public void IsBehindClosedDoor_NeverHidesTheDoorItself()
        {
            DoorInteractable door = SpawnDoor(2f);
            Assert.IsFalse(Behind(door, 2.1f));
        }

        [Test]
        public void IsBehindClosedDoor_ItemInFrontOfTheDoor_IsVisible()
        {
            SpawnDoor(2f);
            var item = SpawnBox("Item", new Vector3(0f, 0f, 1f), Vector3.one * 0.2f).AddComponent<InteractableObject>();
            Assert.IsFalse(Behind(item, 0.85f), "probe stops before reaching the leaf");
        }

        [Test]
        public void IsBehindClosedDoor_AnotherDoorBehindAClosedOne_IsHidden()
        {
            SpawnDoor(2f);
            DoorInteractable doorB = SpawnDoor(4f);
            Assert.IsTrue(Behind(doorB, 3.9f));
        }

        // Point-blank: the player against the leaf, an NPC's 0.5 m talk capsule (a trigger) reaching through it.
        [Test]
        public void IsOverlapBehindClosedDoor_CapsuleReachingThroughTheLeaf_IsHiddenUntilTheDoorOpens()
        {
            DoorInteractable door = SpawnDoor(0.4f);
            var npc = new GameObject("Npc") { layer = InteractableLayer };
            npc.transform.position = Origin + new Vector3(0f, 0f, 0.85f);
            _spawned.Add(npc);
            var capsule = npc.AddComponent<CapsuleCollider>();
            capsule.radius = 0.5f;
            capsule.height = 2f;
            capsule.isTrigger = true;
            var presence = npc.AddComponent<InteractableObject>();
            Physics.SyncTransforms();

            Assert.IsTrue(InteractionSystem.IsOverlapBehindClosedDoor(Origin, capsule, ProbeMask, presence, new RaycastHit[16]));
            door.SetOpenImmediate(true);
            Assert.IsFalse(InteractionSystem.IsOverlapBehindClosedDoor(Origin, capsule, ProbeMask, presence, new RaycastHit[16]));
        }

        [Test]
        public void IsOverlapBehindClosedDoor_ItemOnThePlayersSide_IsVisible()
        {
            SpawnDoor(0.6f);
            var item = SpawnBox("Item", new Vector3(0f, 0f, 0.3f), Vector3.one * 0.2f);
            var target = item.AddComponent<InteractableObject>();
            Physics.SyncTransforms();
            Assert.IsFalse(InteractionSystem.IsOverlapBehindClosedDoor(Origin, item.GetComponent<BoxCollider>(), ProbeMask,
                                                                      target, new RaycastHit[16]));
        }

        [Test]
        public void IsBehindClosedDoor_OwnLatchIsVisible_AnotherDoorsLatchIsNot()
        {
            DoorInteractable door = SpawnDoor(2f);
            DoorInteractable otherDoor = SpawnDoor(10f);
            var latch = SpawnBox("Latch", new Vector3(0f, 0f, 2.1f), new Vector3(0.2f, 0.2f, 0.05f)).AddComponent<DoorLatch>();
            var doorField = typeof(DoorLatch).GetField("_door",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

            doorField.SetValue(latch, door);
            Assert.IsFalse(Behind(latch, 2.2f), "own latch, probe grazing the leaf");
            doorField.SetValue(latch, otherDoor);
            Assert.IsTrue(Behind(latch, 2.2f), "another door's latch behind this leaf");
        }
    }
}
