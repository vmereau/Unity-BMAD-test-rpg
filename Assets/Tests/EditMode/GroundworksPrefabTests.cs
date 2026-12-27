using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Editor.World;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The timber on the camp's ground shapes (Tools/World/Build Groundworks Prefab): every piece as the model script wrote it, stairs a player
/// and an agent can use, and no ground showing through the timber when the shapes of camp-relief.json are dug (spec-camp-relief-east-court-ground).
/// </summary>
public class GroundworksPrefabTests
{
    private const float PLAYER_STEP = 0.3f, PLAYER_SLOPE = 45f, STAIR_WIDTH = 1.3f;   // CharacterController; WretchesShelves/CLAUDE.md -> stairs
    private const float CELL = 1000f / 1024f;

    private static JObject Parts() => JObject.Parse(File.ReadAllText(GroundworksBuilder.PARTS_PATH));

    private static GameObject Prefab()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GroundworksBuilder.PREFAB_PATH);
        Assert.IsNotNull(prefab, $"{GroundworksBuilder.PREFAB_PATH} is missing: run Tools/World/Build Groundworks Prefab");
        return prefab;
    }

    private static Vector3 V(JToken a) => new Vector3((float)a[0], (float)a[1], (float)a[2]);

    private static JToken Piece(JObject parts, string name)
    {
        foreach (JToken piece in parts["pieces"])
            if ((string)piece["name"] == name) return piece;
        Assert.Fail($"no piece '{name}'");
        return null;
    }

    [Test]
    public void EveryPiece_StandsWhereThePartsFileSays_WithItsMeshesCollidersAndVolumes()
    {
        JObject parts = Parts();
        Assert.IsTrue(GroundworksBuilder.TryRead(parts, out string problem), problem);
        Transform pieces = Prefab().transform.Find("Pieces");
        Assert.AreEqual(((JArray)parts["pieces"]).Count, pieces.childCount);
        foreach (JToken token in parts["pieces"])
        {
            string name = (string)token["name"];
            Transform piece = pieces.Find(name);
            Assert.IsNotNull(piece, name);
            Assert.Less(Vector3.Distance(piece.localPosition, V(token["position"])), 0.001f, name);
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(piece.localEulerAngles.y, (float)token["yaw"])), 0.01f, name);
            foreach (JToken mesh in token["meshes"])
            {
                Transform part = piece.Find((string)mesh["part"]);
                Assert.IsNotNull(part, $"{name}/{mesh["part"]}");
                foreach (Material material in part.GetComponent<MeshRenderer>().sharedMaterials)
                {
                    Assert.IsTrue(material != null && SiteInteriors.IsCampOrKit(material.name), $"{name}/{part.name}: camp material");
                    if (part.name == GroundworksBuilder.LOGS) Assert.AreEqual(DistrictWoods.For(DistrictWoods.OfPiece(name), DistrictWoods.FRAME), material.name, $"{name}/{part.name}");
                }
            }
            SameBoxes(token["colliders"], piece.Find("Colliders"), name, b => (b.GetComponent<BoxCollider>().center, b.GetComponent<BoxCollider>().size));
            SameBoxes(token["notWalkable"], piece.Find("NavMesh"), name, b =>
            {
                var volume = new SerializedObject(b.GetComponent("NavMeshModifierVolume"));
                Assert.AreEqual(1, volume.FindProperty("m_Area").intValue, $"{name}/{b.name}: area Not Walkable");
                return (volume.FindProperty("m_Center").vector3Value, volume.FindProperty("m_Size").vector3Value);
            });
            foreach (JToken walk in token["walk"])
            {
                Transform box = piece.GetComponentsInChildren<Transform>().First(t => t.name == (string)walk["name"]);
                Assert.IsTrue(box.TryGetComponent(out BoxCollider collider), $"{name}/{box.name}: collider");
                Assert.Less(Vector3.Distance(piece.InverseTransformPoint(box.TransformPoint(collider.center)), V(walk["centre"])), 0.001f, $"{name}/{box.name}: centre");
                Assert.Less(Vector3.Distance(Vector3.Scale(collider.size, box.localScale), V(walk["size"])), 0.001f, $"{name}/{box.name}: size");
                Assert.Less(Quaternion.Angle(Quaternion.Inverse(piece.rotation) * box.rotation, Quaternion.Euler(V(walk["euler"]))), 0.1f, $"{name}/{box.name}: pitch");
            }
        }
    }

    private static void SameBoxes(JToken list, Transform holder, string piece, System.Func<Transform, (Vector3 centre, Vector3 size)> read)
    {
        int count = ((JArray)list).Count;
        Assert.AreEqual(count, holder == null ? 0 : holder.childCount, $"{piece}: boxes");   // a piece without boxes has no holder
        foreach (JToken box in list)
        {
            Transform built = holder.Find((string)box["name"]);
            Assert.IsNotNull(built, $"{piece}/{box["name"]}");
            (Vector3 centre, Vector3 size) = read(built);
            Assert.Less(Vector3.Distance(built.localPosition + built.localRotation * centre, V(box["centre"])), 0.001f, $"{piece}/{box["name"]}: centre");
            Assert.Less(Vector3.Distance(size, V(box["size"])), 0.001f, $"{piece}/{box["name"]}: size");
        }
    }

    [Test]
    public void EveryCollider_BelongsToVisibleTimber()   // no invisible walls: each box lies inside the bounds of its piece's meshes
    {
        foreach (Transform piece in Prefab().transform.Find("Pieces"))
        {
            var seen = new Bounds();
            bool first = true;
            foreach (MeshFilter filter in piece.GetComponentsInChildren<MeshFilter>())
            {
                if (first) seen = filter.sharedMesh.bounds;
                else seen.Encapsulate(filter.sharedMesh.bounds);
                first = false;
            }
            Transform colliders = piece.Find("Colliders");
            if (colliders == null) continue;   // pegs in a slope: nothing to stand on
            foreach (Transform holder in colliders)
            {
                Vector3 half = holder.GetComponent<BoxCollider>().size * 0.5f, top = holder.localPosition + half, low = holder.localPosition - half;
                Assert.LessOrEqual(top.y, seen.max.y + 0.03f, $"{piece.name}/{holder.name}: over its timber");
                Assert.IsTrue(low.x > seen.min.x - 0.05f && top.x < seen.max.x + 0.05f && low.z > seen.min.z - 0.05f && top.z < seen.max.z + 0.05f, $"{piece.name}/{holder.name}: beside its timber");
            }
        }
    }

    [Test]
    public void EveryStair_CanBeWalked()
    {
        JObject parts = Parts();
        CollectionAssert.AreEquivalent(new[] { "EastCourt_North_Stair", "EastCourt_South_Stair", "EastCourt_West_Stair", "Warren_Stair" },
            parts["stairs"].Select(s => (string)s["piece"]).ToArray());
        foreach (JToken stair in parts["stairs"])
        {
            string name = (string)stair["piece"];
            float rise = (float)stair["rise"], step = rise / (int)stair["risers"];
            Assert.GreaterOrEqual((float)stair["width"], STAIR_WIDTH, name);
            Assert.LessOrEqual(step, PLAYER_STEP, name);
            Assert.Less(Mathf.Atan2(rise, (float)stair["run"]) * Mathf.Rad2Deg, PLAYER_SLOPE, name);
            JToken walk = Piece(parts, name)["walk"][0];
            Quaternion turn = Quaternion.Euler(V(walk["euler"]));
            Vector3 centre = V(walk["centre"]), size = V(walk["size"]);
            Vector3 foot = centre + turn * new Vector3(0f, size.y, -size.z) * 0.5f, head = centre + turn * new Vector3(0f, size.y, size.z) * 0.5f;
            Assert.Less(Mathf.Abs(foot.y), PLAYER_STEP, $"{name}: lip at the foot");
            Assert.Less(Mathf.Abs(head.y - rise), PLAYER_STEP, $"{name}: lip at the head");
            Assert.Greater(head.y, foot.y, $"{name}: climbs");
            for (int i = 0; i < (int)stair["risers"]; i++)   // feet on the wood: the slope crosses each tread at its middle
                Assert.AreEqual(step * (i + 1), Mathf.Lerp(foot.y, head.y, (i + 0.5f) / (int)stair["risers"]), 0.03f, $"{name}: walk surface at tread {i + 1}");
            if (!name.StartsWith("EastCourt_")) continue;    // only the court's cribs close in on their stairs
            JToken left = Volume(parts, name, "Left"), right = Volume(parts, name, "Right");
            float gap = (float)right["centre"][0] - (float)right["size"][0] * 0.5f - (float)left["centre"][0] - (float)left["size"][0] * 0.5f;
            Assert.GreaterOrEqual(gap, 0.8f, $"{name}: way left for NPCs between the Not Walkable volumes");
        }
    }

    private static JToken Volume(JObject parts, string piece, string name) => Piece(parts, piece)["notWalkable"].First(v => (string)v["name"] == name);

    [Test]
    public void TheTimber_IsBuiltForTheShapesOfTheReliefFile()   // a changed shape needs build_groundworks.py again
    {
        Assert.IsTrue(CampRelief.TryParse(File.ReadAllText(CampRelief.FILE), out List<CampRelief.Shape> shapes, out string problem), problem);
        CampRelief.Shape square = shapes.Find(s => s.Id == "east-court-square");
        JToken floor = Parts()["floors"]["east-court-square"];
        Assert.AreEqual(square.Y, (float)floor["y"], 0.001f);
        Vector2 x = Samples(square.Min.x, square.Max.x), z = Samples(square.Min.y, square.Max.y);
        Assert.AreEqual(x.x, (float)floor["x"][0], 0.001f);
        Assert.AreEqual(x.y, (float)floor["x"][1], 0.001f);
        Assert.AreEqual(z.x, (float)floor["z"][0], 0.001f);
        Assert.AreEqual(z.y, (float)floor["z"][1], 0.001f);
        foreach (CampRelief.Shape cut in shapes.Where(s => s.Id.StartsWith("east-court-stair-")))
        {
            Assert.AreEqual(square.Y, cut.Y, 0.001f, cut.Id);
            Vector2 cx = Samples(cut.Min.x, cut.Max.x), cz = Samples(cut.Min.y, cut.Max.y);
            float beyond = Mathf.Max(Mathf.Max(x.x - cx.x, cx.y - x.y), Mathf.Max(z.x - cz.x, cz.y - z.y));
            Assert.AreEqual(CELL, beyond, 0.001f, $"{cut.Id}: one row of samples outside the square, no more");
        }
        // the fire of the east court's own prefab stands on that floor, and its seats lie on the lining's lower tier
        JObject court = JObject.Parse(File.ReadAllText(EastCourtBuilder.PARTS_PATH));
        foreach (string name in new[] { "Fire", "Firewood" })
            Assert.AreEqual(square.Y - (float)floor["yard"], (float)Piece(court, name)["position"][1], 0.001f, name);
        foreach (string side in new[] { "North", "East", "South", "West" })
        {
            JToken tier = Piece(Parts(), $"EastCourt_{side}_Lining")["colliders"].First(c => (string)c["name"] == "Seat");
            Assert.AreEqual(SeatAndToolPrefabBuilder.LEDGE, (float)tier["centre"][1] + (float)tier["size"][1] * 0.5f, 0.001f, $"{side}: the tier Seat_PitLedge lies on");
        }
    }

    [Test]
    public void TheTowerPath_IsFittedToTheGroundThatIsThere()   // moved ground there needs arrival-tower-ground.json read again, then the script
    {
        JObject read = JObject.Parse(File.ReadAllText("docs/World/Areas/area-001/arrival-tower-ground.json"));
        var data = AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/_Game/Art/Terrain/StartingTownTerrain.asset");
        var rows = (JArray)read["heights"];
        int count = rows.Count;
        float[,] now = data.GetHeights((int)read["first"][0], (int)read["first"][1], count, count);
        for (int z = 0; z < count; z++)
            for (int x = 0; x < count; x++) Assert.AreEqual((float)rows[z][x], now[z, x] * data.size.y - 30f, 0.03f, $"sample {x}, {z}");
        JToken[] treads = Piece(Parts(), "Arrival_TowerPath")["colliders"].Where(c => ((string)c["name"]).StartsWith("Tread_")).ToArray();
        float[] tops = treads.Select(t => (float)t["centre"][1] + (float)t["size"][1] * 0.5f).ToArray();
        for (int i = 1; i < tops.Length; i++) Assert.That(tops[i - 1] - tops[i], Is.InRange(0f, PLAYER_STEP - 0.05f), $"step {i}");
    }

    private static Vector2 Samples(float min, float max) =>
        new Vector2(Mathf.Ceil((min + 500f) / CELL) * CELL - 500f, Mathf.Floor((max + 500f) / CELL) * CELL - 500f);

    /// <summary>The dug ground round the east court, a yard at 0.47 before the dig.</summary>
    private static float[,] Dug(out Vector3 corner)
    {
        const int COUNT = 24;
        corner = new Vector3(-500f + 522 * CELL, 0f, -500f + 524 * CELL);
        var heights = new float[COUNT, COUNT];
        for (int z = 0; z < COUNT; z++)
            for (int x = 0; x < COUNT; x++) heights[z, x] = 0.47f;
        Assert.IsTrue(CampRelief.TryParse(File.ReadAllText(CampRelief.FILE), out List<CampRelief.Shape> shapes, out string problem), problem);
        Assert.Greater(CampRelief.Apply(heights, shapes.FindAll(s => s.District == "east-court"), corner, new Vector3((COUNT - 1) * CELL, 1f, (COUNT - 1) * CELL)), 0);
        return heights;
    }

    /// <summary>The committed terrain round a piece: the other districts' shapes blend into uneven ground, so they are checked on the real thing.</summary>
    private static float[,] Committed(Vector3 centre, out Vector3 corner)
    {
        const int COUNT = 16;
        const float TERRAIN_Y = -30f;   // Terrain_StartingArea
        var data = AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/_Game/Art/Terrain/StartingTownTerrain.asset");
        int i = Mathf.FloorToInt((centre.x + 500f) / CELL) - COUNT / 2, j = Mathf.FloorToInt((centre.z + 500f) / CELL) - COUNT / 2;
        corner = new Vector3(-500f + i * CELL, 0f, -500f + j * CELL);
        float[,] heights = data.GetHeights(i, j, COUNT, COUNT);
        for (int z = 0; z < COUNT; z++)
            for (int x = 0; x < COUNT; x++) heights[z, x] = heights[z, x] * data.size.y + TERRAIN_Y;
        return heights;
    }

    /// <summary>The ground at a point, the higher of the two ways a cell can be cut into triangles.</summary>
    private static float Highest(float[,] heights, Vector3 corner, float x, float z)
    {
        float fx = (x - corner.x) / CELL, fz = (z - corner.z) / CELL;
        int i = Mathf.FloorToInt(fx), j = Mathf.FloorToInt(fz);
        float u = fx - i, v = fz - j, a = heights[j, i], b = heights[j, i + 1], c = heights[j + 1, i], d = heights[j + 1, i + 1];
        float one = u > v ? a + (b - a) * u + (d - b) * v : a + (c - a) * v + (d - c) * u;
        float other = u + v < 1f ? a + (b - a) * u + (c - a) * v : d + (c - d) * (1f - u) + (b - d) * (1f - v);
        return Mathf.Max(one, other);
    }

    private static bool InCourt(JToken piece) => ((string)piece["name"]).StartsWith("EastCourt_");

    [Test]
    public void DugGround_StaysUnderTheTimber()
    {
        JObject parts = Parts();
        float[,] court = Dug(out Vector3 courtCorner), heights;
        Vector3 corner;
        void Ground(JToken piece)
        {
            corner = courtCorner;
            heights = InCourt(piece) ? court : Committed(V(piece["position"]), out corner);
        }
        foreach (JToken piece in parts["pieces"])
        {
            Ground(piece);
            Quaternion turn = Quaternion.Euler(0f, (float)piece["yaw"], 0f);
            Vector3 origin = V(piece["position"]);
            void Covers(string what, float x0, float x1, float z0, float z1, float top)
            {
                for (float x = x0 + 0.01f; x < x1; x += 0.05f)
                    for (float z = z0 + 0.01f; z < z1; z += 0.05f)
                    {
                        Vector3 at = origin + turn * new Vector3(x, 0f, z);
                        Assert.LessOrEqual(Highest(heights, corner, at.x, at.z), origin.y + top + 0.01f, $"{piece["name"]}/{what}: ground shows at {at.x:F2}, {at.z:F2}");
                    }
            }
            JToken own = InCourt(piece) ? null : parts["stairs"].FirstOrDefault(s => (string)s["piece"] == (string)piece["name"]);
            float up = own == null ? 0f : (float)own["rise"] / (int)own["risers"] - 0.03f;   // a step's box is one riser under its tread
            foreach (JToken box in piece["colliders"])
            {
                string name = (string)box["name"];
                if (name.Contains("Kerb") || name.Contains("Post") || name.StartsWith("Rail") || name == "Planks") continue;   // loose planks run into the bank at their ends
                Vector3 centre = V(box["centre"]), half = V(box["size"]) * 0.5f;
                float back = name == "Ledge" ? 0.09f : 0f;   // the ledge's box starts behind the seat's back logs
                float front = centre.z - half.z + back;
                Covers(name, centre.x - half.x, centre.x + half.x, InCourt(piece) ? Mathf.Max(0f, front) : front, centre.z + half.z, centre.y + half.y + (name.StartsWith("Step_") ? up : 0f));
            }
        }
        foreach (JToken stair in parts["stairs"])
        {
            JToken piece = Piece(parts, (string)stair["piece"]);
            if (!InCourt(piece)) continue;   // the other stairs are solid steps, checked above box by box
            Ground(piece);
            Quaternion turn = Quaternion.Euler(0f, (float)piece["yaw"], 0f);
            Vector3 origin = V(piece["position"]);
            float half = (float)stair["width"] * 0.5f, rise = (float)stair["rise"], run = (float)stair["run"];
            int risers = (int)stair["risers"];
            for (float x = -half; x <= half; x += 0.04f)
                for (float z = 0.01f; z < run; z += 0.04f)
                {
                    Vector3 at = origin + turn * new Vector3(x, 0f, z);
                    float tread = rise / risers * (Mathf.Floor(z / (run / risers)) + 1f);
                    Assert.LessOrEqual(Highest(heights, corner, at.x, at.z), origin.y + tread + 0.02f, $"{stair["piece"]}: ground over a tread at {at.x:F2}, {at.z:F2}");
                }
        }
    }

    [Test]
    public void TryRead_RefusesMalformedPartsFiles()
    {
        var cases = new List<JObject> { null, new JObject() };
        foreach (string field in new[] { "version", "stairs", "pieces" })
        {
            JObject broken = Parts();
            broken.Remove(field);
            cases.Add(broken);
        }
        JObject stray = Parts();
        stray["stairs"][0]["piece"] = "nowhere";
        cases.Add(stray);
        foreach (string list in new[] { "goods", "lights", "lanterns" })
        {
            JObject unbuilt = Parts();
            unbuilt["pieces"][0][list] = new JArray(new JObject());
            cases.Add(unbuilt);
        }
        foreach (JObject broken in cases)
        {
            Assert.IsFalse(GroundworksBuilder.TryRead(broken, out string problem));
            Assert.IsNotEmpty(problem);
        }
    }
}
