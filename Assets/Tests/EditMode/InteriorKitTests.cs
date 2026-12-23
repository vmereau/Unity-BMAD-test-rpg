using System.IO;
using System.Linq;
using Game.Crafting;
using Game.Editor.World;
using Game.Inventory;
using Game.World;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>The interior kit as built by <c>Tools/World/Build Interior Kit</c>: materials, furniture, beds, cooking stations, chests; and the lid rule.</summary>
    public class InteriorKitTests
    {
        private static GameObject Load(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, $"{path} is missing: run Tools/World/Build Interior Kit");
            return prefab;
        }

        [Test]
        public void EveryModel_WearsKitMaterialsOnly()
        {
            foreach (var part in JObject.Parse(File.ReadAllText(InteriorKitBuilder.MODELS + "InteriorKit.json")))
                foreach (Renderer renderer in Load($"{InteriorKitBuilder.MODELS}{part.Key}.fbx").GetComponentsInChildren<Renderer>(true))
                    foreach (Material material in renderer.sharedMaterials)
                        Assert.That(AssetDatabase.GetAssetPath(material), Does.StartWith(InteriorKitBuilder.MATERIALS), $"{part.Key}/{renderer.name}");
        }

        [TestCase("Bed_Bunk")]
        [TestCase("Bed_Good")]
        [TestCase("Bed_Good_Rust")]
        [TestCase("Bed_SickCot")]
        public void Beds_AreForNpcsToo(string name)
        {
            GameObject prefab = Load($"{InteriorKitBuilder.BED_FOLDER}{name}.prefab");
            var bed = prefab.GetComponent<Bed>();
            Assert.IsTrue(bed.IsNpcBed);
            Assert.IsTrue(prefab.GetComponent<BoxCollider>().isTrigger);
            Assert.That(prefab.GetComponentsInChildren<BoxCollider>().Count(b => !b.isTrigger), Is.GreaterThan(0), "something to bump into");
            Assert.AreEqual(270f, bed.NpcSleepAnchor.localEulerAngles.y, 0.1f, "head on the pillow at +X");
        }

        [TestCase("CookingStation_BreadOven")]
        [TestCase("CookingStation_HearthRange")]
        [TestCase("CookingStation_SickBrazier")]
        public void Stations_CookWhatTheFireplaceCooks_OverALiveFire(string name)
        {
            GameObject prefab = Load($"{InteriorKitBuilder.STATION_FOLDER}{name}.prefab");
            SerializedProperty Recipes(GameObject station) => new SerializedObject(station.GetComponent<CookingStation>()).FindProperty("_recipes");
            SerializedProperty here = Recipes(prefab), there = Recipes(Load($"{InteriorKitBuilder.STATION_FOLDER}CookingStation_Base.prefab"));
            Assert.AreEqual(there.arraySize, here.arraySize);
            for (int i = 0; i < here.arraySize; i++) Assert.AreEqual(there.GetArrayElementAtIndex(i).objectReferenceValue, here.GetArrayElementAtIndex(i).objectReferenceValue);
            Assert.IsNotNull(prefab.GetComponentInChildren<ClockHearth>(true));
            Assert.IsNotNull(prefab.GetComponentInChildren<FireEffect>(true));
            foreach (Light light in prefab.GetComponentsInChildren<Light>(true)) Assert.IsFalse(light.enabled, "the clock lights it");
        }

        [TestCase("Container_WorkerBox_A")]
        [TestCase("Container_WorkerBox_B")]
        [TestCase("Container_CompanyChest")]
        [TestCase("Container_Strongbox")]
        [TestCase("Container_Footlocker")]
        public void Chests_OpenALid_AndCarryNoSaveIdentity(string name)
        {
            GameObject prefab = Load($"{InteriorKitBuilder.CONTAINER_FOLDER}{name}.prefab");
            Assert.IsNotNull(prefab.GetComponent<InventorySystem>());
            Assert.IsNotNull(prefab.GetComponent<ContainerInteractable>());
            Assert.IsFalse(prefab.GetComponent<Lockable>().IsLocked, "whoever places it locks it");
            Assert.IsNull(prefab.GetComponent<SaveableObject>(), "a save id on the prefab would be shared by every chest");
            var lid = new SerializedObject(prefab.GetComponent<ContainerLid>()).FindProperty("_lid").objectReferenceValue as Transform;
            Assert.IsNotNull(lid);
            Assert.IsNotNull(lid.GetComponent<MeshRenderer>());
            Assert.IsFalse(prefab.GetComponentsInChildren<Transform>(true).Any(t => t.name.StartsWith("SM_chest")), "the base's pack chest is still inside");
        }

        [Test]
        public void Lid_GoesUpWhileOpen_AndBackDown()
        {
            Assert.AreEqual(-30f, ContainerLid.Step(0f, true, -100f, 30f));
            Assert.AreEqual(-100f, ContainerLid.Step(-90f, true, -100f, 30f), "stops at its stay");
            Assert.AreEqual(-70f, ContainerLid.Step(-100f, false, -100f, 30f));
            Assert.AreEqual(0f, ContainerLid.Step(-10f, false, -100f, 30f));
        }
    }
}
