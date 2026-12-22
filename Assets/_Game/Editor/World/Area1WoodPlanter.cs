using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEditor;
using UnityEngine;
using Cover = Game.Editor.World.Area1WoodRules.Cover;

namespace Game.Editor.World
{
    /// <summary>
    /// The Unity side of <see cref="Area1WoodRules"/>, called by the terrain run only: the patch's tree models as terrain tree
    /// prototypes after the valley's own three, and its undergrowth as terrain details after the camp ground's three grasses.
    /// The models are prefab variants of pack trees with this project's materials (<see cref="TREES"/>); details have no
    /// collider and no part in the NavMesh.
    /// </summary>
    public static class Area1WoodPlanter
    {
        private const string TAG = "[WoodPlanter]";
        public const string TREES = "Assets/_Game/Art/Environment/Wilds/Trees/";
        public const string DETAILS = "Assets/_Game/Art/Environment/Wilds/Undergrowth/";

        /// <summary>One detail prefab per cover, in the order of <see cref="Cover"/>, with its size range.</summary>
        private static readonly (string name, float minHeight, float maxHeight, float minWidth, float maxWidth, float align)[] Kinds =
        {
            ("Under_LeafLitter", 0.9f, 1.1f, 0.85f, 1.3f, 1f),
            ("Under_Moss", 0.9f, 1.1f, 0.7f, 1.4f, 1f),
            ("Under_Straw", 0.75f, 1.2f, 0.85f, 1.25f, 0.2f),
            ("Under_FernGreen", 0.8f, 1.35f, 0.8f, 1.35f, 0.4f),
            ("Under_FernBrown", 0.7f, 1.2f, 0.8f, 1.35f, 0.4f),
        };

        /// <summary>True when what follows the camp ground's grasses is this class's undergrowth, or nothing.</summary>
        public static bool Owns(IEnumerable<DetailPrototype> extra) =>
            extra.All(p => p.prototype != null && Kinds.Any(k => AssetDatabase.GetAssetPath(p.prototype) == DETAILS + k.name + ".prefab"));

        /// <summary>The prefabs of every model and cover, or false naming the missing ones.</summary>
        public static bool TryLoad(Area1WoodRules wood, out GameObject[] trees, out GameObject[] covers, out string problem)
        {
            string[] models = wood.Models();
            trees = models.Select(m => AssetDatabase.LoadAssetAtPath<GameObject>(TREES + m + ".prefab")).ToArray();
            covers = Kinds.Select(k => AssetDatabase.LoadAssetAtPath<GameObject>(DETAILS + k.name + ".prefab")).ToArray();
            GameObject[] t = trees, c = covers;
            string[] missing = models.Where((m, i) => t[i] == null || t[i].GetComponent<LODGroup>() == null).Select(m => TREES + m + ".prefab (with an LOD group)")
                .Concat(Kinds.Where((k, i) => c[i] == null || c[i].GetComponent<MeshFilter>() == null).Select(k => DETAILS + k.name + ".prefab (with a mesh on its root)")).ToArray();
            problem = missing.Length == 0 ? null : string.Join(", ", missing);
            return missing.Length == 0;
        }

        /// <summary>The patch's trees as terrain instances; their prototypes follow <paramref name="firstPrototype"/> others.</summary>
        internal static IEnumerable<TreeInstance> Instances(Area1WoodRules wood, IEnumerable<Area1WoodRules.Tree> trees, int firstPrototype, float terrainSize)
        {
            string[] models = wood.Models();
            float half = terrainSize * 0.5f;
            return trees.Select(t => new TreeInstance
            {
                position = new Vector3((t.At.x + half) / terrainSize, 0f, (t.At.y + half) / terrainSize),
                prototypeIndex = firstPrototype + Array.IndexOf(models, t.Model),
                heightScale = t.Scale, widthScale = t.Width, rotation = t.Yaw, color = Color.white, lightmapColor = Color.white,
            });
        }

        /// <summary>
        /// Writes the undergrowth after the camp ground's grass, or takes it off the terrain when <paramref name="wood"/> is null.
        /// The camp ground's own layers are read first and put back as they were.
        /// </summary>
        internal static void Plant(Terrain terrain, Area1WoodRules wood, GameObject[] covers, Func<Vector2, float> roadDistance)
        {
            TerrainData data = terrain.terrainData;
            DetailPrototype[] protos = data.detailPrototypes;
            const int own = CampGroundRules.GRASS_KINDS;
            if (protos.Length < own)
            {
                if (wood != null) GameLog.Error(TAG, "The terrain has no camp ground grass yet, so the forest patch has no undergrowth: run Tools/World/Paint Area 1 Camp Ground, then this again.");
                return;
            }
            if (wood == null && protos.Length == own) return;
            if (!Owns(protos.Skip(own)))
            {
                GameLog.Error(TAG, "The terrain has detail prototypes that are neither the camp ground's grass nor the forest patch's: undergrowth left as it is.");
                return;
            }

            int res = data.detailResolution;
            var kept = new int[own][,];
            for (int k = 0; k < own; k++) kept[k] = data.GetDetailLayer(0, 0, res, res, k);

            IEnumerable<DetailPrototype> extra = wood == null ? Enumerable.Empty<DetailPrototype>() : Kinds.Select((k, i) => new DetailPrototype
            {
                prototype = covers[i], usePrototypeMesh = true, useInstancing = true, renderMode = DetailRenderMode.VertexLit,
                minHeight = k.minHeight, maxHeight = k.maxHeight, minWidth = k.minWidth, maxWidth = k.maxWidth,
                noiseSpread = 1.5f, alignToGround = k.align, positionJitter = 1f,
            });
            data.detailPrototypes = protos.Take(own).Concat(extra).ToArray();
            for (int k = 0; k < own; k++) data.SetDetailLayer(0, 0, k, kept[k]);
            if (wood == null) return;

            Vector3 origin = terrain.transform.position;
            float cell = data.size.x / res;
            int x0 = Mathf.Clamp(Mathf.FloorToInt((wood.Min.x - origin.x) / cell), 0, res - 1), x1 = Mathf.Clamp(Mathf.CeilToInt((wood.Max.x - origin.x) / cell), 0, res - 1);
            int z0 = Mathf.Clamp(Mathf.FloorToInt((wood.Min.y - origin.z) / cell), 0, res - 1), z1 = Mathf.Clamp(Mathf.CeilToInt((wood.Max.y - origin.z) / cell), 0, res - 1);
            var counts = new int[(int)Cover.Count];
            for (int k = 0; k < (int)Cover.Count; k++)
            {
                var full = new int[res, res];   // outside the patch: nothing, whatever an earlier patch held
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                    {
                        var p = new Vector2(origin.x + (x + 0.5f) * cell, origin.z + (z + 0.5f) * cell);
                        if (!wood.InPatch(p)) continue;
                        float u = (p.x - origin.x) / data.size.x, v = (p.y - origin.z) / data.size.z;
                        full[z, x] = wood.Undergrowth((Cover)k, p, data.GetInterpolatedHeight(u, v) + origin.y, data.GetSteepness(u, v), roadDistance(p), z * res + x);
                        counts[k] += full[z, x];
                    }
                data.SetDetailLayer(0, 0, own + k, full);
            }
            GameLog.Info(TAG, "Undergrowth: " + string.Join(", ", counts.Select((n, i) => $"{n} {(Cover)i}")) + ".");
        }
    }
}
