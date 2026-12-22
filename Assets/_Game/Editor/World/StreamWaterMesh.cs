using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The water of a walkable stream as one ribbon mesh for the <c>Game/StreamWater</c> shader, and its pebble bed as a
    /// strip draped over the ground for <c>Game/StreamBed</c> (spec-area-1-wilds-stream). Pure: no scene, no assets.
    /// Water contract: uv.x = metres across (0 on the centre line), uv.y = metres along the flow, tangent = the flow's
    /// direction, colour r = white water, g = froth (foam drifting below a cascade), b = room for the shader's ledges to lift
    /// the surface (0 at the ribbon's edges and under the banks), a = opacity. Bed contract: uv = world x and z in metres, colour a = cover
    /// (0 at the strip's edge), r = wet (1 at and under the waterline).
    /// </summary>
    public static class StreamWaterMesh
    {
        /// <summary>One cross-section of the ribbon, square to the flow.</summary>
        public struct Section
        {
            public Vector3 Centre;      // on the water's surface
            public Vector2 Flow;        // unit, downstream, on the ground plane
            public float Along;         // metres from the stream's first point
            public float Left, Right;   // metres from the centre to each edge (left of the flow, right of it)
            public float White;         // 0 calm .. 1 cascade
            public float Froth;         // foam left on the water: 1 on a cascade, thinning out below it
            public float Alpha;         // 0 at a faded end .. 1
        }

        public const float STEP = 1f;                // metres between sections (a cascade has CASCADE_ROWS in each)
        public const int COLUMNS = 6;                // quads across
        private const float SLOPE_CALM = 0.06f;      // surface drop per metre under which the water is calm
        private const float SLOPE_WHITE = 0.3f;      // ... and at which it is all white
        private const float RUN_WHITE = 0.12f;      // a run to step over glints on its steps, it never foams
        private const float CASCADE = 0.25f;         // whiter than this the water breaks into ledges (Game/StreamWater starts there too)
        private const float CASCADE_FULL = 0.7f;     // ... and stands at full height on them from here
        private const int CASCADE_ROWS = 4;          // sections per STEP on a cascade: the ledges need them
        private const float FROTH_RUN = 7f;          // metres a cascade's foam drifts before it is gone
        private const float LEDGE_EDGE = 1f;         // metres from the waterline over which the ledges rise
        private const float EDGE_PAST_BANK = 0.35f;  // the ribbon ends this far inside the bank, under the ground
        private const float EDGE_STEP = 0.25f;
        private const float FADE = 3f;               // metres over which an end fades out
        public const int BED_COLUMNS = 12;           // quads across the bed strip
        public const float BED_LIFT = 0.03f;         // the strip lies this far over the ground (as the camp's ground marks)
        private const float BED_OVER = 0.3f;         // the pebbles climb the bank to this height over the water ...
        private const float BED_PAST = 0.5f;         // ... and this much further out
        private const float BED_EDGE = 1.2f;         // metres over which the strip's cover fades at each side
        private const float WET_OVER = 0.22f;        // ground this far over the water is dry

        /// <summary>
        /// Sections every <see cref="STEP"/> metres (closer on a cascade, for its ledges) between two distances along the stream, the line's corners rounded.
        /// Each edge stops just inside the bank: the first ground higher than the surface, found by <paramref name="ground"/>
        /// (world y at a point), at most <paramref name="maxHalf"/> metres out. <paramref name="fadeStart"/> /
        /// <paramref name="fadeEnd"/> fade that end out (the lake, a test reach's cut ends).
        /// </summary>
        public static List<Section> Sections(Area1WildsRules.Stream st, float from, float to, float maxHalf,
            Func<Vector2, float> ground, bool fadeStart, bool fadeEnd) =>
            Sections(st, from, to, maxHalf, ground, fadeStart, fadeEnd, 0.02f, EDGE_PAST_BANK, CASCADE_ROWS);

        private static List<Section> Sections(Area1WildsRules.Stream st, float from, float to, float maxHalf,
            Func<Vector2, float> ground, bool fadeStart, bool fadeEnd, float over, float pastBank, int cascadeRows)
        {
            var sections = new List<Section>();
            if (st == null || st.Line == null || st.Line.Length < 2 || to - from < STEP || maxHalf <= 0f || ground == null) return sections;
            Vector2[] line = Rounded(st.Line);
            float total = 0f;
            for (int i = 1; i < line.Length; i++) total += Vector2.Distance(line[i - 1], line[i]);
            float origTotal = 0f;
            for (int i = 1; i < st.Line.Length; i++) origTotal += Vector2.Distance(st.Line[i - 1], st.Line[i]);
            if (total <= 0f || origTotal <= 0f) return sections;

            int count = Mathf.Max(2, Mathf.CeilToInt((to - from) / STEP) + 1);
            float froth = 0f, before = from;
            void Add(Section s)
            {
                // Foam is made on the cascade and carried down from it, never up.
                froth = Mathf.Max(froth - (s.Along - before) / FROTH_RUN, Mathf.InverseLerp(CASCADE, CASCADE_FULL, s.White));
                before = s.Along;
                s.Froth = Mathf.Max(0f, froth);
                sections.Add(s);
            }
            for (int k = 0; k < count; k++)
            {
                float along = Mathf.Lerp(from, to, k / (float)(count - 1));
                Section s = SectionAt(along);
                if (k > 0)
                {
                    Section last = sections[sections.Count - 1];
                    if (Mathf.Max(last.White, s.White) > CASCADE)
                        for (int i = 1; i < cascadeRows; i++) Add(SectionAt(Mathf.Lerp(last.Along, along, i / (float)cascadeRows)));
                }
                Add(s);
            }
            return sections;

            Section SectionAt(float along)
            {
                // The rounded line is a little shorter than the stream's own: walk it by share, read heights by the nearest point.
                Vector2 p = PointAt(line, along / origTotal * total, out Vector2 flow);
                st.Distance(p, out float onLine, out _);
                float y = st.SurfaceAt(onLine);
                float drop = (st.SurfaceAt(Mathf.Max(0f, onLine - 1f)) - st.SurfaceAt(Mathf.Min(origTotal, onLine + 1f))) / 2f;
                Vector2 side = new Vector2(-flow.y, flow.x);   // left of the flow
                var s = new Section
                {
                    Centre = new Vector3(p.x, y, p.y), Flow = flow, Along = along,
                    Left = Reach(p, side, y + over, maxHalf, pastBank, ground), Right = Reach(p, -side, y + over, maxHalf, pastBank, ground),
                    White = Mathf.InverseLerp(SLOPE_CALM, SLOPE_WHITE, drop) * (st.StepOver ? RUN_WHITE : 1f),
                    Alpha = 1f,
                };
                if (fadeStart) s.Alpha = Mathf.Min(s.Alpha, Mathf.Clamp01((along - from) / FADE));
                if (fadeEnd) s.Alpha = Mathf.Min(s.Alpha, Mathf.Clamp01((to - along) / FADE));
                return s;
            }
        }

        /// <summary>The ribbon. Returns null for fewer than two sections.</summary>
        public static Mesh Build(IReadOnlyList<Section> sections, string name)
        {
            if (sections == null || sections.Count < 2) return null;
            int rows = sections.Count, cols = COLUMNS + 1;
            var vertices = new Vector3[rows * cols];
            var normals = new Vector3[rows * cols];
            var tangents = new Vector4[rows * cols];
            var uvs = new Vector2[rows * cols];
            var colours = new Color[rows * cols];
            for (int r = 0; r < rows; r++)
            {
                Section s = sections[r];
                Vector3 prev = sections[Mathf.Max(0, r - 1)].Centre, next = sections[Mathf.Min(rows - 1, r + 1)].Centre;
                Vector3 flow = (next - prev).sqrMagnitude > 1e-6f ? (next - prev).normalized : new Vector3(s.Flow.x, 0f, s.Flow.y);
                Vector3 across = new Vector3(s.Flow.y, 0f, -s.Flow.x);   // right of the flow, level: the surface never tilts sideways
                Vector3 normal = Vector3.Cross(flow, across).normalized;
                if (normal.y < 0f) normal = -normal;
                for (int c = 0; c < cols; c++)
                {
                    float offset = Mathf.Lerp(-s.Left, s.Right, c / (float)COLUMNS);
                    int i = r * cols + c;
                    vertices[i] = s.Centre + across * offset;
                    normals[i] = normal;
                    tangents[i] = new Vector4(flow.x, flow.y, flow.z, 1f);
                    uvs[i] = new Vector2(offset, s.Along);
                    // The ribbon's last stretch is under the bank: the ledges rise from the waterline, not from the edge.
                    float open = Mathf.Min(offset + s.Left, s.Right - offset) - EDGE_PAST_BANK - EDGE_STEP;
                    float room = Mathf.InverseLerp(CASCADE, CASCADE_FULL, s.White) * Mathf.Clamp01(open / LEDGE_EDGE);
                    colours[i] = new Color(s.White, s.Froth, room, s.Alpha);
                }
            }
            var triangles = new int[(rows - 1) * COLUMNS * 6];
            int t = 0;
            for (int r = 0; r < rows - 1; r++)
                for (int c = 0; c < COLUMNS; c++)
                {
                    int a = r * cols + c, b = a + 1, d = a + cols, e = d + 1;
                    // Top face up: across runs right of the flow, rows run downstream.
                    triangles[t++] = a; triangles[t++] = b; triangles[t++] = d;
                    triangles[t++] = b; triangles[t++] = e; triangles[t++] = d;
                }
            var mesh = new Mesh { name = name, vertices = vertices, normals = normals, tangents = tangents, uv = uvs, colors = colours, triangles = triangles };
            // Winding check: a ribbon built upside down would be culled.
            if (Vector3.Dot(Vector3.Cross(vertices[1] - vertices[0], vertices[cols] - vertices[0]), Vector3.up) < 0f)
            {
                Array.Reverse(triangles);
                mesh.triangles = triangles;
            }
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Metres from the centre to where the ribbon ends on one side: just inside the first ground over the surface.</summary>
        private static float Reach(Vector2 centre, Vector2 side, float level, float maxHalf, float pastBank, Func<Vector2, float> ground)
        {
            for (float d = EDGE_STEP; d <= maxHalf; d += EDGE_STEP)
                if (ground(centre + side * d) > level) return Mathf.Min(maxHalf, d + pastBank);
            return maxHalf;
        }

        /// <summary>
        /// The pebble bed between two distances along the stream: a strip lying <see cref="BED_LIFT"/> over the ground, as
        /// wide as the water and the first <see cref="BED_OVER"/> metres of bank over it (so it spreads into beaches where
        /// the banks are low), at most <paramref name="maxHalf"/> either side. Both ends fade out. Null when too short.
        /// </summary>
        public static Mesh BuildBed(Area1WildsRules.Stream st, float from, float to, float maxHalf, Func<Vector2, float> ground, string name)
        {
            List<Section> sections = Sections(st, from, to, maxHalf, ground, true, true, BED_OVER, BED_PAST, 1);
            if (sections.Count < 2) return null;
            int rows = sections.Count, cols = BED_COLUMNS + 1;
            var vertices = new Vector3[rows * cols];
            var normals = new Vector3[rows * cols];
            var uvs = new Vector2[rows * cols];
            var colours = new Color[rows * cols];
            for (int r = 0; r < rows; r++)
            {
                Section s = sections[r];
                var across = new Vector2(s.Flow.y, -s.Flow.x);   // right of the flow
                for (int c = 0; c < cols; c++)
                {
                    float offset = Mathf.Lerp(-s.Left, s.Right, c / (float)BED_COLUMNS);
                    Vector2 p = new Vector2(s.Centre.x, s.Centre.z) + across * offset;
                    float y = ground(p);
                    int i = r * cols + c;
                    vertices[i] = new Vector3(p.x, y + BED_LIFT, p.y);
                    normals[i] = new Vector3(ground(p - Vector2.right * 0.5f) - ground(p + Vector2.right * 0.5f), 1f,
                        ground(p - Vector2.up * 0.5f) - ground(p + Vector2.up * 0.5f)).normalized;
                    uvs[i] = p;
                    float cover = Mathf.Clamp01(Mathf.Min(offset + s.Left, s.Right - offset) / BED_EDGE) * s.Alpha;
                    colours[i] = new Color(1f - Mathf.InverseLerp(0.02f, WET_OVER, y - s.Centre.y), 0f, 0f, cover);
                }
            }
            var triangles = new int[(rows - 1) * BED_COLUMNS * 6];
            int t = 0;
            for (int r = 0; r < rows - 1; r++)
                for (int c = 0; c < BED_COLUMNS; c++)
                {
                    int a = r * cols + c, b = a + 1, d = a + cols, e = d + 1;
                    triangles[t++] = a; triangles[t++] = b; triangles[t++] = d;
                    triangles[t++] = b; triangles[t++] = e; triangles[t++] = d;
                }
            if (Vector3.Dot(Vector3.Cross(vertices[1] - vertices[0], vertices[cols] - vertices[0]), Vector3.up) < 0f) Array.Reverse(triangles);
            var mesh = new Mesh { name = name, vertices = vertices, normals = normals, uv = uvs, colors = colours, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>The line with its corners cut twice (Chaikin), ends kept: bends become curves inside the bed.</summary>
        private static Vector2[] Rounded(Vector2[] line)
        {
            Vector2[] current = line;
            for (int pass = 0; pass < 2; pass++)
            {
                var next = new List<Vector2> { current[0] };
                for (int i = 0; i < current.Length - 1; i++)
                {
                    next.Add(Vector2.Lerp(current[i], current[i + 1], 0.25f));
                    next.Add(Vector2.Lerp(current[i], current[i + 1], 0.75f));
                }
                next.Add(current[current.Length - 1]);
                current = next.ToArray();
            }
            return current;
        }

        private static Vector2 PointAt(Vector2[] line, float along, out Vector2 direction)
        {
            float walked = 0f;
            direction = (line[1] - line[0]).normalized;
            for (int i = 1; i < line.Length; i++)
            {
                float length = Vector2.Distance(line[i - 1], line[i]);
                if (length <= 0f) continue;
                direction = (line[i] - line[i - 1]) / length;
                if (along <= walked + length || i == line.Length - 1)
                    return Vector2.Lerp(line[i - 1], line[i], Mathf.Clamp01((along - walked) / length));
                walked += length;
            }
            return line[line.Length - 1];
        }
    }
}
