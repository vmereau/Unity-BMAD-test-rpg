using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Math = Game.Editor.World.Area1TerrainMath;

namespace Game.Editor.World
{
    /// <summary>A mesh being put together, in world space, for <c>Game/FootEarth</c>: colours follow that shader's contract.</summary>
    public sealed class FootDraft
    {
        public readonly List<Vector3> Vertices = new List<Vector3>();
        public readonly List<Vector3> Normals = new List<Vector3>();
        public readonly List<Color> Colors = new List<Color>();
        public readonly List<int> Triangles = new List<int>();
        /// <summary>Per vertex, 0..1: how much tools have dressed the rock there (uv.x; the shader draws the pick marks).</summary>
        public readonly List<float> Dressed = new List<float>();

        public int TriangleCount => Triangles.Count / 3;

        public int Add(Vector3 position, Vector3 normal, Color color, float dressed = 0f)
        {
            Vertices.Add(position);
            Normals.Add(normal);
            Colors.Add(color);
            Dressed.Add(dressed);
            return Vertices.Count - 1;
        }

        public void Triangle(int a, int b, int c)
        {
            Triangles.Add(a);
            Triangles.Add(b);
            Triangles.Add(c);
        }
    }

    /// <summary>
    /// Pure rules of the ground at the camp palisades' feet, from <c>docs/World/Areas/area-001/palisade-foot.json</c>: the
    /// spoil men threw against the logs, the lip of the ditch it came from, the stones they packed the logs with, and the
    /// skin of rock and washed earth over the steep banks. No scene access: heights and clear ground come in as functions.
    /// A wall is walked by <c>s</c> (metres along it) and <c>d</c> (metres away from the panels' middle line).
    /// </summary>
    public static class PalisadeFootRules
    {
        public const string FILE = "docs/World/Areas/area-001/palisade-foot.json";
        public const int VERSION = 1;

        public const float SINK = 0.07f;            // how far a foot's edge goes under the ground
        public const float COLUMN = 0.24f;          // metres between two columns of a spoil bank
        public const float BANK_COLUMN = 0.18f, BANK_ROW = 0.19f;
        public const float BANK_CLEAR = 0.05f;      // a bank's skin stays this far outside the terrain
        public const float MIN_DROP = 0.9f;         // a lower bank is left to the spoil
        public const float STANDABLE_UNDER_TOP = 1.55f;   // the player's jump: nothing to stand on closer to a panel's top
        public const float DIP = 0.16f;             // the rock's beds rise this much per metre along x: one geology everywhere
        private const float BED = 0.62f;            // thickness of a bed of rock
        private const float LOG_FACE = 0.17f;       // the logs' face, from the panels' middle line
        private static readonly float[] Rows = { 0.05f, 0.2f, 0.34f, 0.5f, 0.7f, 0.92f, 1.18f, 1.46f, 1.76f, 2.08f, 2.42f };

        public sealed class Style
        {
            public string Id;
            public float Crest;      // spoil height at the logs, metres
            public float Width;      // how far it runs out
            public float Gaps;       // share of the wall left without
            public float Stones;     // packing stones per metre
            public float Clods;      // clods of earth per metre
            public float Lip;        // height of the ditch's far lip, 0 for none
            public float LipAt = 1.7f;
            public float Pebbles;    // share of pebbly earth
            public float Wet;        // how damp the hollows are
            public bool Turf;        // the ground round it is grass, else packed earth: the spoil's edge fades into it
        }

        public sealed class Run
        {
            public string Id, Line;
            public int From, To;     // panel numbers, both included
            public bool Camp;        // the line's camp side, else the outside
            public Style Style;
        }

        /// <summary>A point of a bank's own line, with what the bank is like there (eased from one point to the next).</summary>
        public struct Crest
        {
            public Vector2 At;
            public float Reach;      // as Bank.Reach
            public float Rim;        // how high the rock stands over the ground behind it, metres
            public float Cut;        // 0 as the weather left it .. 1 quarried by men: flat faces, open joints, pick marks
        }

        /// <summary>A part of a bank left open (a room, a mouth): the skin folds back into the hill there.</summary>
        public struct Opening
        {
            public Vector2 At;
            public float Width, Low, High;   // along the bank, and between two world heights
        }

        public sealed class Bank
        {
            public string Id, Line;
            public int From, To;
            public bool Camp;
            public Crest[] Path;     // the bank's own line, about a metre behind its lip, instead of a palisade; null for a palisade's bank
            public bool Left;        // with a path: the bank falls to the left of it, walking from the first point to the last
            public float Lean = 9f;  // most it leans back, metres out per metre down: earth stood in a gentle slope is faced this steep
            public float Soil;       // metres of earth on top of the rock
            public float Overhang = 9f;   // most the face hangs over what holds it back below (a deck), metres out per metre up
            public Opening[] Openings = Array.Empty<Opening>();
            public float Reach;      // how far from the wall the bank's toe can be
            public float Rock;       // share of bare rock, 0..1
            public float Relief = 1f; // scales how far rock and earth stand out: less where a building is close
            public float Scree;      // fallen stones per metre of toe
        }

        /// <summary>A heap of spoil, or the ring of it round a post hole.</summary>
        public sealed class Heap
        {
            public string Id;
            public Vector2 At;
            public float Radius, Height;
            public bool Hole, Turf;
        }

        public sealed class Prop
        {
            public string Id, Kit;
            public Vector2 At;
            public float Yaw, Scale = 1f, Sink;
            public Vector2 Tilt;
            public bool Solid;       // its colliders stay and it is in the bake
            public float? Height;    // world y instead of the ground
        }

        public sealed class Data
        {
            public int Seed;
            public Run[] Runs;
            public Bank[] Banks;
            public Heap[] Heaps;
            public Prop[] Props;
            public (Vector2 at, float radius)[] KeepOut;
            public Dictionary<string, string> Kit;   // the props' short names, to prefabs or models
        }

