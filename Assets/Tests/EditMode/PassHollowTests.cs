using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Editor.World;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>The night camp's hollow as the project's own data gives it: pass.json, pass-ground.bin, pass-dressing.json, pass-camp-rocks.json.</summary>
    public class PassHollowTests
    {
        private const float WALKABLE = 45f;     // the player's slope limit
        private static readonly Vector2 Fire = new Vector2(-668f, 180.5f);
        private Area1PassGround _pass;

        [OneTimeSetUp]
        public void Load() => Assert.IsTrue(Area1PassGround.TryLoad(out _pass, out string problem), problem);

        private float Height(Vector2 p)
        {
            float step = 1000f / (_pass.Resolution - 1), u = (p.x + 1500f) / step, v = (p.y + 500f) / step;
            int x = Mathf.FloorToInt(u), z = Mathf.FloorToInt(v);
            float[,] h = _pass.West;
            return Mathf.Lerp(Mathf.Lerp(h[z, x], h[z, x + 1], u - x), Mathf.Lerp(h[z + 1, x], h[z + 1, x + 1], u - x), v - z);
        }

        private float Slope(Vector2 p) => Mathf.Atan(new Vector2(Height(p + Vector2.right * 0.5f) - Height(p - Vector2.right * 0.5f),
            Height(p + Vector2.up * 0.5f) - Height(p - Vector2.up * 0.5f)).magnitude) * Mathf.Rad2Deg;

        private static IEnumerable<Vector2> Along(Vector2[] line, float step = 0.5f)
        {
            for (int i = 1; i < line.Length; i++)
                for (float d = 0f; d < (line[i] - line[i - 1]).magnitude; d += step) yield return Vector2.MoveTowards(line[i - 1], line[i], d);
            yield return line[line.Length - 1];
        }

        private static JObject Json(string path) => JObject.Parse(File.ReadAllText(path));

        [Test]
        public void Outline_IsRound_NoLongStraightSide()
        {
            Vector2[] o = _pass.Camp.Outline;
            Assert.IsTrue(_pass.Camp.Past(Fire) < -8f, "the fire is well inside");
            for (int i = 0; i < o.Length; i++) Assert.Less((o[(i + 1) % o.Length] - o[i]).magnitude, 16f, $"side {i}");
        }

        [Test]
        public void Levels_FloorShelfLookoutAndFirstStep()
        {
            Assert.AreEqual(60f, Height(Fire), 0.1f);
            Assert.AreEqual(61.6f, Height(new Vector2(-675f, 192f)), 0.1f);
            Assert.AreEqual(65f, Height(_pass.Camp.Lookout), 0.15f);
            Assert.That(Height(new Vector2(-650f, 204.5f)), Is.InRange(70f, 73f));
        }

        [Test]
        public void ShelfFront_IsASoftSlope_WalkableEverywhere()
        {
            for (float x = -684f; x <= -661f; x += 1f)
            {
                float steepest = 0f;
                // Up to the shelf's own edge: behind it stands the first step's wall.
                for (float z = 178f; _pass.Camp.PastBench(new Vector2(x, z)) > 0f && z < 194f; z += 0.5f) steepest = Mathf.Max(steepest, Slope(new Vector2(x, z)));
                Assert.That(steepest, Is.InRange(15f, 32f), $"the front at x {x}");
            }
        }

        [Test]
        public void WalkedLines_CanBeWalked()
        {
            var camp = _pass.Camp;
            foreach (Vector2[] line in camp.Worn.Append(camp.LookoutPath).Append(camp.Scramble))
                foreach (Vector2 p in Along(line)) Assert.Less(Slope(p), WALKABLE - 3f, $"at {p}");
        }

        /// <summary>The shape once stopped at the end of its window in a straight cliff 18 m high: it must join the old mountain.</summary>
        [Test]
        public void Ends_JoinTheMountain_WithoutAStep()
        {
            float cell = 1000f / (_pass.Resolution - 1);
            foreach ((float from, float to) in new[] { (-704f, -697f), (-626f, -602f) })
                for (float z = 144f; z < 240f; z += cell)
                    for (float x = from; x < to; x += cell)
                        Assert.Less(Mathf.Abs(Height(new Vector2(x + cell, z)) - Height(new Vector2(x, z))), 6f, $"at {x:F1}, {z:F1}");
        }

        [Test]
        public void Road_KeepsItsHeight_ButForTheFord()
        {
            JToken[] road = Json(Area1PassGround.DATA)["ways"].First(w => (string)w["id"] == "pass-road-west")["points"].ToArray();
            int ford = 0;
            for (int i = 1; i < road.Length; i++)
                for (float t = 0f; t <= 1f; t += 0.02f)
                {
                    Vector3 p = Vector3.Lerp(Point(road[i - 1]), Point(road[i]), t);     // x, z, y
                    bool wet = _pass.Camp.StreamDistance(p) < 4f;
                    if (wet) ford++;
                    Assert.AreEqual(p.z, Height(p), wet ? 0.32f : 0.06f, $"road at {p}");
                    if (wet) Assert.Less(Slope(p), 20f, $"the ford at {p}");
                }
            Assert.Greater(ford, 3, "the road crosses the stream");

            Vector3 Point(JToken t) => new Vector3((float)t[0], (float)t[1], (float)t[2]);
        }

        [Test]
        public void Water_IsShallowWhereOneWalks_AndLiesOnTheGround()
        {
            Area1PassWater.StreamProfile(_pass.Camp, Height, out Vector2[] line, out float[] bed, out float[] top);
            Area1PassGround.Way road = _pass.Ways.First(w => w.Id == "pass-road-west");
            for (int i = 0; i < line.Length; i++)
            {
                float deep = top[i] - bed[i];
                Assert.Less(deep, _pass.Camp.Past(line[i]) < 0f ? 1f : 1.6f, $"water at {line[i]}");
                if (Along(road.Points).Any(p => (p - line[i]).magnitude < road.Half)) Assert.Less(deep, 0.3f, $"the ford at {line[i]}");
                if (i > 0) Assert.LessOrEqual(top[i], top[i - 1] + 0.001f, "water runs down");
            }
            // Below the lip nothing holds water in: a rib across the line once left it hanging 4 m over the ground.
            float least = float.PositiveInfinity;
            foreach (Vector2 p in Along(_pass.Camp.StreamDown))
            {
                Assert.Less(Height(p), least + 0.2f, $"the drop rises at {p}");
                least = Mathf.Min(least, Height(p));
            }
        }

        [Test]
        public void Beds_LieOnTheLevelShelf()
        {
            foreach ((string who, float x, float z, float yaw) in PassOpeningPlacer.Bedrolls)
            {
                Vector3 along = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
                foreach (float end in new[] { -1f, 0f, 1f }) Assert.AreEqual(61.6f, Height(new Vector2(x, z) + new Vector2(along.x, along.z) * end), 0.12f, who ?? "Free");
            }
        }

        [Test]
        public void RockCentres_AreInTheWall_ClearOfWaterPathAndScramble()
        {
            JObject[] slabs = Json(PassDresser.ROCKS)["pieces"].SelectMany(p => p["parts"]).OfType<JObject>().ToArray();
            Assert.That(slabs.Length, Is.InRange(50, 130));
            foreach (JObject slab in slabs)
            {
                var p = new Vector2((float)slab["position"][0], (float)slab["position"][2]);
                CollectionAssert.Contains(new[] { "SM_Rock_07", "SM_Rock_08", "SM_Rock_09" }, (string)slab["kit"], "the others render black");
                Assert.That(Height(p) - (float)slab["position"][1], Is.InRange(0.2f, 5f), $"slab at {p}: run pass_camp_rocks.py after a change to the ground");
                // From the top of a slab here the player jumped to the ledge above, and on over the mountain.
                if ((float)slab["position"][1] > 68f) Assert.Greater((p - new Vector2(-629.2f, 189f)).magnitude, 1f, "a stepping stone out of the camp");
                Assert.Greater(_pass.Camp.StreamDistance(p), 1.2f, $"slab at {p}");
                Assert.Greater(_pass.Camp.ClimbDistance(p), 0.5f, $"slab at {p}");
                Assert.Greater(_pass.WayDistance(p), 0.5f, $"slab at {p}");
            }
        }

        [Test]
        public void Dressing_NamesAreUnique()
        {
            foreach (JToken site in Json(PassDresser.FILE)["sites"])
            {
                IEnumerable<JToken> pieces = site["pieces"];
                if ((bool?)site["rocks"] ?? false) pieces = pieces.Concat(Json(PassDresser.ROCKS)["pieces"]);
                CollectionAssert.AllItemsAreUnique(pieces.Select(p => (string)p["name"]), (string)site["name"]);
            }
        }
    }
}
