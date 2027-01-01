using System.Collections.Generic;
using System.Linq;
using Game.Editor.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>The river's way out (spec-area-1-design-north-arm) as north-arm.json has it and as it stands in the valley's terrain.</summary>
    public class Area1NorthArmTests
    {
        private const float WATER = Area1NorthArm.WATER, SWIM = 1.3f;
        private Area1NorthArm _arm;
        private TerrainData _data;

        [SetUp]
        public void Load()
        {
            Assert.IsTrue(Area1NorthArm.TryLoad(out _arm, out string problem), problem);
            _data = AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/_Game/Art/Terrain/StartingTownTerrain.asset");
        }

        private float Ground(Vector2 p) => _data.GetInterpolatedHeight((p.x + 500f) / 1000f, (p.y + 500f) / 1000f) - 30f;

        private static IEnumerable<Vector2> Along(Vector2[] line, float step)
        {
            for (int i = 1; i < line.Length; i++)
                for (float d = 0f; d < Vector2.Distance(line[i - 1], line[i]); d += step) yield return Vector2.MoveTowards(line[i - 1], line[i], d);
        }

        [Test]
        public void Water_RunsFromTheRiver_ToTheSlide_DeepEnoughForBarges()
        {
            // Up to the foot of the rubble, which runs out into the water some fifty metres before the crest.
            foreach (Vector2 p in Along(_arm.Arm, 2f).Where(p => p.y < 344f)) Assert.Less(Ground(p), WATER - 2f, $"at {p}");
        }

        [Test]
        public void Slide_ClosesTheGap_WallToWall()
        {
            foreach (Vector2 p in Along(_arm.Crest, 1f)) Assert.Greater(Ground(p), 28f, $"the crest at {p}");
            // The hillside beside it is climbed up to y 62 (searched with the player's own body): the ends stand over that.
            foreach (Vector2 end in new[] { _arm.Crest[0], _arm.Crest[_arm.Crest.Length - 1] }) Assert.Greater(Ground(end), 63f, $"the crest's end at {end}");
        }

        [Test]
        public void TroughUnderTheCrest_CanBeWalkedOutOf()
        {
            // Whoever drops off the rough way towards the crest stands in it: its side to the way may not be steeper than a walker climbs.
            for (float x = -158f; x <= -148f; x += 2f)
                for (float z = 372f; z < 381f; z += 1f)
                    Assert.Less(Ground(new Vector2(x, z)) - Ground(new Vector2(x, z + 1f)), 0.95f, $"at ({x}, {z})");
        }

        [TestCase(-474f, 1.5f, true, TestName = "A river piece that stops short of the rapids is drawn out to them")]
        [TestCase(-500f, 500f, true, TestName = "A river piece that runs past the rapids ends at them")]
        [TestCase(-479.5f, 500f, false, TestName = "A river piece that ends at the rapids stays")]
        [TestCase(40f, 500f, false, TestName = "The river piece east of the fort dungeon stays: drawn out it floods the dungeon")]
        public void RiverPieces_EndAtTheRapids(float west, float east, bool moves) => Assert.AreEqual(moves, Area1PassWater.EndsAtFoot(west, east, -479.5f));

        [Test]
        public void RoughWay_StaysDry_AndUnderTheCrest()
        {
            foreach (Vector2 p in Along(_arm.Bench, 1f)) Assert.That(Ground(p), Is.InRange(WATER + 3f, 27f), $"at {p}");
        }

        [Test]
        public void EachLanding_LeadsOutOfTheWater()
        {
            foreach (Vector2[] line in _arm.Landings)
            {
                Assert.Less(Ground(line[0]), WATER, $"{line[0]} lies in the water");
                Assert.Greater(Ground(line[line.Length - 1]), WATER + 3f, $"{line[line.Length - 1]} lies on the bank");
                // A swimmer floats with the feet 1.45 m down: what lies deeper is never walked.
                float last = WATER - 1.45f;
                foreach (Vector2 p in Along(line, 1f)) { float y = Mathf.Max(Ground(p), WATER - 1.45f); Assert.Less(y - last, 0.85f, $"too steep at {p}"); last = y; }
            }
        }

        [Test]
        public void Bridge_LiesOverTheWater_HighEnoughForABarge_ItsEndsOnTheBanks()
        {
            Assert.Greater(_arm.BridgeY - _arm.BridgeThick - WATER, 6f);
            // A bank lower than the tread gets a ramp; a higher one would be a step.
            foreach (Vector2 end in new[] { _arm.BridgeFrom, _arm.BridgeTo }) Assert.That(Ground(end) - _arm.BridgeY, Is.InRange(-0.9f, 0.35f), $"at {end}");
        }

        [Test]
        public void NothingGrows_InTheWater_OnTheWays_OnTheSlide()
        {
            foreach (Vector2 p in Along(_arm.Arm, 3f).Concat(Along(_arm.Bench, 1f)).Concat(Along(_arm.Crest, 2f)).Concat(_arm.Landings.SelectMany(l => Along(l, 1f))))
                Assert.IsTrue(_arm.TreeFree(p), $"at {p}");
            Assert.IsFalse(_arm.TreeFree(new Vector2(-120f, 180f)), "the wood west of it stays");
            foreach (TreeInstance t in _data.treeInstances)
            {
                var p = new Vector2(t.position.x * 1000f - 500f, t.position.z * 1000f - 500f);
                Assert.IsFalse(_arm.TreeFree(p), $"a tree at {p}");
            }
        }

        [Test]
        public void GorgeOfThePass_LiesOverTheRiver()
        {
            Assert.IsTrue(Area1PassGround.TryLoad(out Area1PassGround pass, out string problem), problem);
            int n = pass.West.GetLength(0);
            float lowest = float.PositiveInfinity;
            for (int z = 0; z < n; z++) for (int x = 0; x < n; x++) lowest = Mathf.Min(lowest, pass.West[z, x]);
            Assert.Greater(lowest, WATER, "the river would flood the gorge");
            Assert.Less(lowest, WATER + SWIM, "it is still the lowest ground there");
        }
    }
}
