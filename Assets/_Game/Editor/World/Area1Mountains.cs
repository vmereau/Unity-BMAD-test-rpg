using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Game.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Math = Game.Editor.World.Area1TerrainMath;

namespace Game.Editor.World
{
    /// <summary>
    /// The mountains round Area 1 (spec-area-1-nordic-mountains), worked out by <c>Tools/World/pass_plan.py --export</c> from
    /// <c>mountains.json</c>: the crests its file adds to the valley's walls, in whole steps of the terrain's heights, and the ring of
    /// far peaks. The laid copy of the crest file says what stands in the terrain, so laying a new one takes the old one off exactly
    /// and hand sculpts stay. Contract: <c>Editor/World/CLAUDE.md</c>, Mountains.
    /// </summary>
    public static class Area1Mountains
    {
        private const string TAG = "[Area1Mountains]";
        private const string FOLDER = "docs/World/Areas/area-001/";
        public const string CRESTS = FOLDER + "mountain-crests.bin.gz", LAID = FOLDER + "mountain-crests-laid.bin.gz", PEAKS = FOLDER + "far-peaks.bin.gz";
        private const int CREST_MAGIC = 0x54534352, PEAK_MAGIC = 0x4B414550, STEPS = 32766;
        private const string PEAK_MESH = "Assets/_Game/Art/Terrain/FarPeaks.asset", PEAK_MATERIAL = "Assets/_Game/Art/Terrain/M_FarPeaks.mat", PEAK_ROOT = "FarPeaks";
        private const float SIZE = 1000f, HEIGHT = 600f, MIN_Y = -30f;
        private const float MOVED = 0.5f;                  // metres of crest from which the ground's paint and trees are made anew
        private const int SEED = 7703, MAX_FIRS = 1500;
        private const float TREE_CELL = 7f, TREE_STEEPEST = 41f, TREE_LINE = 150f;
        private static readonly string[] Firs = { "Wood_Fir_L_01", "Wood_Fir_L_02", "Wood_Fir_M_01", "Wood_Fir_S_01" };

        /// <summary>A crest file: steps of height per sample, z first. False when it is missing or not one.</summary>
        public static bool TryRead(string file, out short[,] steps)
        {
            steps = null;
            string path = Area1TerrainSculpt.PathOf(file);
            if (!File.Exists(path)) return false;
            try
            {
                using var reader = new BinaryReader(new GZipStream(File.OpenRead(path), CompressionMode.Decompress));
                if (reader.ReadInt32() != CREST_MAGIC) return false;
                int n = reader.ReadInt32();
                if (n < 2 || n > 4097) return false;
                var read = new short[n, n];
                for (int z = 0; z < n; z++) for (int x = 0; x < n; x++) read[z, x] = reader.ReadInt16();
                steps = read;
                return true;
            }
            catch (Exception e) when (e is IOException || e is InvalidDataException) { return false; }
        }

        /// <summary>False when the file of the crests that stand in the terrain is lost or broken: a terrain run would then build the walls without them, and a
        /// sculpt capture would store them as hand edits. A project without any crest file has none, and that is fine.</summary>
        internal static bool CanAddLaid(int resolution, out string problem)
        {
            problem = null;
            bool there = File.Exists(Area1TerrainSculpt.PathOf(LAID));
            if (!there && !File.Exists(Area1TerrainSculpt.PathOf(CRESTS))) return true;
            if (there && TryRead(LAID, out short[,] steps) && steps.GetLength(0) == resolution) return true;
            problem = $"{LAID} (the mountain crests that stand in the terrain) is missing or can't be read: restore it from git";
            return false;
        }

        /// <summary>Adds the crests that stand in the terrain to a terrain run's heights (metres). Without a laid file there are none (<see cref="CanAddLaid"/>).</summary>
        internal static void AddLaid(float[,] heights)
        {
            if (!File.Exists(Area1TerrainSculpt.PathOf(LAID))) return;
            if (!TryRead(LAID, out short[,] steps) || steps.GetLength(0) != heights.GetLength(0)) { GameLog.Error(TAG, $"{LAID} can't be read: restore it from git, or the walls lose their crests."); return; }
            int n = heights.GetLength(0);
            for (int z = 0; z < n; z++) for (int x = 0; x < n; x++) heights[z, x] += steps[z, x] * (HEIGHT / STEPS);
        }

