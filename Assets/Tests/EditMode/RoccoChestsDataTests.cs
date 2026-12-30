using System.Collections.Generic;
using System.Linq;
using Game.AI;
using Game.Inventory;
using Game.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tests.EditMode
{
    /// <summary>
    /// Rocco's chests in the gang house (spec-rocco-two-chests-gang-house): what each holds, which take sets which fact, that all
    /// are his and what the Company's seizure takes; and his guard over them: his day spot on the ramp, the house and its balcony off limits
    /// (spec-rocco-on-the-ramp-restricted-house). Reads StartingTown.
    /// </summary>
    public class RoccoChestsDataTests
    {
        private const string SCENE = "Assets/_Game/Scenes/StartingTown.unity";
        private const string GOODS = "BrannsStash", FOOD = "BrannsFoodChest", LOCKED = "GangHouseChest";
        private const string AREA = "RA_GangHouse";
        private Scene _scene;

        [OneTimeSetUp]
        public void OpenScene() => _scene = EditorSceneManager.OpenPreviewScene(SCENE);

        [OneTimeTearDown]
        public void CloseScene()
        {
            if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene);
        }

        private IEnumerable<T> InScene<T>() where T : Component => _scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true));

        private ContainerInteractable Chest(string name) => InScene<ContainerInteractable>().Single(c => c.name == name);

        private static Object Ref(Object target, string field) => new SerializedObject(target).FindProperty(field).objectReferenceValue;

        private static string[] Names(Object target, string list)
        {
            SerializedProperty array = new SerializedObject(target).FindProperty(list);
            return Enumerable.Range(0, array.arraySize).Select(i => array.GetArrayElementAtIndex(i).objectReferenceValue.name).ToArray();
        }

        private static string[] Stock(Component chest)
        {
            SerializedProperty array = new SerializedObject(chest.GetComponent<InventorySystem>()).FindProperty("_startingItems");
            return Enumerable.Range(0, array.arraySize).Select(i => array.GetArrayElementAtIndex(i))
                .Select(e => $"{e.FindPropertyRelative("item").objectReferenceValue.name} x{e.FindPropertyRelative("count").intValue}").ToArray();
        }

        /// <summary>Items whose take sets the fact, over every take fact of the chest.</summary>
        private static string[] Setting(Component chest, string fact) => chest.GetComponents<ContainerTakeFact>()
            .Where(f => Ref(f, "_fact").name == fact).SelectMany(f => Names(f, "_items")).ToArray();

        [Test]
        public void FoodAndGoods_AreApart()
        {
            CollectionAssert.AreEquivalent(new[] { "Item_Bread x5", "Item_Apple x2" }, Stock(Chest(FOOD)));
            CollectionAssert.AreEquivalent(new[] { "Item_Gold x25", "Item_BrannsTally x1", "Key_GangTunnel x1", "Key_GangBasement x1", "Item_SilverPlate x1" },
                Stock(Chest(GOODS)));
        }

        [Test]
        public void EveryChest_IsRoccos_WithASaveKeyOfItsOwn()
        {
            string[] keys = new[] { GOODS, FOOD, LOCKED }.Select(name =>
            {
                ContainerInteractable chest = Chest(name);
                Assert.AreEqual("NPC_StashOwner", chest.GetComponent<Ownership>().Owner.name, name);
                Assert.AreEqual(name == LOCKED, chest.GetComponent<Lockable>().IsLocked, $"{name}: only the third chest is locked, the tally must be had without lockpicking");
                return chest.GetComponent<SaveableObject>().SaveKey;
            }).ToArray();
            CollectionAssert.AllItemsAreUnique(keys);
            Assert.AreEqual("StartingTown_Container_HiddenStash", keys[0], "the goods chest keeps the old stash's saves: the tally and the keys are never doubled");
        }

        [Test]
        public void ThirdChest_OpensWithBeginnerLockpicking() =>
            Assert.AreEqual("Skill_Begginer_Lockpicking", Ref(Chest(LOCKED).GetComponent<Lockable>(), "_requiredSkill").name);

        [Test]
        public void FoodOrGold_RobsRocco_AndOnlyTheTallySetsItsFact()
        {
            const string ROBBED = "WorldFact_HiddenStash_Taken", TALLY = "WorldFact_GangStash_TallyTaken";
            CollectionAssert.AreEquivalent(new[] { "Item_Bread", "Item_Apple" }, Setting(Chest(FOOD), ROBBED));
            CollectionAssert.IsEmpty(Setting(Chest(FOOD), TALLY));
            // bread and apple too: an old save still has them in this chest
            CollectionAssert.AreEquivalent(new[] { "Item_Gold", "Item_Bread", "Item_Apple" }, Setting(Chest(GOODS), ROBBED));
            CollectionAssert.AreEquivalent(new[] { "Item_BrannsTally" }, Setting(Chest(GOODS), TALLY));
        }

        [Test]
        public void Seizure_EmptiesAllThree_ButSparesTheTallyAndTheKeys()
        {
            FactSeizure seizure = InScene<FactSeizure>().Single(s => s.name == "Seizure");
            CollectionAssert.IsSubsetOf(new[] { GOODS, FOOD, LOCKED }, Names(seizure, "_containers"));
            CollectionAssert.IsSubsetOf(new[] { "Item_BrannsTally", "Key_GangTunnel", "Key_GangBasement" }, Names(seizure, "_spareItems"));
        }

        [Test]
        public void Chests_StandWhereThePrefabTestsKeepRoom()
        {
            foreach ((string name, Vector3 at) in new[] { (GOODS, GangHousePrefabTests.Stash), (FOOD, GangHousePrefabTests.FoodChest) })
            {
                Vector3 off = Chest(name).transform.position - at;
                Assert.Less(new Vector2(off.x, off.z).magnitude, 0.02f, $"{name}: moved, update GangHousePrefabTests");
            }
        }

        private Transform Spot() => InScene<Transform>().Single(t => t.name == "Brann_DaySpot");

        private Transform House() => InScene<Transform>().Single(t => t.name == "GangHouse" && t.parent != null && t.parent.name == "Area1_Blockout");

        [Test]
        public void Rocco_StandsOnTheRamp_BeforeHisDoor_FacingTheCamp()
        {
            Vector3 local = House().InverseTransformPoint(Spot().position);
            Transform ramp = House().Find("Ramp");
            Vector3 onRamp = ramp.InverseTransformPoint(Spot().position) - ramp.GetComponent<BoxCollider>().center;
            Vector3 half = ramp.GetComponent<BoxCollider>().size * 0.5f;
            Assert.IsTrue(Mathf.Abs(onRamp.x) < half.x && Mathf.Abs(onRamp.z) < half.z, $"off the ramp: {local}");
            Assert.AreEqual(half.y, onRamp.y, 0.1f, "his feet are on the boards");
            Assert.Less(local.z, 4.5f, "at the top, by the door");
            Assert.That(local.x, Is.InRange(-2.55f, -1.45f), "before the camp door's opening");
            Vector3 feet = Spot().position;
            Physics.SyncTransforms();
            string[] blocking = Physics.OverlapCapsule(feet + Vector3.up * 0.7f, feet + Vector3.up * 1.5f, 0.3f, ~0, QueryTriggerInteraction.Ignore)
                .Where(c => c.GetComponentInParent<Animator>() == null).Select(c => c.name).ToArray();
            CollectionAssert.IsEmpty(blocking, "he stands clear of the rails, the posts and the door's leaf");
            Assert.Greater(Vector3.Dot(Spot().forward, House().forward), 0.95f, "he faces the camp");
        }

        [Test]
        public void HouseAndBalcony_AreOffLimits_AtAnyHour_ForEverybody()
        {
            RestrictedArea area = InScene<RestrictedArea>().Single(a => a.name == AREA);
            Assert.IsTrue(area.gameObject.activeInHierarchy && area.enabled);
            CollectionAssert.AreEquivalent(new[] { "NPC_StashOwner", "NPC_GangDoorman" }, Names(area, "_ownerEntities"));
            var data = new SerializedObject(area);
            foreach (string list in new[] { "_ownerFactions", "_legalWhile", "_legalUntil" }) Assert.AreEqual(0, data.FindProperty(list).arraySize, list);
            Assert.IsFalse(data.FindProperty("_useHours").boolValue);
            Assert.AreEqual(1, data.FindProperty("_warningsBeforeFight").intValue, "one warning, then a fight");
        }

        [TestCase(0f, 0f, 0f, true, TestName = "OffLimits_Room")]
        [TestCase(-2f, 0f, 2.7f, true, TestName = "OffLimits_InsideTheCampDoor")]
        [TestCase(1.1f, 0f, -2.95f, true, TestName = "OffLimits_BalconyDoorway_RoomSide")]
        [TestCase(1.1f, 0f, -3.05f, true, TestName = "OffLimits_BalconyDoorway_LakeSide")]
        [TestCase(4.2f, 0f, -3.8f, true, TestName = "OffLimits_BalconysOpenEnd")]
        [TestCase(-2f, -0.4f, 4f, false, TestName = "Allowed_BeforeRoccoOnTheRamp")]
        [TestCase(1.1f, -2.65f, -3.8f, false, TestName = "Allowed_DeckUnderTheBalcony")]
        [TestCase(0f, -2.65f, 0f, false, TestName = "Allowed_ByThisArea_Basement")]
        [TestCase(-5.3f, -1.5f, -1f, false, TestName = "Allowed_Walkway")]
        [TestCase(5.6f, -0.7f, -4.35f, false, TestName = "Allowed_LowestStepOfTheRockyWay")]
        [TestCase(5.7f, 0f, 0.5f, false, TestName = "Allowed_RockyWay")]
        public void Area_CoversTheRoomAndTheBalconyOnly(float x, float y, float z, bool inside)
        {
            Vector3 feet = House().TransformPoint(new Vector3(x, y, z));
            BoxCollider[] boxes = InScene<RestrictedArea>().Single(a => a.name == AREA).GetComponentsInChildren<BoxCollider>();
            Assert.AreEqual(inside, boxes.Any(b => RestrictedAreaRules.IsInsideBox(b.transform.InverseTransformPoint(feet), b.center, b.size)));
        }

        [Test]
        public void EveryChestOfHis_StandsInTheArea_AndHeDoesNot()
        {
            BoxCollider[] boxes = InScene<RestrictedArea>().Single(a => a.name == AREA).GetComponentsInChildren<BoxCollider>();
            bool Inside(Vector3 p) => boxes.Any(b => RestrictedAreaRules.IsInsideBox(b.transform.InverseTransformPoint(p), b.center, b.size));
            foreach (string name in new[] { GOODS, FOOD, LOCKED }) Assert.IsTrue(Inside(Chest(name).transform.position), name);
            Assert.IsFalse(Inside(Spot().position), "Rocco's spot");
        }
    }
}