        public static bool TryParse(string json, out Data data, out string problem)
        {
            data = null;
            problem = null;
            try
            {
                JObject root = JObject.Parse(json);
                if (root["version"]?.Type != JTokenType.Integer || (int)root["version"] != VERSION) { problem = $"version must be {VERSION}"; return false; }

                var styles = new Dictionary<string, Style>();
                foreach (JProperty p in ((JObject)root["styles"]).Properties())
                {
                    var style = new Style
                    {
                        Id = p.Name, Crest = (float)p.Value["crest"], Width = (float)p.Value["width"], Gaps = (float)p.Value["gaps"],
                        Stones = (float)p.Value["stones"], Clods = (float)p.Value["clods"], Lip = (float?)p.Value["lip"] ?? 0f,
                        LipAt = (float?)p.Value["lipAt"] ?? 1.7f, Pebbles = (float?)p.Value["pebbles"] ?? 0.3f, Wet = (float?)p.Value["wet"] ?? 0f,
                        Turf = (bool?)p.Value["turf"] ?? false,
                    };
                    if (style.Crest <= 0f || style.Crest > 0.6f || style.Width < 0.4f || style.Width > Rows[Rows.Length - 1] || style.Gaps < 0f || style.Gaps > 1f)
                    {
                        problem = $"style '{p.Name}': crest must be 0..0.6 m, width 0.4..{Rows[Rows.Length - 1]} m, gaps 0..1";
                        return false;
                    }
                    styles[p.Name] = style;
                }

                var ids = new HashSet<string>();
                var runs = new List<Run>();
                foreach (JToken r in (JArray)root["runs"])
                {
                    var run = new Run { Id = (string)r["id"], Line = (string)r["line"], From = (int)r["panels"][0], To = (int)r["panels"][1], Camp = Side(r) };
                    if (!styles.TryGetValue((string)r["style"] ?? "", out run.Style)) { problem = $"run '{run.Id}': no style '{(string)r["style"]}'"; return false; }
                    if (!Check(ids, run.Id, run.Line, run.From, run.To, out problem)) return false;
                    runs.Add(run);
                }

                var banks = new List<Bank>();
                foreach (JToken b in (JArray)root["banks"])
                {
                    var bank = new Bank
                    {
                        Id = (string)b["id"], Reach = (float)b["reach"], Rock = (float)b["rock"], Relief = (float?)b["relief"] ?? 1f, Scree = (float?)b["scree"] ?? 0f,
                        Lean = (float?)b["lean"] ?? 9f, Soil = (float?)b["soil"] ?? 0f, Overhang = (float?)b["overhang"] ?? 9f,
                    };
                    if (b["path"] != null)
                    {
                        if (string.IsNullOrEmpty(bank.Id) || !ids.Add(bank.Id)) { problem = $"'{bank.Id}': needs an id of its own"; return false; }
                        string fall = (string)b["side"];
                        if (fall != "left" && fall != "right" || b["line"] != null) { problem = $"bank '{bank.Id}': a path falls to one side, 'left' or 'right', and has no line"; return false; }
                        bank.Left = fall == "left";
                        if (!TryPath(b, bank, out problem)) return false;
                    }
                    else
                    {
                        bank.Line = (string)b["line"];
                        bank.From = (int)b["panels"][0];
                        bank.To = (int)b["panels"][1];
                        bank.Camp = Side(b);
                        if (!Check(ids, bank.Id, bank.Line, bank.From, bank.To, out problem)) return false;
                    }
                    if (b["openings"] is JArray openings)
                    {
                        var open = new List<Opening>();
                        foreach (JToken o in openings)
                        {
                            Vector2 heights = Point(o["heights"]);
                            var opening = new Opening { At = Point(o["at"]), Width = (float)o["width"], Low = heights.x, High = heights.y };
                            if (opening.Width <= 0f || opening.High <= opening.Low) { problem = $"bank '{bank.Id}': an opening needs a width and its heights [low, high]"; return false; }
                            open.Add(opening);
                        }
                        bank.Openings = open.ToArray();
                    }
                    if (bank.Lean < 0.05f || bank.Soil < 0f || bank.Overhang < 0f) { problem = $"bank '{bank.Id}': lean must be 0.05 or more, soil and overhang 0 or more"; return false; }
                    if (bank.Reach < 1f || bank.Reach > 8f || bank.Rock < 0f || bank.Rock > 1f) { problem = $"bank '{bank.Id}': reach must be 1..8 m, rock 0..1"; return false; }
                    banks.Add(bank);
                }

                var heaps = new List<Heap>();
                foreach (JToken h in (JArray)root["heaps"])
                {
                    var heap = new Heap
                    {
                        Id = (string)h["id"], At = Point(h["at"]), Radius = (float)h["radius"], Height = (float)h["height"],
                        Hole = (bool?)h["hole"] ?? false, Turf = (bool?)h["turf"] ?? false,
                    };
                    if (string.IsNullOrEmpty(heap.Id) || !ids.Add(heap.Id) || heap.Radius < 0.3f || heap.Radius > 2.5f || heap.Height <= 0f || heap.Height > 0.9f)
                    {
                        problem = $"heap '{heap.Id}': needs an id of its own, a radius of 0.3..2.5 m and a height of 0..0.9 m";
                        return false;
                    }
                    heaps.Add(heap);
                }

                var kit = new Dictionary<string, string>();
                foreach (JProperty k in ((JObject)root["kit"]).Properties()) kit[k.Name] = (string)k.Value;

                var props = new List<Prop>();
                foreach (JToken p in (JArray)root["props"])
                {
                    var prop = new Prop
                    {
                        Id = (string)p["id"], Kit = (string)p["kit"], At = Point(p["at"]), Yaw = (float?)p["yaw"] ?? 0f, Scale = (float?)p["scale"] ?? 1f,
                        Sink = (float?)p["sink"] ?? 0f, Tilt = p["tilt"] != null ? Point(p["tilt"]) : Vector2.zero, Solid = (bool?)p["solid"] ?? false, Height = (float?)p["y"],
                    };
                    if (string.IsNullOrEmpty(prop.Id) || string.IsNullOrEmpty(prop.Kit) || prop.Scale <= 0f || !ids.Add(prop.Id))
                    {
                        problem = $"prop '{prop.Id}': needs an id of its own, a kit piece and a scale above 0";
                        return false;
                    }
                    if (!kit.ContainsKey(prop.Kit)) { problem = $"prop '{prop.Id}': no kit piece '{prop.Kit}'"; return false; }
                    props.Add(prop);
                }

                var keep = new List<(Vector2, float)>();
                foreach (JToken k in (JArray)root["keepOut"]) keep.Add((Point(k["at"]), (float)k["radius"]));

                data = new Data { Seed = (int)root["seed"], Runs = runs.ToArray(), Banks = banks.ToArray(), Heaps = heaps.ToArray(), Props = props.ToArray(), KeepOut = keep.ToArray(), Kit = kit };
                return true;
            }
            catch (Exception e) when (e is Newtonsoft.Json.JsonException || e is FormatException || e is NullReferenceException || e is ArgumentException
                || e is InvalidCastException || e is OverflowException)
            {
                problem = $"not valid, or a field is missing or of the wrong type ({e.Message})";
                return false;
            }
        }

        private static bool TryPath(JToken b, Bank bank, out string problem)
        {
            problem = null;
            var path = new List<Crest>();
            var last = new Crest { Reach = bank.Reach };
            foreach (JToken p in (JArray)b["path"])
            {
                last.At = Point(p["at"]);          // what a point doesn't say goes on from the one before
                last.Reach = (float?)p["reach"] ?? last.Reach;
                last.Rim = (float?)p["rim"] ?? last.Rim;
                last.Cut = (float?)p["cut"] ?? last.Cut;
                if (last.Reach < 1f || last.Reach > 8f || last.Rim < 0f || last.Rim > 1.5f || last.Cut < 0f || last.Cut > 1f)
                {
                    problem = $"bank '{bank.Id}': a point's reach must be 1..8 m, its rim 0..1.5 m, its cut 0..1";
                    return false;
                }
                if (path.Count > 0 && Vector2.Distance(path[path.Count - 1].At, last.At) < 0.5f) { problem = $"bank '{bank.Id}': two points of its path are closer than 0.5 m"; return false; }
                path.Add(last);
            }
            if (path.Count < 2) { problem = $"bank '{bank.Id}': a path needs two points or more"; return false; }
            bank.Path = path.ToArray();
            return true;
        }

        private static bool Check(HashSet<string> ids, string id, string line, int from, int to, out string problem)
        {
            problem = null;
            if (string.IsNullOrEmpty(id) || !ids.Add(id)) problem = $"'{id}': needs an id of its own";
            else if (string.IsNullOrEmpty(line) || from < 0 || to < from) problem = $"'{id}': needs a line and its panels [first, last]";
            return problem == null;
        }

        private static bool Side(JToken t)
        {
            string side = (string)t["side"];
            if (side != "camp" && side != "out") throw new FormatException($"side must be 'camp' or 'out', got '{side}'");
            return side == "camp";
        }

        private static Vector2 Point(JToken t)
        {
            if (!(t is JArray a) || a.Count != 2) throw new FormatException($"a point must be two numbers, got {t}");
            return new Vector2((float)a[0], (float)a[1]);
        }

