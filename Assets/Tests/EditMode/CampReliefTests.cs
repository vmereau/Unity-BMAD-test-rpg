using System.Collections.Generic;
using System.IO;
using Game.Editor.World;
using NUnit.Framework;
using UnityEngine;

/// <summary>The camp's ground shapes: the data file, what a dig changes, and what a malformed file is told (spec-camp-relief-east-court-ground).</summary>
public class CampReliefTests
{
    private static readonly Vector3 Corner = new Vector3(-10f, -30f, -10f), Size = new Vector3(20f, 600f, 20f);

    private static float[,] Flat(float y, int resolution = 21)
    {
        var heights = new float[resolution, resolution];
        for (int z = 0; z < resolution; z++)
            for (int x = 0; x < resolution; x++) heights[z, x] = (y - Corner.y) / Size.y;
        return heights;
    }

    private static float World(float stored) => stored * Size.y + Corner.y;

    private static string One(string id = "\"id\":\"a\",", string kind = "\"kind\":\"rect\",", string x = "\"x\":[-2.5,2.5],", string z = "\"z\":[0.5,1.5],", string y = "\"y\":-0.5") =>
        "{\"shapes\":[{" + id + "\"district\":\"d\"," + kind + x + z + y + "}]}";

    private static List<CampRelief.Shape> Parse(string json)
    {
        Assert.IsTrue(CampRelief.TryParse(json, out List<CampRelief.Shape> shapes, out string problem), problem);
        return shapes;
    }

    [Test]
    public void DataFile_IsValid_AndHoldsTheEastCourt()
    {
        List<CampRelief.Shape> shapes = Parse(File.ReadAllText(CampRelief.FILE));
        Assert.IsTrue(shapes.Exists(s => s.Id == "east-court-square" && s.District == "east-court"));
    }

    [Test]
    public void Apply_SetsTheSamplesInside_AndKeepsTheBitsOfAllOthers()
    {
        float[,] heights = Flat(0.47f), before = Flat(0.47f);
        int changed = CampRelief.Apply(heights, Parse(One()), Corner, Size);   // a sample every metre
        Assert.AreEqual(5, changed, "x -2..2 on the one row z 1");
        for (int z = 0; z < 21; z++)
            for (int x = 0; x < 21; x++)
            {
                bool inside = z == 11 && x >= 8 && x <= 12;
                if (inside) Assert.AreEqual(-0.5f, World(heights[z, x]), 0.001f);
                else Assert.AreEqual(before[z, x], heights[z, x], $"sample {x}, {z}");
            }
    }

    [Test]
    public void Apply_Twice_ChangesNothingTheSecondTime()
    {
        float[,] heights = Flat(0.47f);
        List<CampRelief.Shape> shapes = Parse(One());
        CampRelief.Apply(heights, shapes, Corner, Size);
        Assert.AreEqual(0, CampRelief.Apply(heights, shapes, Corner, Size));
    }

    [Test]
    public void Apply_LaterShapeWins_AndAShapeOverTheEdgeIsClipped()
    {
        float[,] heights = Flat(0f);
        var shapes = new List<CampRelief.Shape>
        {
            new CampRelief.Shape { Id = "a", Min = new Vector2(-50f, -50f), Max = new Vector2(-8.5f, -8.5f), Y = 1f },
            new CampRelief.Shape { Id = "b", Min = new Vector2(-9.5f, -9.5f), Max = new Vector2(-8.5f, -8.5f), Y = 2f },
        };
        Assert.AreEqual(4, CampRelief.Apply(heights, shapes, Corner, Size));
        Assert.AreEqual(1f, World(heights[0, 0]), 0.001f);
        Assert.AreEqual(2f, World(heights[1, 1]), 0.001f);
    }

    private static float At(float[,] heights, int x, int z) => World(heights[z + 10, x + 10]);   // a sample every metre, from -10

    [Test]
    public void Mound_RaisesWithSlopingSides_AndNeverLowersHigherGround()
    {
        float[,] heights = Flat(0f);
        heights[10, 10] = (5f - Corner.y) / Size.y;     // a peak in its middle
        List<CampRelief.Shape> shapes = Parse(One(kind: "\"kind\":\"mound\",\"slope\":2,\"rim\":0,", z: "\"z\":[-2.5,2.5],", y: "\"y\":1"));
        CampRelief.Apply(heights, shapes, Corner, Size);
        Assert.AreEqual(1f, At(heights, 2, 0), 0.001f, "the flat top");
        Assert.AreEqual(0.75f, At(heights, 3, 0), 0.001f, "half a metre out, a quarter of the slope");
        Assert.AreEqual(0f, At(heights, 5, 0), 0.001f, "past the slope");
        Assert.AreEqual(5f, At(heights, 0, 0), 0.001f, "higher ground stays");
        Assert.AreEqual(0, CampRelief.Apply(heights, shapes, Corner, Size), "a second run changes nothing");
    }

    [Test]
    public void Hollow_LowersARoundBowl()
    {
        float[,] heights = Flat(0f);
        List<CampRelief.Shape> shapes = Parse(One(kind: "\"kind\":\"hollow\",\"centre\":[0,0],\"radius\":1,\"slope\":2,\"rim\":0,", x: "", z: "", y: "\"y\":-1"));
        CampRelief.Apply(heights, shapes, Corner, Size);
        Assert.AreEqual(-1f, At(heights, 0, 1), 0.001f, "the flat bottom");
        Assert.AreEqual(-0.5f, At(heights, 2, 0), 0.001f, "half way up the side");
        Assert.AreEqual(0f, At(heights, 3, 0), 0.001f);
        Assert.AreEqual(0, CampRelief.Apply(heights, shapes, Corner, Size), "a second run changes nothing");
    }

