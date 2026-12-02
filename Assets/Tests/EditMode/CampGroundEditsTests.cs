using System.IO;
using Game.Editor.World;
using NUnit.Framework;

namespace Tests.EditMode
{
    public class CampGroundEditsTests
    {
        private const int Res = 16, X0 = 4, Z0 = 5, W = 3, H = 2, Layers = 8, Kinds = 3;

        private static float[,,] Window(float grass)
        {
            var a = new float[H, W, Layers];
            for (int z = 0; z < H; z++)
                for (int x = 0; x < W; x++)
                {
                    a[z, x, 0] = grass;
                    a[z, x, 2] = 1f - grass;
                }
            return a;
        }

        private static int[][,] Grass(int value)
        {
            var g = new int[Kinds][,];
            for (int k = 0; k < Kinds; k++) g[k] = new int[H, W];
            g[0][0, 0] = value;
            return g;
        }

        private static CampGroundEdits Painted(float[,,] rules, int[][,] rulesGrass)
        {
            var e = new CampGroundEdits { Resolution = Res, X0 = X0, Z0 = Z0, Width = W, Height = H };
            e.SetBase(Window(0.9f));
            e.SetRules(rules, rulesGrass);
            return e;
        }

        private static string TempFile() => Path.Combine(Path.GetTempPath(), $"cge_{System.Guid.NewGuid():N}.bin");

        [Test]
        public void Recapture_FindsOnlyCellsThatDifferFromTheLastPaint()
        {
            CampGroundEdits e = Painted(Window(0.5f), Grass(2));
            float[,,] live = Window(0.5f);
            live[1, 2, 0] = 0f;
            live[1, 2, 6] = 0.5f;               // hand-painted wet mud
            live[0, 0, 0] = 0.5f + 1f / 255f;   // under the tolerance
            Assert.IsTrue(e.Recapture(live, Grass(0)));
            Assert.AreEqual(1, e.Alpha.Count);
            Assert.IsTrue(e.Alpha.ContainsKey((Z0 + 1) * Res + X0 + 2));
            Assert.AreEqual(1, e.Grass.Count, "removed grass is an edit too");
        }

        [Test]
        public void Recapture_WithoutStoredRules_IsRefused()
        {
            var e = new CampGroundEdits { Resolution = Res, X0 = X0, Z0 = Z0, Width = W, Height = H };
            Assert.IsFalse(e.Recapture(Window(0.5f), Grass(0)));
        }

        [Test]
        public void Apply_ReproducesTheCapturedLive()
        {
            CampGroundEdits e = Painted(Window(0.5f), Grass(3));
            float[,,] live = Window(0.5f);
            live[1, 2, 0] = 0f;
            live[1, 2, 6] = 0.5f;
            int[][,] liveGrass = Grass(0);
            Assert.IsTrue(e.Recapture(live, liveGrass));

            float[,,] repaint = Window(0.5f);
            int[][,] regrow = Grass(3);
            e.Apply(Res, X0, Z0, repaint, regrow);
            Assert.AreEqual(CampGroundEdits.Hash(live, liveGrass), CampGroundEdits.Hash(repaint, regrow));
        }

        [Test]
        public void Apply_SkipsCellsOutsideTheWindowAndAnotherResolution()
        {
            CampGroundEdits e = Painted(Window(0.5f), Grass(0));
            e.Alpha[0] = new byte[Layers];                       // cell (0, 0): outside the window
            e.Grass[Res * Res - 1] = new byte[Kinds];            // last cell: outside the window
            Assert.AreEqual(0, e.Apply(Res, X0, Z0, Window(0.5f), Grass(0)));
            Assert.AreEqual(0, e.Apply(Res * 2, X0, Z0, Window(0.5f), Grass(0)));
        }

        [Test]
        public void Hash_ChangesWithPaintAndGrass()
        {
            uint a = CampGroundEdits.Hash(Window(0.5f), Grass(0));
            Assert.AreNotEqual(a, CampGroundEdits.Hash(Window(0.2f), Grass(0)));
            Assert.AreNotEqual(a, CampGroundEdits.Hash(Window(0.5f), Grass(1)));
            Assert.AreEqual(a, CampGroundEdits.Hash(Window(0.5f), Grass(0)));
        }

        [Test]
        public void SaveLoad_RoundTripsBaseRulesAndEdits()
        {
            CampGroundEdits e = Painted(Window(0.5f), Grass(1));
            float[,,] live = Window(0.5f);
            live[1, 1, 7] = 1f;
            Assert.IsTrue(e.Recapture(live, Grass(0)));
            e.PaintedHash = 1234u;
            string path = TempFile();
            try
            {
                e.Save(path);
                Assert.IsFalse(File.Exists(path + ".tmp"));
                Assert.IsTrue(CampGroundEdits.TryLoad(out CampGroundEdits back, out string problem, path), problem);
                Assert.AreEqual(1234u, back.PaintedHash);
                Assert.AreEqual(e.Alpha.Count, back.Alpha.Count);
                Assert.AreEqual(e.Grass.Count, back.Grass.Count);
                CollectionAssert.AreEqual(e.Rules, back.Rules);
                CollectionAssert.AreEqual(e.RulesGrass, back.RulesGrass);
                var w = new float[Layers];
                Assert.IsTrue(back.TryGetBase(X0 + 1, Z0 + 1, w));
                Assert.AreEqual(0.9f, w[0], 1f / 255f);
                Assert.IsFalse(back.TryGetBase(X0 + W, Z0, w), "outside the stored window");
            }
            finally { File.Delete(path); }
        }

        [Test]
        public void TryLoad_NoFile_IsNullAndOk()
        {
            Assert.IsTrue(CampGroundEdits.TryLoad(out CampGroundEdits e, out string problem, TempFile()));
            Assert.IsNull(e);
            Assert.IsNull(problem);
        }

        [Test]
        public void TryLoad_BrokenOrOutOfRangeFiles_AreRefused()
        {
            string path = TempFile();
            try
            {
                File.WriteAllBytes(path, new byte[] { (byte)'C', (byte)'G', (byte)'E', (byte)'1', 2, 0, 0, 0, 16 });
                Assert.IsFalse(CampGroundEdits.TryLoad(out CampGroundEdits e, out string problem, path));
                Assert.IsNull(e);
                Assert.IsFalse(string.IsNullOrEmpty(problem));

                var bad = new CampGroundEdits { Resolution = Res, X0 = Res - 1, Z0 = 0, Width = W, Height = H };
                bad.SetBase(Window(0.5f));
                bad.Save(path);
                Assert.IsFalse(CampGroundEdits.TryLoad(out e, out problem, path), "window past the terrain's edge");
            }
            finally { File.Delete(path); }
        }
    }
}