        /// <summary>A stretch of standing panels walked end to end, seen from one of its sides.</summary>
        public sealed class Wall
        {
            private readonly Vector2[] _points;     // joints
            private readonly Vector2[] _normals;    // one per segment, toward the side that is dressed
            private readonly float[] _starts;       // s at each joint
            private readonly Crest[] _crest;        // one per joint, on a bank's own line only
            private const float TURN = 0.9f;        // metres each side of a joint over which the direction turns

            public float Length { get; }
            /// <summary>No logs stand on it: a bank's own line.</summary>
            public bool Bare => _crest != null;

            /// <summary>A bank's own line: its corners rounded, each short piece looking the way the line turns there.</summary>
            public static Wall Along(IReadOnlyList<Crest> path, bool left)
            {
                var points = new List<Crest>(path);
                for (int pass = 0; pass < 3; pass++)      // corner cutting: a quarter in from each end, three times over
                {
                    var next = new List<Crest> { points[0] };
                    for (int i = 0; i < points.Count - 1; i++)
                    {
                        if (i > 0) next.Add(Between(points[i], points[i + 1], 0.25f));
                        if (i < points.Count - 2) next.Add(Between(points[i], points[i + 1], 0.75f));
                    }
                    next.Add(points[points.Count - 1]);
                    points = next;
                }
                var normals = new List<Vector2>();
                for (int i = 0; i < points.Count - 1; i++)
                {
                    Vector2 along = (points[i + 1].At - points[i].At).normalized;
                    normals.Add(left ? new Vector2(-along.y, along.x) : new Vector2(along.y, -along.x));
                }
                return new Wall(points.ConvertAll(p => p.At), normals, points.ToArray());
            }

            private static Crest Between(Crest a, Crest b, float t) => new Crest
            {
                At = Vector2.Lerp(a.At, b.At, t), Reach = Mathf.Lerp(a.Reach, b.Reach, t), Rim = Mathf.Lerp(a.Rim, b.Rim, t), Cut = Mathf.Lerp(a.Cut, b.Cut, t),
            };

            /// <summary>What the bank is like at s. Only on a bank's own line.</summary>
            public Crest CrestAt(float s)
            {
                int i = Segment(s);
                return Between(_crest[i], _crest[i + 1], (s - _starts[i]) / Mathf.Max(1e-4f, _starts[i + 1] - _starts[i]));
            }

            /// <summary>The s nearest a point.</summary>
            public float Nearest(Vector2 p)
            {
                float best = float.MaxValue, at = 0f;
                for (int i = 0; i < _points.Length - 1; i++)
                {
                    Vector2 run = _points[i + 1] - _points[i];
                    float t = Mathf.Clamp01(Vector2.Dot(p - _points[i], run) / Mathf.Max(1e-6f, run.sqrMagnitude));
                    float away = (_points[i] + run * t - p).sqrMagnitude;
                    if (away >= best) continue;
                    best = away;
                    at = _starts[i] + run.magnitude * t;
                }
                return at;
            }

            public Wall(IReadOnlyList<Vector2> joints, IReadOnlyList<Vector2> normals, Crest[] crest = null)
            {
                _crest = crest;
                _points = new List<Vector2>(joints).ToArray();
                _normals = new List<Vector2>(normals).ToArray();
                _starts = new float[_points.Length];
                for (int i = 1; i < _points.Length; i++) _starts[i] = _starts[i - 1] + Vector2.Distance(_points[i - 1], _points[i]);
                Length = _starts[_points.Length - 1];
            }

            public Vector2 At(float s, float d)
            {
                int i = Segment(s);
                Vector2 p = Vector2.Lerp(_points[i], _points[i + 1], (s - _starts[i]) / Mathf.Max(1e-4f, _starts[i + 1] - _starts[i]));
                return p + Normal(s) * d;
            }

            public Vector2 Normal(float s)
            {
                int i = Segment(s);
                Vector2 n = _normals[i];
                float before = s - _starts[i], after = _starts[i + 1] - s;
                float turn = Mathf.Min(TURN, (_starts[i + 1] - _starts[i]) * 0.5f);    // a short piece turns over its whole length
                if (i > 0 && before < turn) n = Vector2.Lerp((_normals[i - 1] + n) * 0.5f, n, before / turn);
                else if (i < _normals.Length - 1 && after < turn) n = Vector2.Lerp((_normals[i + 1] + n) * 0.5f, n, after / turn);
                return n.normalized;
            }

            private int Segment(float s)
            {
                int i = 0;
                while (i < _points.Length - 2 && s > _starts[i + 1]) i++;
                return i;
            }
        }

        // ---- the spoil at the logs' feet

        /// <summary>Height of the spoil over the ground at (s, d); minus <see cref="SINK"/> where there is none.</summary>
        public static float Rise(Style style, float seed, float s, float d)
        {
            float gate = Gate(style, seed, s);
            float rise = -SINK;
            if (gate > 0f)
            {
                float crest = style.Crest * gate * (0.45f + 1.1f * Noise(s * 0.55f + seed, 3.7f));
                float width = style.Width * (0.55f + 0.75f * Noise(s * 0.41f + seed, 11.3f)) * (0.55f + 0.45f * gate);
                float t = d / width;
                if (t < 1f)
                {
                    float shape = Mathf.Pow(1f - t, 1.35f) * (1f + 0.45f * Mathf.Sin(Mathf.PI * t));
                    float lumps = (Noise(s * 2.7f + seed, d * 2.7f) - 0.5f) * 0.34f + (Noise(s * 6.1f + seed, d * 6.1f) - 0.5f) * 0.12f;
                    rise = crest * shape * (1f + lumps * 1.6f) - SINK * Math.Ramp(t, 0.72f, 1f);
                }
            }
            if (style.Lip > 0f)
            {
                float lip = Lip(style, seed, s);
                float at = style.LipAt + 0.9f * (Noise(s * 0.42f + seed, 31f) - 0.5f);
                float x = (d - at) / (0.22f + 0.22f * Noise(s * 0.7f + seed, 37f));
                rise = Mathf.Max(rise, lip * Mathf.Exp(-x * x) - SINK);
            }
            return Mathf.Min(rise, style.Crest * 1.7f);
        }

        /// <summary>Height of the ditch's far lip: a few metres of it, then nothing, for the ditch has filled in.</summary>
        private static float Lip(Style style, float seed, float s) =>
            style.Lip * Math.Ramp(Spread(Noise(s * 0.27f + seed, 47.1f)), 0.5f, 0.75f) * (0.45f + 1.1f * Noise(s * 1.3f + seed, 23f));

        /// <summary>0 where a style leaves the wall bare, 1 where the spoil is whole.</summary>
        public static float Gate(Style style, float seed, float s) =>
            style.Gaps >= 1f ? 0f : Math.Ramp(Spread(Noise(s * 0.19f + seed, 71.9f)), style.Gaps - 0.12f, style.Gaps + 0.16f);

