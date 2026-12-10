using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The spider cave's parts file (<c>Art/Environment/Cave/Cave.json</c>, written by
    /// <c>Source~/build_cave_shell.py</c>): the pieces <see cref="Area1Wilds"/> builds under <c>Cave/Pieces</c>, each
    /// with its first pose, meshes, box colliders and optional pack stand-in, plus the anchors and the sizes the tests
    /// check. Pure: no scene, no assets.
    /// </summary>
    public sealed class CaveParts
    {
        public const int VERSION = 1;
        public const string BAKE_WALK = "walk", BAKE_NOT_WALKABLE = "notWalkable", BAKE_IGNORE = "ignore";
        public const string COLLIDER_MESH = "mesh", COLLIDER_CONVEX = "convex", COLLIDER_NONE = "none";

        public sealed class MeshPart
        {
            public string Mesh, Bake, Collider;
            public string[] Materials;
            public int Triangles;
        }

        public sealed class Piece
        {
            public string Name, Pack;
            public Vector3 Position, Euler;
            public MeshPart[] Meshes;
            public (Vector3 center, Vector3 size)[] Boxes;
            public (Vector3 position, float range, float intensity, Color color)[] Lights;
        }

        public string Fbx;
        public int Triangles;
        public float DoorFloor, DoorHeight, DoorFront, RoomHeight, RubbleTop;
        public Vector2 DoorX;
        public float[] RoomInside, Breach;   // x0, x1, z0, z1
        public Piece[] Pieces;
        public readonly Dictionary<string, Vector3> Anchors = new Dictionary<string, Vector3>();

        public bool Has(string piece) => Pieces.Any(p => p.Name == piece);
        public bool HasPrefix(string prefix) => Pieces.Any(p => p.Name.StartsWith(prefix, StringComparison.Ordinal));

        /// <summary>Reads the file's text. False with a problem naming what is wrong; never throws.</summary>
        public static bool TryRead(string json, out CaveParts parts, out string problem)
        {
            parts = null;
            problem = null;
            try
            {
                JObject file = JObject.Parse(json);
                if ((int?)file["version"] != VERSION)
                    throw new FormatException($"version must be {VERSION} (rerun build_cave_shell.py)");
                var p = new CaveParts
                {
                    Fbx = Text(file, "fbx"), Triangles = (int)Number(file, "triangles"), RubbleTop = Number(file, "rubble_top"),
                };
                JObject door = Child(file, "door"), room = Child(file, "room");
                p.DoorFloor = Number(door, "floor");
                p.DoorHeight = Number(door, "height");
                p.DoorFront = Number(door, "front");
                float[] doorX = Numbers(door, "x", 2);
                p.DoorX = new Vector2(doorX[0], doorX[1]);
                p.RoomInside = Numbers(room, "inside", 4);
                p.Breach = Numbers(room, "breach", 4);
                p.RoomHeight = Number(room, "height");
                foreach (JProperty a in Child(file, "anchors").Properties())
                    p.Anchors[a.Name] = Vector(a.Value, a.Name);
                if (!(file["pieces"] is JArray pieces) || pieces.Count == 0) throw new FormatException("'pieces' must be a list with a piece in it");
                var names = new HashSet<string>();
                var meshes = new HashSet<string>();
                p.Pieces = pieces.Select(t =>
                {
                    if (!(t is JObject o)) throw new FormatException("a piece must be an object");
                    var piece = new Piece
                    {
                        Name = Text(o, "name"), Position = Vector(o["position"], "position"), Euler = Vector(o["euler"], "euler"),
                        Pack = o["pack"] is JObject pack ? Text(pack, "prefab") : null,
                    };
                    if (!names.Add(piece.Name)) throw new FormatException($"two pieces are named '{piece.Name}'");
                    if (!(o["meshes"] is JArray list) || list.Count == 0) throw new FormatException($"piece '{piece.Name}' has no mesh");
                    piece.Meshes = list.Select(m =>
                    {
                        if (!(m is JObject mo)) throw new FormatException($"piece '{piece.Name}': a mesh must be an object");
                        var part = new MeshPart { Mesh = Text(mo, "mesh"), Bake = Text(mo, "bake"), Collider = Text(mo, "collider"), Triangles = (int)Number(mo, "triangles") };
                        if (!meshes.Add(part.Mesh)) throw new FormatException($"two meshes are named '{part.Mesh}'");
                        if (part.Bake != BAKE_WALK && part.Bake != BAKE_NOT_WALKABLE && part.Bake != BAKE_IGNORE)
                            throw new FormatException($"mesh '{part.Mesh}': bake must be walk, notWalkable or ignore, not '{part.Bake}'");
                        if (part.Collider != COLLIDER_MESH && part.Collider != COLLIDER_CONVEX && part.Collider != COLLIDER_NONE)
                            throw new FormatException($"mesh '{part.Mesh}': collider must be mesh, convex or none, not '{part.Collider}'");
                        if (!(mo["materials"] is JArray mats) || mats.Count == 0 || mats.Any(x => x.Type != JTokenType.String))
                            throw new FormatException($"mesh '{part.Mesh}': materials must be a list of names");
                        part.Materials = mats.Select(x => (string)x).ToArray();
                        return part;
                    }).ToArray();
                    piece.Boxes = (o["boxes"] as JArray ?? new JArray()).Select(b =>
                    {
                        if (!(b is JObject bo)) throw new FormatException($"piece '{piece.Name}': a box must be an object");
                        Vector3 size = Vector(bo["size"], "size");
                        if (!(size.x > 0f) || !(size.y > 0f) || !(size.z > 0f)) throw new FormatException($"piece '{piece.Name}': a box has no size");
                        return (Vector(bo["center"], "center"), size);
                    }).ToArray();
                    piece.Lights = (o["lights"] as JArray ?? new JArray()).Select(l =>
                    {
                        if (!(l is JObject lo)) throw new FormatException($"piece '{piece.Name}': a light must be an object");
                        Vector3 c = Vector(lo["color"], "color");
                        float range = Number(lo, "range"), intensity = Number(lo, "intensity");
                        if (!(range > 0f) || !(intensity > 0f)) throw new FormatException($"piece '{piece.Name}': a light needs a range and an intensity above 0");
                        return (Vector(lo["position"], "position"), range, intensity, new Color(c.x, c.y, c.z));
                    }).ToArray();
                    return piece;
                }).ToArray();
                parts = p;
                return true;
            }
            catch (Exception e) when (e is FormatException || e is Newtonsoft.Json.JsonException || e is InvalidCastException || e is ArgumentException || e is OverflowException)
            {
                problem = e.Message;
                return false;
            }
        }

        private static JObject Child(JObject n, string key) =>
            n[key] as JObject ?? throw new FormatException($"'{key}' must be an object");

        private static string Text(JObject n, string key)
        {
            JToken t = n[key];
            if (t == null || t.Type != JTokenType.String || string.IsNullOrEmpty((string)t)) throw new FormatException($"'{key}' must be a name");
            return (string)t;
        }

        private static float Number(JObject n, string key)
        {
            JToken t = n[key];
            if (t == null || (t.Type != JTokenType.Float && t.Type != JTokenType.Integer) || !Finite(t)) throw new FormatException($"'{key}' must be a number");
            return (float)t;
        }

        private static bool Finite(JToken t)
        {
            double d = (double)t;
            return !double.IsNaN(d) && !double.IsInfinity(d);
        }

        private static float[] Numbers(JObject n, string key, int count)
        {
            if (!(n[key] is JArray a) || a.Count != count || a.Any(t => (t.Type != JTokenType.Float && t.Type != JTokenType.Integer) || !Finite(t)))
                throw new FormatException(string.Format(CultureInfo.InvariantCulture, "'{0}' must be a list of {1} numbers", key, count));
            return a.Select(t => (float)t).ToArray();
        }

        private static Vector3 Vector(JToken t, string key)
        {
            if (!(t is JArray a) || a.Count != 3 || a.Any(x => (x.Type != JTokenType.Float && x.Type != JTokenType.Integer) || !Finite(x)))
                throw new FormatException($"'{key}' must be a list of 3 numbers");
            return new Vector3((float)a[0], (float)a[1], (float)a[2]);
        }
    }
}
