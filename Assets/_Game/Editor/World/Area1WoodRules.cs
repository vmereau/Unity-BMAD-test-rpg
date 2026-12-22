using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Math = Game.Editor.World.Area1TerrainMath;

namespace Game.Editor.World
{
    /// <summary>
    /// One region of designed forest (spec-area-1-design-felling-black-firs; looks: docs/World/Areas/area-001/region-looks.md):
    /// its outline and borders, which trees stand on which ground, its clearings, lanes and ways, the paint and the
    /// undergrowth. Pure rules over one entry of the optional <c>wood.regions</c> list of wilds.json;
    /// <see cref="Area1WoodRegions"/> sets the regions beside each other and <see cref="Area1TerrainBuilder"/> applies them.
    /// Where <see cref="Share"/> is 0 nothing here changes a tree, a height, a paint sample or a plant.
    /// </summary>
    public sealed class Area1WoodRules
    {
        public enum Cover { Litter, Moss, Straw, FernGreen, FernBrown, Needles, Count }

        public struct Tree { public Vector2 At; public string Model; public float Scale, Width, Yaw; }

        /// <summary>Open ground: no trunk within Radius, and no fern or leaf within Bare.</summary>
        public struct Clear { public string Id; public Vector2 At; public float Radius, Bare; }

        /// <summary>A line kept open to the eye: no trunk within Half, no undergrowth within Under. Cut: opened after the
        /// accepted patch was planted, so there it fells what stands in it and moves nothing else.</summary>
        public struct Lane { public string Id; public Vector2 From, To; public float Half, Under; public bool Cut, Low; }

        /// <summary>A stretch of the outline with a width of its own (0: hard). Fence: runs straight, and the trees stand right up to it.</summary>
        public struct Border { public Vector2[] Line; public float Edge; public bool Fence; }

        /// <summary>A drag rut: churned mud within Half, no plant within Bare.</summary>
        public struct Track { public Vector2[] Points; public float Half, Bare; }

        public struct Tufts { public Vector2 At; public float Radius, Density; }

        /// <summary>What stands on one kind of ground. The first stand whose test the ground passes takes it; the last has no test.</summary>
        public sealed class Stand
        {
            public string Id;
            public float Above = float.PositiveInfinity, Below = float.NegativeInfinity, Steeper = float.PositiveInfinity;
            public float SteepSouthOf = float.PositiveInfinity, WestOf = float.NegativeInfinity, Share = 1f;
            public bool Tested;              // one of the five tests above is set
            public float Near = float.PositiveInfinity;   // metres from a border line or the path
            public bool? Accepted;           // only inside (true) or outside (false) the accepted patch
            public float Ledge;              // degrees: this stand may stand on ground this steep, and higher than the valley's trees (0: no)
            public bool Rest;                // no condition: takes whatever is left
            public string[] Centre, Others, Extra;
            public int Fewest, Most, ExtraEvery;
            public float Chance = 1f;        // share of the group cells that hold a group
            public float Reach, Litter, Moss, Fern, BrownFern, Straw, Needles;
        }

        private const float GAP = 2f;             // metres between any two trunks
        private const float BIG_GAP = 4.2f;       // between a group's centre and any trunk
        private const float EXTRA_SLOPE = 9f;     // a log lies on ground flatter than this; a boulder stands anywhere
        private const float PILE_SLOPE = 14f;     // a brush pile or a root plate
        private const float WANDER = 0.22f;       // how far a soft border strays, as a share of its width
        private const int MAX_STAND = 50;
        private const float RANK_WIDTH = 0.085f;  // of Unity's Perlin noise, measured
        private const float MAX_UNDER_SLOPE = 38f;
        private const float TRAIL_EDGE = 1.5f;    // the drag mark keeps its strength up to the patch's edge
        private const float MAX_CLUMPS = 12f;     // a cell, whatever the kind
        private const float WORLD = 500f;         // half the terrain