        [MenuItem("Tools/World/Raise Area 1 Mountain Crests")]
        public static void Raise()
        {
            Terrain valley = Area1Terrain.Valley;
            if (EditorApplication.isPlayingOrWillChangePlaymode || valley == null) { GameLog.Error(TAG, "Need edit mode and StartingTown open; nothing changed."); return; }
            TerrainData data = valley.terrainData;
            int n = data.heightmapResolution;
            if (!TryRead(CRESTS, out short[,] fresh) || fresh.GetLength(0) != n) { GameLog.Error(TAG, $"{CRESTS} is missing or broken (run Tools/World/pass_plan.py --export); nothing changed."); return; }
            bool laid = TryRead(LAID, out short[,] old);
            if (!laid && File.Exists(Area1TerrainSculpt.PathOf(LAID))) { GameLog.Error(TAG, $"{LAID} can't be read: restore it from git; nothing changed."); return; }
            if (laid && old.GetLength(0) != n) { GameLog.Error(TAG, $"{LAID} is not for this terrain; nothing changed."); return; }
            if (!Area1PassGround.TryLoad(out Area1PassGround pass, out string problem)) { GameLog.Error(TAG, $"{problem}; nothing changed."); return; }

            if (!Area1NorthArm.TryLoad(out Area1NorthArm arm, out problem)) { GameLog.Error(TAG, $"{problem}; nothing changed."); return; }

            float[,] heights = data.GetHeights(0, 0, n, n), heightsBefore = (float[,])heights.Clone();
            float[,,] paintBefore = data.GetAlphamaps(0, 0, data.alphamapResolution, data.alphamapResolution);
            TreeInstance[] treesBefore = data.treeInstances;
            int[][,] coverBefore = Cover(data);
            bool captured = Area1TerrainSculpt.TryLoad(out Area1TerrainSculpt sculpt) && Area1TerrainBuilder.HeightHash(heights) == sculpt.BuiltHash;
            int moved = 0;
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    int change = fresh[z, x] - (laid ? old[z, x] : 0);
                    if (change == 0) continue;
                    heights[z, x] = (Mathf.RoundToInt(heights[z, x] * STEPS) + change) / (float)STEPS;
                    moved++;
                }
            // Paint and trees are made anew only where the ground moves now: hand work on the rest of the walls stays, and a second run changes nothing.
            var raise = new short[n, n];
            for (int z = 0; z < n; z++) for (int x = 0; x < n; x++) raise[z, x] = (short)(fresh[z, x] - (laid ? old[z, x] : 0));
            int firs;
            try
            {
                data.SetHeights(0, 0, heights);
                firs = moved == 0 ? 0 : Dress(data, heights, pass, arm, raise);
                // Last: the file must say what stands in the terrain, or the next run adds the same metres twice.
                File.Copy(Area1TerrainSculpt.PathOf(CRESTS), Area1TerrainSculpt.PathOf(LAID), true);
            }
            catch (Exception e)
            {
                data.SetHeights(0, 0, heightsBefore);
                data.SetAlphamaps(0, 0, paintBefore);
                data.SetTreeInstances(treesBefore, false);
                for (int l = 0; l < coverBefore.Length; l++) data.SetDetailLayer(0, 0, l, coverBefore[l]);
                GameLog.Error(TAG, $"{e.Message}; the terrain was put back as it was.");
                return;
            }

            if (captured)
            {
                sculpt.BuiltHash = Area1TerrainBuilder.HeightHash(data.GetHeights(0, 0, n, n));
                sculpt.Save();
            }
            valley.Flush();
            EditorUtility.SetDirty(data);
            EditorSceneManager.MarkSceneDirty(valley.gameObject.scene);
            AssetDatabase.SaveAssets();
            GameLog.Info(TAG, $"Done. {moved} samples moved, {firs} firs on the walls, {data.treeInstanceCount} trees in all{(captured ? "" : "; the terrain already held heights nobody captured")}.");
        }