        /// <summary>
        /// The spoil bank between two distances along a wall, draped on <paramref name="ground"/>. <paramref name="clear"/> is 1
        /// on free ground and 0 where something stands, lies or is walked: the spoil sinks away there. Faces wholly under the
        /// ground are left out.
        /// </summary>
        public static void AddSpoil(FootDraft draft, Wall wall, Style style, float seed, float from, float to,
            Func<Vector2, float> ground, Func<float, float, float> clear)
        {
            int columns = Mathf.Max(1, Mathf.CeilToInt((to - from) / COLUMN)), rows = Rows.Length, first = draft.Vertices.Count;
            var rises = new float[columns + 1, rows];
            for (int i = 0; i <= columns; i++)
            {
                float s = Mathf.Lerp(from, to, (float)i / columns);
                for (int j = 0; j < rows; j++)
                {
                    float d = Rows[j] + (j > 2 ? 0.08f * (Noise(s * 1.9f + seed, j * 5.3f) - 0.5f) : 0f);
                    float rise = Mathf.Lerp(-SINK, Rise(style, seed, s, d), clear(s, d));
                    rises[i, j] = rise;
                    Vector2 p = wall.At(s, d);
                    float pebbles = Math.Ramp(Noise(p.x * 0.55f + 40f, p.y * 0.55f + 40f), 0.75f - 0.55f * style.Pebbles, 1.05f - 0.45f * style.Pebbles);
                    float wet = style.Wet * Math.Ramp(Noise(s * 0.33f + seed, 91f), 0.35f, 0.7f) * (1f - Math.Ramp(rise, 0f, style.Crest * 0.7f));
                    float worn = 1f - Math.Ramp(rise, -0.01f, 0.05f);                 // thin spoil is trodden into the ground round it
                    if (style.Turf && d > style.LipAt - 0.6f) worn = Mathf.Max(worn, 0.35f + 0.55f * Noise(p.x * 0.8f, p.y * 0.8f + 70f));   // the lip has grown over
                    draft.Add(new Vector3(p.x, ground(p) + rise, p.y), Vector3.up, new Color(0f, Mathf.Max(pebbles, worn * 0.9f), wet, Mathf.Lerp(0.6f, 1f, Math.Ramp(d, 0.1f, 0.5f))));
                }
            }
            int start = draft.Triangles.Count;
            for (int i = 0; i < columns; i++)
                for (int j = 0; j < rows - 1; j++)
                {
                    const float BURIED = -SINK * 0.55f;
                    if (rises[i, j] < BURIED && rises[i + 1, j] < BURIED && rises[i, j + 1] < BURIED && rises[i + 1, j + 1] < BURIED) continue;
                    int a = first + i * rows + j, b = a + 1, c = a + rows, e = c + 1;
                    Up(draft, a, b, c);
                    Up(draft, b, e, c);
                }
            Smooth(draft, first, start);
        }

        /// <summary>The stones packed round the logs' feet and the clods between them, for a stretch of wall.</summary>
        public static void AddPacking(FootDraft draft, Wall wall, Style style, float seed, float from, float to, int randomSeed,
            Func<Vector2, float> ground, Func<float, float, float> clear)
        {
            var random = new System.Random(randomSeed);
            float Next() => (float)random.NextDouble();
            const float STEP = 0.2f;
            for (float s = from; s < to; s += STEP)
            {
                float gate = Gate(style, seed, s);
                // Stones come by the barrowful: a few metres of them, then none.
                float load = 0.25f + 2.2f * Math.Ramp(Noise(s * 0.36f + seed, 137f), 0.42f, 0.62f);
                if (Next() < style.Stones * STEP * load * (0.35f + 0.65f * gate))
                {
                    bool stray = Next() < 0.2f;
                    float size = Mathf.Lerp(0.13f, 0.46f, Mathf.Pow(Next(), 1.7f)) * (stray ? 0.7f : 1f);
                    float d = stray ? Mathf.Lerp(0.6f, 1.5f, Next()) : LOG_FACE + size * 0.36f + 0.16f * Next();
                    Vector2 p = wall.At(s + (Next() - 0.5f) * STEP, d);
                    float rest = Mathf.Max(0f, Rise(style, seed, s, d)), roll = Next(), yaw = Next(), tone = Next();
                    if (clear(s, d) > 0.55f)
                    {
                        var shape = new Vector3(size * (1.1f + 0.5f * roll), size * (0.55f + 0.25f * tone), size);
                        Quaternion turn = Quaternion.Euler(-22f + 44f * roll, yaw * 360f, -20f + 40f * tone);
                        AddStone(draft, new Vector3(p.x, ground(p) + rest * 0.75f + shape.y * 0.18f, p.y), turn, shape, random.Next(), 1f, 1);
                    }
                }
                if (Next() < style.Clods * STEP * (0.2f + gate))
                {
                    float d = Mathf.Lerp(0.35f, style.Width * 1.15f, Next()), size = Mathf.Lerp(0.05f, 0.15f, Next() * Next());
                    Vector2 p = wall.At(s, d);
                    float rest = Mathf.Max(0f, Rise(style, seed, s, d)), yaw = Next();
                    if (clear(s, d) > 0.55f)
                        AddStone(draft, new Vector3(p.x, ground(p) + rest + size * 0.12f, p.y), Quaternion.Euler(0f, yaw * 360f, 0f), new Vector3(size * 1.3f, size * 0.8f, size), random.Next(), 0f, 0);
                }
            }
        }

        // ---- stones

        /// <summary>
        /// A rough stone: a ball cut by a few planes, flat-shaded, with the faces that look down left out when it lies bedded.
        /// <paramref name="detail"/> 0, 1 or 2: 20, 80 or 320 faces before that. <paramref name="rock"/> is the colour's rock share.
        /// </summary>
        public static void AddStone(FootDraft draft, Vector3 centre, Quaternion turn, Vector3 size, int seed, float rock, int detail, bool bedded = true)
        {
            Ball(detail, out Vector3[] ball, out int[] faces);
            var random = new System.Random(seed);
            float Next() => (float)random.NextDouble();
            var points = (Vector3[])ball.Clone();
            for (int c = 0; c < 7; c++)
            {
                var n = new Vector3(Next() * 2f - 1f, (Next() * 2f - 1f) * 0.9f, Next() * 2f - 1f).normalized;
                float at = 0.56f + 0.26f * Next();
                for (int i = 0; i < points.Length; i++)
                {
                    float over = Vector3.Dot(points[i], n) - at;
                    if (over > 0f) points[i] -= n * over;
                }
            }
            Vector3 half = size * 0.62f;
            for (int i = 0; i < points.Length; i++) points[i] = centre + turn * Vector3.Scale(points[i], half);
            float low = centre.y - size.y * 0.25f, high = centre.y + size.y * 0.35f;
            for (int f = 0; f < faces.Length; f += 3)
            {
                Vector3 a = points[faces[f]], b = points[faces[f + 1]], e = points[faces[f + 2]];
                Vector3 normal = Vector3.Cross(b - a, e - a);
                if (normal.sqrMagnitude < 1e-12f) continue;
                normal.Normalize();
                if (bedded && normal.y < -0.35f) continue;
                int first = draft.Vertices.Count;
                foreach (Vector3 p in new[] { a, b, e }) draft.Add(p, normal, new Color(rock, 0f, 0f, Mathf.Lerp(0.5f, 1f, Math.Ramp(p.y, low, high))));
                draft.Triangle(first, first + 1, first + 2);
            }
        }

        private static readonly Dictionary<int, (Vector3[] points, int[] faces)> Balls = new Dictionary<int, (Vector3[], int[])>();

