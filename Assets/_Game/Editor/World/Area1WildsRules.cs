using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Math = Game.Editor.World.Area1TerrainMath;

namespace Game.Editor.World
{
    /// <summary>
    /// Pure rules for the Quarry Road Wilds (spec-area-1-design-quarry-road-wilds): the scarp, the Tooth, the wash, the
    /// knolls, the ground noise, the forest and the cave's terrain holes. Positions and lines come from the
    /// <c>wild-*</c> features of layout.json; the numbers the planner would drop come from wilds.json, keyed by feature id.
    /// Every shape is an offset over the ground the terrain tool has already built, so two runs give the same result.
    /// </summary>
    public sealed class Area1WildsRules
    {
        public const string FILE = "docs/World/Areas/area-001/wilds.json";
        private const float FACE_WIDTH = 3f;    // plan width of a scarp's rock face
        private const float FOOT_SHELF = 2f;    // level ground at a scarp's foot
        private const float FOOT_APRON = 14f;   // then back to the old ground
        private const float END_FADE = 0.15f;   // share of a scarp's length over which each end sinks back
        private const float ZONE_EDGE = 10f;    // noise fades out over this distance inside the zone's edge
        private const float MOUTH_HOLE = 1.2f;   // how far into the face the mouth's hole reaches
        public const float CHIMNEY_HOLE = 4f;
        private const float HOLE_MARGIN = 0.7f;  // the last metres of the chimney's ramp are open to the sky

        public sealed class Scarp { public string Id; public Vector2[] Line; public float Foot, Top, Crest, Blend; public Vector2 Low; }
        public sealed class Crag { public string Id; public Vector2 At; public float Height, Radius; }
        public sealed class Wash { public string Id; public Vector2[] Line; public float Depth, Width, RoadBlend; }
        public sealed class Box { public float X, Z, W, D, H, Floor; }

        /// <summary>The cave under the scarp, in world metres (see wilds.json → cave).</summary>
        public sealed class Cave
        {
            public float MouthWidth, MouthHeight, TunnelHeight, ChimneyWidth;
            public Vector2[] Tunnel;
            public Box Chamber, Ledge;
            public Vector2[] Chimney;   // from the ledge room's wall to the exit on the scarp top
            public Vector2 ChimneyFrom => Chimney[0];
            public Vector2 ChimneyExit => Chimney[Chimney.Length - 1];
            public Vector2 ChimneyDown => (Chimney[Chimney.Length - 2] - ChimneyExit).normalized;   // from the exit, back down the ramp
        }

        public readonly List<Scarp> Scarps = new List<Scarp>();
        public readonly List<Crag> Crags = new List<Crag>();
        public readonly List<Crag> Knolls = new List<Crag>();
        public readonly List<Wash> Washes = new List<Wash>();
        public readonly List<(Vector2 center, Vector2 size, float share)> Forests = new List<(Vector2, Vector2, float)>();
        public readonly List<(Vector2[] line, float half)> Corridors = new List<(Vector2[], float)>();
        public readonly List<(Vector2 center, float radius)> Clearings = new List<(Vector2, float)>();
        public Vector2[] VergeRoad;
        public float VergeBare, VergeThin;
        public Vector2 NoiseCenter, NoiseSize;
        public float NoiseAmplitude, NoiseWavelength;
        public Cave TheCave;

