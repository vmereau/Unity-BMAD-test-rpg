using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Math = Game.Editor.World.Area1TerrainMath;

namespace Game.Editor.World
{
    /// <summary>
    /// A patch of designed forest (spec-area-1-wolf-meadow; look: Art/Environment/Wilds/WOLF_MEADOW_CONCEPTS.md): which trees
    /// stand on which ground, the open bowl, the den's cut, the drag trail, the paint and the undergrowth. Pure rules over
    /// the optional <c>wood</c> block of wilds.json; <see cref="Area1TerrainBuilder"/> applies them. Outside
    /// <see cref="InPatch"/> nothing here changes a tree, a height, a paint sample or a plant.
    /// </summary>
    public sealed class Area1WoodRules
    {
        public enum Cover { Litter, Moss, Straw, FernGreen, FernBrown, Count }

        public struct Tree { public Vector2 At; public string Model; public float Scale, Width, Yaw; }

        /// <summary>Open ground: no trunk within Radius, and no fern or leaf within Bare.</summary>
        public struct Clear { public string Id; public Vector2 At; public float Radius, Bare; }

        /// <summary>A line kept open to the eye: no trunk within Half, no undergrowth within Under.</summary>
        public struct Lane { public string Id; public Vector2 From, To; public float Half, Under; }

        public struct Tufts { public Vector2 At; public float Radius, Density; }

        /// <summary>What stands on one kind of ground. The first stand whose test the ground passes takes it; the last has no test.</summary>
        public sealed class Stand
        {
            public string Id;
            public float Above = float.PositiveInfinity, Below = float.NegativeInfinity, Steeper = float.PositiveInfinity;
            public float SteepSouthOf = float.PositiveInfinity, WestOf = float.NegativeInfinity, Share = 1f;
            public bool Rest;                // no test: takes whatever is left
            public string[] Centre, Others, Extra;
            public int Fewest, Most, ExtraEvery;
            public float Chance = 1f;        // share of the group cells that hold a group
            public float Reach, Litter, Moss, Fern, BrownFern, Straw;
        }

        private const float GAP = 2f;             // metres between any two trunks
        private const float BIG_GAP = 4.2f;       // between a group's centre and any trunk
        private const float EXTRA_SLOPE = 9f;     // a log lies on ground flatter than this; a boulder stands anywhere
        private const float MAX_UNDER_SLOPE = 38f;
        private const float TRAIL_EDGE = 1.5f;    // the drag mark keeps its strength up to the patch's edge
        private const float MAX_CLUMPS = 12f;     // a cell, whatever the kind
        private const float WORLD = 500f;         // half the terrain

        /// <summary>False when a tree or plant model is missing: only the den's cut is applied, the valley keeps its trees and paint.</summary>
        public bool Planted = true;
        public Vector2 Min, Max;
        public float Edge, Spacing;
        public int Seed;
        public readonly List<Clear> Clears = new List<Clear>();
        public readonly List<Lane> Lanes = new List<Lane>();
        public readonly List<Stand> Stands = new List<Stand>();
        public readonly List<Tufts> Slopes = new List<Tufts>();
        public Vector2 BowlAt;
        public float BowlRadius, BowlThin, BowlRagged, BowlDensity;
        public Vector2[] Trail;
        public float TrailHalf, TrailBare;
        public bool HasDen;
        public Vector2 DenMin, DenMax;
        public float DenFloor, DenEase;
        public float RockFrom, RockTo;

        public bool InPatch(Vector2 p) => p.x >= Min.x && p.x <= Max.x && p.y >= Min.y && p.y <= Max.y;

        /// <summary>0 at the patch's edge and outside, 1 from <see cref="Edge"/> metres in.</summary>
        public float Share(Vector2 p) => Math.Ramp(Inside(p), 0f, Edge);

        private float Inside(Vector2 p) => Mathf.Min(Mathf.Min(p.x - Min.x, Max.x - p.x), Mathf.Min(p.y - Min.y, Max.y - p.y));

        /// <summary>The model names the stands use, each once, in the order they first appear.</summary>
        public string[] Models() =>
            Stands.SelectMany(s => s.Centre.Concat(s.Others).Concat(s.Extra)).Distinct().ToArray();

        /// <summary>The ground with the den's floor cut into it: only ever lower than <paramref name="h"/>.</summary>
        public float Height(Vector2 p, float h)
        {
            if (!HasDen || !InPatch(p)) return h;
            float d = Math.RectDistance(p, (DenMin + DenMax) * 0.5f, DenMax - DenMin);
            return d >= DenEase ? h : Mathf.Min(h, Mathf.Lerp(DenFloor, h, Math.Ramp(d, 0f, DenEase)));
        }

