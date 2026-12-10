using System;
using System.Collections.Generic;
using UnityEngine;
using Math = Game.Editor.World.Area1TerrainMath;

namespace Game.Editor.World
{
    /// <summary>
    /// Where a stream's dressing goes (spec-area-1-wilds-stream; look: Art/Environment/Wilds/STREAM_CONCEPTS.md): few large
    /// boulders sunk in the banks, most of them at the cascade, small stones at the bed's edge, ferns in bands on the
    /// bank tops. Pure and seeded: the same stream gives the same plan. Positions are metres along the line and metres
    /// to its left; <see cref="Area1Wilds"/> seats them on the ground, one group per <see cref="Item.Piece"/>.
    /// </summary>
    public static class StreamLayout
    {
        public enum Kind { Boulder, Stone, Fern, Plant }

        /// <summary>A pack rock: its prefab, half its widest plan size and its height at scale 1, its triangles at full detail.</summary>
        public readonly struct Rock
        {
            public readonly string Prefab;
            public readonly float Radius, Height;
            public readonly int Triangles;
            public Rock(string prefab, float radius, float height, int triangles) { Prefab = prefab; Radius = radius; Height = height; Triangles = triangles; }
        }

        // Measured on the prefabs (Medieval_Docks mossy rocks, MedievalFantasyVillage big rock and small stones).
        public static readonly Rock[] Boulders =
        {
            new Rock("SM_Small_Rock_E", 1.18f, 0.70f, 888),
            new Rock("SM_Small_Rock_A", 0.85f, 0.95f, 1220),
            new Rock("SM_bigRockB_a1", 1.27f, 2.85f, 1390),
        };
        public static readonly Rock[] Stones =
        {
            new Rock("SM_smallStoneA_a1", 0.21f, 0.26f, 144),
            new Rock("SM_smallStoneC_a1", 0.21f, 0.23f, 288),
        };
        // Both are green ferns: the mountain pack's plants (SM_Plant_0x, SM_Fern_01) are straw and rust coloured.
        public const string FERN = "SM_EagleFern_S_01", PLANT = "SM_EagleFern_M_01";
        public const int FERN_LOD = 2;            // the fern's third detail level is the one drawn (327 triangles)
        public const int PLANT_LOD = 3;           // the tall fern's fourth (87 triangles)

        public const float LANE = 1.5f;           // the walk up the bed: this wide, round the channel, free of colliders
        public const float ROAD_CLEAR = 1.6f;     // nothing stands within this distance of the ford road's edge
        public const float BRIDGE_CLEAR = 1.5f;   // ... nor of the footbridge's line
        private const float MOUTH = 6f, LAKE = 8f;       // metres of stream that belong to the mouth and to the lake end
        private const float FALLS_SLOPE = 0.15f, FALLS_MARGIN = 2f;
        private const int REACHES = 6;

        public struct Item
        {
            public string Piece;
            public Kind Kind;
            public int Variant;        // index in Boulders or Stones
            public float Along, Side, Scale, Yaw;
            public float Sunk;         // share of the rock's height under the ground
            public bool Collides;      // boulders on the banks; rocks standing in the water never do
        }

        /// <summary>The named stretches of the stream, upstream to downstream: MouthApron, Reach_1, Falls, Reach_2..6, LakeMouth.</summary>
        public static List<(string piece, float from, float to)> Spans(Area1WildsRules.Stream st)
        {
            var spans = new List<(string, float, float)>();
            float total = st.Length;
            if (total < MOUTH + LAKE + 12f) return spans;
            float fallsFrom = -1f, fallsTo = -1f;
            for (float a = 0f; a <= total; a += 1f)
            {
                if (Mathf.Abs(st.BedAt(a - 1f) - st.BedAt(a + 1f)) * 0.5f <= FALLS_SLOPE) continue;
                if (fallsFrom < 0f) fallsFrom = a;
                fallsTo = a;
            }
            spans.Add(("MouthApron", 1f, MOUTH));
            float lower = MOUTH;
            int reach = 1;
            if (fallsFrom >= 0f)
            {
                fallsFrom = Mathf.Max(MOUTH + 1f, fallsFrom - FALLS_MARGIN);
                fallsTo = Mathf.Min(total - LAKE - 1f, fallsTo + FALLS_MARGIN);
                if (fallsFrom - MOUTH > 4f) spans.Add(($"Reach_{reach++}", MOUTH, fallsFrom));
                spans.Add(("Falls", fallsFrom, fallsTo));
                lower = fallsTo;
            }
            int left = REACHES - reach + 1;
            float step = (total - LAKE - lower) / left;
            for (int i = 0; i < left; i++) spans.Add(($"Reach_{reach++}", lower + step * i, lower + step * (i + 1)));
            spans.Add(("LakeMouth", total - LAKE, total - 0.5f));
            return spans;
        }

