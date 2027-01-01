using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Math = Game.Editor.World.Area1TerrainMath;

namespace Game.Editor.World
{
    /// <summary>
    /// The river's way out, north through the valley's wall, and the landslide that closes it (spec-area-1-design-north-arm), as
    /// <c>north-arm.json</c> has them. The ground itself comes with the mountain crests (<c>north_arm_plan.py</c>, laid by
    /// <see cref="Area1Mountains"/>); this says what is painted there and where nothing grows.
    /// </summary>
    public sealed class Area1NorthArm
    {
        public const string FILE = "docs/World/Areas/area-001/north-arm.json";
        public const float WATER = -2f;                     // the valley's water level
        private const float WALL_Z = 372f, WALL_EASE = 14f; // from here on the arm runs through the mountain; metres over which the banks' paint gives way to the slide's
        private const float BANK = 16f;                     // metres past the bed: the raw banks
        private const float BED_TREES = 4f, GAP_TREES = 12f, SLIDE_TREES = 14f, WAY_TREES = 1f;   // kept free of trees: the steep banks above take none anyway
        private const float SLIDE = 20f, SCAR = 12f;

        public Vector2[] Arm { get; private set; }
        public Vector2[] Crest { get; private set; }
        public Vector2[] Bench { get; private set; }
        public Vector2[][] Landings { get; private set; }
        public Vector2 BridgeFrom { get; private set; }
        public Vector2 BridgeTo { get; private set; }
        public float BridgeY { get; private set; }
        public float BridgeThick { get; private set; }
        private float[] _half;
        private float _benchHalf, _landingHalf, _scarHalf;
        private Vector2[] _scar;
        private Vector2 _min, _max;

        public static bool TryLoad(out Area1NorthArm arm, out string problem)
        {
            arm = null;
            try
            {
                arm = Read(JObject.Parse(File.ReadAllText(Area1TerrainSculpt.PathOf(FILE))));
                problem = null;
                return true;
            }
            catch (Exception e) when (e is IOException || e is FormatException || e is Newtonsoft.Json.JsonException || e is ArgumentException || e is InvalidCastException
                                      || e is InvalidOperationException || e is NullReferenceException)
            {
                problem = $"{FILE} can't be read ({e.Message})";
                return false;
            }
        }

        private static Area1NorthArm Read(JObject data)
        {
            Vector2 At(JToken p) => new Vector2((float)p[0], (float)p[1]);
            Vector2[] Line(JToken points) => points.Select(At).ToArray();
            JToken slide = data["slide"], landings = data["landings"], bridge = data["bridge"];
            var arm = new Area1NorthArm
            {
                Arm = Line(data["arm"]["points"]), _half = data["arm"]["points"].Select(p => (float)p[2]).ToArray(),
                Crest = Line(slide["crest"]), Bench = Line(slide["bench"]["points"]), _benchHalf = (float)slide["bench"]["half"],
                _scar = Line(slide["scar"]["at"]), _scarHalf = (float)slide["scar"]["half"],
                Landings = landings["lines"].Select(Line).ToArray(), _landingHalf = (float)landings["half"],
                BridgeFrom = At(bridge["from"]), BridgeTo = At(bridge["to"]), BridgeY = (float)bridge["y"], BridgeThick = (float)bridge["thick"],
            };
            IEnumerable<Vector2> all = arm.Arm.Concat(arm.Crest).Concat(arm.Bench).Concat(arm._scar).Concat(arm.Landings.SelectMany(l => l));
            arm._min = new Vector2(all.Min(p => p.x), all.Min(p => p.y)) - Vector2.one * 45f;
            arm._max = new Vector2(all.Max(p => p.x), all.Max(p => p.y)) + Vector2.one * 45f;
            return arm;
        }

        /// <summary>False for ground the arm has nothing to do with.</summary>
        public bool Near(Vector2 p) => p.x > _min.x && p.x < _max.x && p.y > _min.y && p.y < _max.y;