        private static void Ball(int detail, out Vector3[] points, out int[] faces)
        {
            if (!Balls.TryGetValue(detail, out (Vector3[] points, int[] faces) ball))
            {
                float t = (1f + Mathf.Sqrt(5f)) / 2f;
                var p = new List<Vector3>
                {
                    new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0), new Vector3(0, -1, t), new Vector3(0, 1, t),
                    new Vector3(0, -1, -t), new Vector3(0, 1, -t), new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
                };
                for (int i = 0; i < p.Count; i++) p[i] = p[i].normalized;
                var f = new List<int>
                {
                    0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                    3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
                };
                for (int level = 0; level < detail; level++)
                {
                    var middles = new Dictionary<(int, int), int>();
                    int Middle(int a, int b)
                    {
                        (int, int) key = a < b ? (a, b) : (b, a);
                        if (middles.TryGetValue(key, out int m)) return m;
                        p.Add(((p[a] + p[b]) * 0.5f).normalized);
                        return middles[key] = p.Count - 1;
                    }
                    var finer = new List<int>(f.Count * 4);
                    for (int i = 0; i < f.Count; i += 3)
                    {
                        int a = f[i], b = f[i + 1], c = f[i + 2], ab = Middle(a, b), bc = Middle(b, c), ca = Middle(c, a);
                        finer.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                    }
                    f = finer;
                }
                ball = Balls[detail] = (p.ToArray(), f.ToArray());
            }
            points = ball.points;
            faces = ball.faces;
        }

        /// <summary>A heap of thrown-up earth on the ground, or with <see cref="Heap.Hole"/> the ring of it round a post hole begun.</summary>
        public static void AddHeap(FootDraft draft, Heap heap, int seed, Func<Vector2, float> ground)
        {
            const int SEGMENTS = 26, RINGS = 9;
            const float MOUTH = 0.3f;       // the hole's half width, as a share of the radius
            int first = draft.Vertices.Count, start = draft.Triangles.Count;
            float At(float angle, float t, out Color color)
            {
                var unit = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float edge = t / (0.78f + 0.4f * Noise(unit.x * 1.1f + seed * 0.37f, unit.y * 1.1f + 5f));
                float lumps = (Noise(unit.x * t * heap.Radius * 2.6f + seed, unit.y * t * heap.Radius * 2.6f) - 0.5f) * 0.5f;
                float shape = heap.Hole
                    ? Math.Ramp(t, MOUTH * 0.55f, MOUTH * 1.5f) * (1f - Math.Ramp(edge, MOUTH * 1.6f, 1f)) * (0.65f + 0.7f * Noise(unit.x + seed, unit.y + 31f))
                    : Mathf.Pow(1f - Mathf.Clamp01(edge), 1.15f);
                float rise = heap.Height * shape * (1f + lumps) - SINK * Math.Ramp(edge, 0.85f, 1f);
                float dark = heap.Hole ? Math.Ramp(t, MOUTH * 0.75f, MOUTH * 1.25f) : 1f;
                color = new Color(0f, 0.9f * (1f - Math.Ramp(rise, -0.01f, 0.06f)) * dark, 0.6f * (1f - dark), dark);
                return heap.Hole && t < MOUTH ? Mathf.Max(rise, 0.025f) : rise;
            }
            draft.Add(new Vector3(heap.At.x, ground(heap.At) + At(0f, 0f, out Color middle), heap.At.y), Vector3.up, middle);
            for (int j = 1; j <= RINGS; j++)
                for (int i = 0; i < SEGMENTS; i++)
                {
                    float angle = i * Mathf.PI * 2f / SEGMENTS, t = (float)j / RINGS;
                    float rise = At(angle, t, out Color color);
                    Vector2 p = heap.At + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (t * heap.Radius);
                    draft.Add(new Vector3(p.x, ground(p) + rise, p.y), Vector3.up, color);
                }
            for (int i = 0; i < SEGMENTS; i++)
            {
                int n = (i + 1) % SEGMENTS;
                Up(draft, first, first + 1 + i, first + 1 + n);
                for (int j = 0; j < RINGS - 1; j++)
                {
                    int a = first + 1 + j * SEGMENTS + i, b = first + 1 + j * SEGMENTS + n;
                    Up(draft, a, a + SEGMENTS, b);
                    Up(draft, b, a + SEGMENTS, b + SEGMENTS);
                }
            }
            Smooth(draft, first, start);

            var random = new System.Random(seed);
            float Next() => (float)random.NextDouble();
            for (int k = 0, n = Mathf.RoundToInt(16f * heap.Radius); k < n; k++)
            {
                float angle = Next() * Mathf.PI * 2f, t = Mathf.Lerp(heap.Hole ? 0.5f : 0.15f, 1.15f, Mathf.Sqrt(Next())), yaw = Next() * 360f;
                bool stone = k % 4 == 0;
                float size = stone ? Mathf.Lerp(0.09f, 0.24f, Next()) : Mathf.Lerp(0.05f, 0.14f, Next());
                Vector2 p = heap.At + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (t * heap.Radius);
                AddStone(draft, new Vector3(p.x, ground(p) + Mathf.Max(0f, At(angle, Mathf.Min(1f, t), out _)) + size * 0.12f, p.y), Quaternion.Euler(0f, yaw, 0f),
                    new Vector3(size * 1.25f, size * 0.75f, size), random.Next(), stone ? 1f : 0f, stone ? 1 : 0);
            }
        }

        // ---- the steep banks

        /// <summary>How the ground falls away from the wall at one place along it.</summary>
        public struct Fall
        {
            public float Top, Foot;      // world heights at the wall and at the bank's toe
            public float[] Out;          // per row from the top to the toe: the farthest the ground reaches at that height
        }

        public const int ENVELOPE_ROWS = 20;

        /// <summary>
        /// The terrain is a one-metre grid cut slantwise, so a steep bank is a row of blades. This reads, at each height, how far
        /// the ground reaches out from the wall.
        /// </summary>
        public static Fall Measure(Wall wall, float s, float reach, Func<Vector2, float> ground)
        {
            const float STEP = 0.1f, FROM = 0.2f;
            int count = Mathf.CeilToInt((reach - FROM) / STEP) + 1;
            var h = new float[count];
            for (int k = 0; k < count; k++) h[k] = ground(wall.At(s, FROM + k * STEP));
            float low = h[count - 1];
            int toe = count - 1;
            for (int k = count - 1; k >= 0; k--)
            {
                low = Mathf.Min(low, h[k]);
                if (h[k] - low < 0.12f) toe = k;
                else break;
            }
            var fall = new Fall { Top = h[0], Foot = h[toe], Out = new float[ENVELOPE_ROWS + 1] };
            for (int j = 0; j <= ENVELOPE_ROWS; j++)
            {
                float y = Mathf.Lerp(fall.Top, fall.Foot, (float)j / ENVELOPE_ROWS);
                float d = FROM;
                for (int k = 0; k <= toe; k++) if (h[k] >= y - 1e-3f) d = FROM + k * STEP;
                fall.Out[j] = j == ENVELOPE_ROWS ? FROM + toe * STEP : d;
            }
            return fall;
        }

        /// <summary>The fall at one place of a bank. Where the ground leans back more than the bank may, the face is brought out over it.</summary>
        private static Fall MeasureBank(Wall wall, Bank bank, float s, Func<Vector2, float> ground)
        {
            Fall fall = Measure(wall, s, wall.Bare ? wall.CrestAt(s).Reach : bank.Reach, ground);
            if (bank.Path == null) return fall;
            float toe = fall.Out[ENVELOPE_ROWS];
            for (int j = 0; j < ENVELOPE_ROWS; j++)
                fall.Out[j] = Mathf.Max(fall.Out[j], toe - (fall.Top - fall.Foot) * (1f - (float)j / ENVELOPE_ROWS) * bank.Lean);
            return fall;
        }

        private static readonly float[] LipRows = { 0f, 0.14f, 0.32f, 0.55f, 0.8f, 0.96f };     // shares of the way from a bank's own line to its lip