        /// <summary>
        /// The plan. <paramref name="bridge"/> is the footbridge's line (null: none). Nothing is placed near the ford road
        /// or the bridge; a colliding boulder never reaches into the <see cref="LANE"/>.
        /// </summary>
        public static List<Item> Plan(Area1WildsRules.Stream st, (Vector2 a, Vector2 b)? bridge, int seed)
        {
            var items = new List<Item>();
            float half = st.Width * 0.5f;
            int index = 0;
            foreach ((string piece, float from, float to) in Spans(st))
            {
                var rng = new System.Random(seed + 7919 * index++);
                float length = to - from;
                float R(float lo, float hi) => Mathf.Lerp(lo, hi, (float)rng.NextDouble());
                float Sign() => rng.Next(2) == 0 ? -1f : 1f;

                void Boulder(float along, float sideSign, float outLo, float outHi, float size, bool collides)
                {
                    int v = rng.Next(10) < 5 ? 0 : rng.Next(10) < 6 ? 1 : 2;
                    float scale = (v == 0 ? R(0.8f, 1.05f) : v == 1 ? R(1f, 1.4f) : R(0.45f, 0.6f)) * size;
                    Add(items, st, bridge, new Item
                    {
                        Piece = piece, Kind = Kind.Boulder, Variant = v, Along = along, Side = sideSign * (half + R(outLo, outHi)),
                        Scale = scale, Yaw = R(0f, 360f), Sunk = v == 2 ? R(0.35f, 0.45f) : R(0.2f, 0.3f), Collides = collides,
                    });
                }
                void Stone(float along, float side)
                {
                    Add(items, st, bridge, new Item
                    {
                        Piece = piece, Kind = Kind.Stone, Variant = rng.Next(Stones.Length), Along = along, Side = side,
                        Scale = R(1.4f, 2.6f), Yaw = R(0f, 360f), Sunk = R(0.3f, 0.5f),
                    });
                }
                void Green(Kind kind, float along) => Add(items, st, bridge, new Item
                {
                    Piece = piece, Kind = kind, Along = along, Side = Sign() * (half + R(1.6f, 3.8f)), Scale = R(0.9f, 1.4f), Yaw = R(0f, 360f),
                });

                if (piece == "Falls")
                {
                    // Boulders down both edges, the largest at the foot; low wet rocks standing in the white water.
                    for (int i = 0; i < 7; i++)
                        Boulder(Mathf.Lerp(from + 1f, to - 0.5f, i / 6f), i % 2 == 0 ? 1f : -1f, 0.3f, 0.9f, i >= 5 ? 1.25f : 1f, true);
                    for (int i = 0; i < 3; i++)
                        Add(items, st, bridge, new Item
                        {
                            Piece = piece, Kind = Kind.Boulder, Variant = 0, Along = Mathf.Lerp(from + 3f, to - 3f, i / 2f) + R(-1f, 1f),
                            Side = Sign() * R(1.2f, 1.7f), Scale = R(0.4f, 0.5f), Yaw = R(0f, 360f), Sunk = 0.35f,
                        });
                    for (int i = 0; i < 5; i++) Stone(R(from, to), Sign() * R(1.1f, 2.1f));
                    for (int i = 0; i < 5; i++) Green(Kind.Fern, R(from, to));
                    continue;
                }
                if (piece == "MouthApron")
                {
                    Boulder(from + 0.8f, 1f, 0.5f, 0.9f, 1.2f, true);
                    Boulder(from + 1.4f, -1f, 0.5f, 0.9f, 1.2f, true);
                    Boulder(to - 1f, Sign(), 0.6f, 1.2f, 1f, true);
                    for (int i = 0; i < 3; i++) Green(Kind.Fern, R(from, to));
                    continue;
                }
                int boulders = piece == "LakeMouth" ? 2 : Mathf.Max(1, Mathf.RoundToInt(length / 11f));
                float firstSide = Sign();
                for (int i = 0; i < boulders; i++)
                    Boulder(from + length * (i + R(0.25f, 0.75f)) / boulders, i % 2 == 0 ? firstSide : -firstSide, 0.55f, 1.05f, 1f, true);
                for (int i = 0, n = Mathf.RoundToInt(length / 7f); i < n; i++) Stone(R(from, to), Sign() * (half - R(0.3f, 0.8f)));
                for (int i = 0, n = Mathf.RoundToInt(length / 3.5f); i < n; i++) Green(Kind.Fern, R(from, to));
                for (int i = 0, n = Mathf.RoundToInt(length / 9f); i < n; i++) Green(Kind.Plant, R(from, to));
            }
            // The ford: one boulder set back on each side of the cart crossing, on opposite banks.
            if (FordAlong(st, out float ford))
            {
                var rng = new System.Random(seed + 104729);
                float back = st.FordRoadWidth * 0.5f + ROAD_CLEAR + 2.4f;
                for (int i = 0; i < 2; i++)
                    Add(items, st, bridge, new Item
                    {
                        Piece = "Ford", Kind = Kind.Boulder, Variant = i, Along = ford + (i == 0 ? -back : back), Side = (i == 0 ? 1f : -1f) * (half + 1.2f),
                        Scale = i == 0 ? 0.95f : 1.2f, Yaw = (float)rng.NextDouble() * 360f, Sunk = 0.3f, Collides = true,
                    });
            }
            return items;
        }

