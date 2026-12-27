using System.IO;
using System.Linq;
using Game.Editor.World;
using Game.World;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The huts of the camp's five districts (Tools/World/Build District Hut Prefabs): every plot has a hut of its own, in its district's wood,
/// with a doorway a tall man walks through and the room the old furniture was placed for (spec-camp-district-huts-and-ground).
/// </summary>
public class DistrictHutTests
{
    private const string PREFABS = "Assets/_Game/Prefabs/World/Huts/";
    private const float HEAD = 1.9f, SHOULDERS = 0.7f, PLAYER_STEP = 0.3f;

    private static JObject Parts() => JObject.Parse(File.ReadAllText(DistrictHutBuilder.PARTS_PATH));

    private static string[] Huts() => Parts()["pieces"].Select(p => (string)p["name"]).ToArray();

    private static JToken Piece(string hut) => Parts()["pieces"].First(p => (string)p["name"] == hut);

    private static Transform Prefab(string hut)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFABS + hut + ".prefab");
        Assert.IsNotNull(prefab, $"{hut} is missing: run Tools/World/Build District Hut Prefabs");
        return prefab.transform;
    }

    [Test]
    public void ThePartsFile_ReadsAndNoTwoPlotsShareAHut()
    {
        Assert.IsTrue(DistrictHutBuilder.TryRead(Parts(), out string problem), problem);
        CollectionAssert.AllItemsAreUnique(DistrictHutBuilder.Plots.Select(p => p.Hut));
        CollectionAssert.AllItemsAreUnique(DistrictHutBuilder.Plots.Select(p => p.Path));
        foreach (DistrictHutBuilder.Plot plot in DistrictHutBuilder.Plots)
            Assert.AreEqual(plot.District, (string)Piece(plot.Hut)["district"], $"{plot.Path}: a hut of its own district");
    }

    [Test]
    public void APartsFileWithoutAMeasure_IsRefused()
    {
        foreach (string field in new[] { "district", "half", "door", "eave", "lift", "mirrored", "roofReach", "top" })
        {
            JObject parts = Parts();
            ((JObject)parts["pieces"][0]).Remove(field);
            Assert.IsFalse(DistrictHutBuilder.TryRead(parts, out string problem), field);
            StringAssert.Contains(field, problem);
        }
    }

    [TestCaseSource(nameof(Huts))]
    public void AHut_WearsItsDistrictsWood(string hut)
    {
        (string board, string frame) wood = DistrictWoods.Woods[(string)Piece(hut)["district"]];
        string[] others = DistrictWoods.Woods.Values.SelectMany(w => new[] { w.board, w.frame }).Where(n => n != wood.board && n != wood.frame).ToArray();
        string[] worn = Prefab(hut).GetComponentsInChildren<MeshRenderer>(true).SelectMany(r => r.sharedMaterials).Select(m => m == null ? "none" : m.name).Distinct().ToArray();
        CollectionAssert.Contains(worn, wood.board);
        CollectionAssert.Contains(worn, wood.frame);
        CollectionAssert.DoesNotContain(worn, "none");
        CollectionAssert.IsEmpty(worn.Intersect(others), "another district's wood");
    }

    [TestCaseSource(nameof(Huts))]
    public void ADoorway_IsOpenForATallMan(string hut)
    {
        JToken piece = Piece(hut);
        float x0 = (float)piece["door"][0], x1 = (float)piece["door"][1], lift = (float)piece["lift"], front = (float)piece["half"][1], middle = (x0 + x1) * 0.5f;
        var way = new Bounds(new Vector3(middle, lift + PLAYER_STEP + (HEAD - PLAYER_STEP) * 0.5f, front), new Vector3(SHOULDERS, HEAD - PLAYER_STEP, 1f));
        foreach (BoxCollider box in Prefab(hut).GetComponentsInChildren<BoxCollider>(true))
        {
            if (box.isTrigger) continue;
            // a grid of points through the doorway, in the box's own frame, so a leaning brace counts too
            for (float x = way.min.x; x <= way.max.x; x += 0.05f)
                for (float y = way.min.y; y <= way.max.y; y += 0.05f)
                    for (float z = way.min.z; z <= way.max.z; z += 0.05f)
                    {
                        Vector3 p = box.transform.InverseTransformPoint(new Vector3(x, y, z)) - box.center;
                        Assert.IsFalse(Mathf.Abs(p.x) < box.size.x * 0.5f && Mathf.Abs(p.y) < box.size.y * 0.5f && Mathf.Abs(p.z) < box.size.z * 0.5f, $"{hut}/{box.name} stands in the doorway at {x:F2}, {y:F2}, {z:F2}");
                    }
        }
    }

    [Test]
    public void OnlyAStiltHut_HasItsFloorOverItsOrigin()   // the furnishing tools add it: a bed would sink through the floor without
    {
        foreach (JToken piece in Parts()["pieces"])
        {
            string hut = (string)piece["name"];
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(Prefab(hut).gameObject);
            try { Assert.AreEqual((float)piece["lift"], DistrictHutBuilder.Lift(instance), 0.001f, hut); }
            finally { Object.DestroyImmediate(instance); }
            Assert.AreEqual(hut.StartsWith("Hut_Stilt"), (float)piece["lift"] > 0f, hut);
        }
    }

    [TestCaseSource(nameof(Huts))]
    public void ARoom_IsMarkedButOwnedByNobody(string hut)
    {
        RestrictedArea[] areas = Prefab(hut).GetComponentsInChildren<RestrictedArea>(true);
        Assert.AreEqual(1, areas.Length);
        Assert.IsFalse(areas[0].gameObject.activeSelf, "a scene hut switches its own on");
        Assert.IsTrue(areas[0].TryGetComponent(out BoxCollider room) && room.isTrigger);
        Assert.AreEqual((float)Piece(hut)["lift"], room.center.y - room.size.y * 0.5f, 0.01f, "from the floor");
    }
}
