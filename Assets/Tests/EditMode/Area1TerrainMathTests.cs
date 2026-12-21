using Game.Editor.World;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    public class Area1TerrainMathTests
    {
        [TestCase(-1f, 0f)]
        [TestCase(0f, 0f)]
        [TestCase(5f, 0.5f)]
        [TestCase(10f, 1f)]
        [TestCase(20f, 1f)]
        public void Ramp_ClampsAndEases(float value, float expected)
        {
            Assert.AreEqual(expected, Area1TerrainMath.Ramp(value, 0f, 10f), 1e-5f);
        }

        [Test]
        public void Ramp_ZeroWidth_IsAStep()
        {
            Assert.AreEqual(0f, Area1TerrainMath.Ramp(1f, 2f, 2f));
            Assert.AreEqual(1f, Area1TerrainMath.Ramp(2f, 2f, 2f));
        }

        [TestCase(30f, 0f, 30f)]   // on the floor edge
        [TestCase(40f, 0f, 40f)]   // on the rise
        [TestCase(70f, 5f, 52f)]   // levels at the top
        [TestCase(70f, 18f, 52f)]  // end of the crest
        [TestCase(70f, 23f, 44f)]  // outer fall
        public void CliffSurface_RisesLevelsAndFalls(float floorRise, float rim, float expected)
        {
            Assert.AreEqual(expected, Area1TerrainMath.CliffSurface(floorRise, rim, 52f, 18f, 1.6f), 1e-4f);
        }

        private static readonly Area1TerrainMath.FightPit Pit =
            new Area1TerrainMath.FightPit(Vector2.zero, 5.5f, Vector2.left, Vector2.up);

        [Test]
        public void GradeAlong_RisesEvenlyOverTheWholeLine()
        {
            var line = new[] { Vector2.zero, new Vector2(10f, 0f), new Vector2(10f, 30f) };
            Assert.AreEqual(1f, Area1TerrainMath.GradeAlong(Vector2.zero, line, 1f, 5f, out _), 1e-5f);
            Assert.AreEqual(2f, Area1TerrainMath.GradeAlong(new Vector2(10f, 0f), line, 1f, 5f, out _), 1e-5f);
            Assert.AreEqual(5f, Area1TerrainMath.GradeAlong(new Vector2(10f, 30f), line, 1f, 5f, out _), 1e-5f);
        }

        [Test]
        public void GradeAlong_ReportsTheDistanceFromTheLine()
        {
            var line = new[] { Vector2.zero, new Vector2(10f, 0f) };
            Area1TerrainMath.GradeAlong(new Vector2(5f, 2.5f), line, 0f, 1f, out float distance);
            Assert.AreEqual(2.5f, distance, 1e-5f);
        }

        [Test]
        public void GradedHeight_AcrossTheRoad_IsTheTarget()
        {
            Assert.AreEqual(5f, Area1TerrainMath.GradedHeight(9f, 0f, 5f, 3f), 1e-5f);
            Assert.AreEqual(5f, Area1TerrainMath.GradedHeight(1f, 3f, 5f, 3f), 1e-5f);
        }

        [Test]
        public void GradedHeight_Bank_LeavesGroundItClears()
        {
            Assert.AreEqual(10f, Area1TerrainMath.GradedHeight(10f, 9f, 1.5f, 3f), 1e-5f); // the rim above the ramp's foot
            Assert.AreEqual(0.5f, Area1TerrainMath.GradedHeight(0.5f, 9f, 7f, 3f), 1e-5f);
        }

        [Test]
        public void GradedHeight_Bank_SteepensWithDistance()
        {
            float first = Area1TerrainMath.GradedHeight(20f, 4f, 0f, 3f);
            float second = Area1TerrainMath.GradedHeight(20f, 5f, 0f, 3f) - first;
            float third = Area1TerrainMath.GradedHeight(20f, 6f, 0f, 3f) - first - second;
            Assert.Greater(first, 0f);
            Assert.Greater(second, first);
            Assert.Greater(third, second);
        }

        [Test]
        public void GradedHeight_SecondPass_ChangesNothing([Values(0f, 2f, 3.5f, 5f, 8f)] float distance, [Values(-4f, 0.5f, 6f, 12f)] float ground)
        {
            float once = Area1TerrainMath.GradedHeight(ground, distance, 4f, 3f);
            Assert.AreEqual(once, Area1TerrainMath.GradedHeight(once, distance, 4f, 3f), 1e-5f);
        }

        [Test]
        public void FightPit_Floor_IsLoweredEvenly()
        {
            Assert.AreEqual(-1.4f, Pit.Offset(Vector2.zero), 1e-5f);
            Assert.AreEqual(-1.4f, Pit.Offset(new Vector2(5.4f, 0f)), 1e-5f);
        }

        [Test]
        public void FightPit_Crest_IsHighestTowardsTheHighSide()
        {
            float high = Pit.Offset(new Vector2(-Area1TerrainMath.FightPit.CREST_RADIUS, 0f));
            float low = Pit.Offset(new Vector2(Area1TerrainMath.FightPit.CREST_RADIUS, 0f));

            Assert.AreEqual(2.7f, high, 1e-5f);
            Assert.AreEqual(1.3f, low, 1e-5f);
        }

        [Test]
        public void FightPit_Gap_OpensAtGroundLevel()
        {
            Assert.AreEqual(0f, Pit.Offset(new Vector2(0f, Area1TerrainMath.FightPit.CREST_RADIUS)), 1e-5f);
            Assert.AreEqual(0f, Pit.Offset(new Vector2(1f, 11f)), 1e-5f);
        }

        [Test]
        public void FightPit_Gap_DoesNotOpenTheFarSide()
        {
            Assert.AreEqual(1.3f, Pit.Offset(new Vector2(0f, -Area1TerrainMath.FightPit.CREST_RADIUS)), 1e-5f);
        }

        [Test]
        public void FightPit_PastTheFoot_LeavesTheGround()
        {
            Assert.AreEqual(0f, Pit.Offset(new Vector2(Area1TerrainMath.FightPit.FOOT_RADIUS, 0f)));
            Assert.AreEqual(0f, Pit.Offset(new Vector2(0f, -30f)));
        }

        [TestCase(1f, 27f)]    // on the floor
        [TestCase(2f, 27f)]    // edge of the floor
        [TestCase(5f, 33f)]    // on the wall
        [TestCase(20f, 40f)]   // past the wall the ground stays
        public void CutCleft_FloorThenWalls(float distance, float expected)
        {
            Assert.AreEqual(expected, Area1TerrainMath.CutCleft(40f, distance, 27f, 2f, 2f), 1e-4f);
        }

        [Test]
        public void PolylineDistance_ReportsNearestSegmentAndPosition()
        {
            var line = new[] { new Vector2(0f, 0f), new Vector2(10f, 0f), new Vector2(10f, 10f) };

            float distance = Area1TerrainMath.PolylineDistance(new Vector2(13f, 5f), line, out float along);

            Assert.AreEqual(3f, distance, 1e-5f);
            Assert.AreEqual(0.75f, along, 1e-5f);
        }

        [Test]
        public void PolylineDistance_PastTheEnd_MeasuresToTheEndPoint()
        {
            var line = new[] { new Vector2(0f, 0f), new Vector2(10f, 0f) };

            float distance = Area1TerrainMath.PolylineDistance(new Vector2(13f, 4f), line, out float along);

            Assert.AreEqual(5f, distance, 1e-5f);
            Assert.AreEqual(1f, along, 1e-5f);
        }

        [Test]
        public void PolylineDistance_RepeatedPoint_IsSkipped()
        {
            var line = new[] { new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(4f, 0f) };

            Assert.AreEqual(2f, Area1TerrainMath.PolylineDistance(new Vector2(2f, 2f), line, out _), 1e-5f);
        }

        [Test]
        public void PolylineDistance_Empty_IsInfinite()
        {
            Assert.IsTrue(float.IsPositiveInfinity(
                Area1TerrainMath.PolylineDistance(Vector2.zero, new Vector2[0], out _)));
        }

        [TestCase(0f, 1f)]    // on the line
        [TestCase(2.5f, 1f)]  // at the edge
        [TestCase(3f, 0.5f)]  // half way through the fade
        [TestCase(3.5f, 0f)]  // past it
        [TestCase(40f, 0f)]
        public void LineBlend_IsFullAcrossTheWidthThenFades(float offset, float expected)
        {
            var line = new[] { new Vector2(-10f, 0f), new Vector2(10f, 0f) };
            Assert.AreEqual(expected, Area1TerrainMath.LineBlend(new Vector2(0f, offset), line, 2.5f, 1f), 1e-4f);
        }

        [Test]
        public void BlendLayer_KeepsTheTotal_AndTheOthersInProportion()
        {
            var weights = new[] { 0.6f, 0.3f, 0.1f, 0f };
            Area1TerrainMath.BlendLayer(weights, 3, 0.5f);
            Assert.AreEqual(0.5f, weights[3], 1e-5f);
            Assert.AreEqual(0.3f, weights[0], 1e-5f);
            Assert.AreEqual(0.15f, weights[1], 1e-5f);
            Assert.AreEqual(1f, weights[0] + weights[1] + weights[2] + weights[3], 1e-5f);
        }

        [Test]
        public void BlendLayer_FullShare_LeavesOnlyThatLayer()
        {
            var weights = new[] { 0.5f, 0.5f, 0f };
            Area1TerrainMath.BlendLayer(weights, 2, 1f);
            CollectionAssert.AreEqual(new[] { 0f, 0f, 1f }, weights);
        }

        [Test]
        public void BlendLayer_NeverThinsTheLayer()
        {
            var weights = new[] { 0.1f, 0.9f };
            Area1TerrainMath.BlendLayer(weights, 1, 0.3f);
            CollectionAssert.AreEqual(new[] { 0.1f, 0.9f }, weights);
        }

        [Test]
        public void BlendLayer_NoShare_ChangesNothing()
        {
            var weights = new[] { 0.5f, 0.5f };
            Area1TerrainMath.BlendLayer(weights, 1, 0f);
            CollectionAssert.AreEqual(new[] { 0.5f, 0.5f }, weights);
        }

        [Test]
        public void RectDistance_IsZeroInsideAndEuclideanAtCorners()
        {
            Vector2 size = new Vector2(4f, 2f);

            Assert.AreEqual(0f, Area1TerrainMath.RectDistance(new Vector2(1f, 0.5f), Vector2.zero, size));
            Assert.AreEqual(5f, Area1TerrainMath.RectDistance(new Vector2(5f, 5f), Vector2.zero, size), 1e-5f);
        }

        [Test]
        public void LimitGrade_KeepsAnchorsAndRampsTowardsThem()
        {
            float[] heights = { 0f, 10f, 10f, 10f, 0f };
            bool[] anchored = { true, false, false, false, true };

            Area1TerrainMath.LimitGrade(heights, anchored, 1f);

            CollectionAssert.AreEqual(new[] { 0f, 1f, 2f, 1f, 0f }, heights);
        }

        [Test]
        public void LimitGrade_FlatProfile_IsUnchanged()
        {
            float[] heights = { 3f, 3f, 3f };

            Area1TerrainMath.LimitGrade(heights, new bool[3], 0.1f);

            CollectionAssert.AreEqual(new[] { 3f, 3f, 3f }, heights);
        }

        [TestCase(15f, 52f, true)]
        [TestCase(21f, 56f, true)]
        [TestCase(21.1f, 52f, false)]
        [TestCase(15f, 47.9f, false)]
        public void InsideRect_IncludesEdges_AndNothingBeyond(float x, float z, bool expected)
        {
            Assert.AreEqual(expected, Area1TerrainMath.InsideRect(new Vector2(x, z), new Vector2(15f, 52f), new Vector2(12f, 8f)));
        }

        [Test]
        public void ClipOutsideRect_WhollyInside_IsDropped()
        {
            Vector2 a = new Vector2(12f, 52f), b = new Vector2(15f, 52f);

            Assert.IsFalse(Area1TerrainMath.ClipOutsideRect(ref a, ref b, new Vector2(15f, 52f), new Vector2(12f, 8f)));
        }

        [Test]
        public void ClipOutsideRect_Straddling_StopsAtTheEdge()
        {
            Vector2 a = new Vector2(7f, 52f), b = new Vector2(10f, 52f);

            Assert.IsTrue(Area1TerrainMath.ClipOutsideRect(ref a, ref b, new Vector2(15f, 52f), new Vector2(12f, 8f)));

            Assert.AreEqual(new Vector2(7f, 52f), a);
            Assert.AreEqual(9f, b.x, 0.001f);
        }

        [Test]
        public void ClipOutsideRect_Outside_IsUnchanged()
        {
            Vector2 a = new Vector2(30f, 52f), b = new Vector2(33f, 52f);

            Assert.IsTrue(Area1TerrainMath.ClipOutsideRect(ref a, ref b, new Vector2(15f, 52f), new Vector2(12f, 8f)));

            Assert.AreEqual(new Vector2(33f, 52f), b);
        }

        [Test]
        public void ClipOutsideRect_Turned_ClipsAgainstTheTurnedSides()
        {
            // A 2 x 2 square turned 45 degrees reaches 1.414 along the axes, 1 along its own.
            Vector2 a = new Vector2(-5f, 0f), b = new Vector2(0f, 0f);
            Assert.IsTrue(Area1TerrainMath.ClipOutsideRect(ref a, ref b, Vector2.zero, Vector2.one * 2f, 45f));
            Assert.AreEqual(new Vector2(-5f, 0f), a, "the end outside keeps its exact place");
            Assert.AreEqual(-Mathf.Sqrt(2f), b.x, 0.001f);

            // Unity's sense: a 6 x 1 box turned 90 degrees about y runs along z.
            a = new Vector2(0f, -8f); b = new Vector2(0f, 0f);
            Assert.IsTrue(Area1TerrainMath.ClipOutsideRect(ref a, ref b, Vector2.zero, new Vector2(6f, 1f), 90f));
            Assert.AreEqual(-3f, b.y, 0.001f);
        }

        [Test]
        public void CutPanels_SplitsEachSegmentEvenly_AndKeepsCorners()
        {
            var line = new[] { new Vector2(0f, 0f), new Vector2(9f, 0f), new Vector2(9f, 4f) };

            var panels = Area1TerrainMath.CutPanels(line, 3f, Vector2.zero, 0f);

            Assert.AreEqual(5, panels.Count);
            Assert.AreEqual(new Vector2(3f, 0f), panels[0].b);
            Assert.AreEqual(new Vector2(9f, 0f), panels[2].b);
            Assert.AreEqual(new Vector2(9f, 0f), panels[3].a);
            Assert.AreEqual(new Vector2(9f, 4f), panels[4].b);
        }

        [Test]
        public void CutPanels_SkipsTheGap_OnlyOnTheSegmentThroughIt()
        {
            var line = new[] { new Vector2(0f, 0f), new Vector2(20f, 0f), new Vector2(20f, 10f) };

            var panels = Area1TerrainMath.CutPanels(line, 4f, new Vector2(10f, 0f), 4f);

            float covered = 0f;
            foreach (var panel in panels)
            {
                covered += Vector2.Distance(panel.a, panel.b);
                Assert.IsFalse(panel.a.y == 0f && panel.a.x >= 6f && panel.a.x < 14f, "Panel starts inside the gap");
            }
            Assert.AreEqual(22f, covered, 1e-3f);
        }

        [Test]
        public void CutPanels_GapOffTheLine_ChangesNothing()
        {
            var line = new[] { new Vector2(0f, 0f), new Vector2(12f, 0f) };

            Assert.AreEqual(4, Area1TerrainMath.CutPanels(line, 3f, new Vector2(6f, 20f), 4f).Count);
        }
        [Test]
        public void GradeAlongProfile_LerpsAlongTheNearestSegment()
        {
            var line = new[] { new Vector2(0f, 0f), new Vector2(10f, 0f), new Vector2(10f, 10f) };
            var heights = new[] { 0f, 10f, 4f };

            Assert.AreEqual(5f, Area1TerrainMath.GradeAlongProfile(new Vector2(5f, 2f), line, heights, out float distance), 1e-4f);
            Assert.AreEqual(2f, distance, 1e-4f);
            Assert.AreEqual(7f, Area1TerrainMath.GradeAlongProfile(new Vector2(11f, 5f), line, heights, out distance), 1e-4f); // rises, then falls
            Assert.AreEqual(1f, distance, 1e-4f);
        }

        [Test]
        public void GradeAlongProfile_MismatchedHeights_IsInfinitelyFar()
        {
            var line = new[] { new Vector2(0f, 0f), new Vector2(10f, 0f) };

            Area1TerrainMath.GradeAlongProfile(Vector2.zero, line, new[] { 1f }, out float distance);
            Assert.IsTrue(float.IsPositiveInfinity(distance));
        }

        [Test]
        public void TrySplitAtCrossing_SquareCrossing_LeavesTheGap()
        {
            var track = new[] { new Vector2(5f, -5f), new Vector2(5f, 5f) };

            Assert.IsTrue(Area1TerrainMath.TrySplitAtCrossing(new Vector2(0f, 0f), new Vector2(20f, 0f), track, 2f, out var pieces));
            Assert.AreEqual(2, pieces.Count);
            Assert.AreEqual(3f, pieces[0].to.x, 1e-4f);
            Assert.AreEqual(7f, pieces[1].from.x, 1e-4f);
            Assert.AreEqual(20f, pieces[1].to.x, 1e-4f);
        }

        [Test]
        public void TrySplitAtCrossing_ObliqueCrossing_OpensMoreWall()
        {
            var track = new[] { new Vector2(0f, -5f), new Vector2(10f, 5f) }; // 45 degrees, crosses at x 5

            Area1TerrainMath.TrySplitAtCrossing(new Vector2(0f, 0f), new Vector2(20f, 0f), track, 2f, out var pieces);
            float open = 2f / Mathf.Sin(45f * Mathf.Deg2Rad);
            Assert.AreEqual(5f - open, pieces[0].to.x, 1e-3f);
            Assert.AreEqual(5f + open, pieces[1].from.x, 1e-3f);
        }

        [Test]
        public void TrySplitAtCrossing_NoCrossing_KeepsTheWall()
        {
            var track = new[] { new Vector2(30f, -5f), new Vector2(30f, 5f) };

            Assert.IsFalse(Area1TerrainMath.TrySplitAtCrossing(new Vector2(0f, 0f), new Vector2(20f, 0f), track, 2f, out var pieces));
            Assert.AreEqual(1, pieces.Count);
            Assert.AreEqual(20f, pieces[0].to.x, 1e-4f);
        }

        [Test]
        public void TrySplitAtCrossing_NearTheEnd_DropsTheEmptyPiece()
        {
            var track = new[] { new Vector2(1f, -5f), new Vector2(1f, 5f) };

            Area1TerrainMath.TrySplitAtCrossing(new Vector2(0f, 0f), new Vector2(20f, 0f), track, 2f, out var pieces);
            Assert.AreEqual(1, pieces.Count);
            Assert.AreEqual(3f, pieces[0].from.x, 1e-4f);
        }

        // ── Drop pit (goat-track drop) ───────────────────────────────────────

        // Drop from (0,0) towards -x: the pit spans along 1.5..8.5 (x -1.5..-8.5), |z| <= 6.
        [TestCase(-3f, 0f, 31f)]    // inside: cut to the floor
        [TestCase(-3f, 5.9f, 31f)]  // inside, near the side
        [TestCase(-1f, 0f, 45f)]    // the ledge stays
        [TestCase(-3f, 6.5f, 45f)]  // beside the pit
        [TestCase(-9f, 0f, 45f)]    // past its far end
        public void DropPitHeight_CutsOnlyThePit(float x, float z, float expected) =>
            Assert.AreEqual(expected, Area1TerrainMath.DropPitHeight(new Vector2(x, z), Vector2.zero, new Vector2(-2f, 0f), 1.5f, 7f, 6f, 31f, 45f), 1e-4f);

        [Test]
        public void DropPitHeight_NeverRaises() =>
            Assert.AreEqual(20f, Area1TerrainMath.DropPitHeight(new Vector2(-3f, 0f), Vector2.zero, new Vector2(-2f, 0f), 1.5f, 7f, 6f, 31f, 20f), 1e-4f);
    }
}