        /// <summary>True where no trunk of the patch may stand.</summary>
        public bool TreeFree(Vector2 p) =>
            Clears.Any(c => Vector2.Distance(p, c.At) < c.Radius) || Lanes.Any(l => Off(p, l) < l.Half) || TrailDistance(p) < TrailHalf + 1.5f;

        public float TrailDistance(Vector2 p) => Trail == null ? float.PositiveInfinity : Math.PolylineDistance(p, Trail, out _);

        private static float Off(Vector2 p, Lane l) => Math.PolylineDistance(p, new[] { l.From, l.To }, out _);

        public Stand StandAt(Vector2 p, float height, float slope)
        {
            foreach (Stand s in Stands)
            {
                if (s.Rest) return s;
                bool fits = height > s.Above || height < s.Below || p.x < s.WestOf || (slope > s.Steeper && p.y < s.SteepSouthOf);
                // The share follows a slow noise, so a wet hollow is one place and not a scatter of single trees.
                if (fits && (s.Share >= 1f || Mathf.InverseLerp(0.2f, 0.8f, Mathf.PerlinNoise(p.x * 0.07f + 91.3f, p.y * 0.07f + 17.7f)) < s.Share)) return s;
            }
            return Stands[Stands.Count - 1];
        }

        /// <summary>
        /// Every tree, log, stump and boulder of the patch. Each group draws from its own seed, so a change in one place leaves the
        /// trees of the other groups as they were; logs and boulders are dealt to every n-th group of a stand, so those can move. <paramref name="allowed"/> is the valley's own rule (roads, sites, slopes, sight corridors);
        /// <paramref name="around"/> are the trunks already standing outside the patch.
        /// </summary>
        public List<Tree> Plan(Func<Vector2, float> ground, Func<Vector2, float> slope, Func<Vector2, bool> allowed, IEnumerable<Vector2> around)
        {
            var trees = new List<Tree>();
            var taken = around.Where(a => a.x > Min.x - BIG_GAP && a.x < Max.x + BIG_GAP && a.y > Min.y - BIG_GAP && a.y < Max.y + BIG_GAP).ToList();
            bool Free(Vector2 p, float gap) => InPatch(p) && !TreeFree(p) && allowed(p) && taken.All(t => Vector2.Distance(t, p) >= gap);

            var groups = new Dictionary<Stand, int>();   // how many groups each stand has so far: every n-th gets a log or a boulder
            for (int cz = Mathf.FloorToInt(Min.y / Spacing); cz * Spacing < Max.y; cz++)
                for (int cx = Mathf.FloorToInt(Min.x / Spacing); cx * Spacing < Max.x; cx++)
                {
                    var random = new System.Random(unchecked(Seed + cx * 7919 + cz * 104729));
                    float R(float from, float to) => from + (float)random.NextDouble() * (to - from);
                    string Pick(string[] from) => from[random.Next(from.Length)];
                    void Add(Vector2 p, string model, float low, float high)
                    {
                        float size = R(low, high);
                        trees.Add(new Tree { At = p, Model = model, Scale = size, Width = size * R(0.94f, 1.06f), Yaw = R(0f, 2f * Mathf.PI) });
                        taken.Add(p);
                    }

                    var centre = new Vector2((cx + R(0.15f, 0.85f)) * Spacing, (cz + R(0.15f, 0.85f)) * Spacing);
                    if (!InPatch(centre)) continue;
                    Stand stand = StandAt(centre, ground(centre), slope(centre));
                    if (R(0f, 1f) > stand.Chance) continue;
                    if (stand.Centre.Length > 0 && Free(centre, BIG_GAP)) Add(centre, Pick(stand.Centre), 0.9f, 1.15f);

                    int wanted = random.Next(stand.Fewest, stand.Most + 1);
                    for (int i = 0, tries = 0; i < wanted && tries < wanted * 6; tries++)
                    {
                        float a = R(0f, 2f * Mathf.PI), r = Mathf.Sqrt(R(0.12f, 1f)) * stand.Reach;
                        Vector2 p = centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                        string model = Pick(stand.Others);
                        if (!Free(p, GAP) || StandAt(p, ground(p), slope(p)) != stand) continue;
                        Add(p, model, 0.8f, 1.2f);
                        i++;
                    }

                    groups.TryGetValue(stand, out int before);
                    groups[stand] = before + 1;
                    if (stand.Extra.Length == 0 || before % stand.ExtraEvery != 0) continue;
                    for (int tries = 0; tries < 30; tries++)   // level ground for a log is rare
                    {
                        float a = R(0f, 2f * Mathf.PI);
                        Vector2 p = centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * R(2.5f, stand.Reach);
                        string model = Pick(stand.Extra);
                        bool lies = model.Contains("Log");
                        if (!Free(p, lies ? 3f : GAP) || (lies && slope(p) > EXTRA_SLOPE)) continue;
                        Add(p, model, 0.75f, 1.15f);
                        break;
                    }
                }
            return trees;
        }

