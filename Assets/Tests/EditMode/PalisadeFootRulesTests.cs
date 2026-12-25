using System;
using System.IO;
using System.Linq;
using Game.Editor.World;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Rules = Game.Editor.World.PalisadeFootRules;

namespace Tests.EditMode
{
    /// <summary>
    /// The camp palisades' feet (Tools/World/Build Area 1 Palisade Foot): the data file, the spoil against the logs, the skin
    /// over a steep bank, heaps and holes, on made-up ground.
    /// </summary>
    public class PalisadeFootRulesTests
    {
        private static string RealJson() => File.ReadAllText(Rules.FILE);

        private static Rules.Data RealData()
        {
            Assert.IsTrue(Rules.TryParse(RealJson(), out Rules.Data data, out string problem), problem);
            return data;
        }

        /// <summary>A straight wall along x from 0 to 12, its cared-for side toward +z.</summary>
        private static Rules.Wall Straight() => new Rules.Wall(new[] { Vector2.zero, new Vector2(12f, 0f) }, new[] { Vector2.up });

        private static Rules.Style Style() => new Rules.Style { Id = "t", Crest = 0.4f, Width = 1.6f, Gaps = 0.1f, Stones = 2f, Clods = 2f, Pebbles = 0.3f };

        private static readonly Func<Vector2, float> Level = _ => 2f;
        private static readonly Func<float, float, float> Open = (_, __) => 1f;

        /// <summary>A shelf at 4 m by the wall, dropping to 0 like the live terrain does: in one-metre blades.</summary>
        private static float Blades(Vector2 p) => Mathf.Lerp(4f, 0f, Mathf.InverseLerp(0.8f, 2f, p.y - 0.35f * Mathf.PingPong(p.x, 1f)));

        private static Rules.Bank Bank() => new Rules.Bank { Id = "b", Line = "l", Camp = true, Reach = 4.5f, Rock = 0.4f, Scree = 1f };

        [Test]
        public void RealFile_Parses_AndEveryKitPieceExists()
        {
            Rules.Data data = RealData();
            Assert.Greater(data.Runs.Length, 0);
            Assert.Greater(data.Banks.Length, 0);
            foreach (string path in data.Kit.Values) Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>(path.Split('#')[0]), path);
        }

        [Test]
        public void MalformedFile_IsRefused_WithoutAThrow()
        {
            foreach ((string what, Action<JObject> change) in new (string, Action<JObject>)[]
            {
                ("another version", r => r["version"] = 99), ("no styles", r => r.Remove("styles")), ("an unknown style", r => r["runs"][0]["style"] = "none"),
                ("a side that is no side", r => r["runs"][0]["side"] = "left"), ("one id twice", r => r["runs"][1]["id"] = r["runs"][0]["id"]),
                ("panels backwards", r => r["banks"][0]["panels"] = new JArray(9, 3)), ("a bank reaching too far", r => r["banks"][0]["reach"] = 40f),
                ("a heap of 3 m", r => r["heaps"][0]["height"] = 3f), ("a prop of an unknown kit piece", r => r["props"][0]["kit"] = "crane"),
                ("a point of one number", r => r["props"][0]["at"] = new JArray(1f)),
            })
            {
                JObject root = JObject.Parse(RealJson());
                change(root);
                Assert.IsFalse(Rules.TryParse(root.ToString(), out Rules.Data data, out string problem), what);
                Assert.IsNull(data, what);
                Assert.IsFalse(string.IsNullOrEmpty(problem), what);
            }
            Assert.IsFalse(Rules.TryParse("{", out _, out _));
        }

        [Test]
        public void Spoil_StaysLow_CloseToTheLogs_AndSinksItsEdges()
        {
            Rules.Style style = Style();
            for (float s = 0f; s < 60f; s += 0.37f)
            {
                for (float d = 0f; d < 3f; d += 0.2f)
                {
                    float rise = Rules.Rise(style, 3f, s, d);
                    Assert.That(rise, Is.InRange(-Rules.SINK - 1e-4f, 0.8f), $"at {s}, {d}");
                }
                Assert.LessOrEqual(Rules.Rise(style, 3f, s, 2.6f), 0f, "the spoil ends under the ground");
            }
        }

        [Test]
        public void Spoil_IsTheSameEveryRun_AndLeavesBlockedGroundAlone()
        {
            FootDraft Draft(Func<float, float, float> clear)
            {
                var draft = new FootDraft();
                Rules.AddSpoil(draft, Straight(), Style(), 3f, 0f, 12f, Level, clear);
                Rules.AddPacking(draft, Straight(), Style(), 3f, 0f, 12f, 5, Level, clear);
                return draft;
            }
            FootDraft a = Draft(Open), b = Draft(Open);
            Assert.Greater(a.TriangleCount, 100);
            CollectionAssert.AreEqual(a.Vertices, b.Vertices);
            CollectionAssert.AreEqual(a.Triangles, b.Triangles);
            FootDraft none = Draft((_, __) => 0f);
            Assert.IsTrue(none.Triangles.All(i => none.Vertices[i].y <= 2f), "nothing shows where something stands");
        }

