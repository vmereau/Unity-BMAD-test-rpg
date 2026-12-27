using System.IO;
using System.Linq;
using Game.Editor.World;
using Game.World;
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
        CollectionAssert.AreEquivalent(new[] { "Kettle Yard", "Wretches' Corner", "The Warren", "East Court", "Pitside" }, d.districts.Select(t => t.name));
        foreach (Rules.District t in d.districts)
            Assert.GreaterOrEqual(d.marks.Count(m => m.district == t.id), 2, t.name + " ways in");
    }

    // The ways in from the square as they were read off the scene: guards the file against a later slip.
    [TestCase("Kettle", 5.5f, 39f)]
    [TestCase("Stroke", -8.5f, 36.5f)]
    [TestCase("Ladder", -22f, 14.3f)]
    [TestCase("Wheel", 9f, 19.9f)]
    [TestCase("Scraped", 34.7f, 19.9f)]
    [TestCase("Cup", 3f, 10f)]
    [TestCase("Fish", 13.5f, 35f)]
    public void Board_PointsWithin15DegreesOfItsPlace(string mark, float x, float z)
    {
        Rules.Data d = Load();
        Rules.Board board = d.post.boards.Single(b => b.mark == mark);
        float wanted = Vector2.SignedAngle(new Vector2(x - d.post.x, z - d.post.z), Vector2.up);
        Assert.LessOrEqual(Mathf.Abs(Mathf.DeltaAngle(wanted, Rules.Yaw(d.post, board))), 15f);
        Assert.IsFalse(string.IsNullOrWhiteSpace(Rules.NameOf(d, board)));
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

    [TestCase("\"mark\": \"Wheel\"}", "\"mark\": \"Kettle\"}", "share the mark")]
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
