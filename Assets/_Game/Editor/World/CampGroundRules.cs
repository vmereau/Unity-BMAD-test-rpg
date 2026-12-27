using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Math = Game.Editor.World.Area1TerrainMath;

namespace Game.Editor.World
{
    /// <summary>
    /// Pure rules of the camp ground pass (spec-area-1-camp-ground-pass): which terrain layers and how much grass a cell
    /// of the starting corner or the docks gets, from <c>docs/World/Areas/area-001/camp-ground.json</c> and what the
    /// painter measured in the scene. No scene or asset access here, so it is testable on its own.
    /// </summary>
    public static class CampGroundRules
    {
        // Layer order of the terrain: the first five are the terrain tool's own, the last three are the camp ground's.
        public const int GRASS = 0, MUD = 1, ROAD = 2, COBBLE = 3, ROCK = 4, TRODDEN = 5, WET_MUD = 6, STONY = 7, LAYER_COUNT = 8;
        public const int GRASS_KINDS = 3;

        public const int VERSION = 1;
        public const float MIN_EDGE = 0.5f;        // a zone's blend band, metres
        public const float WALL_STRIP_FULL = 0.45f; // the wall strip is full this close to a wall
        public const float FLOOR_SPILL = 0.7f;      // a cell this near a floor could put a clump or its blades on it (cells are 1 m)

        // Meadow tufts (see Tuft): noise below GAP is bare (about 23% of the ground), above FULL is a full tuft. The blended
        // Perlin noise averages a little under 0.5, so GAP / FULL sit low to keep Tuft's mean at about 1 (1.02 measured).
        public const float TUFT_GAIN = 2f;
        private const float TUFT_FREQUENCY = 0.45f, TUFT_GAP = 0.36f, TUFT_FULL = 0.56f;
        // Unity's per-cell detail cap in instance-count mode (the terrain's maxDetailScatterPerRes): a higher count would be
        // clamped on write, and the next capture would take the difference for a hand edit.
        public const int MAX_PER_CELL = 16;

        private static readonly Dictionary<string, int> GroundNames = new Dictionary<string, int>
        {
            { "grass", GRASS }, { "mud", MUD }, { "packed", ROAD }, { "trodden", TRODDEN }, { "wet", WET_MUD }, { "stony", STONY },
        };

        public sealed class Zone
        {
            public string Id;
            public Vector2 Min, Max;
            public int Ground;
            public float Edge;

            /// <summary>False: the ground is painted, but no rule piece (stones, pebbles) is scattered on it. The caps are shared by the whole camp.</summary>
            public bool Clutter;

            /// <summary>True: cobbles already painted there stay as they are, under the lines and spots too (the Company road through the square).</summary>
            public bool KeepCobble;
        }

        public sealed class Line
        {
            public string Id;
            public Vector2[] Points;
            public float HalfWidth;
            public int Ground;
        }

        public sealed class Spot
        {
            public Vector2 Center;
            public float Radius;
            public int Ground;
        }

        /// <summary>The floor of a building seen from inside, found in the scene by its name's start, so it follows a moved hut.</summary>
        public sealed class Floor
        {
            public string ObjectPrefix;
            public Vector2 Half;       // half its inside, in the object's own x and z
        }

        public sealed class GrassSettings
        {
            public int OutsideMax;     // instances per cell on open grass
            public int WallMax;        // instances per cell at a wall's foot inside the camp
            public float WallReach;    // metres from a wall where the strip ends
            public float[] KindShare;  // share of each grass kind, summing to 1
        }

        public sealed class Data
        {
            public Zone[] Zones;
            public Line[] Lines;
            public Spot[] Spots;
            public Floor[] Floors;
            public float WaterlineTop;
            public GrassSettings Grass;
        }

        /// <summary>What the painter measured at one cell.</summary>
        public struct Cell
        {
            public Vector2 Position;
            public float Height;        // world y of the ground
            public float WallDistance;  // to the nearest solid wall, post or rock; float.MaxValue when none within reach
            public bool Covered;        // a floor or roof stands over it
            public bool Enclosed;       // walls on most sides (inside a hut)
        }

