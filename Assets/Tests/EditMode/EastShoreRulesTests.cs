using System.IO;
using Game.Editor.World;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>The Area 1 east shore's plan (spec-area-1-east-shore-rocks): the project's file, its checks and the new ground.</summary>
    public class EastShoreRulesTests
    {
        private static JObject File() =>
            JObject.Parse(System.IO.File.ReadAllText(Path.Combine(Application.dataPath, "..", EastShoreRules.FILE)));

        private static EastShoreRules.Plan Plan()
        {
            Assert.IsTrue(EastShoreRules.TryRead(File(), out EastShoreRules.Plan plan, out string problem), problem);
            return plan;
        }

        [Test]
        public void ProjectFile_IsReadWhole()
        {
            EastShoreRules.Plan plan = Plan();
            Assert.Greater(plan.RockCount, 0);
            Assert.Greater(plan.Walls.Length, 0);
        }

        [Test]
        public void NoPlan_IsRefused()
        {
            Assert.IsFalse(EastShoreRules.TryRead(null, out EastShoreRules.Plan plan, out string problem));
            Assert.IsNull(plan);
            Assert.IsNotEmpty(problem);
        }

        [TestCase("version")]
        [TestCase("water")]
        [TestCase("plot")]
        [TestCase("bank")]
        [TestCase("shelf")]
        [TestCase("ramp")]
        [TestCase("groups")]
        [TestCase("walls")]
        public void MissingOrMalformedPart_IsRefusedByName(string part)
        {
            JObject without = File(), wrong = File();
            without.Remove(part);
            wrong[part] = "not this";
            foreach (JObject json in new[] { without, wrong })
            {
                Assert.IsFalse(EastShoreRules.TryRead(json, out EastShoreRules.Plan plan, out string problem));
                Assert.IsNull(plan);
                StringAssert.Contains($"'{part}'", problem);
            }
        }

        [Test]
        public void RockWithoutScale_IsRefusedWithItsGroup()
        {
            JObject json = File();
            ((JObject)json["groups"][0]["rocks"][0]).Remove("scale");
            Assert.IsFalse(EastShoreRules.TryRead(json, out _, out string problem));
            StringAssert.Contains((string)json["groups"][0]["name"], problem);
        }

        [Test]
        public void RockWithAScaleThatIsNoNumber_IsRefused()
        {
            JObject json = File();
            json["groups"][0]["rocks"][0]["scale"] = float.NaN;
            Assert.IsFalse(EastShoreRules.TryRead(json, out _, out string problem));
            StringAssert.Contains((string)json["groups"][0]["name"], problem);
        }

        [Test]
        public void SteepRamp_IsRefused()
        {
            JObject json = File();
            json["ramp"]["from"] = new JArray(65f, 28f);
            Assert.IsFalse(EastShoreRules.TryRead(json, out _, out string problem));
            StringAssert.Contains("'ramp'", problem);
        }

        [TestCase(3f)]
        [TestCase(-6f)]
        public void Ramp_FallsEvenlyWithinTheLimit(float old)
        {
            EastShoreRules.Plan plan = Plan();
            Assert.LessOrEqual(plan.RampDegrees, EastShoreRules.MAX_RAMP_DEGREES);
            // the heightmap holds one sample about every metre, so grades are taken over that span
            const float SPAN = 1000f / 1024f;
            Vector2 along = plan.RampTo - plan.RampFrom;
            float length = along.magnitude;
            for (float at = 0f; at + SPAN <= length; at += 0.1f)
            {
                float high = EastShoreRules.Height(plan, plan.RampFrom + along * (at / length), old);
                float low = EastShoreRules.Height(plan, plan.RampFrom + along * ((at + SPAN) / length), old);
                float degrees = Mathf.Atan2(high - low, SPAN) * Mathf.Rad2Deg;
                Assert.That(degrees, Is.InRange(0f, EastShoreRules.MAX_RAMP_DEGREES), $"{at:F1} m down the ramp");
            }
        }

        [TestCase(0.6f)]
        [TestCase(-6f)]
        public void Shelf_IsLevelOverTheWater(float old)
        {
            EastShoreRules.Plan plan = Plan();
            Assert.AreEqual(-1.5f, plan.ShelfLevel, 1e-4f);
            Assert.AreEqual(plan.ShelfLevel, EastShoreRules.Height(plan, plan.ShelfCentre, old), 1e-3f);
            Assert.AreEqual(plan.ShelfLevel, EastShoreRules.Height(plan, plan.RampTo, old), 1e-3f);
            Assert.GreaterOrEqual(plan.ShelfHalf.x * 2f, 2.8f);
            Assert.GreaterOrEqual(plan.ShelfHalf.y * 2f, 2.3f);
        }

        [Test]
        public void Ground_ChangesOnlyInsideThePlot()
        {
            EastShoreRules.Plan plan = Plan();
            Assert.GreaterOrEqual(plan.Plot.xMin, 56f);
            Assert.LessOrEqual(plan.Plot.xMax, 74f);
            Assert.GreaterOrEqual(plan.Plot.yMin, 17f);
            Assert.LessOrEqual(plan.Plot.yMax, 38f);
            for (float x = 45f; x <= 85f; x += 0.5f)
                for (float z = 5f; z <= 50f; z += 0.5f)
                    if (!plan.Plot.Contains(new Vector2(x, z)))
                        Assert.AreEqual(1.23f, EastShoreRules.Height(plan, new Vector2(x, z), 1.23f), $"({x}, {z})");
        }

        [TestCase("Layout_EastShore")]
        [TestCase("GardenWalls")]
        public void GroupWithAReservedName_IsRefused(string name)
        {
            JObject json = File();
            json["groups"][0]["name"] = name;
            Assert.IsFalse(EastShoreRules.TryRead(json, out _, out string problem));
            StringAssert.Contains(name, problem);
        }

        [Test]
        public void Bank_FallsFromTheLandToTheLake()
        {
            EastShoreRules.Plan plan = Plan();
            EastShoreRules.BankPoint a = plan.Bank[7], b = plan.Bank[8];   // a stretch clear of the ramp, the shelf and the ends
            Vector2 d = (b.At - a.At).normalized, lake = new Vector2(-d.y, d.x), middle = (a.At + b.At) * 0.5f;
            Assert.AreEqual(0.7f, EastShoreRules.Height(plan, middle - lake * 3.5f, 0.7f), 0.3f, "the land behind the edge");
            float before = float.MaxValue;
            for (float at = 0.1f; at < 3f; at += 0.2f)
            {
                float height = EastShoreRules.Height(plan, middle + lake * at, -5f);
                Assert.Less(height, before, $"{at:F1} m out");
                before = height;
            }
            Assert.Less(before, plan.Water);
        }

        [Test]
        public void Ground_MeetsTheOldGroundAtThePlotsBorder()
        {
            EastShoreRules.Plan plan = Plan();
            Rect plot = plan.Plot;
            const float IN = 0.2f, OLD = -6f;
            for (float x = plot.xMin + IN; x <= plot.xMax - IN; x += 0.5f)
            {
                Assert.AreEqual(OLD, EastShoreRules.Height(plan, new Vector2(x, plot.yMin + IN), OLD), 0.15f, $"south, x {x}");
                Assert.AreEqual(OLD, EastShoreRules.Height(plan, new Vector2(x, plot.yMax - IN), OLD), 0.15f, $"north, x {x}");
            }
            for (float z = plot.yMin + IN; z <= plot.yMax - IN; z += 0.5f)
            {
                Assert.AreEqual(OLD, EastShoreRules.Height(plan, new Vector2(plot.xMin + IN, z), OLD), 0.15f, $"west, z {z}");
                Assert.AreEqual(OLD, EastShoreRules.Height(plan, new Vector2(plot.xMax - IN, z), OLD), 0.15f, $"east, z {z}");
            }
        }
    }
}
