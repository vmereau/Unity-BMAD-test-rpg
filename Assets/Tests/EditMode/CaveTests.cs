using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Editor.World;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// The spider cave's parts file as <c>build_cave_shell.py</c> writes it (spec-area-1-spider-cave): the reader, the
    /// model beside it, and the sizes the walk depends on. These check the layout the script builds, not a piece
    /// moved by hand in the scene.
    /// </summary>
    public class CaveTests
    {
        private const float JUMP = 1.27f;        // PlayerConfig.jumpForce 5: 5 * 5 / (2 * 9.81)
        private const float HEADROOM = 1.95f;    // Editor/World/CLAUDE.md -> NavMesh bake
        private const int BUDGET = 150000;       // the spec's triangle budget for the whole cave
        private const string SHELL = "Shell";    // names Area1Wilds keys on (internal there)

        private static CaveParts Parts(out Area1WildsRules.Cave cave)
        {
            Assert.IsTrue(Area1WildsRules.TryLoad(out Area1WildsRules rules, out string problem, null), problem);
            cave = rules.TheCave;
            Assert.IsNotNull(cave?.PartsFile, "wilds.json names the cave's parts file");
            Assert.IsTrue(File.Exists(cave.PartsFile), $"{cave.PartsFile} exists (run build_cave_shell.py)");
            Assert.IsTrue(CaveParts.TryRead(File.ReadAllText(cave.PartsFile), out CaveParts parts, out problem), problem);
            return parts;
        }

        [Test]
        public void PartsFile_ReadsAndNamesTheModel()
        {
            CaveParts parts = Parts(out Area1WildsRules.Cave cave);
            Assert.AreEqual(cave.ShellFbx, parts.Fbx, "the parts file was written beside the model wilds.json names");
            foreach (string name in new[] { SHELL, "CutFace_Slot", "CutFace_Door", "Corridor", "Room", "Stalactites", "Webs" })
                Assert.IsTrue(parts.Has(name), $"piece '{name}'");
            Assert.IsTrue(parts.HasPrefix("Mouth_"), "the mouth's boulders");
            Assert.GreaterOrEqual(parts.Pieces.Count(p => p.Name.StartsWith("Fallen_")), 6, "the collapse field is several pieces, each its own object");
        }

        [Test]
        public void Model_HoldsEveryMeshThePartsFileNames_AndTheCountsAgree()
        {
            CaveParts parts = Parts(out _);
            Dictionary<string, Mesh> meshes = AssetDatabase.LoadAllAssetsAtPath(parts.Fbx).OfType<Mesh>().ToDictionary(m => m.name);
            int total = 0;
            foreach (CaveParts.MeshPart part in parts.Pieces.SelectMany(p => p.Meshes))
            {
                Assert.IsTrue(meshes.TryGetValue(part.Mesh, out Mesh mesh), $"mesh '{part.Mesh}' in {parts.Fbx}");
                // the importer drops the zero-area triangles of the cut stone's joints, so the model may hold fewer
                Assert.That(mesh.triangles.Length / 3, Is.InRange(part.Triangles * 0.8f, (float)part.Triangles),
                    $"triangles of '{part.Mesh}' (model and parts file a run apart?)");
                Assert.AreEqual(part.Materials.Length, mesh.subMeshCount, $"material slots of '{part.Mesh}'");
                total += part.Triangles;
            }
            Assert.AreEqual(parts.Triangles, total);
            Assert.LessOrEqual(total, BUDGET);
        }

        [Test]
        public void Pieces_CarryTheirOwnMeshesAndColliders()
        {
            CaveParts parts = Parts(out Area1WildsRules.Cave cave);
            foreach (CaveParts.Piece piece in parts.Pieces)
            {
                bool solid = piece.Boxes.Length > 0 || piece.Meshes.Any(m => m.Collider != CaveParts.COLLIDER_NONE);
                bool looksOnly = piece.Name == "Stalactites" || piece.Name == "Webs";
                Assert.AreEqual(!looksOnly, solid, $"piece '{piece.Name}' collides unless it is looks only");
                if (piece.Name.StartsWith("Fallen_") || piece.Name.StartsWith("Rib_") || piece.Name.StartsWith("Boulder_"))
                    Assert.IsTrue(piece.Meshes.All(m => m.Bake == CaveParts.BAKE_NOT_WALKABLE), $"'{piece.Name}' is cut out of the NavMesh");
            }
            CaveParts.Piece shell = parts.Pieces.First(p => p.Name == SHELL);
            Assert.AreEqual(new Vector3(cave.Tunnel[0].x, 0f, cave.Tunnel[0].y), shell.Position, "the shell's frame is the mouth's x and z");
            Assert.IsTrue(shell.Meshes.Any(m => m.Mesh == "Shell" && m.Collider == CaveParts.COLLIDER_MESH && m.Bake == CaveParts.BAKE_WALK));
            Assert.IsTrue(shell.Meshes.Any(m => m.Mesh == "Water" && m.Collider == CaveParts.COLLIDER_NONE && m.Bake == CaveParts.BAKE_IGNORE));
        }

        [Test]
        public void Door_Room_AndGallery_LeaveRoomToWalk()
        {
            CaveParts parts = Parts(out Area1WildsRules.Cave cave);
            Assert.GreaterOrEqual(parts.DoorHeight, 2.1f, "doorway height");
            Assert.GreaterOrEqual(parts.DoorX.y - parts.DoorX.x, 1f, "doorway width");
            Assert.GreaterOrEqual(parts.RoomHeight, HEADROOM);
            float[] room = parts.RoomInside, breach = parts.Breach;
            Assert.IsTrue(breach[0] >= room[0] && breach[1] <= room[1] && breach[2] >= room[2] && breach[3] <= room[3], "the breach is in the room's floor");
            Assert.GreaterOrEqual(breach[1] - breach[0], 1f);
            Assert.GreaterOrEqual(breach[3] - breach[2], 1f);
            CaveParts.Piece roomPiece = parts.Pieces.First(p => p.Name == "Room");
            float under = roomPiece.Boxes.Min(b => roomPiece.Position.y + b.center.y - b.size.y * 0.5f);
            Assert.GreaterOrEqual(under - cave.Chamber.Floor, HEADROOM, "the pool gallery passes under the room's floor");
            Assert.IsTrue(parts.Anchors.ContainsKey("find") && parts.Anchors.ContainsKey("stub") && parts.Anchors.ContainsKey("ledge_edge"));
        }

        [Test]
        public void Stub_IsReachedFromTheLedgeOnly()
        {
            CaveParts parts = Parts(out Area1WildsRules.Cave cave);
            Assert.Less(parts.DoorFloor, cave.Ledge.Floor, "the stub lies below the ledge: the jump goes down");
            Assert.Greater(parts.DoorFloor - cave.Chamber.Floor, JUMP + 0.5f, "no jump from the chamber floor reaches the stub");
            Assert.Greater(parts.DoorFloor - parts.RubbleTop, JUMP + 0.3f, "nor one from the highest fallen piece");
            foreach (CaveParts.Piece piece in parts.Pieces.Where(p => p.Name.StartsWith("Fallen_")))
                Assert.Less(piece.Position.y, parts.RubbleTop, $"'{piece.Name}' lies on the floor");
        }

        [Test]
        public void TryRead_RefusesBrokenFiles_WithoutThrowing()
        {
            Parts(out Area1WildsRules.Cave cave);
            string text = File.ReadAllText(cave.PartsFile);
            JObject Good() => JObject.Parse(text);
            var broken = new List<(string why, string json)> { ("empty", ""), ("not json", "{"), ("no fields", "{}") };
            JObject f = Good();
            f["version"] = 99;
            broken.Add(("version", f.ToString()));
            f = Good();
            ((JArray)f["pieces"]).Clear();
            broken.Add(("no pieces", f.ToString()));
            f = Good();
            f["pieces"][0]["meshes"] = new JArray();
            broken.Add(("piece without a mesh", f.ToString()));
            f = Good();
            f["pieces"][1]["name"] = f["pieces"][0]["name"];
            broken.Add(("two pieces of one name", f.ToString()));
            f = Good();
            f["pieces"][0]["meshes"][0]["bake"] = "maybe";
            broken.Add(("bake", f.ToString()));
            f = Good();
            f["pieces"][0]["position"] = new JArray(1, 2);
            broken.Add(("position", f.ToString()));
            f = Good();
            f["room"]["inside"] = "wide";
            broken.Add(("room", f.ToString()));
            foreach ((string why, string json) in broken)
            {
                Assert.IsFalse(CaveParts.TryRead(json, out CaveParts parts, out string problem), why);
                Assert.IsNull(parts, why);
                Assert.IsNotEmpty(problem, why);
            }
        }
    }
}