    [Test]
    public void Lane_FollowsItsPointsHeights_AndWinsOverAnEarlierMound()
    {
        float[,] heights = Flat(0f);
        string mound = One(id: "\"id\":\"m\",", kind: "\"kind\":\"mound\",\"slope\":1,\"rim\":0,", x: "\"x\":[-8,8],", z: "\"z\":[-1,1],", y: "\"y\":1");
        string lane = One(kind: "\"kind\":\"lane\",\"points\":[[-4,0,0],[4,0,-1]],\"width\":1,\"slope\":1,\"rim\":0,", x: "", z: "", y: "\"w\":0");
        List<CampRelief.Shape> shapes = Parse(mound.Replace("]}", "," + lane.Substring(lane.IndexOf('[') + 1)));
        Assert.AreEqual(2, shapes.Count);
        CampRelief.Apply(heights, shapes, Corner, Size);
        Assert.AreEqual(-0.5f, At(heights, 0, 0), 0.001f, "half way along");
        Assert.AreEqual(-1f, At(heights, 4, 0), 0.001f, "its end");
        Assert.AreEqual(1f, At(heights, 7, 0), 0.001f, "the mound past it");
        Assert.AreEqual(0, CampRelief.Apply(heights, shapes, Corner, Size), "a second run changes nothing");
    }

    [Test]
    public void Empty_NamesTheShapeThatHoldsNoSample()   // a sample every metre
    {
        Assert.IsNull(CampRelief.Empty(Parse(One()), 21, Corner, Size));
        Assert.AreEqual("a", CampRelief.Empty(Parse(One(x: "\"x\":[0.2,0.8],")), 21, Corner, Size), "between two samples");
        Assert.AreEqual("a", CampRelief.Empty(Parse(One(z: "\"z\":[40,50],")), 21, Corner, Size), "off the terrain");
        Assert.AreEqual("a", CampRelief.Empty(Parse(One(z: "\"z\":[-50,-40],")), 21, Corner, Size), "off the terrain, the other side");
    }

    [Test]
    public void Blocked_OnlyWhenADigWouldChangeUncapturedTerrain()
    {
        StringAssert.Contains("Capture Area 1 Terrain Sculpt", CampRelief.Blocked(3, captured: false));
        Assert.IsNull(CampRelief.Blocked(3, captured: true));
        Assert.IsNull(CampRelief.Blocked(0, captured: false), "a second run changes nothing");
    }

    [Test]
    public void TryParse_NamesTheShapeAndTheField()
    {
        var cases = new (string json, string says)[]
        {
            ("{", "JSON"), ("{}", "shapes"), ("{\"shapes\":[]}", "shapes"), ("{\"shapes\":[3]}", "id"),
            (One(id: ""), "'id'"), (One(kind: ""), "'kind'"), (One(kind: "\"kind\":\"bowl\","), "'kind'"), (One(kind: "\"kind\":\"mound\","), "'slope'"),
            (One(kind: "\"kind\":\"mound\",\"slope\":1,"), "'rim'"), (One(kind: "\"kind\":\"hollow\","), "'centre'"),
            (One(kind: "\"kind\":\"lane\","), "'points'"), (One(kind: "\"kind\":\"lane\",\"points\":[[0,0,0],[1,1]],"), "'points'"),
            (One(x: ""), "'x'"), (One(x: "\"x\":[2,-2],"), "'x'"), (One(z: "\"z\":[1],"), "'z'"), (One(z: "\"z\":[\"a\",2],"), "'z'"),
            (One(y: "\"w\":1"), "'y'"), (One(y: "\"y\":-3"), "'y'"),
            (One().Replace("}]}", "},{\"id\":\"a\"}]}"), "two shapes"), (One().Replace("\"district\":\"d\",", ""), "'district'"),
        };
        foreach ((string json, string says) in cases)
        {
            Assert.IsFalse(CampRelief.TryParse(json, out List<CampRelief.Shape> shapes, out string problem), json);
            Assert.IsNull(shapes, json);
            StringAssert.Contains(says, problem, json);
            if (json.Contains("\"id\":\"a\"")) StringAssert.Contains("'a'", problem, json);
        }
    }

    [Test]
    public void TheDugGround_LeavesTheRimsOfTheShelvesHoles()   // their model is fitted to it: past the tolerance the Shelves' place command refuses
    {
        Assert.IsTrue(WretchesShelvesBuilder.TryRead(Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(WretchesShelvesBuilder.PARTS_PATH)), out WretchesShelvesBuilder.Facts facts, out string problem), problem);
        var data = UnityEditor.AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/_Game/Art/Terrain/StartingTownTerrain.asset");
        var corner = new Vector3(-500f, -30f, -500f);   // Terrain_StartingArea
        System.Collections.Generic.HashSet<Vector2Int> cells = WretchesShelvesBuilder.Cells(facts.Holes, new Vector2(corner.x, corner.z), data.size.x, data.holesResolution);
        RectInt window = WretchesShelvesBuilder.Window(cells);
        float[,] now = data.GetHeights(window.xMin, window.yMin, window.width + 1, window.height + 1);
        for (int z = 0; z <= window.height; z++)
            for (int x = 0; x <= window.width; x++) now[z, x] = now[z, x] * data.size.y + corner.y;
        Assert.Less(WretchesShelvesBuilder.BankDrift(facts.BankHeights, now, cells, window), WretchesShelvesBuilder.BANK_TOLERANCE);
    }
}