        /// <summary>False when a tree or plant model is missing: only the ground's cuts are applied, the valley keeps its trees and paint.</summary>
        public bool Planted = true;
        public string Id;
        public Vector2[] Outline;        // the middle of the border
        public float Edge, Spacing;
        public int Seed, Cap = int.MaxValue;
        public readonly List<Border> Borders = new List<Border>();
        public Vector2 Min, Max;         // everything the region can reach, its border included
        public bool HasAccepted;         // a patch the user accepted before the region grew: planted first, on its own
        public Vector2 AcceptedMin, AcceptedMax;
        public float TroddenLeast = 0.6f, TroddenMost = 0.85f, MudMost = 0.35f, Bare;   // Bare 1: no grass left under the trees
        public Vector2[] Path;
        public float PathHalf, PathBare, PathGrade;   // PathGrade: steepest climb along it in degrees (0: the ground as it is)
        public readonly List<Track> Tracks = new List<Track>();
        public float WallAbove = float.PositiveInfinity, WallSoil, WallStony;
        public readonly List<Clear> Clears = new List<Clear>();
        public readonly List<Lane> Lanes = new List<Lane>();
        public readonly List<Stand> Stands = new List<Stand>();
        public readonly List<Tufts> Slopes = new List<Tufts>();
        public bool HasBowl;
        public Vector2 BowlAt;
        public float BowlRadius, BowlThin, BowlRagged, BowlDensity;
        public Vector2[] Trail;
        public float TrailHalf, TrailBare;
        public bool HasDen;
        public Vector2 DenMin, DenMax;
        public float DenFloor, DenEase;
        public bool HasDenHole;          // the terrain cells opened over the burrow's passage
        public Vector2 DenHoleMin, DenHoleMax;
        public float RockFrom, RockTo;

        /// <summary>True where the region has any share of the ground.</summary>
        public bool InPatch(Vector2 p) => Share(p) > 0f;

        public bool InAccepted(Vector2 p) => HasAccepted && p.x >= AcceptedMin.x && p.x <= AcceptedMax.x && p.y >= AcceptedMin.y && p.y <= AcceptedMax.y;

        /// <summary>0 outside the region, 1 inside, half on the outline. Two regions along the same line add up to 1.</summary>
        public float Share(Vector2 p) => Blend(p, false);

        /// <summary>The same for trunks: at a fence they stand at full strength up to the border's outer edge.</summary>
        public float TreeShare(Vector2 p) => Blend(p, true);

        private float Blend(Vector2 p, bool trees)
        {
            if (p.x < Min.x || p.x > Max.x || p.y < Min.y || p.y > Max.y) return 0f;
            float edge = EdgeAt(p, out bool fence, out float loose);
            if (edge <= 0f) return Inside(p) >= 0f ? 1f : 0f;
            float stray = WANDER * edge * loose;
            if (stray > 0f)   // the same bend for every region, so neighbours keep adding up
                p += 2f * stray * new Vector2(Mathf.PerlinNoise(p.x * 0.045f + 311f, p.y * 0.045f + 47f) - 0.5f, Mathf.PerlinNoise(p.x * 0.045f + 73f, p.y * 0.045f + 209f) - 0.5f);
            float share = Math.Ramp(Inside(p) + edge * 0.5f, 0f, edge);
            return trees && fence && share > 0f ? 1f : share;
        }

        /// <summary>The border's width by the nearest stretch of outline, easing from a border line's own width to the region's past its ends.</summary>
        private float EdgeAt(Vector2 p, out bool fence, out float loose)
        {
            float edge = Edge, d = Borders.Count == 0 ? 0f : OutlineDistance(p);
            fence = false; loose = 1f;
            foreach (Border b in Borders)
            {
                float past = Math.PolylineDistance(p, b.Line, out _) - d;
                float t = Mathf.Clamp01(past / Mathf.Max(Edge * 0.5f, 0.01f));
                float own = Mathf.Lerp(b.Edge, Edge, t);   // narrower or wider than the region's: the one that differs most holds
                if (Mathf.Abs(own - Edge) > Mathf.Abs(edge - Edge)) edge = own;
                loose = Mathf.Min(loose, t);
                fence |= b.Fence && past < 0.01f;
            }
            return edge;
        }

        private float OutlineDistance(Vector2 p)
        {
            float best = float.PositiveInfinity;
            for (int i = 0, j = Outline.Length - 1; i < Outline.Length; j = i++)
            {
                Vector2 a = Outline[j], ab = Outline[i] - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, (p - a - ab * t).sqrMagnitude);
            }
            return Mathf.Sqrt(best);
        }

