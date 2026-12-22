using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The designed forest's regions side by side (<see cref="Area1WoodRules"/> is one of them): how much of a place each one
    /// has, which of the valley's own trees still stand there, and their trees planned one region after the other. Pure.
    /// </summary>
    public static class Area1WoodRegions
    {
        /// <summary>The regions whose models are all there: the others keep the valley's trees, paint and grass.</summary>
        public static Area1WoodRules[] Planted(Area1WildsRules wilds) => wilds == null ? Array.Empty<Area1WoodRules>() : wilds.Woods.Where(w => w.Planted).ToArray();

        /// <summary>The part of the ground that is <paramref name="of"/>'s. Where outlines overlap the parts are scaled, so they never pass 1.</summary>
        public static float Share(IReadOnlyList<Area1WoodRules> woods, Area1WoodRules of, Vector2 p) => Part(woods, of, p, false);

        public static float TreeShare(IReadOnlyList<Area1WoodRules> woods, Area1WoodRules of, Vector2 p) => Part(woods, of, p, true);

        /// <summary>
        /// <see cref="Share"/> for what lies flat on the ground (litter, needles, moss): nothing in the outer part of a border with
        /// the valley, where the ground is still painted green and each patch would show as a dot from far off. A border between
        /// two regions keeps its cover.
        /// </summary>
        public static float FloorShare(IReadOnlyList<Area1WoodRules> woods, Area1WoodRules of, Vector2 p)
        {
            float mine = Share(woods, of, p);
            if (mine <= 0f) return 0f;
            float all = 0f;
            for (int i = 0; i < woods.Count; i++) all += Share(woods, woods[i], p);
            return mine * Area1TerrainMath.Ramp(all, 0.5f, 0.9f);
        }

        private static float Part(IReadOnlyList<Area1WoodRules> woods, Area1WoodRules of, Vector2 p, bool trees)
        {
            float mine = trees ? of.TreeShare(p) : of.Share(p);
            if (mine <= 0f) return 0f;
            float sum = mine;
            for (int i = 0; i < woods.Count; i++)
                if (woods[i] != of) sum += trees ? woods[i].TreeShare(p) : woods[i].Share(p);
            return sum > 1f ? mine / sum : mine;
        }

        /// <summary>The regions' ground paint added up, so a border between two of them is as covered as their middles.</summary>
        public static (float trodden, float mud, float wet, float rock) Paint(IReadOnlyList<Area1WoodRules> woods, Vector2 p, float slope, float roadDistance)
        {
            (float trodden, float mud, float wet, float rock) all = default;
            for (int i = 0; i < woods.Count; i++)
            {
                float part = Share(woods, woods[i], p);
                if (part <= 0f) continue;
                (float trodden, float mud, float wet, float rock) = woods[i].Paint(p, slope, roadDistance, part);
                all = (all.trodden + trodden, all.mud + mud, Mathf.Max(all.wet, wet), all.rock + rock);
            }
            return all;
        }

        /// <summary><see cref="Area1WoodRules.Wall"/> of every region, added up.</summary>
        public static (float soil, float stony) Wall(IReadOnlyList<Area1WoodRules> woods, Vector2 p, float height, float slope)
        {
            (float soil, float stony) all = default;
            for (int i = 0; i < woods.Count; i++)
            {
                float part = Share(woods, woods[i], p);
                if (part <= 0f) continue;
                (float soil, float stony) = woods[i].Wall(p, height, slope, part);
                all = (all.soil + soil, all.stony + stony);
            }
            return all;
        }

        /// <summary>
        /// True where one of the valley's own trees still stands: never inside a region, thinning out over its soft border, and
        /// there too never in a clearing, a lane, a path or a rut of the region.
        /// </summary>
        public static bool KeepsValleyTree(IReadOnlyList<Area1WoodRules> woods, Vector2 p)
        {
            float taken = 0f;
            for (int i = 0; i < woods.Count; i++)
            {
                float share = woods[i].TreeShare(p);
                if (share > 0f && woods[i].FellsValleyTree(p)) return false;
                taken += share;
            }
            return taken <= 0f || Area1WoodRules.Hash(p) >= taken;
        }

        /// <summary>
        /// Every region's trees, in the order of the list; each region stands round the trees of the ones before it.
        /// <paramref name="valley"/> are all the trees the valley would grow, those inside the regions included.
        /// </summary>
        public static List<(Area1WoodRules region, List<Area1WoodRules.Tree> trees)> Plan(IReadOnlyList<Area1WoodRules> woods, Func<Vector2, float> ground, Func<Vector2, float> slope,
            Func<Vector2, bool> allowed, Func<Vector2, float, bool> ledge, IReadOnlyCollection<Vector2> valley, List<string> warnings)
        {
            var all = new List<(Area1WoodRules, List<Area1WoodRules.Tree>)>();
            List<Vector2> standing = valley.Where(t => KeepsValleyTree(woods, t)).ToList();
            foreach (Area1WoodRules w in woods)
            {
                List<Area1WoodRules.Tree> trees = w.Plan(ground, slope, allowed, standing, valley.Where(t => !w.InAccepted(t)), ledge, p => TreeShare(woods, w, p), warnings);
                standing.AddRange(trees.Select(t => t.At));
                all.Add((w, trees));
            }
            return all;
        }
    }
}
