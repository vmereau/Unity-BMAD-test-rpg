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
    /// The Unity side of <see cref="Area1WoodRules"/>, called by the terrain run only: the regions' tree models as terrain tree
    /// prototypes after the valley's own three, and their undergrowth as terrain details after the camp ground's three grasses.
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
            ("Under_Needles", 0.9f, 1.1f, 0.85f, 1.3f, 1f),
        };

        /// <summary>True when what follows the camp ground's grasses is this class's undergrowth, or nothing.</summary>
        public static bool Owns(IEnumerable<DetailPrototype> extra) =>
            extra.All(p => p.prototype != null && Kinds.Any(k => AssetDatabase.GetAssetPath(p.prototype) == DETAILS + k.name + ".prefab"));

        /// <summary>The undergrowth's prefabs, one per cover, or false naming the missing ones.</summary>
        public static bool TryLoadCovers(out GameObject[] covers, out string problem)
        {
            covers = Kinds.Select(k => AssetDatabase.LoadAssetAtPath<GameObject>(DETAILS + k.name + ".prefab")).ToArray();
            GameObject[] c = covers;
            string[] missing = Kinds.Where((k, i) => c[i] == null || c[i].GetComponent<MeshFilter>() == null).Select(k => DETAILS + k.name + ".prefab (with a mesh on its root)").ToArray();
            problem = missing.Length == 0 ? null : string.Join(", ", missing);
            return missing.Length == 0;
        }

        /// <summary>One region's tree prefabs in the order of its models, or false naming the missing ones.</summary>
        public static bool TryLoad(Area1WoodRules wood, out GameObject[] trees, out string problem)
        {
            string[] models = wood.Models();
            trees = models.Select(m => AssetDatabase.LoadAssetAtPath<GameObject>(TREES + m + ".prefab")).ToArray();
            GameObject[] t = trees;
            string[] missing = models.Where((m, i) => t[i] == null || t[i].GetComponent<LODGroup>() == null).Select(m => TREES + m + ".prefab (with an LOD group)").ToArray();
            problem = missing.Length == 0 ? null : string.Join(", ", missing);
            return missing.Length == 0;
        }

        /// <summary>Planned trees as terrain instances; the prototypes of <paramref name="models"/> follow <paramref name="firstPrototype"/> others.</summary>
        internal static IEnumerable<TreeInstance> Instances(IReadOnlyList<string> models, IEnumerable<Area1WoodRules.Tree> trees, int firstPrototype, float terrainSize)
        {
            Dictionary<string, int> index = models.Select((m, i) => (m, i)).ToDictionary(e => e.m, e => firstPrototype + e.i);
            float half = terrainSize * 0.5f;
            return trees.Select(t => new TreeInstance
            {
                position = new Vector3((t.At.x + half) / terrainSize, 0f, (t.At.y + half) / terrainSize),
                prototypeIndex = index[t.Model],
                heightScale = t.Scale, widthScale = t.Width, rotation = t.Yaw, color = Color.white, lightmapColor = Color.white,
            });
        }

        /// <summary>
        /// Writes the undergrowth after the camp ground's grass, or takes it off the terrain when no region is planted.
        /// The camp ground's own layers are read first and put back as they were. <paramref name="bare"/>: ground nothing grows on
        /// (streams, building pads).
        /// </summary>
        internal static void Plant(Terrain terrain, IReadOnlyList<Area1WoodRules> woods, GameObject[] covers, Func<Vector2, float> roadDistance, Func<Vector2, bool> bare)
        {
            bool none = woods.Count == 0;
            TerrainData data = terrain.terrainData;
            DetailPrototype[] protos = data.detailPrototypes;
            const int own = CampGroundRules.GRASS_KINDS;
            if (protos.Length < own)
            {
                if (!none) GameLog.Error(TAG, "The terrain has no camp ground grass yet, so the forest has no undergrowth: run Tools/World/Paint Area 1 Camp Ground, then this again.");
                return;
            }
            if (none && protos.Length == own) return;
            if (!Owns(protos.Skip(own)))
            {
                GameLog.Error(TAG, "The terrain has detail prototypes that are neither the camp ground's grass nor the forest's: undergrowth left as it is.");
                return;
            }

            int res = data.detailResolution;
            var kept = new int[own][,];
            for (int k = 0; k < own; k++) kept[k] = data.GetDetailLayer(0, 0, res, res, k);

            IEnumerable<DetailPrototype> extra = none ? Enumerable.Empty<DetailPrototype>() : Kinds.Select((k, i) => new DetailPrototype
            {
                prototype = covers[i], usePrototypeMesh = true, useInstancing = true, renderMode = DetailRenderMode.VertexLit,
                minHeight = k.minHeight, maxHeight = k.maxHeight, minWidth = k.minWidth, maxWidth = k.maxWidth,
                noiseSpread = 1.5f, alignToGround = k.align, positionJitter = 1f,
            });
            data.detailPrototypes = protos.Take(own).Concat(extra).ToArray();
            for (int k = 0; k < own; k++) data.SetDetailLayer(0, 0, k, kept[k]);
            if (none) return;

            Vector3 origin = terrain.transform.position;
            float cell = data.size.x / res;
            int Cell(float v, float from) => Mathf.Clamp(Mathf.FloorToInt((v - from) / cell), 0, res - 1);
            const int kinds = (int)Cover.Count;
            var full = new int[kinds][,];   // outside the regions: nothing, whatever an earlier run held
            for (int k = 0; k < kinds; k++) full[k] = new int[res, res];
            var counts = new int[kinds];
            foreach (Area1WoodRules wood in woods)
                for (int z = Cell(wood.Min.y, origin.z); z <= Cell(wood.Max.y, origin.z); z++)
                    for (int x = Cell(wood.Min.x, origin.x); x <= Cell(wood.Max.x, origin.x); x++)
                    {
                        var p = new Vector2(origin.x + (x + 0.5f) * cell, origin.z + (z + 0.5f) * cell);
                        float share = Area1WoodRegions.Share(woods, wood, p);
                        if (share <= 0f || bare(p)) continue;
                        float floor = Area1WoodRegions.FloorShare(woods, wood, p);
                        float u = (p.x - origin.x) / data.size.x, v = (p.y - origin.z) / data.size.z;
                        float height = data.GetInterpolatedHeight(u, v) + origin.y, slope = data.GetSteepness(u, v), road = roadDistance(p);
                        for (int k = 0; k < kinds; k++)
                        {
                            bool flat = (Cover)k == Cover.Litter || (Cover)k == Cover.Needles || (Cover)k == Cover.Moss;
                            int n = wood.Undergrowth((Cover)k, p, height, slope, road, z * res + x, flat ? floor : share);
                            full[k][z, x] += n;
                            counts[k] += n;
                        }
                    }
            for (int k = 0; k < kinds; k++) data.SetDetailLayer(0, 0, own + k, full[k]);
            GameLog.Info(TAG, "Undergrowth: " + string.Join(", ", counts.Select((n, i) => $"{n} {(Cover)i}")) + ".");
        }
    }
}