        /// <summary>Metres inside the outline; negative outside it.</summary>
        private float Inside(Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = Outline.Length - 1; i < Outline.Length; j = i++)
            {
                Vector2 a = Outline[i], b = Outline[j];
                if (a.y > p.y != b.y > p.y && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside ? OutlineDistance(p) : -OutlineDistance(p);
        }

        /// <summary>The model names the stands use, each once, in the order they first appear.</summary>
        public string[] Models() =>
            Stands.SelectMany(s => s.Centre.Concat(s.Others).Concat(s.Extra)).Distinct().ToArray();

        /// <summary>The ground with the den's floor cut into it: only ever lower than <paramref name="h"/>.</summary>
        public float Height(Vector2 p, float h)
        {
            if (!HasDen) return h;
            float d = Math.RectDistance(p, (DenMin + DenMax) * 0.5f, DenMax - DenMin);
            return d >= DenEase ? h : Mathf.Min(h, Mathf.Lerp(DenFloor, h, Math.Ramp(d, 0f, DenEase)));
        }

        /// <summary>True where no trunk of the region may stand.</summary>
        public bool TreeFree(Vector2 p) => Kept(p) || CutOpen(p);

        /// <summary>The same for a tree of the valley's own still standing in the soft border; a low lane fells it too.</summary>
        public bool FellsValleyTree(Vector2 p) => TreeFree(p) || Lanes.Any(l => l.Low && Off(p, l) < l.Half);

        private bool Kept(Vector2 p)
        {
            foreach (Clear c in Clears) if (Vector2.Distance(p, c.At) < c.Radius) return true;
            foreach (Lane l in Lanes) if (!l.Cut && !l.Low && Off(p, l) < l.Half) return true;
            return TrailDistance(p) < TrailHalf + 1.5f;
        }

        /// <summary>Ground opened after the accepted patch was planted: cut lanes, the path and the drag ruts.</summary>
        private bool CutOpen(Vector2 p)
        {
            foreach (Lane l in Lanes) if (l.Cut && !l.Low && Off(p, l) < l.Half) return true;
            foreach (Track t in Tracks) if (Math.PolylineDistance(p, t.Points, out _) < t.Half + 1f) return true;
            return PathDistance(p) < PathHalf + 1.5f;
        }

        /// <summary>A low lane fells what stands up into the view and leaves the stumps, logs and brush under it.</summary>
        private bool HidesAView(Tree t)
        {
            if (Flattest(t.Model) < 90f || t.Model.Contains("Stump") || t.Model.Contains("Boulder")) return false;
            foreach (Lane l in Lanes) if (l.Low && Off(t.At, l) < l.Half) return true;
            return false;
        }

        public float TrailDistance(Vector2 p) => Trail == null ? float.PositiveInfinity : Math.PolylineDistance(p, Trail, out _);

        public float PathDistance(Vector2 p) => Path == null ? float.PositiveInfinity : Math.PolylineDistance(p, Path, out _);

        private static float Off(Vector2 p, Lane l) => Math.PolylineDistance(p, new[] { l.From, l.To }, out _);

        public Stand StandAt(Vector2 p, float height, float slope)
        {
            for (int i = 0; i < Stands.Count; i++)
            {
                Stand s = Stands[i];
                if (s.Rest) return s;
                if (s.Accepted is bool only && only != InAccepted(p)) continue;
                if (s.Tested && !(height > s.Above || height < s.Below || p.x < s.WestOf || (slope > s.Steeper && p.y < s.SteepSouthOf))) continue;
                // The share follows a slow noise of the stand's own, so a wet hollow is one place and not a scatter of single trees.
                if (s.Share < 1f && Rank(Mathf.PerlinNoise(p.x * 0.07f + 91.3f + i * 37.1f, p.y * 0.07f + 17.7f + i * 11.9f)) >= s.Share) continue;
                if (s.Near < float.PositiveInfinity && !Near(p, s.Near)) continue;
                return s;
            }
            return Stands[Stands.Count - 1];
        }

        /// <summary>Noise gathers round its middle: this spreads it, so a share of 0.1 covers about a tenth of the ground.</summary>
        private static float Rank(float noise) => 1f / (1f + Mathf.Exp((0.47f - noise) / RANK_WIDTH));

        private bool Near(Vector2 p, float metres)
        {
            foreach (Border b in Borders) if (Math.PolylineDistance(p, b.Line, out _) < metres) return true;
            return PathDistance(p) < metres;
        }

        /// <summary>
        /// Every tree, log, stump and boulder of the region. Each group draws from its own seed, so a change in one place leaves the
        /// trees of the other groups as they were; logs and boulders are dealt to every n-th group of a stand, so those can move.
        /// The accepted patch comes first and as if the region ended there (<paramref name="before"/>: the valley's trunks as they stood
        /// round it), then only loses what stands on ground opened since. <paramref name="allowed"/> is the valley's own rule (roads, sites,
        /// slopes, sight corridors), <paramref name="ledge"/> the same for a stand that may stand steeper; <paramref name="around"/> are the
        /// trunks already standing; <paramref name="share"/> is the region's part of the ground beside its neighbours.
        /// </summary>
        public List<Tree> Plan(Func<Vector2, float> ground, Func<Vector2, float> slope, Func<Vector2, bool> allowed, IEnumerable<Vector2> around,
            IEnumerable<Vector2> before = null, Func<Vector2, float, bool> ledge = null, Func<Vector2, float> share = null, List<string> warnings = null)
        {
            share ??= TreeShare;
            var trees = new List<Tree>();
            if (HasAccepted)
            {
                Grow(trees, new Spots(before ?? around), AcceptedMin, AcceptedMax, ground, slope, InAccepted, _ => true, (p, _) => !Kept(p) && allowed(p));
                trees.RemoveAll(t => CutOpen(t.At));
            }

            int accepted = trees.Count;
            var taken = new Spots(around);
            foreach (Tree t in trees) taken.Add(t.At);
            Grow(trees, taken, Min, Max, ground, slope, p => !InAccepted(p) && share(p) > 0f, p => Hash(p) < share(p),
                (p, s) => !TreeFree(p) && (s.Ledge > 0f && ledge != null ? ledge(p, s.Ledge) : allowed(p)));
            accepted -= trees.Take(accepted).Count(HidesAView);
            trees.RemoveAll(HidesAView);

            if (trees.Count <= Cap) return trees;
            warnings?.Add($"wood: region '{Id}' plans {trees.Count} trees, over its cap of {Cap}: thinned evenly to {Cap}");
            int room = Mathf.Max(Cap - accepted, 0), extra = trees.Count - accepted;
            List<Tree> kept = trees.GetRange(0, Mathf.Min(accepted, Cap));
            for (int i = 0; i < room; i++) kept.Add(trees[accepted + (int)((long)i * extra / room)]);
            return kept;
        }

        private void Grow(List<Tree> trees, Spots taken, Vector2 min, Vector2 max, Func<Vector2, float> ground, Func<Vector2, float> slope,
            Func<Vector2, bool> mine, Func<Vector2, bool> begins, Func<Vector2, Stand, bool> open)
        {
            var groups = new Dictionary<Stand, int>();   // how many groups each stand has so far: every n-th gets a log or a boulder
            for (int cz = Mathf.FloorToInt(min.y / Spacing); cz * Spacing < max.y; cz++)
                for (int cx = Mathf.FloorToInt(min.x / Spacing); cx * Spacing < max.x; cx++)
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
                    if (!mine(centre) || !begins(centre)) continue;
                    Stand stand = StandAt(centre, ground(centre), slope(centre));
                    bool Free(Vector2 p, float gap) => mine(p) && open(p, stand) && taken.Clear(p, gap);

                    if (R(0f, 1f) > stand.Chance) continue;
                    if (stand.Centre.Length > 0 && Free(centre, BIG_GAP))
                    {
                        string model = Pick(stand.Centre);
                        if (slope(centre) <= Flattest(model)) Add(centre, model, 0.9f, 1.15f);
                    }

                    int wanted = random.Next(stand.Fewest, stand.Most + 1);
                    for (int i = 0, tries = 0; i < wanted && tries < wanted * 6; tries++)
                    {
                        float a = R(0f, 2f * Mathf.PI), r = Mathf.Sqrt(R(0.12f, 1f)) * stand.Reach;
                        Vector2 p = centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                        string model = Pick(stand.Others);
                        if (!Free(p, GAP) || StandAt(p, ground(p), slope(p)) != stand || slope(p) > Flattest(model)) continue;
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
                        float flattest = Flattest(model);
                        if (!Free(p, flattest < 90f ? 3f : GAP) || slope(p) > flattest) continue;
                        Add(p, model, 0.75f, 1.15f);
                        break;
                    }
                }
        }