        public static bool TryParse(string json, out Data data, out string problem)
        {
            data = null;
            problem = null;
            JObject root;
            try { root = JObject.Parse(json); }
            catch (Exception e) { problem = $"not valid JSON ({e.Message})"; return false; }

            try
            {
                if (root["version"]?.Type != JTokenType.Integer || (int)root["version"] != VERSION)
                {
                    problem = $"version must be {VERSION}";
                    return false;
                }

                var zones = new List<Zone>();
                foreach (JObject z in Array(root, "zones"))
                {
                    var zone = new Zone
                    {
                        Id = (string)z["id"],
                        Min = Point(z["min"]),
                        Max = Point(z["max"]),
                        Ground = GroundOf(z),
                        Edge = (float?)z["edge"] ?? 3f,
                        Clutter = (bool?)z["clutter"] ?? true,
                        KeepCobble = (bool?)z["keepCobble"] ?? false,
                    };
                    if (zone.Max.x <= zone.Min.x || zone.Max.y <= zone.Min.y) { problem = $"zone '{zone.Id}' is empty"; return false; }
                    if (zone.Edge < MIN_EDGE) { problem = $"zone '{zone.Id}' needs an edge of at least {MIN_EDGE} m"; return false; }
                    zones.Add(zone);
                }
                if (zones.Count == 0) { problem = "no zones"; return false; }

                var lines = new List<Line>();
                foreach (JObject l in Array(root, "lines", optional: true))
                {
                    var line = new Line
                    {
                        Id = (string)l["id"],
                        Points = l["points"].Select(Point).ToArray(),
                        HalfWidth = (float)l["width"] * 0.5f,
                        Ground = GroundOf(l),
                    };
                    if (line.Points.Length < 2) { problem = $"line '{line.Id}' needs two points"; return false; }
                    if (line.HalfWidth <= 0f) { problem = $"line '{line.Id}' needs a width above 0"; return false; }
                    lines.Add(line);
                }

                var spots = new List<Spot>();
                foreach (JObject s in Array(root, "spots", optional: true))
                {
                    var spot = new Spot { Center = Point(s["at"]), Radius = (float)s["radius"], Ground = GroundOf(s) };
                    if (spot.Radius <= 0f) { problem = $"spot at {spot.Center} needs a radius above 0"; return false; }
                    spots.Add(spot);
                }

                var floors = new List<Floor>();
                foreach (JObject f in Array(root, "floors", optional: true))
                {
                    var floor = new Floor { ObjectPrefix = (string)f["object"], Half = Point(f["half"]) };
                    if (string.IsNullOrEmpty(floor.ObjectPrefix)) { problem = "a floor needs an object name"; return false; }
                    if (floor.Half.x <= 0f || floor.Half.y <= 0f) { problem = $"floor '{floor.ObjectPrefix}' needs a size above 0"; return false; }
                    floors.Add(floor);
                }

                JObject g = root["grass"] as JObject;
                if (g == null) { problem = "no grass settings"; return false; }
                var grass = new GrassSettings
                {
                    OutsideMax = (int)g["outsideMax"],
                    WallMax = (int)g["wallMax"],
                    WallReach = (float)g["wallReach"],
                    KindShare = g["kindShare"].Select(v => (float)v).ToArray(),
                };
                if (grass.KindShare.Length != GRASS_KINDS) { problem = $"grass.kindShare needs {GRASS_KINDS} values"; return false; }
                if (grass.KindShare.Any(v => v < 0f) || Mathf.Abs(grass.KindShare.Sum() - 1f) > 0.01f)
                {
                    problem = "grass.kindShare must be at least 0 each and sum to 1";
                    return false;
                }
                if (grass.OutsideMax < 0 || grass.WallMax < 0 || grass.OutsideMax > 16 || grass.WallMax > 16)
                {
                    problem = "grass counts must be 0..16 per cell";
                    return false;
                }
                if (grass.WallReach <= WALL_STRIP_FULL) { problem = $"grass.wallReach must be above {WALL_STRIP_FULL}"; return false; }

                data = new Data
                {
                    Zones = zones.ToArray(),
                    Lines = lines.ToArray(),
                    Spots = spots.ToArray(),
                    Floors = floors.ToArray(),
                    WaterlineTop = (float)root["waterlineTop"],
                    Grass = grass,
                };
                return true;
            }
            catch (FormatException e) { problem = e.Message; return false; }
            catch (Exception e) when (e is NullReferenceException || e is ArgumentException || e is InvalidCastException
                || e is OverflowException)
            {
                problem = $"a field is missing or has the wrong type ({e.Message})";
                return false;
            }
        }

        /// <summary>
        /// How much the zones own a point: 1 inside any zone, fading to 0 over a ragged edge band, 0 outside. Where two zones
        /// meet, the seam wanders with the same noise.
        /// </summary>
        public static float ZoneShare(Data data, Vector2 p, out Zone owner)
        {
            owner = null;
            float best = 0f, ragged = Noise(p * 0.6f) - 0.5f;
            foreach (Zone z in data.Zones)
            {
                Vector2 center = (z.Min + z.Max) * 0.5f, size = z.Max - z.Min;
                float distance = Math.RectDistance(p, center, size);
                // Inside the rectangle the depth counts as a negative distance, so the noise can bite into the zone too.
                if (distance <= 0f)
                {
                    Vector2 d = size * 0.5f - new Vector2(Mathf.Abs(p.x - center.x), Mathf.Abs(p.y - center.y));
                    distance = -Mathf.Min(d.x, d.y);
                }
                float share = 1f - Math.Ramp(distance + ragged * z.Edge, -z.Edge * 0.4f, z.Edge * 0.6f);
                if (share > best) { best = share; owner = z; }
            }
            return best;
        }