        /// <summary>Paints and plants the whole of the crests again: a terrain run lays their heights, but the valley's own paint and trees over them.</summary>
        [MenuItem("Tools/World/Dress Area 1 Mountain Crests")]
        public static void DressAll()
        {
            Terrain valley = Area1Terrain.Valley;
            if (EditorApplication.isPlayingOrWillChangePlaymode || valley == null) { GameLog.Error(TAG, "Need edit mode and StartingTown open; nothing changed."); return; }
            TerrainData data = valley.terrainData;
            int n = data.heightmapResolution;
            if (!TryRead(LAID, out short[,] laid) || laid.GetLength(0) != n) { GameLog.Error(TAG, $"{LAID} can't be read; nothing changed."); return; }
            if (!Area1PassGround.TryLoad(out Area1PassGround pass, out string problem)) { GameLog.Error(TAG, $"{problem}; nothing changed."); return; }
            if (!Area1NorthArm.TryLoad(out Area1NorthArm arm, out problem)) { GameLog.Error(TAG, $"{problem}; nothing changed."); return; }
            if (!EditorUtility.DisplayDialog("Dress the mountain crests", "Paint and trees on the raised walls are made anew, and paint, grass and trees along the north arm. Anything painted or planted there by hand is lost.", "Dress", "Cancel")) return;
            int firs = Dress(data, data.GetHeights(0, 0, n, n), pass, arm, laid);
            valley.Flush();
            EditorUtility.SetDirty(data);
            EditorSceneManager.MarkSceneDirty(valley.gameObject.scene);
            AssetDatabase.SaveAssets();
            GameLog.Info(TAG, $"Crests dressed: {firs} firs on the walls, {data.treeInstanceCount} trees in all.");
        }

        private static int Dress(TerrainData data, float[,] heights, Area1PassGround pass, Area1NorthArm arm, short[,] raised)
        {
            Paint(data, heights, p => pass.InValley(p) ? 0f : Mathf.Max(Math.Ramp(Metres(raised, p), MOVED, MOVED + 1.5f), arm.Share(p)), arm);
            Clear(data, arm);
            return Plant(data, heights, p => !pass.InValley(p) && Metres(raised, p) > MOVED, arm);
        }

        private static int[][,] Cover(TerrainData data) =>
            Enumerable.Range(0, data.detailPrototypes.Length).Select(l => data.GetDetailLayer(0, 0, data.detailResolution, data.detailResolution, l)).ToArray();

        // No grass or fern in the north arm's water, nor on its raw banks and ways.
        private static void Clear(TerrainData data, Area1NorthArm arm)
        {
            int res = data.detailResolution;
            int[][,] cover = Cover(data);
            for (int z = 0; z < res; z++)
                for (int x = 0; x < res; x++)
                {
                    var p = new Vector2(((x + 0.5f) / res - 0.5f) * SIZE, ((z + 0.5f) / res - 0.5f) * SIZE);
                    if (!arm.Near(p) || arm.BedDistance(p) > 9f && !(arm.WayDistance(p) < 0.5f) && arm.SlideDistance(p) > 16f) continue;
                    foreach (int[,] layer in cover) layer[z, x] = 0;
                }
            for (int l = 0; l < cover.Length; l++) data.SetDetailLayer(0, 0, l, cover[l]);
        }

        private static float Metres(short[,] steps, Vector2 p)
        {
            int n = steps.GetLength(0);
            int x = Mathf.Clamp(Mathf.RoundToInt((p.x / SIZE + 0.5f) * (n - 1)), 0, n - 1), z = Mathf.Clamp(Mathf.RoundToInt((p.y / SIZE + 0.5f) * (n - 1)), 0, n - 1);
            return Mathf.Abs(steps[z, x]) * (HEIGHT / STEPS);
        }

        private static float Height(float[,] h, Vector2 p)
        {
            int n = h.GetLength(0);
            float fx = Mathf.Clamp((p.x / SIZE + 0.5f) * (n - 1), 0f, n - 1.001f), fz = Mathf.Clamp((p.y / SIZE + 0.5f) * (n - 1), 0f, n - 1.001f);
            int x = (int)fx, z = (int)fz;
            return Mathf.Lerp(Mathf.Lerp(h[z, x], h[z, x + 1], fx - x), Mathf.Lerp(h[z + 1, x], h[z + 1, x + 1], fx - x), fz - z) * HEIGHT + MIN_Y;
        }