        /// <summary>The steepest ground a model lies on: terrain trees stand upright, so a long one would hang in the air on a slope.</summary>
        private static float Flattest(string model) =>
            model.Contains("Log") || model.Contains("Felled") ? EXTRA_SLOPE : model.Contains("Brush") || model.Contains("RootPlate") ? PILE_SLOPE : 90f;

        /// <summary>Trunks on a grid, to ask quickly whether a spot is free.</summary>
        private sealed class Spots
        {
            private const float CELL = 5f;   // over the widest gap asked for
            private readonly Dictionary<(int, int), List<Vector2>> _cells = new Dictionary<(int, int), List<Vector2>>();

            public Spots(IEnumerable<Vector2> trunks) { foreach (Vector2 t in trunks) Add(t); }

            private static int Cell(float v) => Mathf.FloorToInt(v / CELL);

            public void Add(Vector2 p)
            {
                (int, int) key = (Cell(p.x), Cell(p.y));
                if (!_cells.TryGetValue(key, out List<Vector2> cell)) _cells[key] = cell = new List<Vector2>();
                cell.Add(p);
            }

            public bool Clear(Vector2 p, float gap)
            {
                int cx = Cell(p.x), cz = Cell(p.y);
                for (int x = cx - 1; x <= cx + 1; x++)
                    for (int z = cz - 1; z <= cz + 1; z++)
                        if (_cells.TryGetValue((x, z), out List<Vector2> cell))
                            foreach (Vector2 t in cell)
                                if (Vector2.Distance(t, p) < gap) return false;
                return true;
            }
        }