        [Test]
        public void Bank_CoversTheTerrainsBlades()
        {
            var draft = new FootDraft();
            Assert.Greater(Rules.AddBank(draft, Straight(), Bank(), 0.7f, 0f, 12f, Blades), 0);
            Assert.IsTrue(draft.Vertices.All(v => !float.IsNaN(v.x + v.y + v.z)));
            // Away from its ends, a level look at the wall meets the skin before the ground.
            GameObject go = Collider(draft);
            try
            {
                for (float x = 1.5f; x < 10.5f; x += 0.23f)
                    for (float y = 0.5f; y < 3.6f; y += 0.31f)
                    {
                        float ground = 5f;
                        while (ground > 0f && Blades(new Vector2(x, ground)) < y) ground -= 0.02f;
                        Assert.IsTrue(go.GetComponent<MeshCollider>().Raycast(new Ray(new Vector3(x, y, 6f), Vector3.back), out RaycastHit hit, 6f), $"no skin at {x}, {y}");
                        Assert.Greater(hit.point.z, ground, $"the ground shows through at {x}, {y}");
                    }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go.GetComponent<MeshCollider>().sharedMesh);
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Bank_KeepsBehindWhatStandsThere_AndALowOneIsLeft()
        {
            var free = new FootDraft();
            var held = new FootDraft();
            Rules.AddBank(free, Straight(), Bank(), 0.7f, 0f, 12f, Blades);
            Rules.AddBank(held, Straight(), Bank(), 0.7f, 0f, 12f, Blades, (s, y) => 1.5f);
            float Farthest(FootDraft draft) => draft.Vertices.Where(v => v.y > 2f && v.y < 3f).Max(v => v.z);   // the blades reach 1.75 m there
            Assert.Greater(Farthest(free), 2f, "the test's bank must stand out past the limit on its own");
            Assert.That(Farthest(held), Is.InRange(1.7f, 1.95f), "back to the ground, and no farther");
            Assert.AreEqual(0, Rules.AddBank(new FootDraft(), Straight(), Bank(), 0.7f, 0f, 12f, p => Blades(p) * 0.15f));
        }

        [Test]
        public void Heap_StandsAsHighAsAsked_AndAHoleIsARing()
        {
            var heap = new FootDraft();
            Rules.AddHeap(heap, new Rules.Heap { Id = "h", At = new Vector2(3f, 4f), Radius = 1f, Height = 0.5f }, 9, Level);
            Assert.That(heap.Vertices.Max(v => v.y), Is.InRange(2.25f, 2.95f));
            Assert.IsTrue(heap.Vertices.All(v => Vector2.Distance(new Vector2(v.x, v.z), new Vector2(3f, 4f)) < 2.2f));
            var hole = new FootDraft();
            Rules.AddHeap(hole, new Rules.Heap { Id = "h", At = new Vector2(3f, 4f), Radius = 1f, Height = 0.3f, Hole = true }, 9, Level);
            float Highest(float from, float to) => hole.Vertices.Where(v => { float d = Vector2.Distance(new Vector2(v.x, v.z), new Vector2(3f, 4f)); return d >= from && d < to; }).Max(v => v.y);
            Assert.Greater(Highest(0.3f, 0.8f), Highest(0f, 0.12f) + 0.1f, "the rim stands over the middle");
        }

        private static Rules.Bank PathBank(float cut = 0f, float rim = 0f, params Vector2[] points) => new Rules.Bank
        {
            Id = "p", Left = true, Reach = 4.5f, Rock = 0.8f, Relief = 1f, Lean = 0.3f, Overhang = 0.6f,
            Path = (points.Length > 0 ? points : new[] { Vector2.zero, new Vector2(12f, 0f) }).Select(p => new Rules.Crest { At = p, Reach = 4.5f, Rim = rim, Cut = cut }).ToArray(),
        };

        [Test]
        public void MalformedPath_IsRefused_WithoutAThrow()
        {
            int at = Array.FindIndex(RealData().Banks, b => b.Path != null), open = Array.FindIndex(RealData().Banks, b => b.Openings.Length > 0);
            Assert.GreaterOrEqual(at, 0);
            Assert.GreaterOrEqual(open, 0);
            foreach ((string what, Action<JObject> change) in new (string, Action<JObject>)[]
            {
                ("one point", r => r["banks"][at]["path"] = new JArray(r["banks"][at]["path"][0])), ("no side", r => ((JObject)r["banks"][at]).Remove("side")),
                ("a palisade's side", r => r["banks"][at]["side"] = "camp"), ("a line too", r => r["banks"][at]["line"] = "outer-fence-3"),
                ("a cut of 3", r => r["banks"][at]["path"][0]["cut"] = 3f), ("a rim of 9 m", r => r["banks"][at]["path"][0]["rim"] = 9f),
                ("a point twice", r => r["banks"][at]["path"][1]["at"] = r["banks"][at]["path"][0]["at"].DeepClone()), ("no lean", r => r["banks"][at]["lean"] = 0f),
                ("another bank's id", r => r["banks"][at]["id"] = r["banks"][0]["id"]), ("an opening upside down", r => r["banks"][open]["openings"][0]["heights"] = new JArray(3f, 1f)),
            })
            {
                JObject root = JObject.Parse(RealJson());
                change(root);
                Assert.IsFalse(Rules.TryParse(root.ToString(), out _, out string problem), what);
                Assert.IsFalse(string.IsNullOrEmpty(problem), what);
            }
        }

        [Test]
        public void Path_CarriesItsNumbersOn_AndRoundsItsCorners()
        {
            Rules.Bank bank = RealData().Banks.First(b => b.Path != null);
            Assert.IsTrue(bank.Path.All(p => p.Reach >= 1f));
            Assert.IsTrue(bank.Path.Any(p => p.Cut >= 0.9f), "the arena's side is quarried");
            Assert.IsTrue(bank.Path.Any(p => p.Cut == 0f && p.Rim > 0.3f), "the garden's outside is rough, with a rim");
            Rules.Wall wall = Rules.Wall.Along(PathBank(0f, 0f, Vector2.zero, new Vector2(6f, 0f), new Vector2(6f, 6f)).Path, true);
            Assert.That(wall.Length, Is.InRange(10f, 12f));
            for (float s = 0f; s < wall.Length - 0.1f; s += 0.1f)
                Assert.Less(Vector2.Angle(wall.Normal(s), wall.Normal(s + 0.1f)), 15f, $"the face turns at once at {s}");
        }

        [Test]
        public void PathBank_CoversTheGround_StandsSteep_AndRaisesItsRim()
        {
            // A long gentle slope: too gentle for a rock face, so the face is brought out over it.
            Func<Vector2, float> slope = p => Mathf.Lerp(4f, 0f, Mathf.InverseLerp(0.6f, 4f, p.y));
            var draft = new FootDraft();
            Rules.Bank bank = PathBank(0.5f, 0.8f);
            Assert.Greater(Rules.AddBank(draft, Rules.Wall.Along(bank.Path, true), bank, 0.7f, 0f, 12f, slope), 0);
            Assert.AreEqual(draft.Vertices.Count, draft.Dressed.Count);
            Assert.IsTrue(draft.Dressed.Any(d => d > 0.4f));
            Assert.Greater(draft.Vertices.Max(v => v.y), 4.25f, "a rim stands over the ground");
            GameObject go = Collider(draft);
            try
            {
                var skin = go.GetComponent<MeshCollider>();
                for (float x = 1.5f; x < 10.5f; x += 0.31f)
                {
                    float At(float y)
                    {
                        Assert.IsTrue(skin.Raycast(new Ray(new Vector3(x, y, 9f), Vector3.back), out RaycastHit hit, 9f), $"no skin at {x}, {y}");
                        Assert.Greater(hit.point.z, 0.6f + (4f - y) / 4f * 3.4f - 0.05f, $"the ground shows through at {x}, {y}");
                        return hit.point.z;
                    }
                    Assert.Less(At(0.6f) - At(3.4f), 2.4f, $"the face at {x} is a slope to walk up");
                    for (float z = 0.3f; z < 2f; z += 0.2f)      // from above, no gap between the rim and the face
                        Assert.IsTrue(skin.Raycast(new Ray(new Vector3(x, 8f, z), Vector3.down), out _, 9f), $"a gap in the rim at {x}, {z}");
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go.GetComponent<MeshCollider>().sharedMesh);
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Bank_LeavesItsOpeningsOpen()
        {
            Rules.Bank bank = Bank();
            bank.Openings = new[] { new Rules.Opening { At = new Vector2(6f, 1f), Width = 2f, Low = -1f, High = 2f } };
            var draft = new FootDraft();
            Rules.AddBank(draft, Straight(), bank, 0.7f, 0f, 12f, Blades);
            Assert.IsFalse(draft.Vertices.Any(v => Mathf.Abs(v.x - 6f) < 0.7f && v.y > 0.1f && v.y < 1.8f && v.z > 0.5f), "something stands in the mouth");
            Assert.IsTrue(draft.Vertices.Any(v => Mathf.Abs(v.x - 6f) < 0.7f && v.y > 2.4f && v.y < 3.5f && v.z > 1f), "the bank goes on over it");
        }

        private static GameObject Collider(FootDraft draft)
        {
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(draft.Vertices);
            mesh.SetTriangles(draft.Triangles, 0);
            var go = new GameObject("skin");
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            Physics.SyncTransforms();
            return go;
        }
    }
}
