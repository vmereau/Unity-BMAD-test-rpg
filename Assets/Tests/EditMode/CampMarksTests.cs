using System.IO;
using System.Linq;
using Game.Editor.World;
using Game.World;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Rules = Game.Editor.World.CampMarksRules;

/// <summary>Camp district marks, the signpost's data and the name shown on a looked-at sign (spec-camp-district-names-marks-post).</summary>
public class CampMarksTests
{
    private static string Json => File.ReadAllText(Rules.DATA_FILE);

    private static Rules.Data Load()
    {
        Assert.IsTrue(Rules.TryParse(Json, out Rules.Data data, out string problem), problem);
        return data;
    }

    [Test]
    public void DataFile_HasTheFiveDistricts_EachMarkedAtItsWaysIn()
    {
        Rules.Data d = Load();
        CollectionAssert.AreEquivalent(new[] { "Washing Yard", "Wretches' Corner", "The Warren", "East Court", "Pitside" }, d.districts.Select(t => t.name));
        foreach (Rules.District t in d.districts)
            Assert.GreaterOrEqual(d.marks.Count(m => m.district == t.id), 2, t.name + " ways in");
    }

    // The ways in from the square as they were read off the scene: guards the file against a later slip.
    [TestCase("Shirt", 5.5f, 39f)]
    [TestCase("Stroke", -8.5f, 36.5f)]
    [TestCase("Ladder", -22f, 14.3f)]
    [TestCase("Wheel", 9f, 19.9f)]
    [TestCase("Scraped", 34.7f, 19.9f)]
    [TestCase("Cup", 3f, 10f)]
    [TestCase("Fish", 13.5f, 35f)]
    public void Board_HangsOnTheArmThatLeadsRoughlyToItsPlace(string mark, float x, float z)
    {
        Rules.Data d = Load();
        Rules.Board board = d.post.boards.Single(b => b.mark == mark);
        float wanted = Vector2.SignedAngle(new Vector2(x - d.post.x, z - d.post.z), Vector2.up);
        Assert.LessOrEqual(Mathf.Abs(Mathf.DeltaAngle(wanted, board.yaw)), Rules.MAX_OFF);
        Assert.IsFalse(string.IsNullOrWhiteSpace(Rules.NameOf(d, board)));
    }

    [Test]
    public void TheSignpost_HasFourArms_WithTheirBoardsOneOverTheOther()
    {
        Rules.Post post = Load().post;
        IGrouping<float, Rules.Board>[] arms = post.boards.GroupBy(b => b.yaw).ToArray();
        Assert.AreEqual(4, arms.Length);
        foreach (IGrouping<float, Rules.Board> arm in arms)
        {
            float[] heights = arm.Select(b => b.height).OrderBy(h => h).ToArray();
            for (int i = 1; i < heights.Length; i++) Assert.GreaterOrEqual(heights[i] - heights[i - 1], post.boardHeight, $"arm {arm.Key}");
        }
    }

    [Test]
    public void ABoardOnTheWrongArm_OrTwoArmsTooClose_AreRefused()
    {
        foreach ((float yaw, string why) in new[] { (225f, "off its target"), (30f, "too close") })
        {
            JObject data = JObject.Parse(Json);
            data["post"]["boards"][0]["yaw"] = yaw;
            Assert.IsFalse(Rules.TryParse(data.ToString(), out _, out string problem));
            StringAssert.Contains(why, problem);
        }
    }