        /// <summary>Paint shares, blended over what is there in this order: bare earth, mud, rock, churned wet mud.</summary>
        /// <param name="part">The region's part of the ground beside its neighbours; by itself its <see cref="Share"/>.</param>
        public (float trodden, float mud, float wet, float rock) Paint(Vector2 p, float slope, float roadDistance, float? part = null)
        {
            float road = Math.Ramp(roadDistance, 2f, 7f), share = (part ?? Share(p)) * road;
            if (share <= 0f) return default;
            // Patches about ten metres across: no wide stretch of one ground, no speckle.
            float patch = Math.Ramp(Mathf.PerlinNoise(p.x * 0.11f + 7f, p.y * 0.11f + 3f), 0.35f, 0.6f);
            float trodden = Mathf.Lerp(Mathf.Lerp(TroddenLeast, TroddenMost, patch), 1f, Bare), mud = MudMost * patch, wet = 0f;
            foreach (Clear c in Clears)
                if (c.Bare > 0f)
                {
                    float bare = 1f - Math.Ramp(Vector2.Distance(p, c.At), c.Bare, c.Bare + 2.5f);
                    trodden = Mathf.Lerp(trodden, 0.95f, bare);
                    mud = Mathf.Lerp(mud, 0.12f, bare);
                }
            float torn = 0.25f * (Mathf.PerlinNoise(p.x * 0.9f + 5f, p.y * 0.9f) - 0.5f);
            if (Path != null)
            {
                float worn = 1f - Math.Ramp(PathDistance(p) + torn * 2f, PathHalf * 0.6f, PathHalf + 1f);
                trodden = Mathf.Lerp(trodden, 0.95f, worn);
                mud = Mathf.Lerp(mud, 0.1f, worn);
            }
            // The drag mark keeps its strength up to the border's outer edge.
            if (Trail != null)
                wet = (1f - Math.Ramp(TrailDistance(p) + torn, TrailHalf * 0.7f, TrailHalf * 1.7f)) * road * Math.Ramp(Inside(p) + EdgeAt(p, out _, out _) * 0.5f, 0f, TRAIL_EDGE);
            foreach (Track t in Tracks)
                wet = Mathf.Max(wet, 0.8f * share * (1f - Math.Ramp(Math.PolylineDistance(p, t.Points, out _) + torn * 2f, t.Half * 0.5f, t.Half + 0.6f)));
            return (trodden * share, mud * share, wet, Math.Ramp(slope, RockFrom, RockTo) * share);
        }

        /// <summary>What breaks up the bare rock high on the mountain wall, blended over it: soil held on the flatter ledges, then loose stone.</summary>
        public (float soil, float stony) Wall(Vector2 p, float height, float slope, float? part = null)
        {
            if (height <= WallAbove - 6f) return default;
            float share = (part ?? Share(p)) * Math.Ramp(height, WallAbove - 6f, WallAbove + 6f);
            if (share <= 0f) return default;
            // Two sizes of patch, longer along the contour than up it, against the rock texture's repeating.
            float wide = Mathf.PerlinNoise(p.x * 0.021f + 131f, height * 0.06f + p.y * 0.012f + 5f), small = Mathf.PerlinNoise(p.x * 0.09f + 17f, height * 0.17f + p.y * 0.05f + 61f);
            float soil = WallSoil * Math.Ramp(wide * 0.6f + small * 0.4f, 0.42f, 0.58f) * (1f - Math.Ramp(slope, 52f, 66f));
            float stony = WallStony * Math.Ramp(small * 0.65f + Mathf.PerlinNoise(p.x * 0.03f + 7f, p.y * 0.03f + 88f) * 0.35f, 0.5f, 0.64f);
            return (soil * share, stony * share);
        }

        /// <summary>How many clumps of one kind a cell holds. <paramref name="cell"/> is any number that tells cells apart.</summary>
        public int Undergrowth(Cover kind, Vector2 p, float height, float slope, float roadDistance, int cell, float? part = null)
        {
            float share = (part ?? Share(p)) * Math.Ramp(roadDistance, 2.5f, 7f);
            if (share <= 0f || slope > MAX_UNDER_SLOPE) return 0;
            float trail = TrailDistance(p);
            if (trail < TrailBare || PathDistance(p) < PathBare) return 0;
            foreach (Track t in Tracks)
                if (Math.PolylineDistance(p, t.Points, out _) < t.Bare) return 0;
            foreach (Clear c in Clears)
                if (Vector2.Distance(p, c.At) < c.Bare) return 0;
            if (kind != Cover.Litter && kind != Cover.Moss && kind != Cover.Needles && Lanes.Any(l => Off(p, l) < l.Under)) return 0;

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
                else if (kind == Cover.Needles) density = s.Needles * Mathf.Lerp(0.5f, 1f, Clump(p, 0.19f, 29f)) * wood;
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
            if (!HasBowl) return 0f;
            float ragged = (Mathf.PerlinNoise(p.x * 0.28f + 33f, p.y * 0.28f + 8f) - 0.5f) * 2f * BowlRagged;
            float cover = 1f - Math.Ramp(Vector2.Distance(p, BowlAt) + ragged, BowlRadius - BowlThin, BowlRadius);
            // Clumps with gaps between them, tighter in the middle.
            return cover * Mathf.Lerp(0.55f, 1f, Clump(p, 0.45f, 71f));
        }

