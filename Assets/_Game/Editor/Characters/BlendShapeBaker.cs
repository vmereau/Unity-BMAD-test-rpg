using System.Collections.Generic;
using UnityEngine;

namespace Game.Editor.Characters
{
    /// <summary>
    /// Carries blend shapes from one mesh to another (spec-npc-talking-head-prototype). Positions go through the bake
    /// transform; normals are computed here, on the baked mesh, because Unity's own calculation is unreliable at the tiny
    /// scale these FBX files are stored in. Tangent changes are left out (not visible on a face).
    /// </summary>
    public static class BlendShapeBaker
    {
        /// <summary>Below this a vertex counts as not moved (metres).</summary>
        private const float MoveEpsilon = 1e-6f;

        /// <summary>Adds every shape of <paramref name="src"/> to <paramref name="dst"/> (same vertex order), transformed by <paramref name="m"/>.</summary>
        public static void Transfer(Mesh src, Mesh dst, Matrix4x4 m)
        {
            if (src.blendShapeCount == 0) return;
            var vertices = dst.vertices;
            var triangles = dst.triangles;
            var groups = GroupByPosition(vertices, out int groupCount);
            var rest = SmoothNormals(vertices, triangles, groups, groupCount);
            var deltas = new Vector3[vertices.Length];
            var moved = new Vector3[vertices.Length];
            var normals = new Vector3[vertices.Length];
            for (int shape = 0; shape < src.blendShapeCount; shape++)
            {
                for (int frame = 0; frame < src.GetBlendShapeFrameCount(shape); frame++)
                {
                    src.GetBlendShapeFrameVertices(shape, frame, deltas, null, null);
                    for (int i = 0; i < deltas.Length; i++)
                    {
                        deltas[i] = m.MultiplyVector(deltas[i]);
                        if (deltas[i].sqrMagnitude < MoveEpsilon * MoveEpsilon) deltas[i] = Vector3.zero;
                        moved[i] = vertices[i] + deltas[i];
                    }
                    var posed = SmoothNormals(moved, triangles, groups, groupCount);
                    for (int i = 0; i < normals.Length; i++) normals[i] = posed[i] - rest[i];
                    dst.AddBlendShapeFrame(src.GetBlendShapeName(shape), src.GetBlendShapeFrameWeight(shape, frame), deltas, normals, null);
                }
            }
        }

        /// <summary>One frame of one shape, taken off a mesh whose vertices are about to change.</summary>
        public class Frame
        {
            public string Name;
            public float Weight;
            public Vector3[] Deltas, Normals, Tangents;
        }

        /// <summary>Copies every shape as it is (same vertices on both sides).</summary>
        public static void Copy(Mesh src, Mesh dst) => Attach(dst, Read(src), null);

        /// <summary>Takes every shape off <paramref name="mesh"/>, so vertices can be added to it.</summary>
        public static List<Frame> Detach(Mesh mesh)
        {
            var frames = Read(mesh);
            mesh.ClearBlendShapes();
            return frames;
        }

        /// <summary>Puts shapes back. <paramref name="copiedFrom"/>: for each vertex added since, the vertex it copies.</summary>
        public static void Attach(Mesh mesh, List<Frame> frames, List<int> copiedFrom)
        {
            foreach (var frame in frames)
                mesh.AddBlendShapeFrame(frame.Name, frame.Weight, Extend(frame.Deltas, copiedFrom),
                    Extend(frame.Normals, copiedFrom), Extend(frame.Tangents, copiedFrom));
        }

        private static List<Frame> Read(Mesh mesh)
        {
            var frames = new List<Frame>();
            for (int shape = 0; shape < mesh.blendShapeCount; shape++)
                for (int index = 0; index < mesh.GetBlendShapeFrameCount(shape); index++)
                {
                    var frame = new Frame
                    {
                        Name = mesh.GetBlendShapeName(shape), Weight = mesh.GetBlendShapeFrameWeight(shape, index),
                        Deltas = new Vector3[mesh.vertexCount], Normals = new Vector3[mesh.vertexCount], Tangents = new Vector3[mesh.vertexCount]
                    };
                    mesh.GetBlendShapeFrameVertices(shape, index, frame.Deltas, frame.Normals, frame.Tangents);
                    frames.Add(frame);
                }
            return frames;
        }

        private static Vector3[] Extend(Vector3[] values, List<int> copiedFrom)
        {
            if (copiedFrom == null || copiedFrom.Count == 0) return values;
            var all = new Vector3[values.Length + copiedFrom.Count];
            values.CopyTo(all, 0);
            for (int i = 0; i < copiedFrom.Count; i++) all[values.Length + i] = values[copiedFrom[i]];
            return all;
        }

        /// <summary>
        /// Names the shapes that move, or re-light, a vertex at or below <paramref name="height"/>: the neck ring shares
        /// its vertices with the body, so a shape there would open the join. Empty = safe.
        /// </summary>
        public static List<string> ShapesBelow(Mesh mesh, float height)
        {
            var found = new List<string>();
            var vertices = mesh.vertices;
            var deltas = new Vector3[vertices.Length];
            var normals = new Vector3[vertices.Length];
            for (int shape = 0; shape < mesh.blendShapeCount; shape++)
                for (int frame = 0; frame < mesh.GetBlendShapeFrameCount(shape); frame++)
                {
                    mesh.GetBlendShapeFrameVertices(shape, frame, deltas, normals, null);
                    bool touches = false;
                    for (int i = 0; i < vertices.Length && !touches; i++)
                        touches = vertices[i].y <= height && (deltas[i] != Vector3.zero || normals[i].sqrMagnitude > 1e-6f);
                    string name = mesh.GetBlendShapeName(shape);
                    if (touches && !found.Contains(name)) found.Add(name);
                }
            return found;
        }

        // Vertices split by UV seams share a position: they must share a normal, or the seams show when a shape plays.
        private static int[] GroupByPosition(Vector3[] vertices, out int count)
        {
            var ids = new Dictionary<Vector3Int, int>();
            var groups = new int[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                var key = Vector3Int.RoundToInt(vertices[i] * 1e6f);
                if (!ids.TryGetValue(key, out int id))
                {
                    id = ids.Count;
                    ids.Add(key, id);
                }
                groups[i] = id;
            }
            count = ids.Count;
            return groups;
        }

        private static Vector3[] SmoothNormals(Vector3[] vertices, int[] triangles, int[] groups, int groupCount)
        {
            var sums = new Vector3[groupCount];
            for (int t = 0; t < triangles.Length; t += 3)
            {
                int a = triangles[t], b = triangles[t + 1], c = triangles[t + 2];
                // In millimetres: the cross product of millimetre-size triangles in metres is close to float noise.
                var n = Vector3.Cross((vertices[b] - vertices[a]) * 1000f, (vertices[c] - vertices[a]) * 1000f);
                sums[groups[a]] += n;
                sums[groups[b]] += n;
                sums[groups[c]] += n;
            }
            var normals = new Vector3[vertices.Length];
            for (int i = 0; i < normals.Length; i++)
            {
                var sum = sums[groups[i]];
                float length = sum.magnitude;
                normals[i] = length > 1e-12f ? sum / length : Vector3.zero;
            }
            return normals;
        }
    }
}
