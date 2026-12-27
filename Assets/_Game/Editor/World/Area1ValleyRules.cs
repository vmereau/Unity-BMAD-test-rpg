using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The valley's large shapes (spec-area-1-reshape-valley), over the ground the other rules leave: the mountain wall's
    /// outline, the floor's climb, the ridges, the plateaus round the quarry, the mass behind it, the folds, then the graded paths. Built ground and
    /// the goat track keep their exact heights. Numbers: valley.json. <c>Tools/World/valley_plan.py</c> holds the same formulas
    /// and checks the result, so change both together: doubles throughout, so that the two agree to the millimetre.
    /// </summary>
    public sealed class Area1ValleyRules
    {
        public const string FILE = "docs/World/Areas/area-001/valley.json";
        private const double SIZE = 1000.0;
        private const double PATH_STEP = 3.0;      // metres between the points of a graded path's profile
        private const double PATH_SHOULDER = 9.0;  // over which a graded path meets the ground beside it
        private const double PATH_FIXED = 4.0;     // a path keeps today's height this close to built ground
        private const int PATH_PASSES = 200;
        private const float TRAIL_VERGE = 1.5f;    // bare of trees on each side of a plateau's trail

        private sealed class Ridge { public Line Line; public int Seed; public double From, To, Crest, Reach; }
        private sealed class Plateau { public double[][] Outline; public Line Edge; public int Seed; public double Height; }
        private sealed class Path { public double[][] Points; public double Half; }

        private readonly struct Rect
        {
            private readonly double _x, _z, _w, _d;
            public Rect(double x, double z, double w, double d) { _x = x; _z = z; _w = w * 0.5; _d = d * 0.5; }
            public double Distance(double x, double z) => Hypot(Math.Max(Math.Abs(x - _x) - _w, 0), Math.Max(Math.Abs(z - _z) - _d, 0));
        }

        private sealed class Line
        {
            private readonly double[][] _points;
            private readonly double[] _along;

            public Line(double[][] points)
            {
                _points = points;
                _along = new double[points.Length];
                for (int i = 1; i < points.Length; i++) _along[i] = _along[i - 1] + Hypot(points[i][0] - points[i - 1][0], points[i][1] - points[i - 1][1]);
            }

            public double Distance(double x, double z) => Distance(x, z, out _, out _);

            /// <summary>Distance to the line; <paramref name="along"/> is the share of its length at the nearest point, <paramref name="at"/> its place in points.</summary>
            public double Distance(double x, double z, out double along, out double at)
            {
                double best = 1e9;
                along = at = 0;
                for (int i = 0; i + 1 < _points.Length; i++)
                {
                    double px = _points[i][0], pz = _points[i][1], vx = _points[i + 1][0] - px, vz = _points[i + 1][1] - pz;
                    double t = Clamp(((x - px) * vx + (z - pz) * vz) / (vx * vx + vz * vz), 0, 1);
                    double e = Hypot(x - px - t * vx, z - pz - t * vz);
                    if (!(e < best)) continue;
                    best = e;
                    along = (_along[i] + t * (_along[i + 1] - _along[i])) / _along[_along.Length - 1];
                    at = i + t;
                }
                return best;
            }
        }

        private bool _shaped, _rolls, _folded;   // false: that part is left out

        // Ground that never moves, and ground that moves less.
        private readonly List<Rect> _rects = new List<Rect>();
        private readonly List<(Line line, double half)> _lines = new List<(Line, double)>();
        private readonly List<(double x, double z, double radius)> _points = new List<(double, double, double)>();
        private readonly List<Line> _easyLines = new List<Line>();
        private Rect _firstPad, _secondPad, _easyRect;
        private Line _padsRoad, _track, _river, _treadFirst, _treadSecond;
        private double[] _trackHeights;
        private double _lakeX, _lakeZ, _easyX, _easyZ;

        private double[][] _pull;
        private int _seed1, _seed2;
        private double _wobble1, _wobbleHeight1, _wobble2, _wobbleHeight2;
        private double _rise, _riseStart, _riseRun;
        private readonly List<Ridge> _ridges = new List<Ridge>();
        private readonly List<Plateau> _plateaus = new List<Plateau>();
        private double _scarp;
        private readonly List<(Vector2 center, float radius)> _clearings = new List<(Vector2, float)>();
        private readonly List<(Vector2[] points, float half)> _trails = new List<(Vector2[], float)>();
        private double[][] _shoulder;
        private Line _shoulderEdge;
        private double _rim, _bench, _ravine, _face;
        private double _foldHeight, _foldSpacing;
        private readonly List<Path> _paths = new List<Path>();
        private double _steepest;

        // ---- reading -------------------------------------------------------------------------------------------------

        /// <summary>The valley's shapes from disk. Without the file: none, and one warning.</summary>
        public static Area1ValleyRules Load(IReadOnlyDictionary<string, JObject> features, List<string> warnings, string file = FILE)
        {
            string path = Area1TerrainSculpt.PathOf(file);
            if (File.Exists(path)) return Read(features, File.ReadAllText(path), warnings);
            warnings?.Add($"{file} not found: the valley keeps the ground it had before it was reshaped");
            return new Area1ValleyRules();
        }

        /// <summary>
        /// Never null. A part that can't be read is left out with one warning naming it, and the rest is still built. Without the
        /// kept ground (<c>keep</c>) nothing is: a shape could then run through the camp.
        /// </summary>
        public static Area1ValleyRules Read(IReadOnlyDictionary<string, JObject> features, string json, List<string> warnings)
        {
            var read = new Area1ValleyRules();
            JObject data = null;
            read._shaped = Try("everything", warnings, () => data = JObject.Parse(json)) && Try("everything", warnings, () => read.ReadKeep(features, Part(data, "keep")));
            if (read._shaped) read.ReadShapes(features, data, warnings);
            return read;
        }

        private static bool Try(string part, List<string> warnings, Action read)
        {
            try { read(); return true; }
            catch (Exception e) when (e is Newtonsoft.Json.JsonException || e is FormatException || e is ArgumentException || e is InvalidCastException || e is InvalidOperationException || e is OverflowException)
            {
                warnings?.Add($"{FILE}: {part} left out, {e.Message}");
                return false;
            }
        }

        private static JObject Feature(IReadOnlyDictionary<string, JObject> features, string id) =>
            features.TryGetValue(id, out JObject f) ? f : throw new FormatException($"the layout has no feature '{id}'");

        private void ReadKeep(IReadOnlyDictionary<string, JObject> features, JObject keep)
        {
            JObject Of(string id) => Feature(features, id);
            Line LineOf(string id) => new Line(Points(Of(id)["points"], id));
            Rect RectOf(string id) { JObject f = Of(id); return new Rect(Number(f, "x"), Number(f, "z"), Positive(Number(f, "w"), id + ".w"), Positive(Number(f, "d"), id + ".d")); }
            Rect RectFrom(JToken r, string name) { double[] v = Numbers(r, 4, name); return new Rect(v[0], v[1], Positive(v[2], name), Positive(v[3], name)); }

            foreach (JToken r in List(keep, "rects")) _rects.Add(RectFrom(r, "keep.rects"));
            foreach (JProperty p in Part(keep, "lines").Properties()) _lines.Add((LineOf(p.Name), Positive(Value(p.Value, p.Name), p.Name)));
            foreach (JProperty p in Part(keep, "points").Properties()) { JObject f = Of(p.Name); _points.Add((Number(f, "x"), Number(f, "z"), Positive(Value(p.Value, p.Name), p.Name))); }
            string[] pads = Names(keep, "pads", 2), trodden = Names(keep, "trodden", 2);
            _firstPad = RectOf(pads[0]);
            _secondPad = RectOf(pads[1]);
            _padsRoad = LineOf((string)keep["pads_road"] ?? "");
            string track = (string)keep["track"] ?? "";
            _track = LineOf(track);
            _trackHeights = Numbers(Of(track)["heights"], Points(Of(track)["points"], track).Length, track + ".heights");
            _easyRect = RectFrom(keep["easy_rect"], "keep.easy_rect");
            foreach (string id in Names(keep, "easy_lines", 1)) _easyLines.Add(LineOf(id));
            JObject glade = Of((string)keep["easy_point"] ?? "");
            (_easyX, _easyZ) = (Number(glade, "x"), Number(glade, "z"));
            (_treadFirst, _treadSecond) = (LineOf(trodden[0]), LineOf(trodden[1]));
            _river = LineOf("river");
            (_lakeX, _lakeZ) = (Number(Of("lake"), "x"), Number(Of("lake"), "z"));
        }

        private void ReadShapes(IReadOnlyDictionary<string, JObject> features, JObject data, List<string> warnings)
        {
            // An entry of a list, by its id when it has one.
            string Named(string kind, JToken entry, int i) => $"{kind} '{(entry as JObject)?["id"] ?? i}'";

            Try("outline", warnings, () =>
            {
                JObject outline = Part(data, "outline");
                double[][] pull = Points(outline["pull"], "pull"), wobble = Points(outline["wobble"], "wobble");
                if (pull[0][0] != 0 || pull[pull.Length - 1][0] != 360) throw new FormatException("pull must run from 0 to 360 degrees");
                for (int i = 1; i < pull.Length; i++) if (pull[i][0] <= pull[i - 1][0]) throw new FormatException("pull must have rising bearings");
                double[] seeds = Numbers(outline["seeds"], 2, "seeds");
                if (seeds.Any(s => s != Math.Floor(s))) throw new FormatException("seeds must be whole numbers");
                if (wobble.Length != 2) throw new FormatException("wobble needs two entries");
                (_wobble1, _wobble2) = (Positive(wobble[0][0], "wobble"), Positive(wobble[1][0], "wobble"));
                (_seed1, _seed2, _wobbleHeight1, _wobbleHeight2) = ((int)seeds[0], (int)seeds[1], wobble[0][1], wobble[1][1]);
                _pull = pull;
            });

            Try("floor", warnings, () =>
            {
                JObject floor = Part(data, "floor");
                (_rise, _riseStart, _riseRun) = (Number(floor, "rise"), Number(floor, "start"), Positive(Number(floor, "run"), "run"));
                _rolls = true;
            });

            int n = 0;
            Try("ridges", warnings, () =>
            {
                foreach (JToken r in List(data, "ridges"))
                {
                    int seed = n++;   // its place in the list seeds its noise: one left out leaves the others as they were
                    Try(Named("ridge", r, seed), warnings, () =>
                    {
                        double[] heights = Numbers(r["heights"], 2, "heights");
                        var ridge = new Ridge { Line = new Line(Points(r["line"], "line")), Seed = seed, From = heights[0], To = heights[1], Crest = Number(r, "crest"), Reach = Number(r, "reach") };
                        if (ridge.Reach <= ridge.Crest) throw new FormatException("reach must be more than crest");
                        _ridges.Add(ridge);
                    });
                }
            });

            JObject plateaus = null;
            Try("plateaus", warnings, () =>
            {
                plateaus = Part(data, "plateaus");
                _scarp = Positive(Number(plateaus, "scarp"), "scarp");
                n = 0;
                foreach (JToken p in List(plateaus, "steps"))
                {
                    int seed = n++;
                    Try(Named("plateau", p, seed), warnings, () =>
                    {
                        double[][] line = Outline(p["line"], "line");
                        _plateaus.Add(new Plateau { Outline = line, Edge = Closed(line), Seed = seed, Height = Number(p, "height") });
                    });
                }
            });
            if (plateaus != null)
            {
                Try("plateaus.clearings", warnings, () =>
                {
                    n = 0;
                    foreach (JToken c in List(plateaus, "clearings"))
                        Try(Named("clearing", c, n++), warnings, () => { double[] v = Numbers(c, 3, "clearings"); _clearings.Add((new Vector2((float)v[0], (float)v[1]), (float)Positive(v[2], "radius"))); });
                });
                Try("plateaus.trails", warnings, () =>
                {
                    foreach (string id in Names(plateaus, "trails", 0))
                        Try($"trail '{id}'", warnings, () =>
                        {
                            JObject f = Feature(features, id);
                            _trails.Add((Points(f["points"], id).Select(p => new Vector2((float)p[0], (float)p[1])).ToArray(), (float)Positive(Number(f, "width"), "width") * 0.5f));
                        });
                });
            }

            Try("quarry_shoulder", warnings, () =>
            {
                JObject shoulder = Part(data, "quarry_shoulder");
                double[][] line = Outline(shoulder["outline"], "outline");
                (_rim, _bench, _ravine, _face) = (Number(shoulder, "rim"), Positive(Number(shoulder, "bench"), "bench"), Number(shoulder, "ravine"), Number(shoulder, "face"));
                (_shoulder, _shoulderEdge) = (line, Closed(line));
            });

            Try("folds", warnings, () =>
            {
                JObject folds = Part(data, "folds");
                (_foldHeight, _foldSpacing) = (Number(folds, "height"), Positive(Number(folds, "spacing"), "spacing"));
                _folded = true;
            });

            Try("paths", warnings, () =>
            {
                JObject paths = Part(data, "paths");
                double steepest = Number(paths, "steepest");
                if (steepest <= 0 || steepest >= 45) throw new FormatException("steepest must lie between 0 and 45 degrees");
                _steepest = steepest;
                foreach (JProperty p in Part(paths, "half").Properties())
                    Try($"path '{p.Name}'", warnings, () => _paths.Add(new Path { Points = Points(Feature(features, p.Name)["points"], p.Name), Half = Positive(Value(p.Value, p.Name), p.Name) }));
            });
        }

        private static double[][] Outline(JToken value, string name)
        {
            double[][] points = Points(value, name);
            if (points.Length < 3) throw new FormatException($"'{name}' needs three points or more");
            if (Same(points[0], points[points.Length - 1])) throw new FormatException($"'{name}' repeats its first point at the end: it closes by itself");
            return points;
        }

        private static bool Same(double[] a, double[] b) => a[0] == b[0] && a[1] == b[1];
        private static Line Closed(double[][] outline) => new Line(outline.Append(outline[0]).ToArray());
        private static JObject Part(JToken from, string name) => from[name] as JObject ?? throw new FormatException($"no '{name}'");
        private static JArray List(JToken from, string name) => from[name] as JArray ?? throw new FormatException($"no list '{name}'");
        private static double Number(JToken from, string name) => Value(from[name], name);

        private static double Value(JToken value, string name) =>
            value != null && (value.Type == JTokenType.Integer || value.Type == JTokenType.Float) ? (double)value : throw new FormatException($"'{name}' is not a number");

        private static double Positive(double value, string name) => value > 0 ? value : throw new FormatException($"'{name}' must be over 0");

        private static double[] Numbers(JToken value, int count, string name)
        {
            if (!(value is JArray list) || list.Count != count) throw new FormatException($"'{name}' needs {count} numbers");
            return list.Select(v => Value(v, name)).ToArray();
        }

        private static double[][] Points(JToken value, string name)
        {
            if (!(value is JArray list) || list.Count < 2) throw new FormatException($"'{name}' needs two points or more");
            double[][] points = list.Select(p => Numbers(p, 2, name)).ToArray();
            for (int i = 1; i < points.Length; i++) if (Same(points[i - 1], points[i])) throw new FormatException($"'{name}' has the same point twice in a row");
            return points;
        }

        private static string[] Names(JToken from, string name, int least)
        {
            string[] names = List(from, name).Select(v => (string)v).ToArray();
            return names.Length >= least ? names : throw new FormatException($"'{name}' needs {least} ids");
        }

        // ---- what the plateaus ask of the forest and the paint ----------------------------------------------------------

        /// <summary>The trodden trails over the plateaus, with half their width.</summary>
        public IReadOnlyList<(Vector2[] points, float half)> Trails => _trails;

        /// <summary>True on a trail's trodden earth: no straw or fern there.</summary>
        public bool OnTrail(Vector2 p)
        {
            foreach ((Vector2[] points, float half) in _trails) if (Area1TerrainMath.PolylineDistance(p, points, out _) < half) return true;
            return false;
        }

        /// <summary>True where no tree may grow: the plateaus' clearings and their trails.</summary>
        public bool TreeFree(Vector2 p)
        {
            foreach ((Vector2 center, float radius) in _clearings) if (Vector2.Distance(p, center) < radius) return true;
            foreach ((Vector2[] points, float half) in _trails) if (Area1TerrainMath.PolylineDistance(p, points, out _) < half + TRAIL_VERGE) return true;
            return false;
        }

        // ---- the shapes: valley_plan.py says the same, line for line ---------------------------------------------------

        /// <summary>Reshapes <paramref name="heights"/> in place: metres, rows along z, a square of 1000 m centred on the origin.</summary>
        public void Apply(float[,] heights)
        {
            if (!_shaped) return;
            int n = heights.GetLength(0);
            double cell = SIZE / (n - 1);
            var before = new double[n, n];
            for (int z = 0; z < n; z++) for (int x = 0; x < n; x++) before[z, x] = heights[z, x];

            var shaped = new double[n, n];
            var kept = new double[n, n];    // distance past built ground
            var water = new double[n, n];
            var own = new double[n, n];     // how much of the new height counts
            Parallel.For(0, n, row =>
            {
                double z = -SIZE * 0.5 + row * cell;
                for (int column = 0; column < n; column++)
                {
                    double x = -SIZE * 0.5 + column * cell;
                    Ground g = Read(x, z);
                    double h = Outline(before, x, z, g);
                    h = Ridges(h, x, z, g);
                    if (_rolls) h += Smooth((g.Water - _riseStart) / _riseRun) * (_rise + 0.8 * Noise(x, z, 60, 21)) * g.Wide * (1 - Smooth((h - 14) / 20));
                    h = Plateaus(h, x, z, g, out double flat);
                    h = Quarry(h, x, z, g);
                    double fold = !_folded ? 0 : _foldHeight * Clamp(1 - Math.Abs(0.75 * Noise(x, z, _foldSpacing, 31)) * 1.25, -1.1, 1) + 1.1 * Noise(x, z, 8, 32) - 0.9;
                    h += fold * g.Land * Smooth((g.Easy - 6) / 20) * (1 - Smooth((h - 30) / 25)) * (1 - 0.75 * flat);
                    shaped[row, column] = h;
                    kept[row, column] = g.Base;
                    water[row, column] = g.Water;
                    own[row, column] = Smooth((Math.Min(Math.Min(g.Pads, g.Built), g.Goat - 2) - 0.5) / 6);
                }
            });

            foreach (Path path in _paths) Grade(shaped, before, kept, water, path, cell);

            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                    if (own[z, x] > 0) heights[z, x] = (float)(before[z, x] * (1 - own[z, x]) + shaped[z, x] * own[z, x]);
        }

        /// <summary>What one spot is near: distances to kept ground, and how freely each shape may move it.</summary>
        private struct Ground { public double Built, Pads, Goat, Water, Easy, Loop, Base, Land, Wide; }

        private Ground Read(double x, double z)
        {
            double built = 1e9;
            foreach (Rect r in _rects) built = Math.Min(built, r.Distance(x, z));
            foreach ((Line line, double half) in _lines) built = Math.Min(built, line.Distance(x, z) - half);
            foreach ((double px, double pz, double radius) in _points) built = Math.Min(built, Hypot(x - px, z - pz) - radius);

            double first = _firstPad.Distance(x, z), easy = 1e9;
            foreach (Line line in _easyLines) easy = Math.Min(easy, line.Distance(x, z));
            var g = new Ground
            {
                Built = built,
                Pads = Math.Min(first, _secondPad.Distance(x, z)),
                Goat = _track.Distance(x, z),
                Water = Math.Min(_river.Distance(x, z) - 9, Hypot(x - _lakeX, z - _lakeZ) - 45),
                Easy = Math.Min(_easyRect.Distance(x, z), easy - 3),
                Loop = _treadSecond.Distance(x, z),
            };
            double glade = Hypot(x - _easyX, z - _easyZ) - 14, trod = Math.Min(_treadFirst.Distance(x, z), g.Loop);
            double front = Math.Min(first, _padsRoad.Distance(x, z) - 4);
            g.Base = Math.Min(built, Math.Min(front, g.Pads + 6));
            double near = Smooth(g.Base / 26) * Smooth((g.Water - 12) / 38) * Smooth((g.Goat - 3) / 16);
            g.Land = near * Smooth(g.Easy / 14) * Smooth(glade / 30) * (0.3 + 0.7 * Smooth((trod - 4) / 26));
            g.Wide = Smooth(g.Base / 75) * Smooth((g.Water - 25) / 110) * Smooth(g.Easy / 70) * Smooth(glade / 60) * Smooth(g.Goat / 60);
            return g;
        }

        /// <summary>The wall's line: the ground is read from further out (the wall comes in) or further in (it goes out).</summary>
        private double Outline(double[,] before, double x, double z, in Ground g)
        {
            if (_pull == null) return Sample(before, x, z);
            double bearing = Math.Atan2(z, x) * 180 / Math.PI;
            if (bearing < 0) bearing += 360;
            double pull = 0;
            for (int i = 0; i + 1 < _pull.Length; i++)
                if (bearing >= _pull[i][0] && bearing <= _pull[i + 1][0])
                    pull = _pull[i][1] + (_pull[i + 1][1] - _pull[i][1]) * Smooth((bearing - _pull[i][0]) / (_pull[i + 1][0] - _pull[i][0]));
            pull = pull + _wobbleHeight1 * Noise(x, z, _wobble1, _seed1) + _wobbleHeight2 * Noise(x, z, _wobble2, _seed2);

            double square = Math.Pow(Math.Pow(Math.Abs(x), 6) + Math.Pow(Math.Abs(z), 6), 1.0 / 6);
            pull *= Smooth(Math.Min(g.Base, g.Goat) / 45) * Smooth((g.Water - 5) / 45) * Smooth(g.Easy / 30) * Smooth((square - 205) / 130)
                * (0.15 + 0.85 * Smooth((g.Loop - 4) / 45)) * Smooth((Math.Min(g.Pads, g.Goat) - 6) / 30);
            double k = 1 + pull / Math.Max(Hypot(x, z), 1);
            return Sample(before, x * k, z * k);
        }

        private double Ridges(double h, double x, double z, in Ground g)
        {
            double top = h;
            foreach (Ridge r in _ridges)
            {
                double d = r.Line.Distance(x, z, out double along, out _);
                if (d > r.Reach * 2) continue;   // the noise below shortens the distance by a third at most
                int i = r.Seed;
                double crest = (r.From + (r.To - r.From) * Math.Pow(along, 0.75)) * (1 + 0.105 * Noise(x, z, 18, 40 + i) + 0.05 * Noise(x, z, 7, 60 + i));
                double up = crest * (1 - Smooth((d * (1 + 0.12 * Noise(x, z, 20, 80 + i)) - r.Crest) / (r.Reach - r.Crest)));
                if (up > 0) top = Math.Max(top, 6 + up * 0.92);
            }
            return h + (top - h) * g.Land;
        }

        /// <summary>Level shelves, low to high, each over a step of rock: they cut into higher ground and stand out of lower ground.
        /// <paramref name="flat"/> is how much of the spot is a level top.</summary>
        private double Plateaus(double h, double x, double z, in Ground g, out double flat)
        {
            double shaped = h;
            flat = 0;
            foreach (Plateau p in _plateaus)
            {
                int i = p.Seed;
                double edge = p.Edge.Distance(x, z);
                double o = (Inside(p.Outline, x, z) ? -edge : edge) + 2.6 * Noise(x, z, 15, 90 + i) + 1.3 * Noise(x, z, 6, 110 + i);
                double top = p.Height + 0.7 * Noise(x, z, 24, 130 + i), inside = 1 - Smooth((o + 6) / 6);
                shaped = shaped > top ? shaped + (top - shaped) * inside : Math.Max(shaped, top - Math.Max(o, 0) * _scarp);
                flat = Math.Max(flat * (1 - inside), inside);
            }
            double share = Smooth(g.Base / 14) * Smooth((g.Water - 12) / 30) * Smooth((g.Goat - 6) / 9);
            flat *= share;
            return h + (shaped - h) * share;
        }

        /// <summary>The mass behind the quarry and Ruins 2: it climbs in benches from their rim to the wall; the goat track is a ravine in it.</summary>
        private double Quarry(double h, double x, double z, in Ground g)
        {
            if (_shoulder == null) return h;
            double edge = _shoulderEdge.Distance(x, z);
            if (edge > 40 && !Inside(_shoulder, x, z)) return h;
            double o = (Inside(_shoulder, x, z) ? -edge : edge) + 4.5 * Noise(x, z, 14, 61) + 2.5 * Noise(x, z, 6, 62);
            if (o >= 0) return h;
            double rise = _rim + Math.Max(g.Pads - 24, 0) + (6 * Noise(x, z, 22, 63) + 10 * Noise(x, z, 46, 65)) * Smooth((g.Pads - 24) / 22);
            double f = rise / _bench - Math.Floor(rise / _bench);
            double cut = 0.85 * Smooth((Noise(x, z, 36, 66) + 0.4) / 1.2);   // the benches come and go, or they read as a contour map
            if (rise < 100) rise = (rise - f * _bench + _bench * Smooth((f - 0.6) / 0.28)) * cut + rise * (1 - cut);
            double outer = 8 - o * 1.75 + Math.Max(-o - 14, 0) * _face; // steeper above the shelves: no ledge to jump up
            double mass = Math.Min(Math.Min(rise, outer), 118 + 0.45 * Math.Max(g.Pads - 85, 0) + 6 * Noise(x, z, 24, 64));
            _track.Distance(x, z, out _, out double at);
            int i = Math.Min((int)at, _trackHeights.Length - 2);
            double track = _trackHeights[i] + (_trackHeights[i + 1] - _trackHeights[i]) * (at - i);
            mass = Math.Min(mass, track + (g.Goat < 5 ? 0 : (g.Goat - 5) * _ravine / 35));
            return h + Math.Max(mass - h, 0) * Smooth((g.Pads - 21) / 7) * Smooth((g.Goat - 4.5) / 9) * Smooth((g.Built - 4) / 14);
        }

        private static bool Inside(double[][] outline, double x, double z)
        {
            bool inside = false;
            double[] q = outline[outline.Length - 1];
            foreach (double[] r in outline)
            {
                if (r[1] > z != q[1] > z && x < (q[0] - r[0]) * (z - r[1]) / (q[1] - r[1]) + r[0]) inside = !inside;
                q = r;
            }
            return inside;
        }

        /// <summary>A walked line keeps a smooth profile, no steeper than asked, over the new ground.</summary>
        private void Grade(double[,] shaped, double[,] before, double[,] kept, double[,] water, Path path, double cell)
        {
            var line = new List<(double x, double z)>();
            for (int i = 0; i + 1 < path.Points.Length; i++)
            {
                double[] p = path.Points[i], r = path.Points[i + 1];
                int pieces = Math.Max((int)(Hypot(r[0] - p[0], r[1] - p[1]) / PATH_STEP), 1);
                for (int k = 0; k < pieces; k++) line.Add((p[0] + (r[0] - p[0]) * k / pieces, p[1] + (r[1] - p[1]) * k / pieces));
            }
            double[] last = path.Points[path.Points.Length - 1];
            line.Add((last[0], last[1]));

            int count = line.Count;
            var ground = new double[count];
            for (int i = 0; i < count; i++)
            {
                double sum = 0;
                for (int dx = -4; dx <= 4; dx += 2) for (int dz = -4; dz <= 4; dz += 2) sum += Sample(shaped, line[i].x + dx, line[i].z + dz);
                ground[i] = sum / 25;
            }
            var profile = new double[count];
            var still = new bool[count];
            for (int i = 0; i < count; i++)
            {
                still[i] = Sample(kept, line[i].x, line[i].z) <= PATH_FIXED;
                if (still[i]) { profile[i] = Sample(before, line[i].x, line[i].z); continue; }
                double sum = 0, weights = 0;
                for (int t = i - 12; t <= i + 12; t++)
                {
                    double w = Math.Exp(-0.5 * ((t - i) / 6.0) * ((t - i) / 6.0));
                    sum += w * ground[Math.Min(Math.Max(t, 0), count - 1)];
                    weights += w;
                }
                profile[i] = sum / weights;
            }

            // The slope is shared out from the ground that can't move.
            double most = Math.Tan(_steepest * Math.PI / 180) * PATH_STEP;
            for (int pass = 0; pass < PATH_PASSES; pass++)
            {
                double moved = 0;
                for (int i = 0; i + 1 < count; i++)
                {
                    double step = profile[i + 1] - profile[i], over = Math.Abs(step) - most;
                    if (over <= 1e-3 || (still[i] && still[i + 1])) continue;
                    over *= Math.Sign(step);
                    double here = still[i] ? 0 : still[i + 1] ? 1 : 0.5;
                    profile[i] += over * here;
                    profile[i + 1] -= over * (1 - here);
                    moved = Math.Max(moved, Math.Abs(over));
                }
                if (moved < 0.01) break;
            }

            int n = shaped.GetLength(0), brush = (int)((path.Half + PATH_SHOULDER + PATH_STEP) / cell) + 2;
            var nearest = new Dictionary<int, (double distance, double height)>();
            // The height runs along each piece: taken from the nearest point it would make stairs.
            for (int i = 0; i + 1 < count; i++)
            {
                double vx = line[i + 1].x - line[i].x, vz = line[i + 1].z - line[i].z;
                int cx = (int)Math.Round((line[i].x + SIZE * 0.5) / cell), cz = (int)Math.Round((line[i].z + SIZE * 0.5) / cell);
                for (int z = Math.Max(cz - brush, 0); z <= Math.Min(cz + brush, n - 1); z++)
                    for (int x = Math.Max(cx - brush, 0); x <= Math.Min(cx + brush, n - 1); x++)
                    {
                        double px = -SIZE * 0.5 + x * cell - line[i].x, pz = -SIZE * 0.5 + z * cell - line[i].z;
                        double t = Clamp((px * vx + pz * vz) / (vx * vx + vz * vz), 0, 1), d = Hypot(px - t * vx, pz - t * vz);
                        int key = z * n + x;
                        if (!nearest.TryGetValue(key, out (double distance, double height) hit) || d < hit.distance) nearest[key] = (d, profile[i] + (profile[i + 1] - profile[i]) * t);
                    }
            }
            foreach (KeyValuePair<int, (double distance, double height)> hit in nearest)
            {
                int z = hit.Key / n, x = hit.Key % n;
                double share = (1 - Smooth((hit.Value.distance - path.Half) / PATH_SHOULDER)) * Smooth(kept[z, x] / 6) * Smooth((water[z, x] - 12) / 38);
                shaped[z, x] = shaped[z, x] * (1 - share) + hit.Value.height * share;
            }
        }

        /// <summary>Gradient noise with a spread of about 1. The hash is written out, so valley_plan.py gives the same ground.</summary>
        public static double Noise(double x, double z, double spacing, int seed)
        {
            double cell = spacing * 2.9, turn = seed * 1.1, cos = Math.Cos(turn), sin = Math.Sin(turn);
            double px = (x * cos - z * sin) / cell, pz = (x * sin + z * cos) / cell;
            double x0 = Math.Floor(px), z0 = Math.Floor(pz), u = px - x0, v = pz - z0;

            double Corner(int dx, int dz)
            {
                unchecked
                {
                    uint h = (uint)(((long)x0 + dx) * 374761393L + ((long)z0 + dz) * 668265263L + seed * 1442695041L);
                    h = (h ^ (h >> 13)) * 1274126177u;
                    h ^= h >> 16;
                    double angle = h * (2 * Math.PI / 4294967296.0);
                    return Math.Cos(angle) * (u - dx) + Math.Sin(angle) * (v - dz);
                }
            }

            double fu = u * u * u * (u * (u * 6 - 15) + 10), fv = v * v * v * (v * (v * 6 - 15) + 10);
            double low = Corner(0, 0) * (1 - fu) + Corner(1, 0) * fu, high = Corner(0, 1) * (1 - fu) + Corner(1, 1) * fu;
            return (low * (1 - fv) + high * fv) * 4;
        }

        private static double Sample(double[,] field, double x, double z)
        {
            int n = field.GetLength(0);
            double cell = SIZE / (n - 1), i = Clamp((z + SIZE * 0.5) / cell, 0, n - 1), j = Clamp((x + SIZE * 0.5) / cell, 0, n - 1);
            int i0 = Math.Min((int)i, n - 2), j0 = Math.Min((int)j, n - 2);
            double u = i - i0, v = j - j0;
            return (field[i0, j0] * (1 - v) + field[i0, j0 + 1] * v) * (1 - u) + (field[i0 + 1, j0] * (1 - v) + field[i0 + 1, j0 + 1] * v) * u;
        }

        private static double Smooth(double t) { t = Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
        private static double Clamp(double v, double min, double max) => v < min ? min : v > max ? max : v;
        private static double Hypot(double a, double b) => Math.Sqrt(a * a + b * b);
    }
}