        /// <summary>
        /// The bank's face as one skin over those blades: the farthest reach over about a metre each way, smoothed, never inside
        /// the ground, then beds of rock and rain-cut earth stood out from it, a turf lip at the logs and a talus at the toe.
        /// </summary>
        /// <remarks><paramref name="limit"/>: how far out (s, world height) is free before something stands there. The skin
        /// keeps behind a wall or a stack of wood unless the ground itself already reaches through it.</remarks>
        public static int AddBank(FootDraft draft, Wall wall, Bank bank, float seed, float from, float to, Func<Vector2, float> ground,
            Func<float, float, float> limit = null)
        {
            const int SMOOTH = 4;    // columns each side
            int columns = Mathf.Max(1, Mathf.RoundToInt((to - from) / BANK_COLUMN));
            float step = (to - from) / columns;
            var falls = new Fall[columns + 1 + SMOOTH * 4];
            int Outer(int i) => i + SMOOTH * 2;
            for (int i = -SMOOTH * 2; i <= columns + SMOOTH * 2; i++)
                falls[Outer(i)] = MeasureBank(wall, bank, Mathf.Clamp(from + i * step, 0f, wall.Length), ground);

            float tallest = 0f;
            for (int i = 0; i <= columns; i++) tallest = Mathf.Max(tallest, falls[Outer(i)].Top - falls[Outer(i)].Foot);
            if (tallest < MIN_DROP) return 0;
            int rows = Mathf.Clamp(Mathf.CeilToInt(tallest / BANK_ROW), 6, 44) + 1;     // face rows
            int lips = wall.Bare ? LipRows.Length : 3;                                   // and the shelf behind the lip
            int stride = rows + lips, first = draft.Vertices.Count;
            var open = new (float s, Opening hole)[bank.Openings.Length];
            for (int k = 0; k < open.Length; k++) open[k] = (wall.Nearest(bank.Openings[k].At), bank.Openings[k]);
            bool Opened(float s, float y)
            {
                foreach ((float at, Opening hole) in open) if (Mathf.Abs(s - at) < hole.Width * 0.5f && y > hole.Low && y < hole.High) return true;
                return false;
            }
            float[,] room = limit == null ? null : Room(falls, from, step, columns, rows, SMOOTH, wall.Length, (s, y) => Opened(s, y) ? float.MaxValue : limit(s, y));
            if (room != null)
                for (int i = 0; i <= columns; i++)
                    for (int j = rows - 2; j >= 0; j--)
                        room[i, j] = Mathf.Min(room[i, j], room[i, j + 1] + bank.Overhang * (falls[Outer(i)].Top - falls[Outer(i)].Foot) / (rows - 1));

            for (int i = 0; i <= columns; i++)
            {
                float s = from + i * step, top = 0f, foot = 0f, weight = 0f;
                for (int k = -SMOOTH; k <= SMOOTH; k++)
                {
                    Fall f = falls[Outer(i + k)];
                    float w = SMOOTH + 1 - Mathf.Abs(k);
                    top += f.Top * w;
                    foot += f.Foot * w;
                    weight += w;
                }
                top /= weight;
                foot /= weight;
                float drop = top - foot;
                float ends = Mathf.Min(Math.Ramp(s, 0f, 0.4f), Math.Ramp(wall.Length - s, 0f, 0.4f));
                float whole = ends * Math.Ramp(drop, MIN_DROP * 0.6f, MIN_DROP * 1.4f);    // the skin sinks into the ground at its ends

                float lipOut = Reach(falls, Outer(i), 0f, SMOOTH);
                Crest crest = wall.Bare ? wall.CrestAt(s) : default;
                float rim = crest.Rim * (0.35f + 0.95f * Spread(Noise(s * 0.42f + seed, 17f))) * whole;
                float soil = bank.Soil * (0.45f + 1.1f * Noise(s * 0.6f + seed, 29f)) * (1f - Math.Ramp(rim, 0.08f, 0.3f));
                float peak = top + rim;
                // The shelf between the logs and the lip.
                for (int r = 0; r < lips; r++)
                {
                    if (wall.Bare)
                    {
                        float out0 = LipRows[r] * lipOut;
                        Vector2 q = wall.At(s, out0);
                        float up = rim * Math.Ramp(LipRows[r], 0f, 0.4f) * (0.72f + 0.45f * Noise(q.x * 1.3f + 7f, q.y * 1.3f + 3f));
                        float bare = Math.Ramp(up, 0.1f, 0.26f);
                        float level = r == 0 ? ground(q) - 0.12f : Mathf.Max(ground(q), top - 0.25f) + 0.04f + up;
                        draft.Add(new Vector3(q.x, level - (1f - whole) * 0.4f, q.y), Vector3.up, new Color(bare, 1f - 0.8f * bare, 0f, 1f));
                        continue;
                    }
                    float d = r == 0 ? 0.05f : Mathf.Lerp(0.3f, lipOut, r * 0.42f);
                    Vector2 p = wall.At(s, d);
                    float high = float.MinValue;
                    for (float a = -0.5f; a <= 0.51f; a += 0.25f)
                        for (float across = -0.25f; across <= 0.26f; across += 0.25f)     // a ridge between two rows shows too
                            high = Mathf.Max(high, ground(wall.At(Mathf.Clamp(s + a, 0f, wall.Length), Mathf.Clamp(d + across, 0.05f, Mathf.Max(0.05f, lipOut)))));
                    float y = r == 0 ? top + 0.12f : Mathf.Max(top - 0.25f, Mathf.Min(high, top + 0.35f)) + 0.05f;
                    draft.Add(new Vector3(p.x, y - (1f - whole) * 0.4f, p.y), Vector3.up, new Color(0f, 1f, 0f, r == 0 ? 0.5f : 0.9f));
                }
                for (int j = 0; j < rows; j++)
                {
                    float w = (float)j / (rows - 1), y = Mathf.Lerp(peak, foot, w), under = Mathf.Max(0f, top - y);
                    float v = rim > 0f ? Mathf.Clamp01(under / Mathf.Max(0.01f, drop)) : w;            // the share of the ground's own fall
                    float reach = Reach(falls, Outer(i), v, SMOOTH) - Mathf.Max(0f, y - top) * 0.3f;
                    float bedrock = Mathf.Lerp(1f, Math.Ramp(under, soil - 0.12f, soil + 0.16f), Mathf.Clamp01(soil / 0.15f));
                    Softened(wall, s, reach, y, v, step, (peak - foot) / (rows - 1), seed, bank, crest.Cut, bedrock, out float stand, out Color color);
                    float turf = (1f - Math.Ramp(v * drop, 0.05f, 0.2f + 0.75f * Noise(s * 1.3f + seed, 7f))) * (1f - 0.85f * Math.Ramp(rim, 0.08f, 0.3f));
                    float talus = 0.55f * Mathf.Pow(Math.Ramp(v, 0.7f, 1f), 1.6f) * (0.35f + 0.9f * Noise(s * 0.5f + seed, 5f));
                    float d = reach + BANK_CLEAR + (stand + (j <= 1 ? 0.12f : 0f)) * bank.Relief * whole + talus * bank.Relief * whole - (1f - whole) * 0.5f;
                    if (room != null) d = Mathf.Min(d, Mathf.Max(room[i, j], Bare(falls, Outer(i), v) + 0.07f));
                    if (Opened(s, y)) d = 0.1f;
                    color.g = Mathf.Max(color.g, turf);
                    // earth washed down over the toe; on a bank of its own, where the toe climbs and falls, a hand's breadth of it
                    color.r *= 1f - (wall.Bare ? 0.45f * (1f - Math.Ramp(y - foot, 0.05f, 0.2f)) : 0.85f * Math.Ramp(v, 0.86f, 1f));
                    Vector2 p = wall.At(s, Mathf.Max(0.1f, d));
                    if (j == rows - 1) y = Mathf.Min(foot, ground(p)) - 0.12f;
                    if (j == 0 && !wall.Bare)       // the brow stands over the ground's own ridge, which the evened top runs under
                    {
                        float ridge = y;
                        for (float along = -0.5f; along <= 0.51f; along += 0.25f)
                            for (float back = 0f; back <= 0.76f; back += 0.25f)
                                ridge = Mathf.Max(ridge, ground(wall.At(Mathf.Clamp(s + along, 0f, wall.Length), Mathf.Max(0.05f, d - back))) + 0.04f);
                        y = Mathf.Min(ridge, top + 0.35f);
                    }
                    draft.Add(new Vector3(p.x, y - (1f - whole) * 0.3f, p.y), Vector3.up, color, crest.Cut);
                }
            }

            int start = draft.Triangles.Count;
            for (int i = 0; i < columns; i++)
            {
                if (falls[Outer(i)].Top - falls[Outer(i)].Foot < MIN_DROP * 0.45f && falls[Outer(i + 1)].Top - falls[Outer(i + 1)].Foot < MIN_DROP * 0.45f) continue;
                for (int j = 0; j < stride - 1; j++)
                {
                    int a = first + i * stride + j, b = a + 1, c = a + stride, e = c + 1;
                    if (wall.Bare && j < lips)      // the rim's back looks at whoever stands behind it
                    {
                        Up(draft, a, b, c);
                        Up(draft, b, e, c);
                        continue;
                    }
                    Out(draft, wall, from + (i + 0.5f) * step, a, b, c);
                    Out(draft, wall, from + (i + 0.5f) * step, b, e, c);
                }
            }
            Smooth(draft, first, start);

            // Stones the rain has bared in the earth, set in its face.
            var random = new System.Random(Mathf.RoundToInt(seed * 100f) + Mathf.RoundToInt(from * 7f));
            for (int k = 0, n = Mathf.RoundToInt((to - from) * tallest * 0.4f); k < n; k++)
            {
                int v = first + random.Next(1, columns) * stride + random.Next(lips + 2, stride - 1);
                float size = Mathf.Lerp(0.13f, 0.55f, Mathf.Pow((float)random.NextDouble(), 2.2f)), yaw = (float)random.NextDouble() * 360f, tone = (float)random.NextDouble();
                if (draft.Colors[v].r > 0.35f || draft.Colors[v].g > 0.4f) continue;
                Vector3 face = draft.Normals[v];
                AddStone(draft, draft.Vertices[v] - face * (size * 0.24f), Quaternion.LookRotation(face, Vector3.up) * Quaternion.Euler(0f, 0f, yaw * (0.2f + 0.8f * tone)),
                    new Vector3(size * 1.25f, size * 0.95f, size * 0.85f), random.Next(), 1f, 1, false);
            }
            return (draft.Triangles.Count - start) / 3;
        }