        /// <summary>Metres past the edge of the bed, negative in it.</summary>
        public float BedDistance(Vector2 p)
        {
            float best = float.PositiveInfinity;
            for (int i = 1; i < Arm.Length; i++)
            {
                Vector2 a = Arm[i - 1], ab = Arm[i] - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t) - Mathf.Lerp(_half[i - 1], _half[i], t));
            }
            return best;
        }

        /// <summary>Metres past the edge of the nearest way on foot: a landing out of the water, or the rough way over the rubble.</summary>
        public float WayDistance(Vector2 p) =>
            Mathf.Min(Math.PolylineDistance(p, Bench, out _) - _benchHalf, Landings.Min(l => Math.PolylineDistance(p, l, out _)) - _landingHalf);

        public float SlideDistance(Vector2 p) => Math.PolylineDistance(p, Crest, out _);

        private float ScarDistance(Vector2 p) => _scar.Min(s => Vector2.Distance(p, s)) - _scarHalf;

        /// <summary>True where no tree may stand: in the water and at its edge, on the ways, on the landslide.</summary>
        public bool TreeFree(Vector2 p) => Near(p)
            && (BedDistance(p) < Mathf.Lerp(BED_TREES, GAP_TREES, Mathf.Clamp01((p.y - WALL_Z) / 20f)) || WayDistance(p) < WAY_TREES || SlideDistance(p) < SLIDE_TREES);

        /// <summary>How much of the ground here is the arm's to paint, moved or not.</summary>
        public float Share(Vector2 p) => Near(p) ? 1f - Math.Ramp(WayDistance(p), 0f, 1.5f) : 0f;

        /// <summary>The arm's paint at one spot, over what lies there: raw banks, a wet stony bed, broken rock on the slide, trodden ways.</summary>
        public void Weigh(Vector2 p, float height, float slope, float patch, float fine, Action<int, float> blend)
        {
            if (!Near(p)) return;
            float bed = BedDistance(p), slide = SlideDistance(p), way = WayDistance(p), scar = ScarDistance(p);
            if (bed < BANK && p.y < WALL_Z + WALL_EASE)
            {
                // A young cut through the wood's soil: earth and stones where it is not too steep, rock where it is.
                float raw = (1f - Math.Ramp(bed + patch * 4f, 9f, BANK)) * (1f - Math.Ramp(p.y + patch * 6f, WALL_Z - 6f, WALL_Z + WALL_EASE));
                blend(Area1TerrainBuilder.MUD_LAYER, raw * 0.75f);
                blend(Area1TerrainBuilder.STONY_LAYER, raw * Math.Ramp(fine, 0.42f, 0.62f) * 0.8f);
                blend(Area1TerrainBuilder.ROCK_LAYER, raw * Math.Ramp(slope, 44f, 54f) * Math.Ramp(patch, 0.3f, 0.6f) * 0.85f);
            }
            if (scar < SCAR) blend(Area1TerrainBuilder.ROCK_LAYER, 1f - Math.Ramp(scar, 0f, SCAR));
            if (slide < SLIDE)
            {
                float raw = 1f - Math.Ramp(slide, 14f, SLIDE);
                blend(Area1TerrainBuilder.MUD_LAYER, raw * 0.9f);
                blend(Area1TerrainBuilder.STONY_LAYER, raw * (0.45f + 0.5f * Math.Ramp(fine, 0.42f, 0.6f)));
            }
            if (way < 1.5f)
            {
                float worn = 1f - Math.Ramp(way + (fine - 0.5f) * 1.5f, 0f, 1.5f);
                blend(Area1TerrainBuilder.STONY_LAYER, worn * 0.85f);
                blend(Area1TerrainBuilder.TRODDEN_LAYER, worn * (0.35f + 0.4f * patch));
            }
            // The water's edge and what lies under it.
            if (bed < BANK && height < WATER + 1.5f)
            {
                blend(Area1TerrainBuilder.WET_LAYER, (1f - Math.Ramp(height + fine, WATER + 0.6f, WATER + 1.5f)) * 0.8f);
                blend(Area1TerrainBuilder.STONY_LAYER, (1f - Math.Ramp(height, WATER - 2f, WATER)) * 0.7f);
            }
        }
    }
}
