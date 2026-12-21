using System.Collections.Generic;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>Pure shaping helpers behind <see cref="Area1TerrainBuilder"/>.</summary>
    public static class Area1TerrainMath
    {
        private const float GAP_TOLERANCE = 1f;
        private const float BANK_SLOPE = 0.6f;  // rise per metre at the road's edge
        private const float BANK_CURVE = 0.4f;  // past about 5 m the bank clears anything on the hill

        /// <summary>Smooth ramp: 0 at or below <paramref name="from"/>, 1 at or above <paramref name="to"/>.</summary>
        public static float Ramp(float value, float from, float to)
        {
            if (to <= from) return value >= to ? 1f : 0f;
            float t = Mathf.Clamp01((value - from) / (to - from));
            return t * t * (3f - 2f * t);
        }

        /// <summary>
        /// The ground of a drop pit: a rectangle beyond a drop's top point (<paramref name="top"/> → <paramref name="foot"/> gives its
        /// direction), from <paramref name="start"/> to <paramref name="start"/> + <paramref name="length"/> metres along it and
        /// <paramref name="halfWidth"/> to each side, cut down to <paramref name="floor"/>. Only ever lowers <paramref name="ground"/>.
        /// </summary>
        public static float DropPitHeight(Vector2 point, Vector2 top, Vector2 foot, float start, float length, float halfWidth,
            float floor, float ground)
        {
            Vector2 forward = foot - top;
            if (forward.sqrMagnitude < 1e-6f) return ground;
            forward.Normalize();
            Vector2 offset = point - top;
            float along = Vector2.Dot(offset, forward);
            float side = Mathf.Abs(offset.x * forward.y - offset.y * forward.x);
            bool inside = along >= start && along <= start + length && side <= halfWidth;
            return inside ? Mathf.Min(ground, floor) : ground;
        }

        /// <summary>True when a point lies inside an axis-aligned rectangle, edges included.</summary>
        public static bool InsideRect(Vector2 point, Vector2 center, Vector2 size) =>
            Mathf.Abs(point.x - center.x) <= size.x * 0.5f && Mathf.Abs(point.y - center.y) <= size.y * 0.5f;

        /// <summary>
        /// Cuts a segment back to where it leaves a rectangle. False when it lies wholly inside; a segment with both ends outside
        /// is left alone, so the rectangle must be longer than the segments.
        /// </summary>
        public static bool ClipOutsideRect(ref Vector2 a, ref Vector2 b, Vector2 center, Vector2 size)
        {
            bool aInside = InsideRect(a, center, size), bInside = InsideRect(b, center, size);
            if (aInside && bInside) return false;
            if (!aInside && !bInside) return true;

            Vector2 inside = aInside ? a : b;
            Vector2 direction = (aInside ? b : a) - inside;
            Vector2 local = inside - center;
            float t = 1f;
            if (direction.x != 0f) t = Mathf.Min(t, (Mathf.Sign(direction.x) * size.x * 0.5f - local.x) / direction.x);
            if (direction.y != 0f) t = Mathf.Min(t, (Mathf.Sign(direction.y) * size.y * 0.5f - local.y) / direction.y);

            Vector2 edge = inside + direction * t;
            if (aInside) a = edge;
            else b = edge;
            return true;
        }

        /// <summary>The same against a rectangle turned by <paramref name="yaw"/> degrees (Unity's sense, about y).</summary>
        public static bool ClipOutsideRect(ref Vector2 a, ref Vector2 b, Vector2 center, Vector2 size, float yaw)
        {
            float angle = yaw * Mathf.Deg2Rad, cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
            Vector2 ToLocal(Vector2 p) => new Vector2(p.x * cos - p.y * sin, p.x * sin + p.y * cos);
            Vector2 ToWorld(Vector2 p) => new Vector2(p.x * cos + p.y * sin, p.y * cos - p.x * sin);
            Vector2 la = ToLocal(a - center), lb = ToLocal(b - center), oldA = la, oldB = lb;
            if (!ClipOutsideRect(ref la, ref lb, Vector2.zero, size)) return false;
            if (la != oldA) a = center + ToWorld(la);
            if (lb != oldB) b = center + ToWorld(lb);
            return true;
        }

        /// <summary>Distance to a polyline, plus the 0..1 position along its nearest segment's whole length.</summary>
        public static float PolylineDistance(Vector2 point, IReadOnlyList<Vector2> line, out float along)
        {
            along = 0f;
            if (line == null || line.Count == 0) return float.PositiveInfinity;
            if (line.Count == 1) return Vector2.Distance(point, line[0]);

            float total = 0f;
            for (int i = 1; i < line.Count; i++) total += Vector2.Distance(line[i - 1], line[i]);

            float best = float.PositiveInfinity;
            float walked = 0f;
            for (int i = 1; i < line.Count; i++)
            {
                Vector2 a = line[i - 1];
                Vector2 ab = line[i] - a;
                float length = ab.magnitude;
                if (length > 0f)
                {
                    float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / (length * length));
                    float distance = Vector2.Distance(point, a + ab * t);
                    if (distance < best)
                    {
                        best = distance;
                        along = total > 0f ? (walked + t * length) / total : 0f;
                    }
                }
                walked += length;
            }
            return best;
        }

        /// <summary>
        /// Road height for a point from one height per line point: lerped along the nearest segment, so a track can rise over a rim
        /// and fall again. <paramref name="heights"/> has one entry per point of <paramref name="line"/>.
        /// </summary>
        public static float GradeAlongProfile(Vector2 point, IReadOnlyList<Vector2> line, IReadOnlyList<float> heights, out float distance)
        {
            distance = float.PositiveInfinity;
            if (line == null || heights == null || line.Count == 0 || heights.Count != line.Count) return 0f;
            if (line.Count == 1)
            {
                distance = Vector2.Distance(point, line[0]);
                return heights[0];
            }

            float height = heights[0];
            for (int i = 1; i < line.Count; i++)
            {
                Vector2 a = line[i - 1];
                Vector2 ab = line[i] - a;
                float lengthSq = ab.sqrMagnitude;
                float t = lengthSq > 0f ? Mathf.Clamp01(Vector2.Dot(point - a, ab) / lengthSq) : 0f;
                float d = Vector2.Distance(point, a + ab * t);
                if (d < distance)
                {
                    distance = d;
                    height = Mathf.Lerp(heights[i - 1], heights[i], t);
                }
            }
            return height;
        }

        /// <summary>
        /// Splits the wall segment <paramref name="a"/>–<paramref name="b"/> where <paramref name="line"/> first crosses it, leaving a gap
        /// <paramref name="halfGap"/> wide on each side measured square to the line (so an oblique crossing opens more wall). Returns false,
        /// with the whole segment as the only piece, when the line doesn't cross it. A piece shorter than 1 cm is dropped.
        /// </summary>
        public static bool TrySplitAtCrossing(Vector2 a, Vector2 b, IReadOnlyList<Vector2> line, float halfGap, out List<(Vector2 from, Vector2 to)> pieces)
        {
            pieces = new List<(Vector2, Vector2)>();
            Vector2 wall = b - a;
            float wallLength = wall.magnitude;
            if (line != null && wallLength > 0f)
            {
                for (int i = 1; i < line.Count; i++)
                {
                    Vector2 c = line[i - 1], track = line[i] - c;
                    float cross = wall.x * track.y - wall.y * track.x;
                    if (Mathf.Abs(cross) < 1e-6f) continue; // parallel
                    Vector2 ac = c - a;
                    float s = (ac.x * track.y - ac.y * track.x) / cross;  // along the wall
                    float u = (ac.x * wall.y - ac.y * wall.x) / cross;    // along the track segment
                    if (s < 0f || s > 1f || u < 0f || u > 1f) continue;

                    float sine = Mathf.Abs(cross) / (wallLength * track.magnitude);
                    float open = halfGap / Mathf.Max(sine, 0.2f) / wallLength; // no wider than 5x at a grazing crossing
                    float from = s - open, to = s + open;
                    if (from > 0.01f / wallLength) pieces.Add((a, a + wall * from));
                    if (to < 1f - 0.01f / wallLength) pieces.Add((a + wall * to, b));
                    return true;
                }
            }
            pieces.Add((a, b));
            return false;
        }

        /// <summary>Paint share at a point: 1 within <paramref name="halfWidth"/> of the line, fading to 0 over <paramref name="edge"/> metres.</summary>
        public static float LineBlend(Vector2 point, IReadOnlyList<Vector2> line, float halfWidth, float edge) =>
            1f - Ramp(PolylineDistance(point, line, out _), halfWidth, halfWidth + edge);

        /// <summary>
        /// Raises <paramref name="layer"/> to at least the share and scales the others into what is left, so a normalised set stays
        /// normalised. A line's fade never thins ground that already has more of the layer.
        /// </summary>
        public static void BlendLayer(float[] weights, int layer, float share)
        {
            if (share <= weights[layer]) return;
            float others = 0f;
            for (int i = 0; i < weights.Length; i++)
                if (i != layer) others += weights[i];

            float rest = 1f - share;
            for (int i = 0; i < weights.Length; i++)
                if (i != layer) weights[i] = others > 0f ? weights[i] / others * rest : 0f;
            weights[layer] = share;
        }

        /// <summary>Distance from a point to an axis-aligned rectangle; 0 inside it.</summary>
        public static float RectDistance(Vector2 point, Vector2 center, Vector2 size)
        {
            float dx = Mathf.Max(Mathf.Abs(point.x - center.x) - size.x * 0.5f, 0f);
            float dy = Mathf.Max(Mathf.Abs(point.y - center.y) - size.y * 0.5f, 0f);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>
        /// Limits a road profile to <paramref name="maxStep"/> per sample in both directions. Anchored samples never
        /// move; free samples are pulled towards them, so a road leaves fixed ground without a step when there is room to climb.
        /// </summary>
        public static void LimitGrade(float[] heights, bool[] anchored, float maxStep)
        {
            for (int i = 1; i < heights.Length; i++)
                if (!anchored[i]) heights[i] = Mathf.Clamp(heights[i], heights[i - 1] - maxStep, heights[i - 1] + maxStep);
            for (int i = heights.Length - 2; i >= 0; i--)
                if (!anchored[i]) heights[i] = Mathf.Clamp(heights[i], heights[i + 1] - maxStep, heights[i + 1] + maxStep);
        }

        /// <summary>
        /// Height of a cliff block: climbs <paramref name="floorRise"/> from its floors, levels at <paramref name="top"/>,
        /// then falls at <paramref name="slope"/> past <paramref name="crest"/> metres from the floor edge.
        /// </summary>
        public static float CliffSurface(float floorRise, float rimDistance, float top, float crest, float slope) =>
            Mathf.Min(Mathf.Min(floorRise, top), top - slope * Mathf.Max(rimDistance - crest, 0f));

        /// <summary>Lowers <paramref name="height"/> to a flat floor within <paramref name="halfWidth"/>, with walls at <paramref name="slope"/> beyond it.</summary>
        public static float CutCleft(float height, float distance, float floor, float halfWidth, float slope) =>
            Mathf.Min(height, floor + slope * Mathf.Max(distance - halfWidth, 0f));

        /// <summary>Road height for a point: an even grade from <paramref name="foot"/> to <paramref name="head"/> along the line.</summary>
        public static float GradeAlong(Vector2 point, IReadOnlyList<Vector2> line, float foot, float head, out float distance)
        {
            distance = PolylineDistance(point, line, out float along);
            return Mathf.Lerp(foot, head, along);
        }

        /// <summary>
        /// Height of graded ground: <paramref name="target"/> across the road, then the old ground held within a bank that steepens
        /// with distance, so it meets a cliff on its own instead of cutting back to the rim. Graded ground stays inside its own
        /// bank, so a second pass changes nothing.
        /// </summary>
        public static float GradedHeight(float ground, float distance, float target, float halfWidth)
        {
            float past = Mathf.Max(distance - halfWidth, 0f);
            float bank = past * (BANK_SLOPE + past * BANK_CURVE);
            return Mathf.Clamp(ground, target - bank, target + bank);
        }

        /// <summary>The fight pit's shape. Radii are in metres from the centre; heights are offsets over the ground.</summary>
        public readonly struct FightPit
        {
            public const float CREST_RADIUS = 9f;
            public const float FOOT_RADIUS = 12.5f;
            public const float GAP_HALF_WIDTH = 2f;
            public const float GAP_BLEND = 1.5f;
            public const float MIN_FLOOR_RADIUS = 3.5f; // the gap needs GAP_HALF_WIDTH + GAP_BLEND of floor to open onto
            public const float MAX_FLOOR_RADIUS = 8f;   // leaves a slope up to the crest
            private const float FLOOR_DROP = 1.4f;
            private const float LOW_CREST = 1.3f;
            private const float HIGH_CREST = 2.7f;
            private const float HIGH_SPREAD = 0.5f; // cosine of the angle off the high side where the crest is fully high

            public readonly Vector2 Center, HighFacing, GapFacing;
            public readonly float FloorRadius;

            public FightPit(Vector2 center, float floorRadius, Vector2 highFacing, Vector2 gapFacing)
            {
                Center = center;
                FloorRadius = floorRadius;
                HighFacing = highFacing.normalized;
                GapFacing = gapFacing.normalized;
            }

            /// <summary>Height to add to the ground at <paramref name="point"/>. Additive, so hand sculpts over it stay valid.</summary>
            public float Offset(Vector2 point)
            {
                Vector2 from = point - Center;
                float radius = from.magnitude;
                if (radius >= FOOT_RADIUS) return 0f;
                if (radius <= FloorRadius) return -FLOOR_DROP;

                Vector2 direction = from / radius;
                float crest = Mathf.Lerp(LOW_CREST, HIGH_CREST, Ramp(Vector2.Dot(direction, HighFacing), 0f, HIGH_SPREAD));
                if (Vector2.Dot(from, GapFacing) > 0f)
                {
                    float sideways = Mathf.Abs(from.x * GapFacing.y - from.y * GapFacing.x);
                    crest *= Ramp(sideways, GAP_HALF_WIDTH, GAP_HALF_WIDTH + GAP_BLEND);
                }

                return radius <= CREST_RADIUS
                    ? Mathf.Lerp(-FLOOR_DROP, crest, Ramp(radius, FloorRadius, CREST_RADIUS))
                    : crest * (1f - Ramp(radius, CREST_RADIUS, FOOT_RADIUS));
            }
        }

        /// <summary>
        /// Cuts a polyline into equal panels of at most <paramref name="panelLength"/>, leaving out the stretch within
        /// <paramref name="gapHalfWidth"/> of <paramref name="gapCentre"/> along any segment that passes through that point.
        /// </summary>
        public static List<(Vector2 a, Vector2 b)> CutPanels(IReadOnlyList<Vector2> line, float panelLength, Vector2 gapCentre, float gapHalfWidth)
        {
            var panels = new List<(Vector2 a, Vector2 b)>();
            for (int i = 1; i < line.Count; i++)
            {
                Vector2 a = line[i - 1], b = line[i];
                float length = Vector2.Distance(a, b);
                if (length <= 0f) continue;

                Vector2 direction = (b - a) / length;
                float along = Vector2.Dot(gapCentre - a, direction);
                bool onSegment = gapHalfWidth > 0f && along >= 0f && along <= length
                    && Vector2.Distance(a + direction * along, gapCentre) < GAP_TOLERANCE;

                if (!onSegment)
                {
                    AddPanels(panels, a, b, panelLength);
                    continue;
                }
                AddPanels(panels, a, a + direction * Mathf.Max(along - gapHalfWidth, 0f), panelLength);
                AddPanels(panels, a + direction * Mathf.Min(along + gapHalfWidth, length), b, panelLength);
            }
            return panels;
        }

        private static void AddPanels(List<(Vector2 a, Vector2 b)> panels, Vector2 a, Vector2 b, float panelLength)
        {
            float length = Vector2.Distance(a, b);
            if (length <= 0f) return;
            int count = Mathf.CeilToInt(length / panelLength);
            for (int n = 0; n < count; n++)
                panels.Add((Vector2.Lerp(a, b, n / (float)count), Vector2.Lerp(a, b, (n + 1) / (float)count)));
        }
    }
}
