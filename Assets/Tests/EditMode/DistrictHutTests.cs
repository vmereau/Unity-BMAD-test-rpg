using System.IO;
using System.Linq;
using Game.Editor.World;
using Game.World;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The huts of the camp's five districts (Tools/World/Build District Hut Prefabs): every plot has a hut of its own, in the camp's common wood
/// or the log huts' own (spec-camp-districts-lore-looks), with a doorway a tall man walks through and the room the old furniture was placed for.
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
        {
            string builders = (string)Piece(plot.Hut)["district"];
            if (builders != plot.District) Assert.AreEqual(DistrictWoods.EAST_COURT, builders, $"{plot.Path}: a hut of its own district, or a log hut");
        }
    }

    [Test]
    public void LogHuts_StandInTheWarrenAndTheWashingYardToo_ButNotAtPitside()
    {
        string[] logs = DistrictHutBuilder.Plots.Where(p => (string)Piece(p.Hut)["district"] == DistrictWoods.EAST_COURT).Select(p => p.District).ToArray();
        Assert.AreEqual(2, logs.Count(d => d == DistrictWoods.WARREN));
        Assert.AreEqual(1, logs.Count(d => d == DistrictWoods.KETTLE));
        CollectionAssert.DoesNotContain(logs, DistrictWoods.PITSIDE);
        CollectionAssert.DoesNotContain(logs, DistrictWoods.WRETCHES);
    }

    [Test]
    public void OneWoodForTheCamp_ButTheEastCourts()
    {
        foreach (string district in DistrictWoods.Woods.Keys.Append(DistrictWoods.COMPANY).Where(d => d != DistrictWoods.EAST_COURT))
        {
            foreach (string wood in new[] { DistrictWoods.BOARD, DistrictWoods.FRAME, DistrictWoods.POLE, DistrictWoods.LOG })
                Assert.AreEqual(wood, DistrictWoods.For(district, wood), district);
            foreach (string old in new[] { "Dry", "Bleached", "Damp", "Tar" })   // a prefab left on a retired wood
            {
                Assert.AreEqual(DistrictWoods.BOARD, DistrictWoods.For(district, $"M_Camp_{old}Board"), district);
                Assert.AreEqual(DistrictWoods.FRAME, DistrictWoods.For(district, $"M_Camp_{old}Frame"), district);
            }
        }
        Assert.AreEqual("M_Camp_BarkBoard", DistrictWoods.For(DistrictWoods.EAST_COURT, DistrictWoods.BOARD));
        Assert.AreEqual(DistrictWoods.BARK, DistrictWoods.For(DistrictWoods.EAST_COURT, DistrictWoods.LOG));
        Assert.AreEqual("M_Camp_Rope", DistrictWoods.For(DistrictWoods.EAST_COURT, "M_Camp_Rope"), "what is not wood stays");
    }

    [TestCase("Warren/Warren")]
    [TestCase("WretchesShelves/WretchesShelves")]
    [TestCase("GangCorner/GangCorner")]
    [TestCase("Groundworks/Groundworks")]
    public void ADistrictsSite_WearsNoWoodThatMarksIt(string site)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Prefabs/World/{site}.prefab");
        Assert.IsNotNull(prefab, site);
        foreach (Renderer renderer in prefab.GetComponentsInChildren<Renderer>(true))
            foreach (Material material in renderer.sharedMaterials)
                StringAssert.DoesNotMatch("^M_Camp_((Dry|Bleached|Damp|Tar)(Board|Frame)|Moss)$", material != null ? material.name : "", $"{site}/{renderer.name}");
    }

    [Test]
    public void OnlyTheGangsHuts_HaveTarredFeet_AndOnlyTheWretchesHaveRags()
    {
        foreach (string hut in Huts())
        {
            string district = (string)Piece(hut)["district"];
            Assert.AreEqual(district == DistrictWoods.PITSIDE, Prefab(hut).Find("Feet") != null, $"{hut}: tar on the posts' feet");
            Assert.AreEqual(district == DistrictWoods.WRETCHES, Prefab(hut).Find("Rag") != null, $"{hut}: rags over holes");
        }
    }

    [Test]
    public void APartsFileWithoutAMeasure_IsRefused()
    {
        foreach (string field in new[] { "district", "half", "door", "eave", "ladders", "lift", "mirrored", "roofReach", "top" })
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

    [TestCase("Hut_Stack_A")]
    [TestCase("Hut_Stack_B")]
    public void AnUpperRoom_IsReachedByItsLadder(string hut)
    {
        Transform prefab = Prefab(hut);
        Ladder ladder = prefab.GetComponentInChildren<Ladder>(true);
        Assert.IsNotNull(ladder, "a way up");
        BoxCollider[] solid = prefab.GetComponentsInChildren<BoxCollider>(true).Where(b => !b.isTrigger && !b.transform.IsChildOf(ladder.transform)).ToArray();
        bool Free(Vector3 feet)   // a standing body: a column of points as wide as the shoulders
        {
            for (float y = 0.1f; y < HEAD; y += 0.1f)
                foreach (Vector2 side in new[] { Vector2.zero, Vector2.left, Vector2.right, Vector2.up, Vector2.down })
                {
                    Vector3 at = feet + new Vector3(side.x * 0.28f, y, side.y * 0.28f);
                    if (solid.Any(b => { Vector3 p = b.transform.InverseTransformPoint(at) - b.center, h = b.size * 0.5f; return Mathf.Abs(p.x) < h.x && Mathf.Abs(p.y) < h.y && Mathf.Abs(p.z) < h.z; })) return false;
                }
            return true;
        }
        float floor = solid.Where(b => b.name.StartsWith("UpperFloor")).Max(b => b.transform.localPosition.y + b.center.y + b.size.y * 0.5f);
        Assert.AreEqual(floor, ladder.transform.localPosition.y + new SerializedObject(ladder).FindProperty("_height").floatValue, 0.02f, "it climbs to the floor");
        Vector3 forward = ladder.transform.forward, climb = ladder.transform.position - forward * 0.42f;
        for (float y = 0f; y <= ladder.TopHeight; y += 0.2f) Assert.IsTrue(Free(climb + Vector3.up * y), $"the climb is clear at {y:F1} m");
        Vector3 top = ladder.TopStand;
        Assert.IsTrue(Free(new Vector3(top.x, floor, top.z)), "room to stand at the top");
        Assert.IsTrue(Free(ladder.FootStand), "room to stand at the foot");
    }
}