        /// <summary>What has fallen off a bank and lies at its toe, between two distances along the wall.</summary>
        public static void AddScree(FootDraft draft, Wall wall, Bank bank, float seed, float from, float to, Func<Vector2, float> ground, Func<Vector2, bool> free)
        {
            var random = new System.Random(Mathf.RoundToInt(seed * 100f) + Mathf.RoundToInt(from * 13f) + 5);
            float Next() => (float)random.NextDouble();
            for (int k = 0, n = Mathf.RoundToInt((to - from) * bank.Scree); k < n; k++)
            {
                float s = Mathf.Lerp(from, to, Next()), size = Mathf.Lerp(0.09f, 0.42f, Mathf.Pow(Next(), 2f)), away = Next() * Next() * 1.3f, yaw = Next() * 360f, roll = Next();
                int shape = random.Next();
                if (Noise(s * 0.3f + seed, 53f) < 0.42f) continue;     // it comes down in places
                Fall fall = MeasureBank(wall, bank, s, ground);
                if (fall.Top - fall.Foot < MIN_DROP) continue;
                Vector2 p = wall.At(s, fall.Out[ENVELOPE_ROWS] + 0.45f * bank.Relief + away);
                if (!free(p)) continue;
                AddStone(draft, new Vector3(p.x, ground(p) + size * 0.1f, p.y), Quaternion.Euler(-14f + 28f * roll, yaw, 0f), new Vector3(size * 1.3f, size * 0.7f, size), shape, 1f, 1);
            }
        }

        /// <summary>The free distance per column and row, eased so that the skin draws back from a post instead of being dented by it.</summary>
        private static float[,] Room(Fall[] falls, float from, float step, int columns, int rows, int smooth, float length, Func<float, float, float> limit)
        {
            const int SIDE = 5, HIGH = 3;
            const float GAP = 0.07f, EASE = 0.07f;
            var raw = new float[columns + 1 + SIDE * 2, rows];
            for (int i = -SIDE; i <= columns + SIDE; i++)
            {
                Fall f = falls[Mathf.Clamp(i + smooth * 2, 0, falls.Length - 1)];
                for (int j = 0; j < rows; j++)
                    raw[i + SIDE, j] = limit(Mathf.Clamp(from + i * step, 0f, length), Mathf.Lerp(f.Top, f.Foot, (float)j / (rows - 1)) + 0.05f) - GAP;
            }
            var room = new float[columns + 1, rows];
            for (int i = 0; i <= columns; i++)
                for (int j = 0; j < rows; j++)
                {
                    float least = float.MaxValue;
                    for (int k = -SIDE; k <= SIDE; k++)
                        for (int m = -HIGH; m <= HIGH; m++)
                            if (j + m >= 0 && j + m < rows) least = Mathf.Min(least, raw[i + SIDE + k, j + m] + (Mathf.Abs(k) + Mathf.Abs(m)) * EASE);
                    room[i, j] = least;
                }
            return room;
        }

        /// <summary>The smoothed envelope at a share of the way down, never inside the ground's own reach near this column.</summary>
        private static float Reach(Fall[] falls, int i, float v, int smooth)
        {
            float sum = 0f, weight = 0f;
            for (int k = -smooth; k <= smooth; k++)
            {
                float most = 0f;
                for (int m = -smooth; m <= smooth; m++) most = Mathf.Max(most, OutAt(falls[Mathf.Clamp(i + k + m, 0, falls.Length - 1)], v));
                float w = smooth + 1 - Mathf.Abs(k);
                sum += most * w;
                weight += w;
            }
            return Mathf.Max(sum / weight, Bare(falls, i, v));
        }

        /// <summary>How far the bare ground itself reaches at this column, its neighbours included: a blade of it may lie between two.</summary>
        private static float Bare(Fall[] falls, int i, float v)
        {
            float most = 0f;
            for (int k = -2; k <= 2; k++)
                for (int m = -1; m <= 1; m++) most = Mathf.Max(most, OutAt(falls[Mathf.Clamp(i + k, 0, falls.Length - 1)], v + m * 0.03f));
            return most;
        }

        private static float OutAt(Fall fall, float v)
        {
            float at = Mathf.Clamp01(v) * ENVELOPE_ROWS;
            int j = Mathf.Min(ENVELOPE_ROWS - 1, (int)at);
            return Mathf.Lerp(fall.Out[j], fall.Out[j + 1], at - j);
        }