        private static float Clump(Vector2 p, float frequency, float offset) =>
            Math.Ramp(Mathf.PerlinNoise(p.x * frequency + offset, p.y * frequency + offset * 0.7f), 0.4f, 0.62f);

        /// <summary>0..1 from a place alone, so whether a tree stands in a soft border doesn't depend on the others.</summary>
        internal static float Hash(Vector2 p) => Hash(unchecked(Mathf.RoundToInt(p.x * 50f) * 73856093 ^ Mathf.RoundToInt(p.y * 50f) * 19349663), 7);

        private static float Hash(int cell, int salt)
        {
            uint h = unchecked((uint)cell * 2654435761u ^ (uint)(salt + 1) * 40503u);
            h ^= h >> 15; h = unchecked(h * 2246822519u); h ^= h >> 13;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }

        // ------------------------------------------------------------------------------------ reading

        /// <summary>
        /// The regions of the wood block. One that can't be read is left out with one warning naming it and the field: its ground
        /// stays as the valley builds it, and the others still stand.
        /// </summary>
        internal static List<Area1WoodRules> ReadAll(JToken token, IReadOnlyDictionary<string, JObject> features, List<string> warnings)
        {
            var all = new List<Area1WoodRules>();
            if (!(token is JObject wood) || !(wood["regions"] is JArray regions))
            {
                warnings?.Add("wood: 'wood' needs a list 'regions', the forest is left as the valley builds it");
                return all;
            }
            for (int i = 0; i < regions.Count; i++)
            {
                Area1WoodRules region = Read(regions[i], i, features, warnings);
                if (region == null) continue;
                if (all.Any(r => r.Id == region.Id)) warnings?.Add($"wood: region '{region.Id}' is there twice, only the first is used");
                else all.Add(region);
            }
            return all;
        }