        /// <summary>Paint shares, blended over what is there in this order: bare earth, mud, rock, churned wet mud.</summary>
        public (float trodden, float mud, float wet, float rock) Paint(Vector2 p, float slope, float roadDistance)
        {
            float road = Math.Ramp(roadDistance, 2f, 7f), share = Share(p) * road;
            if (share <= 0f) return default;
            // Patches about ten metres across: no wide stretch of one ground, no speckle.
            float patch = Math.Ramp(Mathf.PerlinNoise(p.x * 0.11f + 7f, p.y * 0.11f + 3f), 0.35f, 0.6f);
            float trodden = Mathf.Lerp(0.6f, 0.85f, patch), mud = 0.35f * patch, wet = 0f;
            foreach (Clear c in Clears)
                if (c.Bare > 0f)
                {
                    float bare = 1f - Math.Ramp(Vector2.Distance(p, c.At), c.Bare, c.Bare + 2.5f);
                    trodden = Mathf.Lerp(trodden, 0.95f, bare);
                    mud = Mathf.Lerp(mud, 0.12f, bare);
                }
            if (Trail != null)
            {
                float torn = 0.25f * (Mathf.PerlinNoise(p.x * 0.9f + 5f, p.y * 0.9f) - 0.5f);
                wet = 1f - Math.Ramp(TrailDistance(p) + torn, TrailHalf * 0.7f, TrailHalf * 1.7f);
            }
            return (trodden * share, mud * share, wet * road * Math.Ramp(Inside(p), 0f, TRAIL_EDGE), Math.Ramp(slope, RockFrom, RockTo) * share);
        }

        /// <summary>How many clumps of one kind a cell holds. <paramref name="cell"/> is any number that tells cells apart.</summary>
        public int Undergrowth(Cover kind, Vector2 p, float height, float slope, float roadDistance, int cell)
        {
            float share = Share(p) * Math.Ramp(roadDistance, 2.5f, 7f);
            if (share <= 0f || slope > MAX_UNDER_SLOPE) return 0;
            float trail = TrailDistance(p);
            if (trail < TrailBare) return 0;
            foreach (Clear c in Clears)
                if (Vector2.Distance(p, c.At) < c.Bare) return 0;
            if (kind != Cover.Litter && kind != Cover.Moss && Lanes.Any(l => Off(p, l) < l.Under)) return 0;

            float bowl = BowlCover(p);
            float density;
            if (kind == Cover.Straw)
            {
                density = bowl * BowlDensity;
                foreach (Tufts t in Slopes)
                    density = Mathf.Max(density, t.Density * (1f - Math.Ramp(Vector2.Distance(p, t.At), t.Radius * 0.5f, t.Radius)) * Clump(p, 0.42f, 3f));
                density = Mathf.Max(density, StandAt(p, height, slope).Straw * Clump(p, 0.23f, 40f));
            }
            else
            {
                Stand s = StandAt(p, height, slope);
                float wood = 1f - Math.Ramp(bowl, 0.1f, 0.5f);
                if (kind == Cover.Litter) density = s.Litter * Mathf.Lerp(0.55f, 1f, Clump(p, 0.2f, 11f)) * Mathf.Max(wood, 0.12f);
                else if (kind == Cover.Moss) density = s.Moss * Clump(p, 0.17f, 57f) * wood;
                else
                {
                    float bed = s.Fern * Clump(p, 0.16f, 23f) * wood;
                    density = kind == Cover.FernBrown ? bed * s.BrownFern : bed * (1f - s.BrownFern);
                }
            }
            return Mathf.FloorToInt(density * share + Hash(cell, (int)kind));
        }

        /// <summary>How thick the bowl's grass stands: 1 in the middle, breaking into single tufts over its ragged edge.</summary>
        public float BowlCover(Vector2 p)
        {
            float ragged = (Mathf.PerlinNoise(p.x * 0.28f + 33f, p.y * 0.28f + 8f) - 0.5f) * 2f * BowlRagged;
            float cover = 1f - Math.Ramp(Vector2.Distance(p, BowlAt) + ragged, BowlRadius - BowlThin, BowlRadius);
            // Clumps with gaps between them, tighter in the middle.
            return cover * Mathf.Lerp(0.55f, 1f, Clump(p, 0.45f, 71f));
        }

