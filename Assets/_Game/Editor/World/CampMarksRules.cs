using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The data of <c>camp-marks.json</c> (spec-camp-district-names-marks-post): which mark each camp district has, where
    /// the marks are painted, and the boards of the signpost on the square; and the landmarks (spec-camp-district-landmarks):
    /// poles over the roofs, washing lines, trade signs and props. No scene access: see <see cref="CampMarksPlacer"/> and
    /// <see cref="CampLandmarks"/>.
    /// </summary>
    public static class CampMarksRules
    {
        public const string DATA_FILE = "docs/World/Areas/area-001/camp-marks.json";

        /// <summary>Every mark that has a texture (<c>Tools/World/build_tally_marks.py</c>).</summary>
        public static readonly string[] MarkNames = { "Shirt", "Stroke", "Ladder", "Wheel", "Scraped", "Cup", "Fish" };

        /// <summary>What hangs on a washing line, with how wide it is and how far it hangs below the line.</summary>
        public static readonly IReadOnlyDictionary<string, Vector2> Washing = new Dictionary<string, Vector2>
        {
            ["shirt"] = new(0.76f, 0.62f), ["sack"] = new(0.95f, 0.87f), ["linen"] = new(0.62f, 0.78f),
        };

        public const float HEADROOM = 2.6f;   // nothing hangs lower over a path

        [Serializable]
        public class District
        {
            public string id;
            public string name;
            public string mark;
        }

        [Serializable]
        public class Mark
        {
            public string id;
            public string district;
            public float size;
            public float[] eye;   // where somebody stands who looks at it
            public float[] aim;   // a point on (or just behind) the painted wall
            public string on;     // name of the painted object, or of any of its parents
            public bool soot;     // drawn dark, for pale wood

            public Vector3 Eye => new(eye[0], eye[1], eye[2]);
            public Vector3 Aim => new(aim[0], aim[1], aim[2]);
        }

        [Serializable]
        public class Board
        {
            public string mark;
            public string name;      // only for a board that leads to no district: shown when it is looked at
            public float height;     // middle of the board over the ground
            public float length;
            public float[] target;   // x, z of the way in it leads to
            public float yaw;        // the arm of the post it hangs on: degrees clockwise from north (360 for north), shared by the boards that lead roughly that way
            public float lean;       // degrees, a hand-nailed board is never level
        }

        [Serializable]
        public class Post
        {
            public float x;
            public float z;
            public float height;
            public float radius;
            public float boardHeight;
            public Board[] boards;
        }

        /// <summary>A pole lashed to a hut's gable, over head height.</summary>
        [Serializable]
        public class Pole
        {
            public string id;
            public string district;
            public string model;
            public string on;        // the hut's name, the only one of that name under Area1_Blockout
            public int end;          // the hut's gable: 1 front (+Z), -1 back, 2 right (+X), -2 left
            public float @out;       // from the hut's middle
            public float height;     // its tip over the hut's floor: must be its model's
            public string top;       // the model on its tip, or none
            public float topYaw;     // the way that model faces: degrees clockwise from north
        }

        /// <summary>A washing line between two poles.</summary>
        [Serializable]
        public class Line
        {
            public string id;
            public string from;      // pole ids
            public string to;
            public float height;     // over the first pole's hut floor
            public float sag;
            public string[] wash;    // keys of Washing, evenly along the line
        }

        /// <summary>A trade's sign on a building's wall, where its eye looks: shows its name like a mark.</summary>
        [Serializable]
        public class TradeSign
        {
            public string id;
            public string name;
            public string model;
            public string on;
            public float[] eye;
            public float[] aim;

            public Vector3 Eye => new(eye[0], eye[1], eye[2]);
            public Vector3 Aim => new(aim[0], aim[1], aim[2]);
        }

        /// <summary>A kit prop standing on the ground.</summary>
        [Serializable]
        public class Prop
        {
            public string id;
            public string district;
            public string kit;
            public float x;
            public float z;
            public float yaw;
            public float scale;
        }

        [Serializable]
        public class Data
        {
            public District[] districts;
            public Mark[] marks;
            public Post post;
            public Pole[] poles;
            public Line[] lines;
            public TradeSign[] tradeSigns;
            public Prop[] props;
        }

        public static bool TryParse(string json, out Data data, out string problem)
        {
            data = null;
            Data read;
            try { read = JsonUtility.FromJson<Data>(json); }
            catch (ArgumentException e) { problem = $"not valid JSON ({e.Message})"; return false; }
            problem = Problem(read);
            if (problem != null) return false;
            data = read;
            return true;
        }

        /// <summary>The first thing wrong with the data, or null.</summary>
        private static string Problem(Data d)
        {
            if (d == null || d.districts == null || d.districts.Length == 0) return "no districts";
            if (d.marks == null || d.marks.Length == 0) return "no marks";
            if (d.post == null || d.post.boards == null || d.post.boards.Length == 0) return "no signpost boards";

            foreach (District t in d.districts)
            {
                if (string.IsNullOrWhiteSpace(t.id) || string.IsNullOrWhiteSpace(t.name)) return "a district has no id or no name";
                if (!MarkNames.Contains(t.mark)) return $"district '{t.id}': unknown mark '{t.mark}'";
            }
            string twice = Twice(d.districts.Select(t => t.id));
            if (twice != null) return $"two districts have the id '{twice}'";
            twice = Twice(d.districts.Select(t => t.name));
            if (twice != null) return $"two districts have the name '{twice}'";
            twice = Twice(d.districts.Select(t => t.mark));
            if (twice != null) return $"two districts share the mark '{twice}'";

            foreach (Mark m in d.marks)
            {
                if (string.IsNullOrWhiteSpace(m.id)) return "a mark has no id";
                if (d.districts.All(t => t.id != m.district)) return $"mark '{m.id}': unknown district '{m.district}'";
                if (!(m.size > 0.1f && m.size < 2f)) return $"mark '{m.id}': size {m.size} is out of range";
                if (!Finite(m.eye, 3) || !Finite(m.aim, 3)) return $"mark '{m.id}': eye and aim need three numbers";
                if (string.IsNullOrWhiteSpace(m.on)) return $"mark '{m.id}': 'on' must name the painted object";
                if (new Vector2(m.Aim.x - m.Eye.x, m.Aim.z - m.Eye.z).magnitude < 0.2f) return $"mark '{m.id}': eye and aim are too close";
            }
            twice = Twice(d.marks.Select(m => m.id));
            if (twice != null) return $"two marks have the id '{twice}'";
            foreach (District t in d.districts)
                if (d.marks.All(m => m.district != t.id)) return $"district '{t.id}' has no mark at a way in";

            Post p = d.post;
            if (!(p.height > 0f) || !(p.radius > 0f) || !(p.boardHeight > 0f)) return "the signpost needs a height, a radius and a board height";
            foreach (Board b in p.boards)
            {
                if (!MarkNames.Contains(b.mark)) return $"signpost: unknown mark '{b.mark}'";
                if (string.IsNullOrWhiteSpace(NameOf(d, b))) return $"signpost board '{b.mark}': no district has this mark, so it needs a name";
                if (!(b.length > p.boardHeight)) return $"signpost board '{b.mark}': too short";
                if (!(b.height > 0f) || b.height + p.boardHeight * 0.5f > p.height) return $"signpost board '{b.mark}': off the post";
                if (!Finite(b.target, 2) || new Vector2(b.target[0] - p.x, b.target[1] - p.z).magnitude < 1f)
                    return $"signpost board '{b.mark}': needs a target away from the post";
                if (!(b.yaw > 0f && b.yaw <= 360f)) return $"signpost board '{b.mark}': needs a yaw over 0, up to 360";
                if (OffTarget(p, b) > MAX_OFF) return $"signpost board '{b.mark}': points {OffTarget(p, b):F0} degrees off its target";
            }
            float[] arms = p.boards.Select(b => b.yaw).Distinct().ToArray();
            foreach (float a in arms)
                foreach (float b in arms)
                    if (a != b && Mathf.Abs(Mathf.DeltaAngle(a, b)) < MIN_APART) return $"signpost: arms at {a:F0} and {b:F0} degrees are too close to be told apart: give their boards one yaw";
            twice = Twice(p.boards.Select(b => b.mark));
            if (twice != null) return $"two signpost boards have the mark '{twice}'";
            foreach (District t in d.districts)
                if (p.boards.All(b => b.mark != t.mark)) return $"the signpost has no board for '{t.id}'";
            return LandmarkProblem(d);
        }

        private static string LandmarkProblem(Data d)
        {
            // An absent block reads as null: no landmarks of that kind.
            d.poles ??= Array.Empty<Pole>();
            d.lines ??= Array.Empty<Line>();
            d.tradeSigns ??= Array.Empty<TradeSign>();
            d.props ??= Array.Empty<Prop>();

            string twice = Twice(d.poles.Select(p => p.id).Concat(d.lines.Select(l => l.id)).Concat(d.tradeSigns.Select(s => s.id)).Concat(d.props.Select(p => p.id)));
            if (twice != null) return $"two landmarks have the id '{twice}'";
            foreach (Pole p in d.poles)
            {
                if (string.IsNullOrWhiteSpace(p.id) || string.IsNullOrWhiteSpace(p.model) || string.IsNullOrWhiteSpace(p.on)) return $"pole '{p.id}': needs an id, a model and the hut it is tied to";
                if (d.districts.All(t => t.id != p.district)) return $"pole '{p.id}': unknown district '{p.district}'";
                if (p.end != 1 && p.end != -1 && p.end != 2 && p.end != -2) return $"pole '{p.id}': end is 1 (the hut's front), -1 (its back), 2 (its right side) or -2 (its left side)";
                if (!(p.@out > 0f) || !(p.height > HEADROOM && p.height < 12f)) return $"pole '{p.id}': out or height is out of range";
            }
            foreach (Line l in d.lines)
            {
                Pole from = d.poles.FirstOrDefault(p => p.id == l.from), to = d.poles.FirstOrDefault(p => p.id == l.to);
                if (string.IsNullOrWhiteSpace(l.id) || from == null || to == null || from == to) return $"line '{l.id}': needs an id and two different poles";
                if (l.wash == null || l.wash.Length == 0 || l.wash.Any(w => !Washing.ContainsKey(w))) return $"line '{l.id}': wash holds {string.Join(", ", Washing.Keys)}";
                if (l.height > Mathf.Min(from.height, to.height)) return $"line '{l.id}': higher than its poles";
                if (!(l.sag >= 0f) || !(l.height - l.sag - l.wash.Max(w => Washing[w].y) >= HEADROOM)) return $"line '{l.id}': its washing hangs lower than {HEADROOM} m";
            }
            foreach (TradeSign s in d.tradeSigns)
            {
                if (string.IsNullOrWhiteSpace(s.id) || string.IsNullOrWhiteSpace(s.name) || string.IsNullOrWhiteSpace(s.model) || string.IsNullOrWhiteSpace(s.on)) return $"trade sign '{s.id}': needs an id, a name, a model and the object it hangs on";
                if (!Finite(s.eye, 3) || !Finite(s.aim, 3)) return $"trade sign '{s.id}': eye and aim need three numbers";
                if (new Vector2(s.Aim.x - s.Eye.x, s.Aim.z - s.Eye.z).magnitude < 0.2f) return $"trade sign '{s.id}': eye and aim are too close";
            }
            foreach (Prop p in d.props)
            {
                if (string.IsNullOrWhiteSpace(p.id) || string.IsNullOrWhiteSpace(p.kit) || !(p.scale > 0f)) return $"prop '{p.id}': needs an id, a kit prefab and a scale";
                if (d.districts.All(t => t.id != p.district)) return $"prop '{p.id}': unknown district '{p.district}'";
            }
            return null;
        }

        /// <summary>The place a board leads to: its district's name, else its own.</summary>
        public static string NameOf(Data data, Board board) =>
            data.districts.FirstOrDefault(t => t.mark == board.mark)?.name ?? board.name;

        /// <summary>How far a board may point off its place, and how far apart two arms of the post must be: a post is read by its few arms, not by exact bearings.</summary>
        public const float MAX_OFF = 40f, MIN_APART = 60f;

        /// <summary>Degrees between the way a board points and the straight line to its place.</summary>
        public static float OffTarget(Post post, Board board) =>
            Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(board.target[0] - post.x, board.target[1] - post.z) * Mathf.Rad2Deg, board.yaw));

        private static bool Finite(float[] v, int count) => v != null && v.Length == count && v.All(float.IsFinite);

        private static string Twice(IEnumerable<string> names) =>
            names.GroupBy(n => n).Where(g => g.Count() > 1).Select(g => g.Key).FirstOrDefault();
    }
}
