using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The wolf meadow's parts file (Art/Environment/Wilds/models/wolf meadow/WolfMeadow.json, written by
    /// build_wolf_meadow.py, the only source of the sizes and of each piece's first pose; spec-area-1-wolf-meadow).
    /// A piece stands at a world x and z, turned by its yaw: upright on the ground, lying on its slope, or at a world height.
    /// It carries meshes of the model and prefabs (pack rocks, the project's trees) given in its own frame.
    /// Pure but for reading the file.
    /// </summary>
    public sealed class WolfMeadowParts
    {
        public const int VERSION = 1;
        public const string FOLDER = "Assets/_Game/Art/Environment/Wilds/models/wolf meadow/";
        public const string FILE = FOLDER + "WolfMeadow.json";
        public const string MODEL = FOLDER + "WolfMeadow.fbx";
        public const string BODY = "Body", CALF = "Calf";

        /// <summary>The meshes that have a model of their own, one object each. Without it only their piece is left out.</summary>
        public static readonly IReadOnlyDictionary<string, string> OWN_MODELS = new Dictionary<string, string>
        {
            [BODY] = FOLDER + "MeadowBody.fbx", [CALF] = FOLDER + "MeadowCalf.fbx",
        };

        public enum Seat { Ground, Slope, Level }
        public struct MeshRef { public string Name, Bake, Collider; }
        public struct Prop { public string Prefab, Bake, Collider; public Vector3 At, Euler; public float Scale; public bool Centred; }

        public sealed class Piece
        {
            public string Name;
            public Vector2 At;
            public float Yaw, Y;
            public Seat Seat;
            public readonly List<MeshRef> Meshes = new List<MeshRef>();
            public readonly List<Prop> Props = new List<Prop>();
        }

        public readonly Dictionary<string, int> MeshTriangles = new Dictionary<string, int>();
        public readonly Dictionary<string, Bounds> Boxes = new Dictionary<string, Bounds>();
        public readonly List<Piece> Pieces = new List<Piece>();

        public static bool TryLoad(out WolfMeadowParts parts, out string problem)
        {
            parts = null;
            string full = Path.GetFullPath(Path.Combine(Application.dataPath, "..", FILE));
            if (!File.Exists(full)) { problem = FILE; return false; }
            string text;
            try { text = File.ReadAllText(full); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { problem = $"{FILE} ({e.Message})"; return false; }
            return TryRead(text, out parts, out problem);
        }

        /// <summary>False with what is wrong; never throws.</summary>
        public static bool TryRead(string json, out WolfMeadowParts parts, out string problem)
        {
            parts = null;
            const string FAIL = "wolf meadow parts file: ";
            try
            {
                JObject o = JObject.Parse(json ?? "");
                if ((int?)o["version"] != VERSION) { problem = FAIL + $"version must be {VERSION}"; return false; }
                var p = new WolfMeadowParts();
                foreach (JProperty t in ((JObject)o["triangles"]).Properties()) p.MeshTriangles[t.Name] = (int)t.Value;
                foreach (JProperty b in ((JObject)o["boxes"]).Properties()) p.Boxes[b.Name] = new Bounds(V3(b.Value["centre"]), V3(b.Value["size"]));
                var names = new HashSet<string>();
                foreach (JObject n in (JArray)o["pieces"])
                {
                    var piece = new Piece { Name = (string)n["name"], At = new Vector2(F(n["x"]), F(n["z"])), Yaw = F(n["yaw"]), Y = F(n["y"]) };
                    if (string.IsNullOrEmpty(piece.Name) || !names.Add(piece.Name)) { problem = FAIL + $"piece '{piece.Name}' has no name or a name used twice"; return false; }
                    switch ((string)n["seat"])
                    {
                        case "ground": piece.Seat = Seat.Ground; break;
                        case "slope": piece.Seat = Seat.Slope; break;
                        case "level": piece.Seat = Seat.Level; break;
                        default: problem = FAIL + $"piece '{piece.Name}' seat must be ground, slope or level"; return false;
                    }
                    foreach (JObject m in n["meshes"] as JArray ?? new JArray())
                    {
                        var mesh = new MeshRef { Name = (string)m["name"], Bake = (string)m["bake"], Collider = (string)m["collider"] };
                        if (mesh.Name == null || !p.MeshTriangles.ContainsKey(mesh.Name)) { problem = FAIL + $"piece '{piece.Name}' names a mesh the model has not"; return false; }
                        if (mesh.Bake != "ignore" && mesh.Bake != "notWalkable") { problem = FAIL + $"mesh '{mesh.Name}' bake must be notWalkable or ignore"; return false; }
                        if (mesh.Collider != "none" && mesh.Collider != "mesh" && mesh.Collider != "box") { problem = FAIL + $"mesh '{mesh.Name}' collider must be none, mesh or box"; return false; }
                        if (mesh.Collider == "box" && !p.Boxes.ContainsKey(mesh.Name)) { problem = FAIL + $"mesh '{mesh.Name}' has no box"; return false; }
                        piece.Meshes.Add(mesh);
                    }
                    foreach (JObject r in n["props"] as JArray ?? new JArray())
                    {
                        var prop = new Prop
                        {
                            Prefab = (string)r["prefab"], Bake = (string)r["bake"], Collider = (string)r["collider"], At = V3(r["at"]), Euler = V3(r["euler"]),
                            Scale = F(r["scale"]), Centred = (bool)r["centred"],
                        };
                        if (string.IsNullOrEmpty(prop.Prefab) || prop.Scale <= 0f || (prop.Bake != "ignore" && prop.Bake != "notWalkable")
                            || (prop.Collider != "keep" && prop.Collider != "mesh" && prop.Collider != "none"))
                        { problem = FAIL + $"a prop of '{piece.Name}' is out of range"; return false; }
                        piece.Props.Add(prop);
                    }
                    if (piece.Meshes.Count + piece.Props.Count == 0) { problem = FAIL + $"piece '{piece.Name}' is empty"; return false; }
                    p.Pieces.Add(piece);
                }
                if (p.Pieces.Count == 0) { problem = FAIL + "no pieces"; return false; }
                parts = p;
                problem = null;
                return true;
            }
            catch (Exception e)
            {
                problem = $"wolf meadow parts file is unusable ({e.GetType().Name})";
                return false;
            }
        }

        private static float F(JToken t)
        {
            float v = (float)t;
            return float.IsNaN(v) || float.IsInfinity(v) ? throw new FormatException("not a finite number") : v;
        }

        private static Vector3 V3(JToken t) => new Vector3(F(t[0]), F(t[1]), F(t[2]));
    }
}
