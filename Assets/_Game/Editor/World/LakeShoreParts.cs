using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The lake shore's parts file (Art/Environment/Wilds/models/lake shore/LakeShore.json, written by
    /// build_lake_shore.py, the only source of the sizes and of each piece's first pose; spec-area-1-wilds-lake-shore).
    /// A piece stands at a world x and z, turned by its yaw (and leaning by pitch and roll), either a height over the
    /// ground or at a world height; it carries meshes of the model, pack rocks and pack plants, the last two given in
    /// the piece's own frame and seated on the ground one by one. Pure but for reading the file.
    /// </summary>
    public sealed class LakeShoreParts
    {
        public const int VERSION = 1;
        public const string FILE = "Assets/_Game/Art/Environment/Wilds/models/lake shore/LakeShore.json";
        public const string MODEL = "Assets/_Game/Art/Environment/Wilds/models/lake shore/LakeShore.fbx";
        public static readonly string[] SITES = { "Stele", "FishingSpot", "Shore" };

        public struct MeshRef { public string Name, Bake, Collider; }
        public struct Rock { public string Prefab; public Vector2 Offset; public float Scale, Yaw, Sunk; public bool Collides; }
        public struct Plant { public string Prefab; public Vector2 Offset; public float Scale, Yaw, Lift; }

        public sealed class Piece
        {
            public string Site, Name;
            public Vector2 At;
            public float Yaw, Pitch, Roll, Y;
            public bool Level;   // true: Y is a world height; false: metres over the ground
            public readonly List<MeshRef> Meshes = new List<MeshRef>();
            public readonly List<Rock> Rocks = new List<Rock>();
            public readonly List<Plant> Plants = new List<Plant>();
        }

        public float Water;
        public int Triangles;
        public Vector2 RowFrom, RowToward;
        public float RowStep;
        public readonly Dictionary<string, int> MeshTriangles = new Dictionary<string, int>();
        public readonly Dictionary<string, Bounds> Boxes = new Dictionary<string, Bounds>();
        public readonly List<Piece> Pieces = new List<Piece>();

        public static bool TryLoad(string assetPath, out LakeShoreParts parts, out string problem)
        {
            parts = null;
            string full = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            if (!File.Exists(full)) { problem = assetPath; return false; }
            return TryRead(File.ReadAllText(full), out parts, out problem);
        }

        /// <summary>False with what is wrong; never throws.</summary>
        public static bool TryRead(string json, out LakeShoreParts parts, out string problem)
        {
            parts = null;
            try
            {
                JObject o = JObject.Parse(json ?? "");
                if ((int?)o["version"] != VERSION) { problem = $"lake shore parts file: version must be {VERSION}"; return false; }
                var p = new LakeShoreParts
                {
                    Water = (float)o["water"], Triangles = (int)o["total"],
                    RowFrom = V(o["row"]["from"]), RowToward = V(o["row"]["toward"]), RowStep = (float)o["row"]["step"],
                };
                foreach (JProperty t in ((JObject)o["triangles"]).Properties()) p.MeshTriangles[t.Name] = (int)t.Value;
                foreach (JProperty b in ((JObject)o["boxes"]).Properties())
                    p.Boxes[b.Name] = new Bounds(V3(b.Value["centre"]), V3(b.Value["size"]));
                var names = new HashSet<string>();
                foreach (JObject n in (JArray)o["pieces"])
                {
                    string seat = (string)n["seat"];
                    var piece = new Piece
                    {
                        Site = (string)n["site"], Name = (string)n["name"], At = new Vector2((float)n["x"], (float)n["z"]), Yaw = (float)n["yaw"],
                        Pitch = (float?)n["pitch"] ?? 0f, Roll = (float?)n["roll"] ?? 0f, Y = (float)n["y"], Level = seat == "level",
                    };
                    if (seat != "level" && seat != "ground") { problem = $"lake shore parts file: piece '{piece.Name}' seat must be ground or level"; return false; }
                    if (string.IsNullOrEmpty(piece.Name) || !SITES.Contains(piece.Site) || !names.Add(piece.Site + "/" + piece.Name))
                    { problem = $"lake shore parts file: piece '{piece.Site}/{piece.Name}' has no name, an unknown site or a name used twice"; return false; }
                    foreach (JObject m in n["meshes"] as JArray ?? new JArray())
                    {
                        var mesh = new MeshRef { Name = (string)m["name"], Bake = (string)m["bake"], Collider = (string)m["collider"] };
                        if (mesh.Name == null || !p.MeshTriangles.ContainsKey(mesh.Name)) { problem = $"lake shore parts file: piece '{piece.Name}' names a mesh the model has not"; return false; }
                        if (mesh.Bake != "ignore" && mesh.Bake != "notWalkable" && mesh.Bake != "walk") { problem = $"lake shore parts file: mesh '{mesh.Name}' bake must be walk, notWalkable or ignore"; return false; }
                        if (mesh.Collider != "none" && mesh.Collider != "mesh" && mesh.Collider != "box") { problem = $"lake shore parts file: mesh '{mesh.Name}' collider must be none, mesh or box"; return false; }
                        if (mesh.Collider == "box" && !p.Boxes.ContainsKey(mesh.Name)) { problem = $"lake shore parts file: mesh '{mesh.Name}' has no box"; return false; }
                        piece.Meshes.Add(mesh);
                    }
                    foreach (JObject r in n["rocks"] as JArray ?? new JArray())
                    {
                        var rock = new Rock
                        {
                            Prefab = (string)r["prefab"], Offset = new Vector2((float)r["dx"], (float)r["dz"]), Scale = (float)r["scale"],
                            Yaw = (float)r["yaw"], Sunk = (float)r["sunk"], Collides = (bool)r["collides"],
                        };
                        if (string.IsNullOrEmpty(rock.Prefab) || rock.Scale <= 0f || rock.Sunk < 0f || rock.Sunk > 0.9f) { problem = $"lake shore parts file: a rock of '{piece.Name}' is out of range"; return false; }
                        piece.Rocks.Add(rock);
                    }
                    foreach (JObject g in n["plants"] as JArray ?? new JArray())
                    {
                        var plant = new Plant
                        {
                            Prefab = (string)g["prefab"], Offset = new Vector2((float)g["dx"], (float)g["dz"]), Scale = (float)g["scale"],
                            Yaw = (float)g["yaw"], Lift = (float)g["lift"],
                        };
                        if (string.IsNullOrEmpty(plant.Prefab) || plant.Scale <= 0f) { problem = $"lake shore parts file: a plant of '{piece.Name}' is out of range"; return false; }
                        piece.Plants.Add(plant);
                    }
                    if (piece.Meshes.Count + piece.Rocks.Count + piece.Plants.Count == 0) { problem = $"lake shore parts file: piece '{piece.Name}' is empty"; return false; }
                    p.Pieces.Add(piece);
                }
                if (p.Pieces.Count == 0) { problem = "lake shore parts file: no pieces"; return false; }
                parts = p;
                problem = null;
                return true;
            }
            catch (Exception e)
            {
                problem = $"lake shore parts file is unusable ({e.GetType().Name})";
                return false;
            }
        }

        private static Vector2 V(JToken t) => new Vector2((float)t[0], (float)t[1]);
        private static Vector3 V3(JToken t) => new Vector3((float)t[0], (float)t[1], (float)t[2]);
    }
}