        /// <summary><see cref="Relief"/> averaged over a cell of the skin: a ledge narrower than the mesh would come out as saw teeth.</summary>
        private static void Softened(Wall wall, float s, float reach, float y, float v, float across, float down, float seed, Bank bank, float cut, float bedrock, out float stand, out Color color)
        {
            stand = 0f;
            color = Color.clear;
            for (int a = -1; a <= 1; a++)
                for (int b = -1; b <= 1; b++)
                {
                    float share = (2 - Mathf.Abs(a)) * (2 - Mathf.Abs(b)) / 16f;
                    float at = Mathf.Clamp(s + a * across, 0f, wall.Length);
                    Vector2 p = wall.At(at, reach);
                    // Along a palisade and across it alike: the beds are the hill's, not the wall's. A bank's own line bends every way.
                    Relief(p, wall.Bare ? at : (p.x + p.y) * 0.7071f, y + b * down, v, seed, bank, cut, bedrock, out float one, out Color c);
                    stand += one * share;
                    color += c * share;
                }
        }

        /// <summary>
        /// What stands out of a bank at a world point: beds of rock, tilted the same way over the whole camp, or earth cut by
        /// rain. <paramref name="stand"/> is never below 0, so the terrain stays inside. <paramref name="u"/> runs along the bank;
        /// <paramref name="cut"/> as <see cref="Crest.Cut"/>; <paramref name="bedrock"/> is 0 up in the soil, where no rock shows.
        /// </summary>
        public static void Relief(Vector2 p, float u, float y, float v, float seed, Bank bank, float cut, float bedrock, out float stand, out Color color)
        {
            float bed = (y - p.x * DIP - p.y * DIP * 0.4f) / BED + 0.7f * Noise(u * 0.35f + 60f, y * 0.4f);
            float outcrop = Spread(0.7f * Noise(p.x * 0.17f + 80f, p.y * 0.17f + y * 0.12f + 20f) + 0.3f * Noise(u * 0.6f + 13f, y * 0.7f + 5f));
            float rock = Math.Ramp(outcrop + 0.1f * (Noise(u * 1.9f, y * 1.9f + 44f) - 0.5f), 0.97f - bank.Rock, 1.03f - bank.Rock) * bedrock;

            int layer = Mathf.FloorToInt(bed);
            float inBed = bed - layer;
            int block = Mathf.FloorToInt(u / 1.9f + Hash(layer, 3) * 5f);
            // Each block of each bed stands out its own amount, and rounds over into the bed above: a sharp step would saw across the mesh.
            float next = Hash(layer + 1, Mathf.FloorToInt(u / 1.9f + Hash(layer + 1, 3) * 5f)) * 0.75f + Hash(layer + 1, 77) * 0.25f;
            float ledge = Mathf.Lerp(Hash(layer, block) * 0.75f + Hash(layer, 77) * 0.25f, next, Math.Ramp(inBed, 0.6f, 1f));
            float seam = Mathf.Abs(u / 1.9f + Hash(layer, 3) * 5f - block - 0.5f) * 2f;     // 1 at the joint between two blocks
            float crack = Mathf.Max(1f - Math.Ramp(Mathf.Min(inBed, 1f - inBed), 0f, 0.16f), Math.Ramp(seam, 0.86f, 1f));
            float rockOut = 0.14f + 0.55f * ledge + 0.12f * (Noise(u * 2.6f, y * 2.6f) - 0.3f) - 0.2f * crack;

            float rill = Mathf.Abs(2f * Noise(u * 0.85f + 0.5f * Noise(u * 0.4f, y * 0.45f), y * 0.13f + 9f) - 1f);
            float earthOut = 0.03f + 0.3f * Mathf.Sqrt(rill) * (0.35f + 0.65f * v) + 0.1f * Noise(u * 1.9f + 30f, y * 1.5f) + 0.07f * Noise(u * 4.3f, y * 3.7f + 8f);

            if (bank.Path != null) rockOut += (1f - cut) * 0.5f * Math.Ramp(Noise(u * 0.31f + seed, y * 0.16f + 61f), 0.38f, 0.7f);    // whole buttresses of it
            if (cut > 0f)
            {
                // Men took the rock out block by block along its beds and left flat faces, each course a little inside the one under it.
                float mark = u / 1.35f + Hash(layer, 9) * 4f;
                int piece = Mathf.FloorToInt(mark);
                float joint = 1f - Mathf.Abs(mark - piece - 0.5f) * 2f;                       // 0 at the joint
                float edge = Mathf.Max(1f - Math.Ramp(Mathf.Min(inBed, 1f - inBed), 0f, 0.12f), 1f - Math.Ramp(joint, 0f, 0.14f));
                crack = Mathf.Lerp(crack, edge, cut);
                rockOut = Mathf.Lerp(rockOut, 0.1f + 0.36f * Hash(layer, piece) + 0.26f * v - 0.12f * edge, cut);
                earthOut = Mathf.Lerp(earthOut, 0.05f + 0.1f * v + 0.06f * Noise(u * 1.7f + 30f, y * 1.1f), cut);   // earth is cut with a spade
                rill = Mathf.Lerp(rill, 1f, 0.6f * cut);
            }

            stand = Mathf.Max(0f, Mathf.Lerp(earthOut, rockOut, rock));
            float open = Mathf.Lerp(0.55f + 0.45f * Math.Ramp(rill, 0f, 0.35f), 1f - 0.5f * crack, rock);
            float pebbles = 0f;
            color = new Color(rock, pebbles, 0.35f * (1f - rock) * (1f - Math.Ramp(rill, 0f, 0.2f)), open);
        }

        // ---- shared

        private static void Up(FootDraft draft, int a, int b, int c)
        {
            Vector3 n = Vector3.Cross(draft.Vertices[b] - draft.Vertices[a], draft.Vertices[c] - draft.Vertices[a]);
            if (n.y >= 0f) draft.Triangle(a, b, c);
            else draft.Triangle(a, c, b);
        }

        private static void Out(FootDraft draft, Wall wall, float s, int a, int b, int c)
        {
            Vector3 n = Vector3.Cross(draft.Vertices[b] - draft.Vertices[a], draft.Vertices[c] - draft.Vertices[a]);
            Vector2 away = wall.Normal(s);
            if (n.x * away.x + n.z * away.y + n.y * 0.6f >= 0f) draft.Triangle(a, b, c);
            else draft.Triangle(a, c, b);
        }

        /// <summary>Area-weighted normals for the vertices added from <paramref name="first"/> on.</summary>
        private static void Smooth(FootDraft draft, int first, int firstIndex)
        {
            var sums = new Vector3[draft.Vertices.Count - first];
            for (int t = firstIndex; t < draft.Triangles.Count; t += 3)
            {
                int a = draft.Triangles[t], b = draft.Triangles[t + 1], c = draft.Triangles[t + 2];
                Vector3 n = Vector3.Cross(draft.Vertices[b] - draft.Vertices[a], draft.Vertices[c] - draft.Vertices[a]);
                sums[a - first] += n;
                sums[b - first] += n;
                sums[c - first] += n;
            }
            for (int i = 0; i < sums.Length; i++) if (sums[i].sqrMagnitude > 1e-12f) draft.Normals[first + i] = sums[i].normalized;
        }

        private static float Noise(float x, float y) => Mathf.Clamp01(Mathf.PerlinNoise(x + 200f, y + 200f));

        /// <summary>Perlin noise bunches round its middle: this spreads it, so a share given as a threshold is about that share.</summary>
        private static float Spread(float noise) => Mathf.Clamp01((noise - 0.5f) * 1.9f + 0.5f);

        private static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663);
                h ^= h >> 13;
                h *= 0x5bd1e995;
                h ^= h >> 15;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }
    }
}