        private static float Clump(Vector2 p, float frequency, float offset) =>
            Math.Ramp(Mathf.PerlinNoise(p.x * frequency + offset, p.y * frequency + offset * 0.7f), 0.4f, 0.62f);

        private static float Hash(int cell, int salt)
        {
            uint h = unchecked((uint)cell * 2654435761u ^ (uint)(salt + 1) * 40503u);
            h ^= h >> 15; h = unchecked(h * 2246822519u); h ^= h >> 13;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }

        // ------------------------------------------------------------------------------------ reading

        /// <summary>The wood block, or null with one warning naming what is wrong (the patch is then left as the valley builds it).</summary>
        internal static Area1WoodRules Read(JToken token, List<string> warnings)
        {
            string block = "", at = "wood";
            float Finite(JToken t)
            {
                if (t == null || (t.Type != JTokenType.Integer && t.Type != JTokenType.Float)) throw new FormatException("not a number");
                float v = (float)t;
                return float.IsNaN(v) || float.IsInfinity(v) ? throw new FormatException("not a finite number") : v;
            }
            float F(JObject o, string key, float? fallback = null, float least = float.MinValue, float most = float.MaxValue)
            {
                at = block + key;
                if (o[key] == null) return fallback ?? throw new FormatException("missing");
                float v = Finite(o[key]);
                return v < least || v > most ? throw new FormatException(most < float.MaxValue ? $"outside {least}..{most}" : $"under {least}") : v;
            }
            Vector2 Point(JToken t) => t is JArray a && a.Count == 2 ? new Vector2(Finite(a[0]), Finite(a[1])) : throw new FormatException("not a pair of numbers");
            Vector2 V(JObject o, string key) { at = block + key; return Point(o[key]); }
            // A block that isn't there is left out; one of the wrong kind is an error, never a silent "none".
            JObject Block(JObject o, string key, bool needed)
            {
                block = ""; at = key;
                if (o[key] == null && !needed) return null;
                JObject found = o[key] as JObject ?? throw new FormatException(o[key] == null ? "missing" : "not a block");
                block = key + ".";
                return found;
            }
            JArray Array(JObject o, string key) { at = block + key; return o[key] == null ? new JArray() : o[key] as JArray ?? throw new FormatException("not a list"); }
            string[] Names(JObject o, string key) =>
                Array(o, key).Select(t => t.Type == JTokenType.String && (string)t != "" ? (string)t : throw new FormatException("not a list of names")).ToArray();
            IEnumerable<JObject> List(JObject o, string key)
            {
                block = "";
                JArray all = Array(o, key);
                for (int i = 0; i < all.Count; i++)
                {
                    at = $"{key}[{i}]"; block = at + ".";
                    yield return all[i] as JObject ?? throw new FormatException("not a block");
                }
                block = "";
            }

            try
            {
                JObject n = token as JObject ?? throw new FormatException("not a block");
                JObject patch = Block(n, "patch", true);
                Vector2 x = V(patch, "x"), z = V(patch, "z");
                var r = new Area1WoodRules { Min = new Vector2(x.x, z.x), Max = new Vector2(x.y, z.y), Edge = F(patch, "edge") };
                block = "";
                r.Spacing = F(n, "spacing"); r.Seed = (int)F(n, "seed", null, -1e6f, 1e6f);
                r.RockFrom = V(n, "rock_slope").x; r.RockTo = V(n, "rock_slope").y;
                foreach (JObject c in List(n, "clear"))
                    r.Clears.Add(new Clear { Id = c["id"]?.ToString(), At = V(c, "at"), Radius = F(c, "radius", null, 0f), Bare = F(c, "bare", 0f, 0f) });
                foreach (JObject l in List(n, "lanes"))
                {
                    var lane = new Lane { Id = l["id"]?.ToString(), Half = F(l, "half", null, 0f), Under = F(l, "under", 0f, 0f), From = V(l, "from"), To = V(l, "to") };
                    if (Vector2.Distance(lane.From, lane.To) < 0.1f) throw new FormatException("a lane of no length");
                    r.Lanes.Add(lane);
                }
                foreach (JObject t in List(n, "slope_tufts"))
                    r.Slopes.Add(new Tufts { At = V(t, "at"), Radius = F(t, "radius", null, 0.1f), Density = F(t, "density", null, 0f, MAX_CLUMPS) });
                JObject bowl = Block(n, "bowl", true);
                r.BowlAt = V(bowl, "at"); r.BowlRadius = F(bowl, "radius"); r.BowlThin = F(bowl, "thin");
                r.BowlRagged = F(bowl, "ragged", null, 0f); r.BowlDensity = F(bowl, "density", null, 0f, MAX_CLUMPS);
                if (Block(n, "trail", false) is JObject trail)
                {
                    r.Trail = Array(trail, "points").Select(Point).ToArray();
                    if (r.Trail.Length < 2 || r.Trail.All(p => Vector2.Distance(p, r.Trail[0]) < 0.1f)) throw new FormatException("two different points at least");
                    r.TrailHalf = F(trail, "half", null, 0.05f); r.TrailBare = F(trail, "bare", null, 0f);
                }
                if (Block(n, "den", false) is JObject den)
                {
                    r.HasDen = true;
                    Vector2 dx = V(den, "x"), dz = V(den, "z");
                    r.DenMin = new Vector2(dx.x, dz.x); r.DenMax = new Vector2(dx.y, dz.y);
                    r.DenFloor = F(den, "floor"); r.DenEase = F(den, "ease");
                }
                foreach (JObject s in List(n, "stands"))
                {
                    var stand = new Stand
                    {
                        Id = s["id"]?.ToString(), Centre = Names(s, "centre"), Others = Names(s, "others"), Extra = Names(s, "extra"),
                        ExtraEvery = (int)F(s, "extra_every", 1f, 1f, 1000f), Chance = F(s, "chance", 1f, 0f, 1f), Reach = F(s, "reach", null, 0.1f, 50f),
                        Above = F(s, "above", float.PositiveInfinity), Below = F(s, "below", float.NegativeInfinity), WestOf = F(s, "west_of", float.NegativeInfinity),
                        Steeper = F(s, "steeper", float.PositiveInfinity), SteepSouthOf = F(s, "steep_south_of", float.PositiveInfinity), Share = F(s, "share", 1f, 0f, 1f),
                        Litter = F(s, "litter", 0f, 0f, MAX_CLUMPS), Moss = F(s, "moss", 0f, 0f, MAX_CLUMPS), Fern = F(s, "fern", 0f, 0f, MAX_CLUMPS),
                        BrownFern = F(s, "brown_fern", 0.5f, 0f, 1f), Straw = F(s, "straw", 0f, 0f, MAX_CLUMPS),
                    };
                    Vector2 count = s["count"] == null ? Vector2.zero : V(s, "count");
                    if (count.x < 0f || count.y < count.x || count.y > 50f || (count.y > 0f && stand.Others.Length == 0)) throw new FormatException($"stand '{stand.Id}': [fewest, most] up to 50, with others to draw from");
                    stand.Fewest = (int)count.x; stand.Most = (int)count.y;
                    stand.Rest = !(s["above"] != null || s["below"] != null || s["west_of"] != null || s["steeper"] != null);
                    r.Stands.Add(stand);
                }

                string bad = r.Max.x - r.Min.x < 1f || r.Max.y - r.Min.y < 1f || r.Edge <= 0f || Mathf.Min(r.Min.x, r.Min.y) < -WORLD || Mathf.Max(r.Max.x, r.Max.y) > WORLD
                        ? "'patch' (x and z as [from, to] on the terrain, an edge over 0)"
                    : r.Spacing < 3f ? "'spacing' (3 m at least)"
                    : r.RockTo <= r.RockFrom ? "'rock_slope' ([from, to] degrees)"
                    : r.BowlRadius <= 0f || r.BowlThin <= 0f || r.BowlThin > r.BowlRadius || !r.InPatch(r.BowlAt) ? "'bowl' (inside the patch, thin within its radius)"
                    : r.HasDen && (r.DenMax.x <= r.DenMin.x || r.DenMax.y <= r.DenMin.y || r.DenEase <= 0f
                                   || !r.InPatch(r.DenMin - Vector2.one * r.DenEase) || !r.InPatch(r.DenMax + Vector2.one * r.DenEase)) ? "'den' (inside the patch, its ease included)"
                    : r.Stands.Count == 0 || r.Stands.Take(r.Stands.Count - 1).Any(s => s.Rest) || !r.Stands[r.Stands.Count - 1].Rest ? "'stands' (the last one, and only it, has no test)"
                    : null;
                if (bad == null) return r;
                warnings?.Add($"wood: {bad} is out of range, the forest is left as the valley builds it");
            }
            catch (Exception e)   // whatever is wrong in here must not take the rest of wilds.json with it
            {
                warnings?.Add($"wood: '{at}' is unusable ({e.Message}), the forest is left as the valley builds it");
            }
            return null;
        }
    }
}