        private static Area1WoodRules Read(JToken token, int index, IReadOnlyDictionary<string, JObject> features, List<string> warnings)
        {
            string name = $"region {index}";
            string block = "", at = "region";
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
            bool? Flag(JObject o, string key) { at = block + key; return o[key] == null ? (bool?)null : o[key].Type == JTokenType.Boolean ? (bool)o[key] : throw new FormatException("not true or false"); }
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
                Vector2[] Line(JObject o, string key)
                {
                    Vector2[] line = Array(o, key).Select(Point).ToArray();
                    if (line.Length < 2 || line.All(p => Vector2.Distance(p, line[0]) < 0.1f)) throw new FormatException("two different points at least");
                    return line;
                }

                JObject n = token as JObject ?? throw new FormatException("not a block");
                at = "id";
                string id = n["id"]?.Type == JTokenType.String && (string)n["id"] != "" ? (string)n["id"] : throw new FormatException("a name");
                name = $"region '{id}'";
                var r = new Area1WoodRules { Id = id, Outline = Line(n, "outline"), Edge = F(n, "edge", null, 0f, 200f) };
                foreach (JObject b in List(n, "borders"))
                    r.Borders.Add(new Border { Line = Line(b, "line"), Edge = F(b, "edge", null, 0f, 200f), Fence = Flag(b, "fence") ?? false });
                float reach = Mathf.Max(r.Edge, r.Borders.Count == 0 ? 0f : r.Borders.Max(b => b.Edge)) * (0.5f + WANDER) + 0.01f;
                r.Min = new Vector2(r.Outline.Min(p => p.x), r.Outline.Min(p => p.y)) - Vector2.one * reach;
                r.Max = new Vector2(r.Outline.Max(p => p.x), r.Outline.Max(p => p.y)) + Vector2.one * reach;
                if (Block(n, "accepted", false) is JObject accepted)
                {
                    Vector2 x = V(accepted, "x"), z = V(accepted, "z");
                    r.HasAccepted = true; r.AcceptedMin = new Vector2(x.x, z.x); r.AcceptedMax = new Vector2(x.y, z.y);
                }
                block = "";
                r.Cap = (int)F(n, "cap", null, 1f, 20000f);
                r.Spacing = F(n, "spacing"); r.Seed = (int)F(n, "seed", null, -1e6f, 1e6f);
                r.RockFrom = V(n, "rock_slope").x; r.RockTo = V(n, "rock_slope").y;
                foreach (JObject c in List(n, "clear"))
                    r.Clears.Add(new Clear { Id = c["id"]?.ToString(), At = V(c, "at"), Radius = F(c, "radius", null, 0f), Bare = F(c, "bare", 0f, 0f) });
                foreach (JObject l in List(n, "lanes"))
                {
                    var lane = new Lane { Id = l["id"]?.ToString(), Half = F(l, "half", null, 0f), Under = F(l, "under", 0f, 0f), Cut = Flag(l, "cut") ?? false, Low = Flag(l, "low") ?? false, From = V(l, "from"), To = V(l, "to") };
                    if (Vector2.Distance(lane.From, lane.To) < 0.1f) throw new FormatException("a lane of no length");
                    r.Lanes.Add(lane);
                }
                foreach (JObject t in List(n, "slope_tufts"))
                    r.Slopes.Add(new Tufts { At = V(t, "at"), Radius = F(t, "radius", null, 0.1f), Density = F(t, "density", null, 0f, MAX_CLUMPS) });
                if (Block(n, "bowl", false) is JObject bowl)
                {
                    r.HasBowl = true;
                    r.BowlAt = V(bowl, "at"); r.BowlRadius = F(bowl, "radius"); r.BowlThin = F(bowl, "thin");
                    r.BowlRagged = F(bowl, "ragged", null, 0f); r.BowlDensity = F(bowl, "density", null, 0f, MAX_CLUMPS);
                }
                if (Block(n, "paint", false) is JObject paint)
                {
                    Vector2 trodden = V(paint, "trodden");
                    if (trodden.x < 0f || trodden.y < trodden.x || trodden.y > 1f) throw new FormatException("[least, most] within 0..1");
                    r.TroddenLeast = trodden.x; r.TroddenMost = trodden.y; r.MudMost = F(paint, "mud", null, 0f, 1f); r.Bare = F(paint, "bare", 0f, 0f, 1f);
                }
                if (Block(n, "wall", false) is JObject wall)
                {
                    r.WallAbove = F(wall, "above"); r.WallSoil = F(wall, "soil", null, 0f, 1f); r.WallStony = F(wall, "stony", null, 0f, 1f);
                }
                if (Block(n, "path", false) is JObject path)
                {
                    at = "path.feature";
                    if (features == null || path["feature"] == null || !features.TryGetValue(path["feature"].ToString(), out JObject way)) throw new FormatException("no such line feature");
                    r.Path = Line(way, "points");
                    r.PathHalf = F(path, "half", null, 0.05f); r.PathBare = F(path, "bare", null, 0f); r.PathGrade = F(path, "grade", 0f, 0f, 44f);
                }
                foreach (JObject t in List(n, "tracks"))
                    r.Tracks.Add(new Track { Points = Line(t, "points"), Half = F(t, "half", null, 0.05f), Bare = F(t, "bare", null, 0f) });
                if (Block(n, "trail", false) is JObject trail)
                {
                    r.Trail = Line(trail, "points");
                    r.TrailHalf = F(trail, "half", null, 0.05f); r.TrailBare = F(trail, "bare", null, 0f);
                }
                if (Block(n, "den", false) is JObject den)
                {
                    r.HasDen = true;
                    Vector2 dx = V(den, "x"), dz = V(den, "z");
                    r.DenMin = new Vector2(dx.x, dz.x); r.DenMax = new Vector2(dx.y, dz.y);
                    r.DenFloor = F(den, "floor"); r.DenEase = F(den, "ease");
                    ReadDenHole(r, den["hole"], name, warnings);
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
                        BrownFern = F(s, "brown_fern", 0.5f, 0f, 1f), Straw = F(s, "straw", 0f, 0f, MAX_CLUMPS), Needles = F(s, "needles", 0f, 0f, MAX_CLUMPS),
                        Near = F(s, "near", float.PositiveInfinity, 0.1f), Accepted = Flag(s, "accepted"), Ledge = F(s, "ledge_slope", 0f, 0f, 60f),
                    };
                    Vector2 count = s["count"] == null ? Vector2.zero : V(s, "count");
                    if (count.x < 0f || count.y < count.x || count.y > MAX_STAND || (count.y > 0f && stand.Others.Length == 0)) throw new FormatException($"stand '{stand.Id}': [fewest, most] up to {MAX_STAND}, with others to draw from");
                    stand.Fewest = (int)count.x; stand.Most = (int)count.y;
                    stand.Tested = s["above"] != null || s["below"] != null || s["west_of"] != null || s["steeper"] != null;
                    stand.Rest = !stand.Tested && stand.Share >= 1f && stand.Near == float.PositiveInfinity && stand.Accepted == null;
                    r.Stands.Add(stand);
                }

