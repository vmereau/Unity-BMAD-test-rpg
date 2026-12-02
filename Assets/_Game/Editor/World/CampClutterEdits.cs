using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// State of the camp ground clutter (spec-area-1-camp-ground-clutter), stored in
    /// <c>docs/World/Areas/area-001/camp-clutter-edits.json</c>:
    /// <list type="bullet">
    /// <item><see cref="Last"/>: what the rules placed at the last scatter, before hand edits, so a capture diffs the live root
    /// against it (never against rules recomputed from a changed file or scene);</item>
    /// <item><see cref="Moved"/>, <see cref="Removed"/>, <see cref="Added"/>: the user's hand edits, by piece id;</item>
    /// <item><see cref="PlacedHash"/>: hash of the root as last scattered or captured; another live hash means uncaptured
    /// hand edits.</item>
    /// </list>
    /// No Unity scene calls: pieces come in and go out as plain data.
    /// </summary>
    public sealed class CampClutterEdits
    {
        public const string FILE = "docs/World/Areas/area-001/camp-clutter-edits.json";
        public const string ADDED_PREFIX = "hand-";
        private const int VERSION = 1;
        private const float POSITION_TOLERANCE = 0.002f, ROTATION_TOLERANCE = 0.2f, SCALE_TOLERANCE = 0.002f;

        /// <summary>One placed piece: its id (the scene object's name), the prefab it is an instance of, and its world transform.</summary>
        public sealed class Piece
        {
            public string Id;
            public string Prefab;
            public Vector3 Position;
            public Quaternion Rotation;
            public Vector3 Scale;

            public Piece Copy(string id = null) =>
                new Piece { Id = id ?? Id, Prefab = Prefab, Position = Position, Rotation = Rotation, Scale = Scale };

            /// <summary>Same prefab, and the transform within the tolerances a capture ignores.</summary>
            public bool SameAs(Piece other) =>
                Prefab == other.Prefab
                && (Position - other.Position).sqrMagnitude <= POSITION_TOLERANCE * POSITION_TOLERANCE
                && Quaternion.Angle(Rotation, other.Rotation) <= ROTATION_TOLERANCE
                && (Scale - other.Scale).sqrMagnitude <= SCALE_TOLERANCE * SCALE_TOLERANCE;
        }

        public uint PlacedHash;
        public readonly Dictionary<string, Piece> Last = new Dictionary<string, Piece>(StringComparer.Ordinal);
        public readonly Dictionary<string, Piece> Moved = new Dictionary<string, Piece>(StringComparer.Ordinal);
        public readonly HashSet<string> Removed = new HashSet<string>(StringComparer.Ordinal);
        public readonly Dictionary<string, Piece> Added = new Dictionary<string, Piece>(StringComparer.Ordinal);

        public int EditCount => Moved.Count + Removed.Count + Added.Count;

        public void SetLast(IEnumerable<Piece> rules)
        {
            Last.Clear();
            foreach (Piece p in rules) Last[p.Id] = p.Copy();
        }

        /// <summary>
        /// The rules' pieces with the hand edits laid on top: removed ones dropped, moved ones at their stored transform (and
        /// prefab), added ones appended. A stored edit whose piece the rules no longer place is dropped, and counted.
        /// </summary>
        public List<Piece> Apply(IEnumerable<Piece> rules, out int stale)
        {
            var result = new List<Piece>();
            var placed = new HashSet<string>(StringComparer.Ordinal);
            foreach (Piece p in rules)
            {
                placed.Add(p.Id);
                if (Removed.Contains(p.Id)) continue;
                result.Add(Moved.TryGetValue(p.Id, out Piece moved) ? moved.Copy(p.Id) : p.Copy());
            }
            stale = Moved.Keys.Count(id => !placed.Contains(id)) + Removed.Count(id => !placed.Contains(id));
            result.AddRange(Added.Values.Select(p => p.Copy()));
            return result;
        }

        /// <summary>
        /// Replaces the hand edits with the differences between the live root and <see cref="Last"/>. Live pieces whose id isn't
        /// in <see cref="Last"/> are additions: a new one gets the next free <c>hand-NNN</c> id, which <paramref name="renamed"/>
        /// lists (index in <paramref name="live"/>, id) so the scene object can take it.
        /// </summary>
        public void Recapture(IList<Piece> live, out List<(int index, string id)> renamed)
        {
            renamed = new List<(int, string)>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var moved = new Dictionary<string, Piece>(StringComparer.Ordinal);
            var added = new Dictionary<string, Piece>(StringComparer.Ordinal);
            var pending = new List<int>();

            for (int i = 0; i < live.Count; i++)
            {
                Piece p = live[i];
                if (Last.TryGetValue(p.Id, out Piece rule) && seen.Add(p.Id))
                {
                    if (!p.SameAs(rule)) moved[p.Id] = p.Copy();
                }
                else if (p.Id.StartsWith(ADDED_PREFIX, StringComparison.Ordinal) && !Last.ContainsKey(p.Id) && !added.ContainsKey(p.Id))
                {
                    added[p.Id] = p.Copy();
                }
                else
                {
                    pending.Add(i); // a duplicate of a built piece, or an object dropped in by hand
                }
            }

            int next = 1;
            foreach (int i in pending)
            {
                string id;
                do id = $"{ADDED_PREFIX}{next++:000}"; while (added.ContainsKey(id) || Last.ContainsKey(id));
                added[id] = live[i].Copy(id);
                renamed.Add((i, id));
            }

            Moved.Clear();
            foreach (KeyValuePair<string, Piece> kv in moved) Moved[kv.Key] = kv.Value;
            Removed.Clear();
            foreach (string id in Last.Keys.Where(id => !seen.Contains(id))) Removed.Add(id);
            Added.Clear();
            foreach (KeyValuePair<string, Piece> kv in added) Added[kv.Key] = kv.Value;
        }

        /// <summary>
        /// True when the live pieces are what the last scatter or capture left (<see cref="Last"/> with the edits on top),
        /// within the capture's tolerances: nothing to capture. Uses <see cref="Piece.SameAs"/>, not the hash, so a nudge
        /// under the tolerance that crosses a rounding step is still "no edit".
        /// </summary>
        public bool Matches(IList<Piece> live)
        {
            var expected = new Dictionary<string, Piece>(StringComparer.Ordinal);
            foreach (Piece p in Apply(Last.Values, out _)) expected[p.Id] = p;
            if (live.Count != expected.Count) return false;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (Piece p in live)
                if (!seen.Add(p.Id) || !expected.TryGetValue(p.Id, out Piece e) || !p.SameAs(e)) return false;
            return true;
        }

        /// <summary>Order-independent hash of a set of pieces, transforms rounded to the capture tolerances. Stamps a scatter:
        /// the scene root and the file carry the same value when they come from the same scatter or capture.</summary>
        public static uint Hash(IEnumerable<Piece> pieces)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (Piece p in pieces.OrderBy(p => p.Id, StringComparer.Ordinal))
                {
                    string line = string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}|{8}|{9}|{10}|{11}",
                        p.Id, p.Prefab,
                        Round(p.Position.x, 500f), Round(p.Position.y, 500f), Round(p.Position.z, 500f),
                        Round(p.Rotation.eulerAngles.x, 5f), Round(p.Rotation.eulerAngles.y, 5f), Round(p.Rotation.eulerAngles.z, 5f),
                        Round(p.Scale.x, 500f), Round(p.Scale.y, 500f), Round(p.Scale.z, 500f), ";");
                    foreach (char c in line) { h ^= c; h *= 16777619; }
                }
                return h;
            }
        }

        /// <summary>Writes a temporary file, then swaps it in: a failed write never leaves a broken or missing file behind.</summary>
        public void Save(string path = FILE)
        {
            var root = new JObject
            {
                ["version"] = VERSION,
                ["_about"] = "Camp ground clutter (spec-area-1-camp-ground-clutter): last scatter and hand edits. Written by Tools/World/Scatter Area 1 Camp Clutter and Capture Area 1 Camp Clutter Hand Edits; don't edit by hand.",
                ["placedHash"] = PlacedHash,
                ["moved"] = new JArray(Moved.Values.OrderBy(p => p.Id, StringComparer.Ordinal).Select(ToJson)),
                ["removed"] = new JArray(Removed.OrderBy(id => id, StringComparer.Ordinal)),
                ["added"] = new JArray(Added.Values.OrderBy(p => p.Id, StringComparer.Ordinal).Select(ToJson)),
                ["last"] = new JArray(Last.Values.OrderBy(p => p.Id, StringComparer.Ordinal).Select(ToJson)),
            };
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string temp = path + ".tmp";
            File.WriteAllText(temp, root.ToString(Formatting.Indented).Replace("\r\n", "\n") + "\n");
            if (File.Exists(path)) File.Replace(temp, path, null); // the old file stays until the swap succeeds
            else File.Move(temp, path);
        }

        /// <summary>False with a problem when the file is broken; true with null when there is no file.</summary>
        public static bool TryLoad(out CampClutterEdits edits, out string problem, string path = FILE)
        {
            edits = null;
            problem = null;
            if (!File.Exists(path)) return true;
            try
            {
                return TryParse(File.ReadAllText(path), out edits, out problem, path);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                problem = $"{path} can't be read ({ex.Message})";
                return false;
            }
        }

        public static bool TryParse(string json, out CampClutterEdits edits, out string problem, string name = FILE)
        {
            edits = null;
            problem = null;
            try
            {
                JObject root = JObject.Parse(json);
                if (root["version"]?.Type != JTokenType.Integer || (int)root["version"] != VERSION)
                {
                    problem = $"{name}: version must be {VERSION}";
                    return false;
                }
                var e = new CampClutterEdits { PlacedHash = (uint)root["placedHash"] };
                foreach (Piece p in Pieces(root, "last")) if (!Add(e.Last, p, name, out problem)) return false;
                foreach (Piece p in Pieces(root, "moved")) if (!Add(e.Moved, p, name, out problem)) return false;
                foreach (Piece p in Pieces(root, "added"))
                {
                    if (!p.Id.StartsWith(ADDED_PREFIX, StringComparison.Ordinal)) { problem = $"{name}: added piece '{p.Id}' must start with '{ADDED_PREFIX}'"; return false; }
                    if (!Add(e.Added, p, name, out problem)) return false;
                }
                if (!(root["removed"] is JArray removed)) { problem = $"{name}: 'removed' must be a list"; return false; }
                foreach (JToken id in removed)
                {
                    if (id.Type != JTokenType.String || !e.Removed.Add((string)id)) { problem = $"{name}: removed id '{id}' is not a name or is listed twice"; return false; }
                }
                edits = e;
                return true;
            }
            catch (Exception ex) when (ex is JsonException || ex is FormatException || ex is NullReferenceException
                || ex is ArgumentException || ex is InvalidCastException || ex is OverflowException)
            {
                problem = $"{name} is broken ({ex.Message})";
                return false;
            }
        }

        private static bool Add(Dictionary<string, Piece> into, Piece p, string name, out string problem)
        {
            problem = null;
            if (string.IsNullOrEmpty(p.Id) || string.IsNullOrEmpty(p.Prefab)) { problem = $"{name}: a piece has no id or prefab"; return false; }
            if (into.ContainsKey(p.Id)) { problem = $"{name}: piece '{p.Id}' is listed twice"; return false; }
            float[] all = { p.Position.x, p.Position.y, p.Position.z, p.Rotation.x, p.Rotation.y, p.Rotation.z, p.Rotation.w, p.Scale.x, p.Scale.y, p.Scale.z };
            if (all.Any(v => float.IsNaN(v) || float.IsInfinity(v)) || p.Position.sqrMagnitude > 1e8f
                || p.Scale.x <= 0f || p.Scale.y <= 0f || p.Scale.z <= 0f || p.Scale.sqrMagnitude > 1e4f)
            {
                problem = $"{name}: piece '{p.Id}' has a transform out of range";
                return false;
            }
            into[p.Id] = p;
            return true;
        }

        private static IEnumerable<Piece> Pieces(JObject root, string key)
        {
            if (!(root[key] is JArray a)) throw new FormatException($"'{key}' must be a list");
            foreach (JToken t in a)
            {
                var o = (JObject)t;
                float[] pos = Floats(o["p"], 3), rot = Floats(o["r"], 4), scale = Floats(o["s"], 3);
                yield return new Piece
                {
                    Id = (string)o["id"],
                    Prefab = (string)o["prefab"],
                    Position = new Vector3(pos[0], pos[1], pos[2]),
                    Rotation = new Quaternion(rot[0], rot[1], rot[2], rot[3]).normalized,
                    Scale = new Vector3(scale[0], scale[1], scale[2]),
                };
            }
        }

        private static JObject ToJson(Piece p) => new JObject
        {
            ["id"] = p.Id,
            ["prefab"] = p.Prefab,
            ["p"] = new JArray(p.Position.x, p.Position.y, p.Position.z),
            ["r"] = new JArray(p.Rotation.x, p.Rotation.y, p.Rotation.z, p.Rotation.w),
            ["s"] = new JArray(p.Scale.x, p.Scale.y, p.Scale.z),
        };

        private static float[] Floats(JToken t, int count)
        {
            if (!(t is JArray a) || a.Count != count) throw new FormatException($"expected {count} numbers, got {t}");
            return a.Select(v => (float)v).ToArray();
        }

        private static long Round(float v, float steps) => (long)Math.Round(v * steps);
    }
}