    [Test]
    public void EveryMark_HasATextureAndAnAlphaTestedMaterial()
    {
        foreach (string mark in Rules.MarkNames)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(CampMarksPlacer.TexturePath(mark));
            var material = AssetDatabase.LoadAssetAtPath<Material>(CampMarksPlacer.MaterialPath(mark));
            Assert.IsNotNull(texture, mark);
            Assert.IsNotNull(material, mark);
            Assert.AreSame(texture, material.GetTexture("_BaseMap"), mark);
            Assert.IsTrue(material.IsKeywordEnabled("_ALPHATEST_ON"), mark);
        }
    }

    [TestCase("\"mark\": \"Wheel\"}", "\"mark\": \"Shirt\"}", "share the mark")]
    [TestCase("\"mark\": \"Wheel\"}", "\"mark\": \"Moon\"}", "unknown mark")]
    [TestCase("\"id\": \"kettle-ramp\"", "\"id\": \"kettle-square\"", "two marks")]
    [TestCase("\"name\": \"Docks\", ", "", "needs a name")]
    [TestCase("\"districts\"", "\"parts\"", "no districts")]
    public void BadFile_IsRefusedWithItsReason(string from, string to, string reason)
    {
        string json = Json;
        Assert.IsTrue(json.Contains(from), $"the file no longer holds {from}");
        Assert.IsFalse(Rules.TryParse(json.Replace(from, to), out Rules.Data data, out string problem));
        Assert.IsNull(data);
        StringAssert.Contains(reason, problem);
    }

    [Test]
    public void NotJson_IsRefused() => Assert.IsFalse(Rules.TryParse("{ marks", out _, out _));

    // ---- Landmarks (spec-camp-district-landmarks) ----

    [Test]
    public void Landmarks_TheFileHoldsThePlannedOnes_WithTheirNames()
    {
        Rules.Data d = Load();
        CollectionAssert.AreEquivalent(new[] { "Top_Rags", "Top_OxSkull" }, d.poles.Select(p => p.top).Where(t => !string.IsNullOrEmpty(t)));
        Assert.AreEqual(2, d.lines.Length, "washing lines");
        foreach (Rules.Line l in d.lines)
            Assert.IsTrue(d.poles.Where(p => p.id == l.from || p.id == l.to).All(p => p.district == "kettle-yard"), l.id);
        CollectionAssert.AreEquivalent(new[] { "Company Store", "The Forge", "The Short Measure", "Sick House" }, d.tradeSigns.Select(t => t.name));
    }

    // Read before TryLoad, which would put a lost mapping back.
    [Test, Order(0)]
    public void SignModel_WearsOnlyCampMaterials()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(CampLandmarks.MODEL);
        Assert.IsNotNull(model);
        foreach (MeshRenderer r in model.GetComponentsInChildren<MeshRenderer>())
            foreach (Material m in r.sharedMaterials)
                CollectionAssert.Contains(CampLandmarks.Slots.Select(s => s.path).ToArray(), AssetDatabase.GetAssetPath(m), r.name);
    }

    [Test]
    public void Landmarks_EveryModelAndMaterialIsThere() =>
        Assert.IsTrue(CampLandmarks.TryLoad(Load(), out _, out string problem), problem);

    [Test]
    public void PoleOfAnotherHeightThanItsModel_IsRefused()
    {
        Rules.Data d = Load();
        d.poles[0].height += 1f;
        Assert.IsFalse(CampLandmarks.TryLoad(d, out _, out string problem));
        StringAssert.Contains("in its model", problem);
    }

    [Test]
    public void PoleModels_StartOverTheHeadroom()
    {
        Rules.Data d = Load();
        Assert.IsTrue(CampLandmarks.TryLoad(d, out CampLandmarks.Kit kit, out string problem), problem);
        foreach (Rules.Pole p in d.poles)
        {
            Assert.GreaterOrEqual(kit.Models[p.model].mesh.bounds.min.y, Rules.HEADROOM, p.id);
        }
    }

    [TestCase("\"height\": 4.4, \"sag\": 0.32", "\"height\": 3.2, \"sag\": 0.32", "hangs lower")]
    [TestCase("\"height\": 4.4, \"sag\": 0.32", "\"height\": 5.4, \"sag\": 0.32", "higher than its poles")]
    [TestCase("\"to\": \"kettle-square-e\"", "\"to\": \"kettle-square-w\"", "two different poles")]
    [TestCase("[\"sack\", \"shirt\", \"linen\", \"shirt\"]", "[\"boot\"]", "wash holds")]
    [TestCase("\"id\": \"warren-skull\"", "\"id\": \"wretches-rags\"", "two landmarks")]
    [TestCase("\"id\": \"warren-skull\", \"district\": \"warren\"", "\"id\": \"warren-skull\", \"district\": \"moon\"", "unknown district")]
    [TestCase("\"name\": \"The Forge\", ", "", "needs an id, a name")]
    [TestCase("\"scale\": 0.72", "\"scale\": 0", "a scale")]
    public void BadLandmark_IsRefusedWithItsReason(string from, string to, string reason) => BadFile_IsRefusedWithItsReason(from, to, reason);

    [Test]
    public void NoLandmarks_IsFine()
    {
        string json = Json;
        foreach (string block in new[] { "poles", "lines", "tradeSigns", "props" }) json = json.Replace($"\"{block}\": [", $"\"no_{block}\": [");
        Assert.IsTrue(Rules.TryParse(json, out Rules.Data d, out string problem), problem);
        Assert.IsEmpty(d.poles);
        Assert.IsEmpty(d.tradeSigns);
    }

    [Test]
    public void EastCourtAndPitsideFires_HaveNoPot()
    {
        foreach (string site in new[] { "east court/EastCourt", "gang corner/GangCorner" })
        {
            JToken fire = JObject.Parse(File.ReadAllText($"Assets/_Game/Art/Environment/Camp/models/{site}.json"))["pieces"].Single(p => (string)p["name"] is "Fire" or "GangFire");
            StringAssert.DoesNotContain("Pot", fire.ToString(), site);
        }
    }

    // ---- The name of the sign the player looks at ----

    private static SignNames.Sign Board(string name, float height) => new()
    {
        name = name, from = new Vector3(-0.2f, height, 5f), to = new Vector3(1f, height, 5f), halfHeight = 0.14f,
    };

    private static int Look(SignNames.Sign[] signs, Vector3 at, float range = 14f) =>
        SignNames.LookedAt(signs, Vector3.zero, at.normalized, range, 0.15f);

    [Test]
    public void LookedAt_PicksTheBoardUnderTheCrosshair_AlongItsWholeLength()
    {
        SignNames.Sign[] boards = { Board("high", 2.4f), Board("low", 2.07f) };
        Assert.AreEqual(0, Look(boards, new Vector3(0.9f, 2.42f, 5f)));
        Assert.AreEqual(1, Look(boards, new Vector3(-0.1f, 2.05f, 5f)));
    }

    [Test]
    public void LookedAt_NothingBesideBehindOrOutOfRange()
    {
        SignNames.Sign[] boards = { Board("board", 0f) };
        Assert.AreEqual(-1, Look(boards, new Vector3(0f, 1.5f, 5f)), "over it");
        Assert.AreEqual(-1, Look(boards, Vector3.back), "behind the player");
        Assert.AreEqual(-1, Look(boards, Vector3.forward, 4f), "too far");
        Assert.AreEqual(-1, Look(new SignNames.Sign[0], Vector3.forward), "no signs");
    }

    [Test]
    public void LookedAt_BoardSeenEndOn_IsStillFound()
    {
        SignNames.Sign[] boards = { new() { name = "end on", from = new Vector3(0f, 0f, 4f), to = new Vector3(0f, 0f, 5f), halfHeight = 0.14f } };
        Assert.AreEqual(0, Look(boards, Vector3.forward));
    }

    [Test]
    public void LookedAt_TheSignTheLineCrosses_BeatsAFarOneBesideIt()
    {
        var near = Board("near", 0.12f);                                                  // the line crosses it off its middle
        var far = new SignNames.Sign { name = "far", from = Vector3.forward * 12f, to = Vector3.forward * 12f, halfHeight = 0.4f };
        Assert.AreEqual(1, Look(new[] { far, near }, Vector3.forward), "both under the crosshair: the near one");
    }

    [Test]
    public void LookedAt_AHiddenSign_LeavesTheNameToTheNextOne()
    {
        SignNames.Sign[] boards = { Board("hidden", 0f), Board("seen", 0.33f) };
        Assert.AreEqual(1, SignNames.LookedAt(boards, Vector3.zero, new Vector3(0f, 0.14f, 5f).normalized, 14f, 0.15f, (_, at) => at.y < 0.1f));
        Assert.AreEqual(-1, SignNames.LookedAt(boards, Vector3.zero, Vector3.forward, 14f, 0.15f, (_, _) => true));
    }

    [Test]
    public void LookedAt_AMark_OnlyFromItsPaintedSide()
    {
        var mark = new SignNames.Sign { name = "mark", from = Vector3.forward * 5f, to = Vector3.forward * 5f, halfHeight = 0.4f, facing = Vector3.back };
        Assert.AreEqual(0, Look(new[] { mark }, Vector3.forward));
        mark.facing = Vector3.forward;
        Assert.AreEqual(-1, Look(new[] { mark }, Vector3.forward), "from inside the hut");
    }
}