        /// <summary>
        /// The layer weights the camp ground wants at a cell (normalised), keeping <paramref name="existing"/>'s rock: cliffs stay
        /// cliffs, and its cobbles where the zone says so. <paramref name="noise"/> is 0..1 and breaks up edges.
        /// </summary>
        /// <param name="keepCobble">False: as if the zone had no cobbles to keep. The grass is counted on these, so feet wear it off cobbles too.</param>
        public static float[] Weights(Data data, Zone zone, Cell cell, float[] existing, float noise, bool keepCobble = true)
        {
            var w = new float[LAYER_COUNT];
            w[zone.Ground] = 1f;

            // Grass creeps in at wall feet inside the camp: a thin share, the grass meshes do the rest.
            if (zone.Ground != GRASS && cell.WallDistance < data.Grass.WallReach && !cell.Enclosed && !cell.Covered)
                Math.BlendLayer(w, GRASS, 0.35f * (1f - Math.Ramp(cell.WallDistance, 0.3f, data.Grass.WallReach)));

            // Ground under a floor or roof never gets the sun: bare damp earth.
            if (cell.Covered) Math.BlendLayer(w, MUD, 0.8f);

            float ragged = 0.35f + 0.65f * noise;
            foreach (Line line in data.Lines)
            {
                float share = Math.LineBlend(cell.Position, line.Points, line.HalfWidth * (0.8f + 0.25f * noise), 0.8f);
                if (share > 0f) Math.BlendLayer(w, line.Ground, Mathf.Min(1f, share * (0.75f + 0.25f * ragged)));
            }

            foreach (Spot spot in data.Spots)
            {
                float r = spot.Radius * (0.8f + 0.4f * noise);
                float share = 1f - Math.Ramp(Vector2.Distance(cell.Position, spot.Center), r * 0.5f, r);
                if (share > 0f) Math.BlendLayer(w, spot.Ground, share);
            }

            // The waterline: wet mud with stones in it, never a bright band.
            float wet = 1f - Math.Ramp(cell.Height, data.WaterlineTop - 0.6f, data.WaterlineTop);
            if (wet > 0f)
            {
                Math.BlendLayer(w, WET_MUD, wet);
                if (noise > 0.45f) Math.BlendLayer(w, STONY, wet * Math.Ramp(noise, 0.45f, 0.75f) * 0.7f);
            }

            if (zone.KeepCobble && keepCobble) Keep(w, existing, COBBLE);
            Keep(w, existing, ROCK);
            Normalise(w);
            return w;
        }

        /// <summary>Gives a layer its existing share back; the others share the rest.</summary>
        private static void Keep(float[] w, float[] existing, int layer)
        {
            float share = existing != null && existing.Length > layer ? existing[layer] : 0f;
            if (share <= 0f) return;
            for (int i = 0; i < LAYER_COUNT; i++) w[i] *= 1f - share;
            w[layer] = share;
        }

        /// <summary>Blends the camp ground's weights over the existing ones by the zone share; outside the zones nothing changes.</summary>
        public static float[] Blend(float[] existing, float[] target, float share)
        {
            var w = new float[LAYER_COUNT];
            for (int i = 0; i < LAYER_COUNT; i++)
            {
                float old = i < existing.Length ? existing[i] : 0f;
                w[i] = Mathf.Lerp(old, target[i], share);
            }
            Normalise(w);
            return w;
        }

        /// <summary>
        /// True when a cell's grass would show on a floor. A clump lands anywhere in its cell (1 m) and spreads past it, through
        /// a board wall, so the cells round the floor count too. <paramref name="local"/> is the cell in the floor's own frame.
        /// </summary>
        public static bool ReachesFloor(Floor floor, Vector2 local) =>
            Mathf.Abs(local.x) <= floor.Half.x + FLOOR_SPILL && Mathf.Abs(local.y) <= floor.Half.y + FLOOR_SPILL;

