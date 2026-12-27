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
    /// A hidden plateau cut into the mountain wall (spec-area-1-design-the-halt): rock raised to a rim in front of it, a level
    /// floor behind, walks graded up to it, and a stream that falls from it and sinks among the trees. Numbers: the
    /// <c>hollow</c> block of wilds.json; lines: layout.json. Applied after the valley's shapes, so it is cut into the wall
    /// as it finally stands. <c>Tools/World/halt_plan.py</c> holds the same formulas and tests them: change both together.
    /// </summary>
    public sealed class Area1HollowRules
    {
        public const string BLOCK = "hollow";
        private const float CUT_FADE = 1.5f;     // the stream's cut fades out over this much height past its max_cut
        private const float FACE_TREES = 2f, FLOOR_TREES = 4f, WALK_TREES = 2f;   // bare of trunks round each shape

        /// <summary>A walk: a line graded through one height per point, level across, its sides back to the ground within <see cref="SideRun"/>.</summary>
        public sealed class Walk { public string Id; public Vector2[] Line; public float[] Heights; public float Half, SideRun; }

        public string Id { get; private set; }
        public Vector2[] Face { get; private set; }
        public Vector2[] Outline { get; private set; }
        public float Rim { get; private set; }
        public float FaceRun { get; private set; }
        public float Floor { get; private set; }
        public float BackRun { get; private set; }

        /// <summary>The walks, then the apron: the order they are graded in.</summary>
        public IReadOnlyList<Walk> Walks => _walks;
        public Walk Apron { get; private set; }

        /// <summary>Null when its numbers can't be read or don't fit its line.</summary>
        public Area1WildsRules.Stream Stream { get; private set; }

        private readonly List<Walk> _walks = new List<Walk>();
        private readonly List<(Vector2[] line, float half)> _lanes = new List<(Vector2[], float)>();
        private Vector2 _min, _max;

        private Area1HollowRules() { }

        /// <summary>
        /// Every hollow of <paramref name="wilds"/> (the parsed wilds.json; none without the block). One that can't be read is left out
        /// with one warning naming the field, a stream whose counts don't match is left out alone: the rest still stands.
        /// </summary>
        public static List<Area1HollowRules> ReadAll(JObject wilds, IReadOnlyDictionary<string, JObject> features, List<string> warnings)
        {
            var read = new List<Area1HollowRules>();
            if (wilds?[BLOCK] == null) return read;
            if (!(wilds[BLOCK] is JObject block)) { warnings?.Add($"{BLOCK} is not an object"); return read; }
            foreach (JProperty entry in block.Properties().Where(p => !p.Name.StartsWith("_", StringComparison.Ordinal)))
            {
                try { read.Add(Read(entry.Name, entry.Value as JObject ?? throw new FormatException("is not an object"), features, warnings)); }
                catch (Exception e) when (e is FormatException || e is ArgumentException || e is InvalidCastException || e is OverflowException)
                {
                    warnings?.Add($"{BLOCK} '{entry.Name}': {e.Message}");
                }
            }
            return read;
        }

        /// <summary>The hollows of wilds.json on disk; none when the file is absent, none and one warning when it isn't JSON.</summary>
        public static List<Area1HollowRules> Load(IReadOnlyDictionary<string, JObject> features, List<string> warnings)
        {
            string path = Area1TerrainSculpt.PathOf(Area1WildsRules.FILE);
            if (!File.Exists(path)) return new List<Area1HollowRules>();
            try { return ReadAll(JObject.Parse(File.ReadAllText(path)), features, warnings); }
            catch (Newtonsoft.Json.JsonException e)
            {
                warnings?.Add($"{BLOCK} not read, not valid JSON ({e.Message})");
                return new List<Area1HollowRules>();
            }
        }

        private static Area1HollowRules Read(string id, JObject n, IReadOnlyDictionary<string, JObject> features, List<string> warnings)
        {
            var r = new Area1HollowRules
            {
                Id = id, Face = Points(n["face"], "face", 3), Outline = Points(n["outline"], "outline", 3),
                Rim = Number(n, "rim"), FaceRun = Positive(n, "face_run"), Floor = Number(n, "floor"), BackRun = Positive(n, "back_run"),
                Apron = ReadWalk(n["apron"], "apron"),
            };
            if (!(n["paths"] is JArray paths)) throw new FormatException("paths is missing");
            for (int i = 0; i < paths.Count; i++) r._walks.Add(ReadWalk(paths[i], $"paths[{i}]"));
            r._walks.Add(r.Apron);
            // Lanes and stream may not be left out in silence: trees would close the views, and a capture would store the missing cut.
            if (!(n["lanes"] is JArray lanes)) throw new FormatException("lanes is missing or not a list");
            for (int i = 0; i < lanes.Count; i++)
            {
                if (!(lanes[i] is JObject l)) throw new FormatException($"lanes[{i}] is not an object");
                string named = (string)l["line_of"];
                Vector2[] line = named == null ? Points(l["line"], $"lanes[{i}].line", 2) : FeatureLine(features, named, $"lanes[{i}].line_of");
                r._lanes.Add((line, Positive(l, "half", $"lanes[{i}]")));
            }
            r.Stream = ReadStream(id, n["stream"] as JObject, features, warnings);

            IEnumerable<(Vector2 at, float reach)> all = r.Face.Select(p => (p, r.FaceRun)).Concat(r.Outline.Select(p => (p, r.BackRun)))
                .Concat(r._walks.SelectMany(w => w.Line.Select(p => (p, w.Half + w.SideRun))));
            if (r.Stream != null) all = all.Concat(r.Stream.Line.Select(p => (p, r.Stream.Width * 0.5f + r.Stream.Bank)));
            r._min = new Vector2(all.Min(a => a.at.x - a.reach), all.Min(a => a.at.y - a.reach));
            r._max = new Vector2(all.Max(a => a.at.x + a.reach), all.Max(a => a.at.y + a.reach));
            return r;
        }

        /// <summary>The ground at <paramref name="p"/> with the hollow cut into <paramref name="h"/>.</summary>
        public float Height(Vector2 p, float h)
        {
            if (p.x < _min.x || p.x > _max.x || p.y < _min.y || p.y > _max.y) return h;
            // The rim only raises: rock already higher stays.
            h = Mathf.Max(h, h + (Rim - h) * (1f - Math.Ramp(Outside(p, Face), 0f, FaceRun)));
            float d = Outside(p, Outline);
            if (d < BackRun) h = Floor + (h - Floor) * Math.Ramp(d, 0f, BackRun);
            foreach (Walk w in _walks)
            {
                float y = Math.GradeAlongProfile(p, w.Line, w.Heights, out d);
                if (d < w.Half + w.SideRun) h = y + (h - y) * Math.Ramp(d, w.Half, w.Half + w.SideRun);
            }
            if (Stream == null) return h;
            // The stream only cuts, and leaves rock far above its bed alone.
            float half = Stream.Width * 0.5f, bed = Math.GradeAlongProfile(p, Stream.Line, Stream.Bed, out d);
            if (d >= half + Stream.Bank) return h;
            float cut = bed + (h - bed) * Math.Ramp(d, half, half + Stream.Bank);
            float reach = 1f - Math.Ramp(h - bed, Stream.MaxCut, Stream.MaxCut + CUT_FADE);
            return Mathf.Min(h, h + (cut - h) * reach);
        }

        /// <summary>True where no tree may grow: the site, its walks, the stream and the lanes that keep a view or a trail open.</summary>
        public bool TreeFree(Vector2 p)
        {
            if (Outside(p, Face) < FACE_TREES || Outside(p, Outline) < FLOOR_TREES) return true;
            foreach (Walk w in _walks) if (Math.PolylineDistance(p, w.Line, out _) < w.Half + WALK_TREES) return true;
            foreach ((Vector2[] line, float half) in _lanes) if (Math.PolylineDistance(p, line, out _) < half) return true;
            return Stream != null && Math.PolylineDistance(p, Stream.Line, out _) < Stream.Width * 0.5f + Stream.Bank + Stream.TreeFree;
        }

        /// <summary>True on the floor, the walks and in the stream: no straw or fern there.</summary>
        public bool Bare(Vector2 p)
        {
            if (Outside(p, Outline) <= 0f) return true;
            foreach (Walk w in _walks) if (Math.PolylineDistance(p, w.Line, out _) < w.Half) return true;
            return Stream != null && Math.PolylineDistance(p, Stream.Line, out _) < Stream.Width * 0.5f + Stream.Bank * 0.5f;
        }

        /// <summary>
        /// Paint shares at <paramref name="p"/>: trodden earth (the floor and the walks, thin at their edges), loose stone (the apron and the
        /// stream's bed), wet earth (its banks).
        /// </summary>
        public (float trodden, float stony, float wet) Paint(Vector2 p)
        {
            float trodden = (1f - Math.Ramp(Outside(p, Outline), -0.01f, 1f)) * 0.7f, stony = 0f, wet = 0f;
            foreach (Walk w in _walks)
            {
                float on = 1f - Math.Ramp(Math.PolylineDistance(p, w.Line, out _), w.Half - 0.4f, w.Half + 0.6f);
                if (w == Apron) stony = Mathf.Max(stony, on * 0.85f);
                else trodden = Mathf.Max(trodden, on * 0.8f);
            }
            if (Stream != null)
            {
                float d = Math.PolylineDistance(p, Stream.Line, out _), half = Stream.Width * 0.5f;
                stony = Mathf.Max(stony, 1f - Math.Ramp(d, half - 0.5f, half + 0.5f));
                wet = 1f - Math.Ramp(d, half + Stream.Bank * 0.5f, half + Stream.Bank + 1f);
            }
            return (trodden, stony, wet);
        }

        /// <summary>Metres from <paramref name="p"/> to an outline, 0 inside it.</summary>
        public static float Outside(Vector2 p, Vector2[] outline)
        {
            bool inside = false;
            float best = float.PositiveInfinity;
            for (int i = 0, j = outline.Length - 1; i < outline.Length; j = i++)
            {
                Vector2 a = outline[i], b = outline[j], ab = b - a;
                if ((a.y > p.y) != (b.y > p.y) && p.x < ab.x * (p.y - a.y) / ab.y + a.x) inside = !inside;
                float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return inside ? 0f : best;
        }

        private static Walk ReadWalk(JToken token, string name)
        {
            if (!(token is JObject n)) throw new FormatException($"{name} is missing");
            var w = new Walk
            {
                Id = (string)n["id"] ?? name, Line = Points(n["line"], name + ".line", 2), Heights = Numbers(n["heights"], name + ".heights"),
                Half = Positive(n, "half", name), SideRun = Positive(n, "side_run", name),
            };
            if (w.Heights.Length != w.Line.Length) throw new FormatException($"{name} has {w.Line.Length} points and {w.Heights.Length} heights");
            return w;
        }

        private static Area1WildsRules.Stream ReadStream(string hollow, JObject n, IReadOnlyDictionary<string, JObject> features, List<string> warnings)
        {
            try
            {
                if (n == null) throw new FormatException("stream is missing or not an object");
                string id = (string)n["line_of"] ?? throw new FormatException("line_of is missing");
                Vector2[] line = FeatureLine(features, id, "line_of");
                float[] bed = Numbers(n["bed"], "bed"), depth = Numbers(n["depth"], "depth");
                if (bed.Length != line.Length || depth.Length != line.Length)
                    throw new FormatException($"'{id}' has {line.Length} points, {bed.Length} bed heights and {depth.Length} depths");
                return new Area1WildsRules.Stream
                {
                    Id = id, Line = line, Bed = bed, Depth = depth, Width = Positive(n, "width"), Bank = Positive(n, "bank"),
                    TreeFree = Number(n, "tree_free"), WaterWidth = Positive(n, "water_width"), MaxCut = Positive(n, "max_cut"),
                };
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException || e is InvalidCastException || e is OverflowException)
            {
                warnings?.Add($"{BLOCK} '{hollow}': stream left out, {e.Message}");
                return null;
            }
        }

        private static Vector2[] FeatureLine(IReadOnlyDictionary<string, JObject> features, string id, string name)
        {
            if (!features.TryGetValue(id, out JObject f)) throw new FormatException($"{name}: layout.json has no '{id}'");
            return Points(f["points"], $"{name} '{id}'", 2);
        }

        private static Vector2[] Points(JToken token, string name, int fewest)
        {
            if (!(token is JArray list) || list.Count < fewest) throw new FormatException($"{name} needs {fewest} points or more");
            var points = new Vector2[list.Count];
            for (int i = 0; i < points.Length; i++)
            {
                float[] xz = Numbers(list[i], name);
                if (xz.Length != 2) throw new FormatException($"{name}: a point is [x, z]");
                points[i] = new Vector2(xz[0], xz[1]);
            }
            // A piece without length has no side to be on. An outline closes itself (three points or more are asked of it).
            for (int i = fewest > 2 ? 0 : 1; i < points.Length; i++)
                if (points[i] == points[(i + points.Length - 1) % points.Length]) throw new FormatException($"{name} has the point ({points[i].x}, {points[i].y}) twice in a row");
            return points;
        }

        private static float[] Numbers(JToken token, string name)
        {
            if (!(token is JArray list) || list.Any(v => !IsNumber(v))) throw new FormatException($"{name} is not a list of numbers");
            return list.Select(v => (float)v).ToArray();
        }

        private static float Number(JObject n, string field, string of = null) =>
            IsNumber(n[field]) ? (float)n[field] : throw new FormatException($"{(of == null ? "" : of + ".")}{field} is missing or not a number");

        private static float Positive(JObject n, string field, string of = null)
        {
            float v = Number(n, field, of);
            return v > 0f ? v : throw new FormatException($"{(of == null ? "" : of + ".")}{field} must be over 0");
        }

        private static bool IsNumber(JToken t) => t != null && (t.Type == JTokenType.Integer || t.Type == JTokenType.Float) && float.IsFinite((float)t);
    }
}