                bool Held(Vector2 p) => r.TreeShare(p) > 0f;
                Vector2 outer = Vector2.one * r.DenEase;
                string bad = r.Outline.Length < 3 || Mathf.Abs(Area(r.Outline)) < 1f || r.Outline.Any(p => Mathf.Abs(p.x) > WORLD || Mathf.Abs(p.y) > WORLD) || RepeatsAPoint(r.Outline)
                        ? "'outline' (three different points at least, on the terrain)"
                    : r.HasAccepted && (r.AcceptedMax.x <= r.AcceptedMin.x || r.AcceptedMax.y <= r.AcceptedMin.y) ? "'accepted' (x and z as [from, to])"
                    : r.Spacing < 3f ? "'spacing' (3 m at least)"
                    : r.RockTo <= r.RockFrom ? "'rock_slope' ([from, to] degrees)"
                    : r.HasBowl && (r.BowlRadius <= 0f || r.BowlThin <= 0f || r.BowlThin > r.BowlRadius || !Held(r.BowlAt)) ? "'bowl' (inside the region, thin within its radius)"
                    : r.HasDen && (r.DenMax.x <= r.DenMin.x || r.DenMax.y <= r.DenMin.y || r.DenEase <= 0f || !Held(r.DenMin - outer) || !Held(r.DenMax + outer))
                        ? "'den' (inside the region, its ease included)"
                    : r.Stands.Count == 0 || r.Stands.Take(r.Stands.Count - 1).Any(s => s.Rest) || !r.Stands[r.Stands.Count - 1].Rest ? "'stands' (the last one, and only it, has no condition)"
                    : null;
                if (bad == null) return r;
                warnings?.Add($"wood: {name}: {bad} is out of range, it stays as the valley builds it");
            }
            catch (Exception e)   // whatever is wrong in here must not take the rest of wilds.json with it
            {
                warnings?.Add($"wood: {name}: '{at}' is unusable ({e.Message}), it stays as the valley builds it");
            }
            return null;
        }

        /// <summary>The den's optional hole. One that cannot be used is one warning and no hole; the den and its region stand.</summary>
        private static void ReadDenHole(Area1WoodRules r, JToken token, string name, List<string> warnings)
        {
            if (token == null) return;
            bool Range(string key, out Vector2 range)
            {
                range = default;
                if (!(token is JObject hole) || !(hole[key] is JArray a) || a.Count != 2 || a.Any(t => t.Type != JTokenType.Integer && t.Type != JTokenType.Float)) return false;
                range = new Vector2((float)a[0], (float)a[1]);
                return range.y > range.x && Mathf.Abs(range.x) <= WORLD && Mathf.Abs(range.y) <= WORLD;   // false for NaN too
            }
            string bad = !Range("x", out Vector2 x) ? "x" : !Range("z", out Vector2 z) ? "z" : null;
            if (bad != null)
            {
                warnings?.Add($"wood: {name}: 'den.hole.{bad}' is unusable ([from, to] on the terrain), no hole is cut: the den's passage is shut by the ground");
                return;
            }
            Range("z", out z);
            r.HasDenHole = true;
            r.DenHoleMin = new Vector2(x.x, z.x); r.DenHoleMax = new Vector2(x.y, z.y);
        }

        /// <summary>
        /// The den hole's cells on a grid of hole cells (those whose middle is inside), as [min, max) indices. Empty without a hole.
        /// </summary>
        public RectInt DenHoleCells(Vector2 terrainMin, float size, int resolution)
        {
            if (!HasDenHole || resolution <= 0) return default;
            float cell = size / resolution;
            int First(float v, float min) => Mathf.Clamp(Mathf.CeilToInt((v - min) / cell - 0.5f), 0, resolution);
            int x0 = First(DenHoleMin.x, terrainMin.x), z0 = First(DenHoleMin.y, terrainMin.y);
            return new RectInt(x0, z0, First(DenHoleMax.x, terrainMin.x) - x0, First(DenHoleMax.y, terrainMin.y) - z0);
        }

        private static float Area(Vector2[] line)
        {
            float sum = 0f;
            for (int i = 0, j = line.Length - 1; i < line.Length; j = i++) sum += line[j].x * line[i].y - line[i].x * line[j].y;
            return sum * 0.5f;
        }

        private static bool RepeatsAPoint(Vector2[] line)
        {
            for (int i = 0, j = line.Length - 1; i < line.Length; j = i++)
                if (Vector2.Distance(line[i], line[j]) < 0.01f) return true;
            return false;
        }
    }
}
