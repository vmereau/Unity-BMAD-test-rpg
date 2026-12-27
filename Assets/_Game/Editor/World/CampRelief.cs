using System.Collections.Generic;
using System.IO;
using Game.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The ground shapes that tell the camp's districts apart, from <see cref="FILE"/>, dug into the live valley terrain.
    /// The heights are absolute (see <see cref="Shape"/>), so a second run changes nothing. A shape made smaller, moved or removed leaves its old
    /// ground as dug: add a rect that fills it at yard height. The result is kept by the terrain sculpt (capture it
    /// after the dig): no terrain build is needed, and one keeps the shapes. The timber that covers the edges is the
    /// Groundworks prefab, whose model script reads the same file (<see cref="GroundworksBuilder"/>).
    /// </summary>
    public static class CampRelief
    {
        private const string TAG = "[CampRelief]";
        public const string FILE = "docs/World/Areas/area-001/camp-relief.json";
        // A shape lower than this would come near the water (y -2); one higher is a slip of the hand.
        private const float LOWEST = -1.5f, HIGHEST = 12f;
        private const float SAME = 0.02f;   // stored heights are 16-bit: about two centimetres

        public enum Kind { Rect, Mound, Hollow, Lane }
        private static readonly Dictionary<string, Kind> Kinds = new Dictionary<string, Kind>
        {
            ["rect"] = Kind.Rect, ["mound"] = Kind.Mound, ["hollow"] = Kind.Hollow, ["lane"] = Kind.Lane,
        };

        /// <summary>
        /// One ground shape in world x, z. A <b>rect</b> sets every sample inside it. The others end in a slope that meets
        /// the ground at the height <see cref="Rim"/>, and only ever raise it (a <b>mound</b>: a rectangle with sloping
        /// sides) or lower it (a <b>hollow</b>: a round bowl; a <b>lane</b>: a sunk way whose points each have a height),
        /// so they join uneven ground without a step.
        /// </summary>
        public struct Shape
        {
            public string Id, District;
            public Kind Kind;
            /// <summary>Rect and mound: the flat part. Hollow and lane: everything the shape can reach.</summary>
            public Vector2 Min, Max;
            public float Y, Rim, Slope;
            public Vector2 Centre, Stretch;     // hollow
            public float Radius;                // hollow: its flat bottom; lane: half its flat width
            public Vector3[] Points;            // lane: x, height, z

            /// <summary>The height this shape gives a sample that stands at <paramref name="ground"/>. False when it does not reach there.</summary>
            public bool TryHeight(float x, float z, float ground, out float height)
            {
                height = ground;
                float away, floor = Y;
                switch (Kind)
                {
                    case Kind.Rect:
                        height = Y;
                        return x >= Min.x && x <= Max.x && z >= Min.y && z <= Max.y;
                    case Kind.Mound:
                        away = new Vector2(Mathf.Max(Min.x - x, 0f, x - Max.x), Mathf.Max(Min.y - z, 0f, z - Max.y)).magnitude;
                        break;
                    case Kind.Hollow:
                        away = new Vector2((x - Centre.x) / Stretch.x, (z - Centre.y) / Stretch.y).magnitude - Radius;
                        break;
                    default:
                        away = AwayFromLane(x, z, out floor) - Radius;
                        break;
                }
                if (away >= Slope) return false;
                float t = Mathf.Clamp01(away / Slope);
                if (Kind == Kind.Hollow) t = t * t * (3f - 2f * t);
                float target = Mathf.Lerp(floor, Rim, t);
                height = Kind == Kind.Mound ? Mathf.Max(ground, target) : Mathf.Min(ground, target);
                return true;
            }

            private float AwayFromLane(float x, float z, out float floor)
            {
                float best = float.MaxValue;
                floor = Y;
                for (int i = 0; i + 1 < Points.Length; i++)
                {
                    Vector2 a = new Vector2(Points[i].x, Points[i].z), along = new Vector2(Points[i + 1].x, Points[i + 1].z) - a;
                    float t = Mathf.Clamp01(Vector2.Dot(new Vector2(x, z) - a, along) / Mathf.Max(along.sqrMagnitude, 1e-6f));
                    float away = Vector2.Distance(new Vector2(x, z), a + along * t);
                    if (away >= best) continue;
                    best = away;
                    floor = Mathf.Lerp(Points[i].y, Points[i + 1].y, t);
                }
                return best;
            }
        }

        /// <summary>Reads the shapes. False, with the shape and the field that are wrong, when the text can't be used.</summary>
        public static bool TryParse(string json, out List<Shape> shapes, out string problem)
        {
            shapes = null;
            JObject root;
            try { root = JObject.Parse(json); }
            catch (JsonException e) { problem = $"not valid JSON ({e.Message})"; return false; }
            if (!(root["shapes"] is JArray list) || list.Count == 0) { problem = "no list 'shapes'"; return false; }

            var read = new List<Shape>();
            var ids = new HashSet<string>();
            foreach (JToken token in list)
            {
                var item = token as JObject;
                string id = Text(item, "id");
                if (id == null) { problem = $"shape {read.Count + 1} has no 'id'"; return false; }
                if (!ids.Add(id)) { problem = $"two shapes have the id '{id}'"; return false; }
                string district = Text(item, "district");
                if (district == null) { problem = $"shape '{id}': no 'district'"; return false; }
                string named = Text(item, "kind");
                if (named == null || !Kinds.TryGetValue(named, out Kind kind)) { problem = $"shape '{id}': 'kind' must be one of {string.Join(", ", Kinds.Keys)}"; return false; }
                var shape = new Shape { Id = id, District = district, Kind = kind, Stretch = Vector2.one };
                problem = kind == Kind.Lane ? ReadLane(item, ref shape) : kind == Kind.Hollow ? ReadHollow(item, ref shape) : ReadBox(item, ref shape);
                if (problem == null && kind != Kind.Rect) problem = ReadSlope(item, ref shape);
                if (problem != null) { problem = $"shape '{id}': {problem}"; return false; }
                read.Add(shape);
            }
            shapes = read;
            problem = null;
            return true;
        }

        private static string ReadBox(JObject item, ref Shape shape)
        {
            if (!TrySpan(item["x"], out Vector2 x)) return "'x' must be [min, max]";
            if (!TrySpan(item["z"], out Vector2 z)) return "'z' must be [min, max]";
            shape.Min = new Vector2(x.x, z.x);
            shape.Max = new Vector2(x.y, z.y);
            return TryHeight(item["y"], out shape.Y) ? null : $"'y' must be a height from {LOWEST} to {HIGHEST}";
        }

        private static string ReadHollow(JObject item, ref Shape shape)
        {
            if (!TryPair(item["centre"], out shape.Centre)) return "'centre' must be [x, z]";
            if (!TryPositive(item["radius"], out shape.Radius)) return "'radius' must be over 0";
            if (item["stretch"] != null && (!TryPair(item["stretch"], out shape.Stretch) || shape.Stretch.x <= 0f || shape.Stretch.y <= 0f)) return "'stretch' must be two numbers over 0";
            return TryHeight(item["y"], out shape.Y) ? null : $"'y' must be a height from {LOWEST} to {HIGHEST}";
        }

        private static string ReadLane(JObject item, ref Shape shape)
        {
            if (!(item["points"] is JArray points) || points.Count < 2) return "'points' must be a list of at least two [x, z, height]";
            shape.Points = new Vector3[points.Count];
            for (int i = 0; i < points.Count; i++)
            {
                if (!(points[i] is JArray { Count: 3 } point) || !GuardPostBuilder.AllNumbers(point) || !TryHeight(point[2], out float y)) return $"'points' {i + 1} must be [x, z, height from {LOWEST} to {HIGHEST}]";
                shape.Points[i] = new Vector3((float)point[0], y, (float)point[1]);
            }
            if (!TryPositive(item["width"], out float width)) return "'width' must be over 0";
            shape.Radius = width * 0.5f;
            return null;
        }

        /// <summary>The slope all kinds but the rect end in, and what the round and the long one can reach.</summary>
        private static string ReadSlope(JObject item, ref Shape shape)
        {
            if (!TryPositive(item["slope"], out shape.Slope)) return "'slope' must be over 0";
            if (!TryHeight(item["rim"], out shape.Rim)) return $"'rim' must be a height from {LOWEST} to {HIGHEST}";
            float reach = shape.Radius + shape.Slope;
            if (shape.Kind == Kind.Hollow)
            {
                shape.Min = shape.Centre - shape.Stretch * reach;
                shape.Max = shape.Centre + shape.Stretch * reach;
            }
            if (shape.Kind != Kind.Lane) return null;
            shape.Min = Vector2.positiveInfinity;
            shape.Max = Vector2.negativeInfinity;
            foreach (Vector3 point in shape.Points)
            {
                shape.Min = Vector2.Min(shape.Min, new Vector2(point.x - reach, point.z - reach));
                shape.Max = Vector2.Max(shape.Max, new Vector2(point.x + reach, point.z + reach));
            }
            return null;
        }

        private static bool TryHeight(JToken token, out float y)
        {
            y = GuardPostBuilder.IsNumber(token) ? (float)token : float.NaN;
            return y >= LOWEST && y <= HIGHEST;
        }

        private static bool TryPositive(JToken token, out float value)
        {
            value = GuardPostBuilder.IsNumber(token) ? (float)token : 0f;
            return value > 0f;
        }

        private static bool TryPair(JToken token, out Vector2 pair)
        {
            pair = default;
            if (!(token is JArray { Count: 2 } two) || !GuardPostBuilder.AllNumbers(two)) return false;
            pair = new Vector2((float)two[0], (float)two[1]);
            return true;
        }

        private static string Text(JObject item, string field)
        {
            JToken token = item?[field];
            return token != null && token.Type == JTokenType.String && !string.IsNullOrWhiteSpace((string)token) ? (string)token : null;
        }

        private static bool TrySpan(JToken token, out Vector2 span)
        {
            span = default;
            if (!(token is JArray pair) || pair.Count != 2 || !GuardPostBuilder.AllNumbers(pair)) return false;
            span = new Vector2((float)pair[0], (float)pair[1]);
            return span.x < span.y;
        }

        /// <summary>
        /// Sets the samples of <paramref name="heights"/> (normalised, [z, x]) that the shapes hold; a later shape wins.
        /// A sample already within <see cref="SAME"/> of its height, and every other sample, keeps its exact value. Returns how many changed.
        /// </summary>
        public static int Apply(float[,] heights, IReadOnlyList<Shape> shapes, Vector3 corner, Vector3 size)
        {
            int rows = heights.GetLength(0), columns = heights.GetLength(1), changed = 0;
            float stepX = size.x / (columns - 1), stepZ = size.z / (rows - 1);
            var wanted = new Dictionary<(int z, int x), float>();
            foreach (Shape shape in shapes)
                foreach ((int z, int x) in Around(shape, rows, columns, corner, stepX, stepZ))
                {
                    float ground = wanted.TryGetValue((z, x), out float set) ? set : heights[z, x] * size.y + corner.y;
                    if (shape.TryHeight(corner.x + x * stepX, corner.z + z * stepZ, ground, out float y)) wanted[(z, x)] = y;
                }
            foreach (KeyValuePair<(int z, int x), float> sample in wanted)
            {
                float old = heights[sample.Key.z, sample.Key.x] * size.y + corner.y;
                if (Mathf.Abs(old - sample.Value) < SAME) continue;
                heights[sample.Key.z, sample.Key.x] = (sample.Value - corner.y) / size.y;
                changed++;
            }
            return changed;
        }

        /// <summary>The first shape that holds no terrain sample (between two samples, or off the terrain), or null. It would dig nothing.</summary>
        public static string Empty(IReadOnlyList<Shape> shapes, int resolution, Vector3 corner, Vector3 size)
        {
            float stepX = size.x / (resolution - 1), stepZ = size.z / (resolution - 1);
            foreach (Shape shape in shapes)
            {
                bool any = false;
                foreach ((int z, int x) in Around(shape, resolution, resolution, corner, stepX, stepZ))
                    any |= shape.TryHeight(corner.x + x * stepX, corner.z + z * stepZ, 0f, out _);
                if (!any) return shape.Id;
            }
            return null;
        }

        /// <summary>The samples in and round a shape's box (a mound's slope reaches past its box).</summary>
        private static IEnumerable<(int z, int x)> Around(Shape shape, int rows, int columns, Vector3 corner, float stepX, float stepZ)
        {
            float past = shape.Kind == Kind.Mound ? shape.Slope : 0f;
            int x0 = Mathf.Max(0, Mathf.FloorToInt((shape.Min.x - past - corner.x) / stepX)), x1 = Mathf.Min(columns - 1, Mathf.CeilToInt((shape.Max.x + past - corner.x) / stepX));
            int z0 = Mathf.Max(0, Mathf.FloorToInt((shape.Min.y - past - corner.z) / stepZ)), z1 = Mathf.Min(rows - 1, Mathf.CeilToInt((shape.Max.y + past - corner.z) / stepZ));
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++) yield return (z, x);
        }

        /// <summary>Why a dig that would change <paramref name="changed"/> samples must not run, or null when it may.</summary>
        public static string Blocked(int changed, bool captured) =>
            changed > 0 && !captured ? "The terrain has heights that were never captured: run Tools/World/Capture Area 1 Terrain Sculpt first" : null;

        /// <summary>True when the live terrain has every shape of <see cref="FILE"/>; else what is wrong.</summary>
        internal static bool IsDug(Terrain terrain, out string problem)
        {
            if (!TryPlan(terrain, out _, out _, out int changed, out problem)) return false;
            if (changed > 0) problem = "The ground is not dug yet: run Tools/World/Dig Area 1 Camp Relief first";
            return changed == 0;
        }

        /// <summary>The terrain's heights with the shapes applied, on a copy.</summary>
        private static bool TryPlan(Terrain terrain, out float[,] heights, out bool captured, out int changed, out string problem)
        {
            heights = null;
            captured = false;
            changed = 0;
            if (terrain == null || GameObject.Find(GroundworksBuilder.PARENT) == null) { problem = $"Open StartingTown first: no terrain or no {GroundworksBuilder.PARENT}"; return false; }
            string path = Area1TerrainSculpt.PathOf(FILE);
            if (!File.Exists(path)) { problem = $"{FILE} is missing"; return false; }
            if (!TryParse(File.ReadAllText(path), out List<Shape> shapes, out problem)) { problem = $"{FILE}: {problem}"; return false; }
            TerrainData data = terrain.terrainData;
            int resolution = data.heightmapResolution;
            string empty = Empty(shapes, resolution, terrain.transform.position, data.size);
            if (empty != null) { problem = $"{FILE}: shape '{empty}' holds no terrain sample (they stand every {data.size.x / (resolution - 1):F3} m)"; return false; }
            heights = data.GetHeights(0, 0, resolution, resolution);
            captured = Area1TerrainSculpt.TryLoad(out Area1TerrainSculpt sculpt) && Area1TerrainBuilder.HeightHash(heights) == sculpt.BuiltHash;
            changed = Apply(heights, shapes, terrain.transform.position, data.size);
            return true;
        }

        [MenuItem("Tools/World/Dig Area 1 Camp Relief")]
        private static void DigMenu() => Dig();

        /// <summary>
        /// Digs the shapes into the live terrain. Refuses while the terrain has heights that were never captured, so a
        /// capture afterwards holds nothing by accident. Everything is checked first; it never saves, captures or bakes.
        /// </summary>
        internal static bool Dig()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Refuse("Leave Play mode first");
            Terrain terrain = Terrain.activeTerrain;
            if (!TryPlan(terrain, out float[,] heights, out bool captured, out int changed, out string problem)) return Refuse(problem);
            if (changed == 0)
            {
                GameLog.Info(TAG, "Every shape is already dug; nothing changed.");
                if (!captured) GameLog.Warn(TAG, "The terrain has heights that were never captured: run Tools/World/Capture Area 1 Terrain Sculpt.");
                return true;
            }
            string blocked = Blocked(changed, captured);
            if (blocked != null) return Refuse(blocked);
            TerrainData data = terrain.terrainData;
            Undo.RegisterCompleteObjectUndo(data, "Dig camp relief");
            data.SetHeights(0, 0, heights);
            EditorUtility.SetDirty(data);
            GameLog.Info(TAG, $"{changed} height samples set. Next: Capture Area 1 Terrain Sculpt, objects on moved ground, bake, ground paint, clutter, decals.");
            return true;
        }

        private static bool Refuse(string why)
        {
            GameLog.Error(TAG, why + "; nothing changed.");
            return false;
        }
    }
}