        /// <summary>
        /// Reads the rules. False (with <paramref name="problem"/>) when the file is unusable; a shape whose feature or
        /// numbers are missing is skipped and named in <paramref name="warnings"/>.
        /// </summary>
        public static bool TryRead(IReadOnlyDictionary<string, JObject> features, string wildsJson, out Area1WildsRules rules, out string problem, List<string> warnings)
        {
            rules = null;
            problem = null;
            JObject file;
            try { file = JObject.Parse(wildsJson ?? ""); }
            catch (Exception e) { problem = $"{FILE} is not valid JSON ({e.Message})"; return false; }
            if ((int?)file["version"] != 1) { problem = $"{FILE}: version must be 1"; return false; }

            var r = new Area1WildsRules();
            try
            {
                foreach ((string id, JObject n) in Entries(file, "scarp"))
                {
                    if (!Line(features, id, out Vector2[] line)) { warnings?.Add($"scarp '{id}' has no line feature"); continue; }
                    r.Scarps.Add(new Scarp { Id = id, Line = line, Foot = F(n, "foot"), Top = F(n, "top"), Crest = F(n, "crest"), Blend = F(n, "blend"), Low = Facing((string)n["face"]) });
                }
                foreach ((string id, JObject n) in Entries(file, "crag"))
                {
                    if (!Point(features, id, out Vector2 at)) { warnings?.Add($"crag '{id}' has no point feature"); continue; }
                    r.Crags.Add(new Crag { Id = id, At = at, Height = F(n, "height"), Radius = F(n, "radius") });
                }
                foreach ((string id, JObject n) in Entries(file, "knoll"))
                {
                    if (!Point(features, id, out Vector2 at)) { warnings?.Add($"knoll '{id}' has no point feature"); continue; }
                    r.Knolls.Add(new Crag { Id = id, At = at, Height = F(n, "height"), Radius = F(n, "radius") });
                }
                foreach ((string id, JObject n) in Entries(file, "wash"))
                {
                    if (!Line(features, id, out Vector2[] line)) { warnings?.Add($"wash '{id}' has no line feature"); continue; }
                    r.Washes.Add(new Wash { Id = id, Line = line, Depth = F(n, "depth"), Width = F(n, "width"), RoadBlend = F(n, "road_blend") });
                }
                foreach ((string id, JObject n) in Entries(file, "forest"))
                {
                    if (!Rect(features, id, out Vector2 c, out Vector2 s)) { warnings?.Add($"forest '{id}' has no zone feature"); continue; }
                    r.Forests.Add((c, s, F(n, "share")));
                }
                foreach ((string id, JObject n) in Entries(file, "corridors"))
                {
                    var from = (JArray)n["from"];
                    if (from == null || from.Count != 2 || !Point(features, (string)n["to"], out Vector2 to)) { warnings?.Add($"corridor '{id}' has no usable ends"); continue; }
                    r.Corridors.Add((new[] { new Vector2((float)from[0], (float)from[1]), to }, F(n, "half_width")));
                }
                if (file["clearings"] is JObject clearings)
                    foreach (JProperty c in clearings.Properties())
                    {
                        if (c.Name.StartsWith("_", StringComparison.Ordinal)) continue;
                        if (!Point(features, c.Name, out Vector2 at)) { warnings?.Add($"clearing '{c.Name}' has no point feature"); continue; }
                        r.Clearings.Add((at, (float)c.Value));
                    }
                if (file["verge"] is JObject verge)
                {
                    if (Line(features, (string)verge["road"], out Vector2[] road)) { r.VergeRoad = road; r.VergeBare = F(verge, "bare"); r.VergeThin = F(verge, "thin"); }
                    else warnings?.Add($"verge road '{(string)verge["road"]}' has no line feature");
                }
                if (file["noise"] is JObject noise)
                {
                    if (Rect(features, (string)noise["zone"], out Vector2 c, out Vector2 s))
                    { r.NoiseCenter = c; r.NoiseSize = s; r.NoiseAmplitude = F(noise, "amplitude"); r.NoiseWavelength = Mathf.Max(1f, F(noise, "wavelength")); }
                    else warnings?.Add($"noise zone '{(string)noise["zone"]}' has no zone feature");
                }
                if (file["cave"] is JObject cave) r.TheCave = ReadCave(cave);
            }
            catch (Exception e) { problem = $"{FILE}: {e.Message}"; return false; }

            foreach (string id in features.Keys.Where(id => id.StartsWith("wild-scarp", StringComparison.Ordinal) || id.StartsWith("wild-knoll", StringComparison.Ordinal)
                                                            || id.StartsWith("wild-wash", StringComparison.Ordinal) || id == "wild-tooth"))
                if (r.Scarps.All(s => s.Id != id) && r.Knolls.All(k => k.Id != id) && r.Washes.All(w => w.Id != id) && r.Crags.All(c => c.Id != id))
                    warnings?.Add($"feature '{id}' has no numbers in {FILE}");

            rules = r;
            return true;
        }

