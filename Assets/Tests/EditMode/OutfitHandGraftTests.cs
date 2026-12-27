using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// The outfits that wear the base hero's hands (OutfitHandGraft) keep no scrap of their own: a loose piece past the
    /// wrist follows the hand bone and hangs by the fingers when the fist closes.
    /// </summary>
    public class OutfitHandGraftTests
    {
        private const float WRIST_X = 0.72f;   // metres, rest pose: the grafted hands start here

        private static readonly string[] Outfits = { "CompanyWorker_baked", "CompanyHunter_baked", "CompanyGrunt_baked", "LeatherArmor_baked" };

        [TestCaseSource(nameof(Outfits))]
        public void Outfit_HasNoLoosePiecePastTheWrist(string outfit)
        {
            string[] found = AssetDatabase.FindAssets($"{outfit} t:Mesh");
            Assert.AreEqual(1, found.Length, outfit);
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(found[0]));
            Vector3[] at = mesh.vertices;
            var parent = new int[at.Length];
            var first = new Dictionary<Vector3, int>();
            for (int v = 0; v < at.Length; v++)
            {
                if (first.TryGetValue(at[v], out int same)) parent[v] = same;
                else { parent[v] = v; first.Add(at[v], v); }
            }
            int Find(int v)
            {
                while (parent[v] != v) v = parent[v] = parent[parent[v]];
                return v;
            }
            var used = new HashSet<int>();
            for (int s = 0; s < mesh.subMeshCount - 1; s++)   // the last submesh is the grafted hands
            {
                int[] tris = mesh.GetTriangles(s);
                for (int t = 0; t < tris.Length; t += 3)
                {
                    parent[Find(tris[t])] = Find(tris[t + 1]);
                    parent[Find(tris[t + 1])] = Find(tris[t + 2]);
                    used.Add(tris[t]); used.Add(tris[t + 1]); used.Add(tris[t + 2]);
                }
            }
            var innermost = new Dictionary<int, float>();
            foreach (int v in used)
            {
                int piece = Find(v);
                float x = Mathf.Abs(at[v].x);
                innermost[piece] = innermost.TryGetValue(piece, out float have) ? Mathf.Min(have, x) : x;
            }
            foreach (float x in innermost.Values)
                Assert.Less(x, WRIST_X, $"{outfit} has a loose piece that starts {x:F3} m out, on the hand");
        }
    }
}