        /// <summary>
        /// Grass instances per kind at a cell. None inside or under buildings, on paths, wet ground or water; a strip along wall
        /// feet in the camp; dense on open grass outside, gathered into tufts. <paramref name="noise"/> and <paramref name="hash"/>
        /// are 0..1; <paramref name="tufts"/> false gives the untufted meadow (tests compare the two).
        /// </summary>
        public static int[] GrassCounts(Data data, Cell cell, float[] weights, float zoneShare, float noise, float hash, bool tufts = true)
        {
            var counts = new int[GRASS_KINDS];
            if (zoneShare <= 0f || cell.Covered || cell.Enclosed || cell.Height < data.WaterlineTop) return counts;

            float walked = weights[TRODDEN] + weights[WET_MUD] + weights[STONY] * 0.8f + weights[ROCK];
            float open = 1f - Math.Ramp(walked, 0.15f, 0.45f);
            if (open <= 0f) return counts;

            float outside = data.Grass.OutsideMax * Math.Ramp(weights[GRASS], 0.45f, 0.9f) * (0.25f + 0.75f * noise)
                * (tufts ? Tuft(cell.Position) : 1f);
            float wall = cell.WallDistance < data.Grass.WallReach
                ? data.Grass.WallMax * (1f - Math.Ramp(cell.WallDistance, WALL_STRIP_FULL, data.Grass.WallReach)) * (0.4f + 0.6f * noise)
                : 0f;
            float total = Mathf.Max(outside, wall) * open * zoneShare;
            // Thin out about a third of the cells, so a meadow reads as clumps, not as a grid of them.
            if (Mathf.Repeat(hash * 7.31f, 1f) < 0.3f) total *= 0.35f;
            int n = Mathf.Min(MAX_PER_CELL, Mathf.FloorToInt(total + hash)); // dithered rounding: thin edges keep single clumps
            if (n <= 0) return counts;

            // Hand out the clumps by share, the remainder to the kind the hash picks.
            int given = 0;
            for (int k = 0; k < GRASS_KINDS; k++)
            {
                counts[k] = Mathf.FloorToInt(n * data.Grass.KindShare[k]);
                given += counts[k];
            }
            float pick = hash, sum = 0f;
            for (int k = 0; k < GRASS_KINDS && given < n; k++)
            {
                sum += data.Grass.KindShare[k];
                if (pick <= sum || k == GRASS_KINDS - 1) { counts[k] += n - given; given = n; }
            }
            return counts;
        }

        public static void Normalise(float[] w)
        {
            float total = 0f;
            for (int i = 0; i < w.Length; i++) total += w[i];
            if (total <= 0f) { w[GRASS] = 1f; return; }
            for (int i = 0; i < w.Length; i++) w[i] /= total;
        }

        /// <summary>A stable 0..1 value per cell, for dithering.</summary>
        public static float Hash(int x, int z)
        {
            unchecked
            {
                uint h = (uint)(x * 73856093) ^ (uint)(z * 19349663);
                h ^= h >> 13;
                h *= 0x5bd1e995;
                h ^= h >> 15;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }

        /// <summary>
        /// The meadow's tufts (spec-area-1-camp-ground-follow-ups): a ~2 m noise in world space that empties the gaps and
        /// doubles the tufts, so the mean stays about 1 but clumps no longer sit evenly, one set per cell, seen from above.
        /// Only the meadow term takes it; at a wall foot on grass the count is the larger of the tufted meadow and the strip.
        /// </summary>
        public static float Tuft(Vector2 p)
        {
            float n = Mathf.PerlinNoise((p.x + 500f) * TUFT_FREQUENCY + 31f, (p.y + 500f) * TUFT_FREQUENCY + 53f) * 0.75f
                + Mathf.PerlinNoise((p.x + 500f) * TUFT_FREQUENCY * 2.3f + 7f, (p.y + 500f) * TUFT_FREQUENCY * 2.3f + 91f) * 0.25f;
            return TUFT_GAIN * Math.Ramp(n, TUFT_GAP, TUFT_FULL);
        }

        public static float Noise(Vector2 p) =>
            Mathf.Clamp01(Mathf.PerlinNoise((p.x + 1000f) * 0.35f, (p.y + 1000f) * 0.35f) * 0.65f
                + Mathf.PerlinNoise((p.x + 1000f) * 1.1f + 17f, (p.y + 1000f) * 1.1f + 17f) * 0.35f);

        private static IEnumerable<JToken> Array(JObject root, string key, bool optional = false)
        {
            if (root[key] is JArray a) return a;
            if (optional && root[key] == null) return System.Array.Empty<JToken>();
            throw new FormatException($"'{key}' must be a list");
        }

        private static Vector2 Point(JToken t)
        {
            if (!(t is JArray a) || a.Count != 2) throw new FormatException($"a point must be [x, z], got {t}");
            return new Vector2((float)a[0], (float)a[1]);
        }

        /// <summary>The layer a ground name of the data file stands for ("wet" → <see cref="WET_MUD"/>).</summary>
        public static bool TryGround(string name, out int layer)
        {
            layer = -1;
            return name != null && GroundNames.TryGetValue(name, out layer);
        }

        private static int GroundOf(JObject o)
        {
            string name = (string)o["ground"];
            if (name == null || !GroundNames.TryGetValue(name, out int layer))
                throw new FormatException($"unknown ground '{name}' (use {string.Join(", ", GroundNames.Keys)})");
            return layer;
        }
    }
}