        /// <summary>Where the ford road crosses the stream, in metres along it. False without a road or a crossing.</summary>
        public static bool FordAlong(Area1WildsRules.Stream st, out float along)
        {
            along = 0f;
            if (st.FordRoad == null) return false;
            float best = float.MaxValue, total = st.Length;
            for (float a = 0f; a <= total; a += 0.5f)
            {
                float d = Math.PolylineDistance(st.PointAt(a, 0f), st.FordRoad, out _);
                if (d >= best) continue;
                best = d;
                along = a;
            }
            return best < 1f;
        }

        /// <summary>Half the plan size an item covers.</summary>
        public static float Radius(Item item) =>
            item.Kind == Kind.Boulder ? Boulders[item.Variant].Radius * item.Scale
            : item.Kind == Kind.Stone ? Stones[item.Variant].Radius * item.Scale : 0.5f * item.Scale;

        /// <summary>Triangles at full detail of a plan.</summary>
        public static int Triangles(IEnumerable<Item> items, int fernTriangles, int plantTriangles)
        {
            int total = 0;
            foreach (Item i in items)
                total += i.Kind == Kind.Boulder ? Boulders[i.Variant].Triangles : i.Kind == Kind.Stone ? Stones[i.Variant].Triangles
                    : i.Kind == Kind.Fern ? fernTriangles : plantTriangles;
            return total;
        }

        private static void Add(List<Item> items, Area1WildsRules.Stream st, (Vector2 a, Vector2 b)? bridge, Item item)
        {
            float radius = Radius(item);
            if (item.Collides)
            {
                // Out of the lane: pushed up the bank until it clears the walk round the channel.
                float need = Mathf.Abs(st.ChannelAt(item.Along)) + LANE * 0.5f + 0.1f + radius;
                if (Mathf.Abs(item.Side) < need) item.Side = Mathf.Sign(item.Side) * need;
            }
            Vector2 p = st.PointAt(item.Along, item.Side);
            if (st.FordRoad != null && Math.PolylineDistance(p, st.FordRoad, out _) < st.FordRoadWidth * 0.5f + ROAD_CLEAR + radius) return;
            if (bridge.HasValue && SegmentDistance(p, bridge.Value.a, bridge.Value.b) < BRIDGE_CLEAR + radius) return;
            items.Add(item);
        }

        public static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector2.Distance(p, a + ab * t);
        }
    }
}