        /// <summary>
        /// Reads wilds.json and layout.json from disk. True with a null <paramref name="rules"/> when there is no
        /// wilds.json (no wilds); false only when a file is unusable.
        /// </summary>
        public static bool TryLoad(out Area1WildsRules rules, out string problem, List<string> warnings)
        {
            rules = null;
            problem = null;
            string root = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, ".."));
            string path = System.IO.Path.Combine(root, FILE), layout = System.IO.Path.Combine(root, "docs/World/Areas/area-001/layout.json");
            if (!System.IO.File.Exists(path)) return true;
            if (!System.IO.File.Exists(layout)) { problem = $"Layout not found at {layout}"; return false; }
            Dictionary<string, JObject> features;
            try
            {
                features = JObject.Parse(System.IO.File.ReadAllText(layout))["features"].Cast<JObject>().ToDictionary(f => (string)f["id"]);
            }
            catch (Exception e) { problem = $"layout.json is unusable ({e.Message})"; return false; }
            return TryRead(features, System.IO.File.ReadAllText(path), out rules, out problem, warnings);
        }

        /// <summary>The ground at <paramref name="p"/> once the wilds' shapes are on it. <paramref name="roadDistance"/> is the distance to the nearest carved road.</summary>
        public float Height(Vector2 p, float h, float roadDistance)
        {
            float offRoad = Math.Ramp(roadDistance, 4f, 14f);

            if (NoiseAmplitude > 0f)
            {
                float inside = Mathf.Min(NoiseSize.x * 0.5f - Mathf.Abs(p.x - NoiseCenter.x), NoiseSize.y * 0.5f - Mathf.Abs(p.y - NoiseCenter.y));
                if (inside > 0f)
                {
                    float f = 1f / NoiseWavelength;
                    float n = Mathf.PerlinNoise(p.x * f + 311.7f, p.y * f + 74.3f) * 0.7f + Mathf.PerlinNoise(p.x * f * 2.3f + 12.9f, p.y * f * 2.3f + 501.1f) * 0.3f;
                    h += (n - 0.5f) * 2f * NoiseAmplitude * Math.Ramp(inside, 0f, ZONE_EDGE) * offRoad * Math.Ramp(h, 0.3f, 1.5f);
                }
            }

            foreach (Crag k in Knolls)
            {
                float d = Vector2.Distance(p, k.At);
                if (d < k.Radius) h += k.Height * (1f - Math.Ramp(d, 0f, k.Radius)) * offRoad;
            }

            foreach (Wash w in Washes)
            {
                float d = Math.PolylineDistance(p, w.Line, out _);
                float half = w.Width * 0.5f + 1.5f;
                if (d >= half) continue;
                float along = Along(p, w.Line);
                h -= w.Depth * (1f - Math.Ramp(d, w.Width * 0.2f, half)) * Math.Ramp(roadDistance, 3f, 3f + w.RoadBlend) * Math.Ramp(along, 0f, 0.1f);
            }

            foreach (Scarp s in Scarps)
            {
                float d = Signed(p, s, out float along);
                if (d > s.Crest + s.Blend || d < -(FACE_WIDTH + FOOT_SHELF + FOOT_APRON)) continue;
                float shaped;
                if (d >= 0f) shaped = Mathf.Max(h, Mathf.Lerp(s.Top, h, Math.Ramp(d, s.Crest, s.Crest + s.Blend)));
                else if (d > -FACE_WIDTH) shaped = Mathf.Lerp(s.Foot, Mathf.Max(h, s.Top), (d + FACE_WIDTH) / FACE_WIDTH);
                else shaped = Mathf.Lerp(s.Foot, h, Math.Ramp(-d - FACE_WIDTH, FOOT_SHELF, FOOT_SHELF + FOOT_APRON));
                float ends = Math.Ramp(along, 0f, END_FADE) * (1f - Math.Ramp(along, 1f - END_FADE, 1f));
                h = Mathf.Lerp(h, shaped, ends);
            }

            foreach (Crag c in Crags)
            {
                float d = Vector2.Distance(p, c.At);
                if (d < c.Radius) h += c.Height * (1f - Math.Ramp(d, c.Radius * 0.3f, c.Radius));
            }
            return h;
        }

        /// <summary>True where no tree may grow: the road's bare verge, sight corridors and clearings.</summary>
        public bool TreeFree(Vector2 p)
        {
            if (VergeRoad != null && InNoiseZone(p) && Math.PolylineDistance(p, VergeRoad, out _) < VergeBare) return true;
            foreach ((Vector2[] line, float half) in Corridors)
                if (Math.PolylineDistance(p, line, out _) < half) return true;
            foreach ((Vector2 center, float radius) in Clearings)
                if (Vector2.Distance(p, center) < radius) return true;
            foreach (Crag c in Crags)
                if (Vector2.Distance(p, c.At) < c.Radius) return true;
            return false;
        }

        /// <summary>The chance a tree cell is kept: raised in the forest zones, thinned along the road's verge.</summary>
        public float TreeChance(Vector2 p, float chance)
        {
            foreach ((Vector2 center, Vector2 size, float share) in Forests)
                if (Math.InsideRect(p, center, size)) chance = Mathf.Max(chance, share);
            if (VergeRoad != null && InNoiseZone(p))
                chance *= Math.Ramp(Math.PolylineDistance(p, VergeRoad, out _), VergeBare, VergeThin);
            return chance;
        }

        /// <summary>The oriented strips of ground the cave opens: the scarp's face at the mouth, and the top of the chimney.</summary>
        public IEnumerable<(Vector2 from, Vector2 to, float half)> HoleStrips()
        {
            if (TheCave == null || TheCave.Tunnel == null || TheCave.Tunnel.Length < 2) yield break;
            Vector2 mouth = TheCave.Tunnel[0], into = (TheCave.Tunnel[1] - mouth).normalized;
            // Only the foot of the face: 1 m in, the rock is already above the tunnel's roof.
            yield return (mouth - into * 0.5f, mouth + into * MOUTH_HOLE, TheCave.MouthWidth * 0.5f);
            if (TheCave.Chimney == null || TheCave.Chimney.Length < 2) yield break;
            // Wider than the ramp: the hole's edge is a staircase of 1 m cells, and it must not pinch the way.
            Vector2 back = TheCave.ChimneyDown;
            yield return (TheCave.ChimneyExit - back * 1f, TheCave.ChimneyExit + back * CHIMNEY_HOLE, TheCave.ChimneyWidth * 0.5f + HOLE_MARGIN);
        }

        /// <summary>Clears the hole cells (false = hole) whose middle lies in a strip. Returns how many were cut.</summary>
        public int CutHoles(bool[,] holes, Vector2 terrainMin, float size)
        {
            if (holes == null) return 0;
            int res = holes.GetLength(0), cut = 0;
            float cell = size / res;
            foreach ((Vector2 from, Vector2 to, float half) in HoleStrips())
            {
                Vector2 lo = Vector2.Min(from, to) - Vector2.one * (half + cell), hi = Vector2.Max(from, to) + Vector2.one * (half + cell);
                int x0 = Mathf.Clamp(Mathf.FloorToInt((lo.x - terrainMin.x) / cell), 0, res - 1), x1 = Mathf.Clamp(Mathf.CeilToInt((hi.x - terrainMin.x) / cell), 0, res - 1);
                int z0 = Mathf.Clamp(Mathf.FloorToInt((lo.y - terrainMin.y) / cell), 0, res - 1), z1 = Mathf.Clamp(Mathf.CeilToInt((hi.y - terrainMin.y) / cell), 0, res - 1);
                Vector2 dir = (to - from).normalized;
                float length = Vector2.Distance(from, to);
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                    {
                        Vector2 mid = terrainMin + new Vector2((x + 0.5f) * cell, (z + 0.5f) * cell) - from;
                        float along = Vector2.Dot(mid, dir), across = Mathf.Abs(mid.x * dir.y - mid.y * dir.x);
                        if (along < 0f || along > length || across > half || !holes[z, x]) continue;
                        holes[z, x] = false;
                        cut++;
                    }
            }
            return cut;
        }

        private bool InNoiseZone(Vector2 p) => NoiseSize.x > 0f && Math.InsideRect(p, NoiseCenter, NoiseSize);

        /// <summary>Distance to the scarp's line: positive on the high side, negative on the low side.</summary>
        private static float Signed(Vector2 p, Scarp s, out float along)
        {
            float best = float.PositiveInfinity, total = 0f, at = 0f, sign = 1f;
            for (int i = 1; i < s.Line.Length; i++) total += Vector2.Distance(s.Line[i - 1], s.Line[i]);
            float walked = 0f;
            for (int i = 1; i < s.Line.Length; i++)
            {
                Vector2 a = s.Line[i - 1], ab = s.Line[i] - a;
                float length = ab.magnitude;
                float t = length > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / (length * length)) : 0f;
                Vector2 near = a + ab * t;
                float d = Vector2.Distance(p, near);
                if (d < best)
                {
                    best = d;
                    at = walked + t * length;
                    var normal = new Vector2(-ab.y, ab.x);
                    if (Vector2.Dot(normal, s.Low) < 0f) normal = -normal;   // the normal points to the low side
                    sign = Vector2.Dot(p - near, normal) > 0f ? -1f : 1f;
                }
                walked += length;
            }
            along = total > 0f ? at / total : 0f;
            return best * sign;
        }

        /// <summary>0..1 along the whole line, at the point nearest to <paramref name="p"/>.</summary>
        private static float Along(Vector2 p, Vector2[] line)
        {
            float best = float.PositiveInfinity, total = 0f, at = 0f, walked = 0f;
            for (int i = 1; i < line.Length; i++) total += Vector2.Distance(line[i - 1], line[i]);
            for (int i = 1; i < line.Length; i++)
            {
                Vector2 a = line[i - 1], ab = line[i] - a;
                float length = ab.magnitude;
                float t = length > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / (length * length)) : 0f;
                float d = Vector2.Distance(p, a + ab * t);
                if (d < best) { best = d; at = walked + t * length; }
                walked += length;
            }
            return total > 0f ? at / total : 0f;
        }

        private static Vector2 Facing(string face)
        {
            switch (face)
            {
                case "west": return Vector2.left;
                case "east": return Vector2.right;
                case "north": return Vector2.up;
                case "south": return Vector2.down;
                default: throw new FormatException($"face must be west, east, north or south, not '{face}'");
            }
        }

        private static Cave ReadCave(JObject n)
        {
            Box ReadBox(JObject b) => new Box { X = F(b, "x"), Z = F(b, "z"), W = F(b, "w"), D = F(b, "d"), H = F(b, "h"), Floor = F(b, "floor") };
            Vector2 V(JToken t) => new Vector2((float)t[0], (float)t[1]);
            var chimney = (JObject)n["chimney"];
            return new Cave
            {
                MouthWidth = F((JObject)n["mouth"], "width"), MouthHeight = F((JObject)n["mouth"], "height"),
                Tunnel = ((JArray)n["tunnel"]).Select(V).ToArray(), TunnelHeight = F(n, "tunnel_height"),
                Chamber = ReadBox((JObject)n["chamber"]), Ledge = ReadBox((JObject)n["ledge"]),
                Chimney = ((JArray)chimney["path"]).Select(V).ToArray(), ChimneyWidth = F(chimney, "width"),
            };
        }

        private static IEnumerable<(string id, JObject numbers)> Entries(JObject file, string block)
        {
            if (!(file[block] is JObject o)) yield break;
            foreach (JProperty p in o.Properties())
                if (!p.Name.StartsWith("_", StringComparison.Ordinal) && p.Value is JObject numbers) yield return (p.Name, numbers);
        }

        private static float F(JObject n, string key)
        {
            JToken t = n?[key];
            if (t == null || (t.Type != JTokenType.Float && t.Type != JTokenType.Integer)) throw new FormatException($"'{key}' must be a number");
            return (float)t;
        }

        private static bool Point(IReadOnlyDictionary<string, JObject> features, string id, out Vector2 at)
        {
            at = default;
            if (id == null || !features.TryGetValue(id, out JObject f) || f["x"] == null || f["z"] == null) return false;
            at = new Vector2((float)f["x"], (float)f["z"]);
            return true;
        }

        private static bool Rect(IReadOnlyDictionary<string, JObject> features, string id, out Vector2 center, out Vector2 size)
        {
            size = default;
            if (!Point(features, id, out center) || features[id]["w"] == null || features[id]["d"] == null) return false;
            size = new Vector2((float)features[id]["w"], (float)features[id]["d"]);
            return true;
        }

        private static bool Line(IReadOnlyDictionary<string, JObject> features, string id, out Vector2[] line)
        {
            line = null;
            if (id == null || !features.TryGetValue(id, out JObject f) || !(f["points"] is JArray points) || points.Count < 2) return false;
            line = points.Select(p => new Vector2((float)p[0], (float)p[1])).ToArray();
            return true;
        }
    }
}