        private static float Slope(float[,] h, Vector2 p) =>
            Mathf.Atan(new Vector2(Height(h, p + Vector2.right) - Height(h, p + Vector2.left), Height(h, p + Vector2.up) - Height(h, p + Vector2.down)).magnitude * 0.5f) * Mathf.Rad2Deg;

        private static float Fbm(Vector2 p, float size, float shift) =>
            (Mathf.PerlinNoise(p.x / size + 400f + shift, p.y / size + 400f + shift) * 2f + Mathf.PerlinNoise(p.x / size * 2.3f + 900f + shift, p.y / size * 2.3f + 900f)) / 3f;

        private static void Paint(TerrainData data, float[,] heights, Func<Vector2, float> share, Area1NorthArm arm)
        {
            int res = data.alphamapResolution, layers = data.alphamapLayers;
            float[,,] alpha = data.GetAlphamaps(0, 0, res, res);
            var w = new float[layers];
            for (int z = 0; z < res; z++)
                for (int x = 0; x < res; x++)
                {
                    var p = new Vector2(((x + 0.5f) / res - 0.5f) * SIZE, ((z + 0.5f) / res - 0.5f) * SIZE);
                    float mine = share(p);
                    if (mine <= 0f) continue;
                    float height = Height(heights, p), slope = Slope(heights, p), patch = Fbm(p, 14f, 0f), fine = Fbm(p, 5f, 60f);
                    Array.Clear(w, 0, layers);
                    w[Area1TerrainBuilder.GRASS_LAYER] = 1f;
                    Math.BlendLayer(w, Area1TerrainBuilder.TRODDEN_LAYER, 0.25f + 0.4f * patch);
                    Math.BlendLayer(w, Area1TerrainBuilder.STONY_LAYER, Math.Ramp(fine + slope * 0.008f, 0.62f, 0.9f) * 0.8f);
                    Math.BlendLayer(w, Area1TerrainBuilder.ROCK_LAYER, Mathf.Max(Math.Ramp(slope, 34f, 45f), Math.Ramp(height + patch * 25f, 110f, 160f) * 0.8f));
                    arm.Weigh(p, height, slope, patch, fine, (layer, amount) => Math.BlendLayer(w, layer, amount));
                    float total = w.Sum();
                    for (int l = 0; l < layers; l++) alpha[z, x, l] = Mathf.Lerp(alpha[z, x, l], w[l] / total, mine);
                }
            data.SetAlphamaps(0, 0, alpha);
        }

        // What stood on ground that moved goes; firs climb the ledges up to the tree line, small and few at the top.
        private static int Plant(TerrainData data, float[,] heights, Func<Vector2, bool> moved, Area1NorthArm arm)
        {
            Vector2 At(TreeInstance t) => new Vector2((t.position.x - 0.5f) * SIZE, (t.position.z - 0.5f) * SIZE);
            List<TreeInstance> trees = data.treeInstances.Where(t => !moved(At(t)) && !arm.TreeFree(At(t))).ToList();
            int[] kinds = Firs.Select(f => Array.FindIndex(data.treePrototypes, p => p.prefab != null && p.prefab.name == f)).ToArray();
            if (kinds.Any(k => k < 0)) { GameLog.Warn(TAG, "the valley's terrain lacks a fir; none on the walls"); return 0; }
            var random = new System.Random(SEED);
            float Roll() => (float)random.NextDouble();
            var firs = new List<TreeInstance>();
            for (float cz = -498f; cz < 498f; cz += TREE_CELL)
                for (float cx = -498f; cx < 498f; cx += TREE_CELL)
                {
                    var p = new Vector2(Mathf.Min(cx + Roll() * TREE_CELL, 499f), Mathf.Min(cz + Roll() * TREE_CELL, 499f));
                    float roll = Roll(), kind = Roll(), size = 0.7f + Roll() * 0.5f, spin = Roll() * Mathf.PI * 2f;
                    if (!moved(p) || arm.TreeFree(p)) continue;
                    float height = Height(heights, p), up = Math.Ramp(height, 60f, TREE_LINE);
                    if (height > TREE_LINE || Slope(heights, p) > TREE_STEEPEST || roll > (Fbm(p, 38f, 20f) > 0.5f ? 0.85f : 0.25f) * (1f - 0.8f * up)) continue;
                    int index = kinds[kind < 0.3f - 0.3f * up ? 0 : kind < 0.6f - 0.5f * up ? 1 : kind < 0.85f - 0.4f * up ? 2 : 3];
                    size *= 1f - 0.35f * up;
                    firs.Add(new TreeInstance
                    {
                        position = new Vector3(p.x / SIZE + 0.5f, 0f, p.y / SIZE + 0.5f), prototypeIndex = index, heightScale = size, widthScale = size,
                        rotation = spin, color = Color.white, lightmapColor = Color.white,
                    });
                }
            if (firs.Count > MAX_FIRS) firs = firs.OrderBy(t => (t.position.x * 7919f + t.position.z * 104729f) % 1f).Take(MAX_FIRS).ToList();
            data.SetTreeInstances(trees.Concat(firs).ToArray(), true);
            return firs.Count;
        }

