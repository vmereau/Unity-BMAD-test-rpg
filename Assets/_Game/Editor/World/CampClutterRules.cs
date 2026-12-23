using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// Pure rules of the camp ground clutter (spec-area-1-camp-ground-clutter): which small pieces a cell, an anchor (a
    /// fire, cut wood, goods) or an area gets, with stable ids and seeded transforms, from the <c>clutter</c> block of
    /// <c>docs/World/Areas/area-001/camp-ground.json</c>. No scene or asset access: the scatter measures the scene and
    /// filters what these rules propose.
    /// </summary>
    public static class CampClutterRules
    {
        public enum Kind { Stone, Pebble, Rubble, Chips, Bark, Straw, Charcoal, Ash }

        public const int KIND_COUNT = 8;
        public const int VERSION = 1;
        public const int MAX_PER_CELL = 8;
        public const int MAX_PER_SOURCE = 40;
        public const int MAX_TOTAL = 1260;

        public static readonly string[] KindNames = { "stone", "pebble", "rubble", "chips", "bark", "straw", "charcoal", "ash" };

        /// <summary>How a kind looks: prefab variants, size, flattening, how deep it sinks, how much it leans with the ground.</summary>
        public readonly struct Look
        {
            public readonly int Variants;
            public readonly float MinScale, MaxScale, Flatten, Sink, Tilt, Radius;

            public Look(int variants, float minScale, float maxScale, float flatten, float sink, float tilt, float radius)
            {
                Variants = variants; MinScale = minScale; MaxScale = maxScale; Flatten = flatten; Sink = sink; Tilt = tilt; Radius = radius;
            }
        }

        /// <summary>Per kind: the prefab's own size is the kit mesh's (stones ≈ 0.2 m, rubble ≈ 7 m, chips and straw patches).</summary>
        public static readonly Look[] Looks =
        {
            new Look(6, 0.55f, 1.0f, 1f, 0.35f, 0.8f, 0.12f),   // stone: ≈ 7–32 cm (meshes 13–32 cm), a third sunk
            new Look(6, 0.2f, 0.38f, 1f, 0.3f, 0.8f, 0.05f),    // pebble: the stone meshes, ≈ 3–12 cm
            new Look(3, 0.1f, 0.15f, 0.8f, 0.3f, 1f, 0.45f),    // rubble: a heap of ≈ 0.7–1.4 m (meshes 6.8–9.3 m)
            new Look(1, 0.55f, 0.85f, 1f, 0f, 1f, 0.15f),       // chips: a patch of ≈ 1 m
            new Look(3, 0.2f, 0.3f, 1f, 0f, 1f, 0.1f),          // bark and twigs
            new Look(1, 0.28f, 0.4f, 1f, 0.01f, 1f, 0.25f),     // straw: a patch of ≈ 0.6 x 1.2 m
            new Look(6, 0.22f, 0.4f, 0.7f, 0.2f, 1f, 0.04f),    // charcoal lumps
            new Look(6, 0.35f, 0.7f, 0.12f, 0.5f, 1f, 0.05f),   // ash: flat grey flakes, half sunk
        };

        public sealed class Anchor
        {
            public string Id;
            public string Recipe;    // a key of Data.Recipes
            public string Path;      // scene path of the object (or of the group, with Children)
            public bool Children;    // each direct child is an anchor of its own
            public float Radius;     // reach beyond the object's footprint
            public bool UnderCover;  // pieces may lie under a roof or the object itself (a fire basket's ash)
            public float Footprint;  // half-width of the object; 0: measured from its meshes
        }

        public sealed class Area
        {
            public string Id;
            public Vector2 Center;
            public float Radius;
            public int[] Counts;     // per kind
        }

        public sealed class Data
        {
            public int Seed;
            public int[] Caps;                           // per kind
            public float[] Stony, RockFoot, WallFoot;    // expected pieces per 1 m cell, per kind
            public Dictionary<string, int[]> Recipes;    // per kind counts round an anchor
            public Anchor[] Anchors;
            public Area[] Areas;
        }

        /// <summary>One proposed piece. <see cref="Rank"/> orders rule pieces when a kind is over its cap (lower kept first).</summary>
        public struct Piece
        {
            public string Id;
            public Kind Kind;
            public int Variant;
            public Vector2 Position;
            public float Yaw;
            public Vector3 Scale;
            public bool Authored;   // from an anchor or an area: kept before rule pieces under a cap
            public float Rank;
        }

        /// <summary>Reads the <c>clutter</c> block of the camp ground data file. False with a problem when it is missing or broken.</summary>
        public static bool TryParse(string json, out Data data, out string problem)
        {
            data = null;
            problem = null;
            JObject root;
            try { root = JObject.Parse(json); }
            catch (Exception e) { problem = $"not valid JSON ({e.Message})"; return false; }

            try
            {
                if (!(root["clutter"] is JObject c)) { problem = "no clutter block"; return false; }
                if (c["version"]?.Type != JTokenType.Integer || (int)c["version"] != VERSION) { problem = $"clutter.version must be {VERSION}"; return false; }

                var d = new Data
                {
                    Seed = (int)c["seed"],
                    Caps = PerKind(c["caps"], "clutter.caps", isCount: true).Select(v => (int)v).ToArray(),
                    Recipes = new Dictionary<string, int[]>(),
                };
                if (d.Caps.Sum() > MAX_TOTAL) { problem = $"clutter.caps add up to {d.Caps.Sum()}; at most {MAX_TOTAL}"; return false; }

                if (!(c["cells"] is JObject cells)) { problem = "clutter.cells must be an object"; return false; }
                d.Stony = PerKind(cells["stony"], "clutter.cells.stony", isCount: false);
                d.RockFoot = PerKind(cells["rockFoot"], "clutter.cells.rockFoot", isCount: false);
                d.WallFoot = PerKind(cells["wallFoot"], "clutter.cells.wallFoot", isCount: false);
                // A cell can be stony, at a rock foot and at a wall foot at once: the three add up, into MAX_PER_CELL slots.
                for (int k = 0; k < KIND_COUNT; k++)
                    if (d.Stony[k] + d.RockFoot[k] + d.WallFoot[k] > MAX_PER_CELL)
                    { problem = $"clutter.cells: stony + rockFoot + wallFoot for {KindNames[k]} must add up to at most {MAX_PER_CELL} per cell"; return false; }

                if (!(c["recipes"] is JObject recipes)) { problem = "clutter.recipes must be an object"; return false; }
                foreach (KeyValuePair<string, JToken> r in recipes)
                {
                    int[] counts = PerKind(r.Value, $"clutter.recipes.{r.Key}", isCount: true).Select(v => (int)v).ToArray();
                    if (counts.Sum() > MAX_PER_SOURCE) { problem = $"recipe '{r.Key}' has more than {MAX_PER_SOURCE} pieces"; return false; }
                    d.Recipes[r.Key] = counts;
                }

                var ids = new HashSet<string>();
                var anchors = new List<Anchor>();
                foreach (JObject a in List(c, "anchors"))
                {
                    var anchor = new Anchor
                    {
                        Id = (string)a["id"],
                        Recipe = (string)a["recipe"],
                        Path = (string)a["path"],
                        Children = (bool?)a["children"] ?? false,
                        Radius = (float?)a["radius"] ?? 1f,
                        UnderCover = (bool?)a["underCover"] ?? false,
                        Footprint = (float?)a["footprint"] ?? 0f,
                    };
                    if (!ValidId(anchor.Id, ids, out problem)) return false;
                    if (string.IsNullOrEmpty(anchor.Path)) { problem = $"anchor '{anchor.Id}' needs a path"; return false; }
                    if (anchor.Recipe == null || !d.Recipes.ContainsKey(anchor.Recipe)) { problem = $"anchor '{anchor.Id}' names an unknown recipe '{anchor.Recipe}'"; return false; }
                    if (!(anchor.Radius > 0f && anchor.Radius <= 5f)) { problem = $"anchor '{anchor.Id}' needs a radius in 0..5 m"; return false; }
                    if (!(anchor.Footprint >= 0f && anchor.Footprint <= 3f)) { problem = $"anchor '{anchor.Id}' needs a footprint in 0..3 m"; return false; }
                    anchors.Add(anchor);
                }
                d.Anchors = anchors.ToArray();

                var areas = new List<Area>();
                foreach (JObject a in List(c, "areas"))
                {
                    var area = new Area
                    {
                        Id = (string)a["id"],
                        Center = Point(a["at"]),
                        Radius = (float)a["radius"],
                        Counts = PerKind(a["counts"], $"area '{(string)a["id"]}' counts", isCount: true).Select(v => (int)v).ToArray(),
                    };
                    if (!ValidId(area.Id, ids, out problem)) return false;
                    if (!(area.Radius > 0f && area.Radius <= 12f)) { problem = $"area '{area.Id}' needs a radius in 0..12 m"; return false; }
                    if (float.IsNaN(area.Center.x) || float.IsNaN(area.Center.y) || float.IsInfinity(area.Center.x) || float.IsInfinity(area.Center.y))
                    { problem = $"area '{area.Id}' needs a finite point"; return false; }
                    if (area.Counts.Sum() > MAX_PER_SOURCE * 3) { problem = $"area '{area.Id}' has more than {MAX_PER_SOURCE * 3} pieces"; return false; }
                    areas.Add(area);
                }
                d.Areas = areas.ToArray();

                data = d;
                return true;
            }
            catch (FormatException e) { problem = e.Message; return false; }
            catch (Exception e) when (e is NullReferenceException || e is ArgumentException || e is InvalidCastException
                || e is OverflowException)
            {
                problem = $"a clutter field is missing or has the wrong type ({e.Message})";
                return false;
            }
        }

        /// <summary>
        /// Rule pieces of one terrain cell from what was measured there: the Stony weight (0..1), whether it is at a rock or
        /// cliff foot, at a wall foot. Wall-foot litter (straw, chips) lies only on stony ground, the shelf and the gateway, so
        /// it is weighted by Stony too. Ids are <c>c{x}_{z}.{kind}{slot}</c>, so a cell's pieces never depend on its neighbours.
        /// </summary>
        public static List<Piece> CellPieces(Data data, int cx, int cz, Vector2 corner, float size, float stony, bool rockFoot, bool wallFoot)
        {
            var result = new List<Piece>();
            string key = $"c{cx}_{cz}";
            var rng = Rng(data.Seed, key);
            for (int k = 0; k < KIND_COUNT; k++)
            {
                float expected = data.Stony[k] * Mathf.Clamp01(stony) + (rockFoot ? data.RockFoot[k] : 0f) + (wallFoot ? data.WallFoot[k] * Mathf.Clamp01(stony) : 0f);
                // Every slot draws its numbers even when it isn't placed, so a slot's piece is the same whatever the count.
                for (int slot = 0; slot < MAX_PER_CELL; slot++)
                {
                    float dither = Next(rng);
                    Vector2 at = corner + new Vector2(Next(rng), Next(rng)) * size;
                    Piece p = Make(data, (Kind)k, $"{key}.{KindNames[k]}{slot}", at, rng, authored: false);
                    if (slot < Mathf.FloorToInt(expected + dither)) result.Add(p);
                }
            }
            return result;
        }

        /// <summary>
        /// Authored pieces round an anchor: its recipe's counts in a ring from the footprint's edge out to its reach.
        /// <paramref name="key"/> is the anchor id, or <c>id/child</c> for a group's children.
        /// </summary>
        public static List<Piece> AnchorPieces(Data data, Anchor anchor, string key, Vector2 center, float footprint)
        {
            var result = new List<Piece>();
            int[] counts = data.Recipes[anchor.Recipe];
            var rng = Rng(data.Seed, key);
            for (int k = 0; k < KIND_COUNT; k++)
            {
                for (int slot = 0; slot < counts[k]; slot++)
                {
                    float a = Next(rng) * Mathf.PI * 2f;
                    // Fire litter crowds in toward the hearth; the rest spreads evenly across the ring.
                    float t = (Kind)k == Kind.Charcoal || (Kind)k == Kind.Ash ? Next(rng) * Next(rng) : Mathf.Sqrt(Next(rng));
                    float r = Mathf.Lerp(footprint * 0.6f, footprint + anchor.Radius, t);
                    Vector2 at = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    result.Add(Make(data, (Kind)k, $"{key}.{KindNames[k]}{slot}", at, rng, authored: true));
                }
            }
            return result;
        }

        /// <summary>Authored pieces spread over a disc, denser toward the middle.</summary>
        public static List<Piece> AreaPieces(Data data, Area area)
        {
            var result = new List<Piece>();
            var rng = Rng(data.Seed, area.Id);
            for (int k = 0; k < KIND_COUNT; k++)
            {
                for (int slot = 0; slot < area.Counts[k]; slot++)
                {
                    float a = Next(rng) * Mathf.PI * 2f, r = area.Radius * Mathf.Pow(Next(rng), 0.65f);
                    Vector2 at = area.Center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    result.Add(Make(data, (Kind)k, $"{area.Id}.{KindNames[k]}{slot}", at, rng, authored: true));
                }
            }
            return result;
        }

        /// <summary>Keeps each kind under its cap: authored pieces first (in order), then rule pieces by rank.</summary>
        public static List<Piece> Cap(IEnumerable<Piece> pieces, int[] caps)
        {
            var result = new List<Piece>();
            foreach (IGrouping<Kind, Piece> group in pieces.GroupBy(p => p.Kind))
            {
                int cap = caps[(int)group.Key];
                result.AddRange(group.Where(p => p.Authored).Concat(group.Where(p => !p.Authored).OrderBy(p => p.Rank).ThenBy(p => p.Id, StringComparer.Ordinal)).Take(cap));
            }
            return result.OrderBy(p => p.Id, StringComparer.Ordinal).ToList();
        }

        /// <summary>A stable hash of a string (FNV-1a), the same on every machine and runtime.</summary>
        public static uint StableHash(string s)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (char ch in s) { h ^= ch; h *= 16777619; }
                return h;
            }
        }

        private static Piece Make(Data data, Kind kind, string id, Vector2 at, System.Random rng, bool authored)
        {
            Look look = Looks[(int)kind];
            float s = Mathf.Lerp(look.MinScale, look.MaxScale, Next(rng));
            float flat = look.Flatten * Mathf.Lerp(0.85f, 1.15f, Next(rng));
            return new Piece
            {
                Id = id,
                Kind = kind,
                Variant = Mathf.Min(look.Variants - 1, (int)(Next(rng) * look.Variants)),
                Position = at,
                Yaw = Next(rng) * 360f,
                Scale = new Vector3(s, s * Mathf.Min(1f, flat), s),
                Authored = authored,
                Rank = StableHash($"{data.Seed}:{id}") / (float)uint.MaxValue,
            };
        }

        private static System.Random Rng(int seed, string key) => new System.Random(unchecked((int)(StableHash(key) ^ (uint)seed * 2654435761u)));

        private static float Next(System.Random rng) => (float)rng.NextDouble();

        private static float[] PerKind(JToken token, string what, bool isCount)
        {
            if (!(token is JObject o)) throw new FormatException($"{what} must be an object of kinds");
            var values = new float[KIND_COUNT];
            foreach (KeyValuePair<string, JToken> kv in o)
            {
                int k = Array.IndexOf(KindNames, kv.Key);
                if (k < 0) throw new FormatException($"{what}: unknown kind '{kv.Key}' (use {string.Join(", ", KindNames)})");
                if (isCount && kv.Value.Type != JTokenType.Integer) throw new FormatException($"{what}.{kv.Key} must be a whole number");
                float v = (float)kv.Value;
                if (!(v >= 0f) || float.IsInfinity(v)) throw new FormatException($"{what}.{kv.Key} must be a number of at least 0");
                values[k] = v;
            }
            return values;
        }

        /// <summary>
        /// Anchor and area ids: lower-case letters, digits and hyphens, used once, never starting like a hand-added piece's
        /// (<c>hand-</c>): piece ids are built from them and must never collide.
        /// </summary>
        private static bool ValidId(string id, HashSet<string> ids, out string problem)
        {
            problem = null;
            // No '_' (so never a cell's c12_34), '.', '/' or '~' (the separators of piece and child keys).
            if (string.IsNullOrEmpty(id) || !System.Text.RegularExpressions.Regex.IsMatch(id, "^[a-z0-9-]+$")
                || id.StartsWith("hand-", StringComparison.Ordinal))
            {
                problem = $"id '{id}' must be lower-case letters, digits and hyphens, and not start with 'hand-'";
                return false;
            }
            if (!ids.Add(id)) { problem = $"id '{id}' is used twice"; return false; }
            return true;
        }

        private static IEnumerable<JToken> List(JObject o, string key)
        {
            if (o[key] == null) return Array.Empty<JToken>();
            if (o[key] is JArray a) return a;
            throw new FormatException($"clutter.{key} must be a list");
        }

        private static Vector2 Point(JToken t)
        {
            if (!(t is JArray a) || a.Count != 2) throw new FormatException($"a point must be [x, z], got {t}");
            return new Vector2((float)a[0], (float)a[1]);
        }
    }
}
