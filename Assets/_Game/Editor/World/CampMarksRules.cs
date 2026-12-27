using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The data of <c>camp-marks.json</c> (spec-camp-district-names-marks-post): which mark each camp district has, where
    /// the marks are painted, and the boards of the signpost on the square. No scene access: see <see cref="CampMarksPlacer"/>.
    /// </summary>
    public static class CampMarksRules
    {
        public const string DATA_FILE = "docs/World/Areas/area-001/camp-marks.json";

        /// <summary>Every mark that has a texture (<c>Tools/World/build_tally_marks.py</c>).</summary>
        public static readonly string[] MarkNames = { "Kettle", "Stroke", "Ladder", "Wheel", "Scraped", "Cup", "Fish" };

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
            public float[] target;   // x, z of the way in it points to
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

        [Serializable]
        public class Data
        {
            public District[] districts;
            public Mark[] marks;
            public Post post;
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
            }
            twice = Twice(p.boards.Select(b => b.mark));
            if (twice != null) return $"two signpost boards have the mark '{twice}'";
            foreach (District t in d.districts)
                if (p.boards.All(b => b.mark != t.mark)) return $"the signpost has no board for '{t.id}'";
            return null;
        }

        /// <summary>The place a board leads to: its district's name, else its own.</summary>
        public static string NameOf(Data data, Board board) =>
            data.districts.FirstOrDefault(t => t.mark == board.mark)?.name ?? board.name;

        /// <summary>The way a board points: degrees clockwise from north (+Z).</summary>
        public static float Yaw(Post post, Board board) =>
            Mathf.Repeat(Mathf.Atan2(board.target[0] - post.x, board.target[1] - post.z) * Mathf.Rad2Deg, 360f);

        private static bool Finite(float[] v, int count) => v != null && v.Length == count && v.All(float.IsFinite);

        private static string Twice(IEnumerable<string> names) =>
            names.GroupBy(n => n).Where(g => g.Count() > 1).Select(g => g.Key).FirstOrDefault();
    }
}