        // ---- the far peaks ---------------------------------------------------------------------------------------------------------

        [MenuItem("Tools/World/Place Area 1 Far Peaks")]
        public static void PlacePeaks()
        {
            Terrain valley = Area1Terrain.Valley;
            if (EditorApplication.isPlayingOrWillChangePlaymode || valley == null) { GameLog.Error(TAG, "Need edit mode and StartingTown open; nothing changed."); return; }
            var material = AssetDatabase.LoadAssetAtPath<Material>(PEAK_MATERIAL);
            string path = Area1TerrainSculpt.PathOf(PEAKS);
            if (material == null || !File.Exists(path)) { GameLog.Error(TAG, $"{(material == null ? PEAK_MATERIAL : PEAKS)} is missing; nothing changed."); return; }
            using var reader = new BinaryReader(new GZipStream(File.OpenRead(path), CompressionMode.Decompress));
            if (reader.ReadInt32() != PEAK_MAGIC) { GameLog.Error(TAG, $"{PEAKS} is not a peaks file; nothing changed."); return; }
            int rings = reader.ReadInt32(), sectors = reader.ReadInt32();
            var points = new Vector3[rings * sectors];
            for (int i = 0; i < points.Length; i++) points[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
            var triangles = new int[(rings - 1) * sectors * 6];
            for (int r = 0, t = 0; r < rings - 1; r++)
                for (int s = 0; s < sectors; s++)
                {
                    int a = r * sectors + s, b = r * sectors + (s + 1) % sectors, c = a + sectors, d = b + sectors;
                    foreach (int v in new[] { a, b, c, b, d, c }) triangles[t++] = v;
                }
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(PEAK_MESH);
            bool made = mesh == null;
            if (made) mesh = new Mesh { name = "FarPeaks" };
            mesh.Clear();
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = points;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (made) AssetDatabase.CreateAsset(mesh, PEAK_MESH); else EditorUtility.SetDirty(mesh);

            GameObject root = valley.gameObject.scene.GetRootGameObjects().FirstOrDefault(o => o.name == PEAK_ROOT);   // switched off too
            if (root == null)
            {
                root = new GameObject(PEAK_ROOT, typeof(MeshFilter), typeof(MeshRenderer), typeof(Unity.AI.Navigation.NavMeshModifier));
                EditorSceneManager.MoveGameObjectToScene(root, valley.gameObject.scene);
            }
            root.GetComponent<MeshFilter>().sharedMesh = mesh;
            var drawn = root.GetComponent<MeshRenderer>();
            (drawn.sharedMaterial, drawn.shadowCastingMode, drawn.receiveShadows) = (material, ShadowCastingMode.Off, false);
            root.GetComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild = true;
            EditorSceneManager.MarkSceneDirty(root.scene);
            AssetDatabase.SaveAssets();
            GameLog.Info(TAG, $"Far peaks: {points.Length} points, {triangles.Length / 3} triangles.");
        }
    }
}
