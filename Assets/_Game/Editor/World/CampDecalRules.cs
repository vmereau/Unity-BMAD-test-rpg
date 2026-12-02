using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Clutter = Game.Editor.World.CampClutterRules;
using Ground = Game.Editor.World.CampGroundRules;

namespace Game.Editor.World
{
    /// <summary>
    /// Pure rules of the camp ground decals (spec-area-1-camp-ground-decals): where the cart ruts, boot prints, puddles
    /// and ash rings go, from the <c>decals</c> block of <c>docs/World/Areas/area-001/camp-ground.json</c>. Strips follow
    /// the file's lines, puddles its spots, ash rings the clutter anchors with a fire recipe. No scene or asset access: the
    /// placer resolves anchors, heights and slopes.
    /// </summary>
    public static class CampDecalRules
    {
        public enum Kind { Ruts, Prints, Puddle, Ash }

        public const int VERSION = 1;
        public const int MAX_DECALS = 200;
        public const float MIN_SPAN = 0.05f;   // metres: closer line points are one point
        public static readonly string[] KindNames = { "ruts", "prints", "puddle", "ash" };

        /// <summary>Ruts and prints are strips laid along a line; puddles and ash rings are single squares.</summary>
        public static bool IsStrip(Kind kind) => kind == Kind.Ruts || kind == Kind.Prints;

        public sealed class LineDecal
        {
            public string Line;   // id of a line of the ground data
            public Kind Kind;
            public float Width;   // metres across the line
            public float Tile;    // metres of line one texture repeat covers
        }

        public sealed class Data
        {
            public int Seed;
            public float Segment;       // longest piece a strip is cut into, metres
            public float Lift;          // metres a decal mesh floats over the terrain
            public float Cell;          // grid step of a decal mesh draped on the terrain, metres
            public float DrawDistance;  // metres from the camera past which a decal is not drawn
            public LineDecal[] Lines;
            public int SpotGround;      // spots of this ground get a SpotKind decal
            public Kind SpotKind;
            public float SpotScale;     // decal width = spot diameter × this
            public string[] AnchorRecipes;
            public Kind AnchorKind;
            public float AnchorScale;   // decal width = (footprint + reach) × 2 × this
        }

        /// <summary>
        /// One decal. <see cref="Yaw"/> turns the decal's V axis (its length) from +Z toward +X, in degrees. UVs are
        /// <c>uv × UvScale + UvBias</c>: a strip's V runs on from piece to piece, so its texture doesn't jump at joints.
        /// </summary>
        public struct Placement
        {
            public string Id;
            public Kind Kind;
            public Vector2 Center;
            public float Yaw;
            public Vector2 Size;     // x across, y along
            public Vector2 UvScale;
            public Vector2 UvBias;
        }

        /// <summary>An anchor found in the scene: its middle and half-width on the ground.</summary>
        public readonly struct AnchorSpot
        {
            public readonly Vector2 Center;
            public readonly float Footprint;

            public AnchorSpot(Vector2 center, float footprint) { Center = center; Footprint = footprint; }
        }

        /// <summary>
        /// Reads the <c>decals</c> block. The ground data names the lines and spots, the clutter data the anchors (null
        /// when there is none). False with a problem when the block is missing or broken.
        /// </summary>
        public static bool TryParse(string json, Ground.Data ground, Clutter.Data clutter, out Data data, out string problem)
        {
            data = null;
            problem = null;
            JObject root;
            try { root = JObject.Parse(json); }
            catch (Exception e) { problem = $"not valid JSON ({e.Message})"; return false; }

            try
            {
                if (!(root["decals"] is JObject d)) { problem = "no decals block"; return false; }
                if (d["version"]?.Type != JTokenType.Integer || (int)d["version"] != VERSION) { problem = $"decals.version must be {VERSION}"; return false; }

                var result = new Data
                {
                    Seed = (int)d["seed"],
                    Segment = (float)d["segment"],
                    Lift = (float)d["lift"],
                    Cell = (float)d["cell"],
                    DrawDistance = (float)d["drawDistance"],
                };
                if (!(result.Segment >= 0.5f && result.Segment <= 10f)) { problem = "decals.segment must be 0.5..10 m"; return false; }
                // Decals are meshes draped on the terrain: lift keeps them over it, cell is their grid step.
                if (!(result.Lift >= 0.005f && result.Lift <= 0.2f)) { problem = "decals.lift must be 0.005..0.2 m"; return false; }
                if (!(result.Cell >= 0.1f && result.Cell <= 1f)) { problem = "decals.cell must be 0.1..1 m"; return false; }
                if (!(result.DrawDistance >= 5f && result.DrawDistance <= 500f)) { problem = "decals.drawDistance must be 5..500 m"; return false; }

                var lines = new List<LineDecal>();
                foreach (JToken t in d["lines"] as JArray ?? throw new FormatException("decals.lines must be a list"))
                {
                    var l = new LineDecal { Line = (string)t["line"], Kind = KindOf(t["kind"]), Width = (float)t["width"], Tile = (float)t["tile"] };
                    if (ground.Lines.All(g => g.Id != l.Line)) { problem = $"decals.lines: no line '{l.Line}' in the ground data"; return false; }
                    if (!IsStrip(l.Kind)) { problem = $"decals.lines: '{KindNames[(int)l.Kind]}' is not a strip kind (use ruts or prints)"; return false; }
                    if (!(l.Width >= 0.2f && l.Width <= 4f)) { problem = $"decals.lines '{l.Line}': width must be 0.2..4 m"; return false; }
                    if (!(l.Tile >= 0.5f && l.Tile <= 10f)) { problem = $"decals.lines '{l.Line}': tile must be 0.5..10 m"; return false; }
                    if (lines.Any(o => o.Line == l.Line && o.Kind == l.Kind)) { problem = $"decals.lines: '{l.Line}' has {KindNames[(int)l.Kind]} twice"; return false; }
                    lines.Add(l);
                }
                result.Lines = lines.ToArray();

                if (!(d["spots"] is JObject s)) { problem = "decals.spots must be an object"; return false; }
                if (!Ground.TryGround((string)s["ground"], out result.SpotGround)) { problem = $"decals.spots: unknown ground '{s["ground"]}'"; return false; }
                result.SpotKind = KindOf(s["kind"]);
                result.SpotScale = (float)s["scale"];
                if (IsStrip(result.SpotKind)) { problem = "decals.spots: kind must be puddle or ash"; return false; }
                if (!(result.SpotScale > 0f && result.SpotScale <= 3f)) { problem = "decals.spots: scale must be above 0 and at most 3"; return false; }

                if (!(d["anchors"] is JObject a)) { problem = "decals.anchors must be an object"; return false; }
                result.AnchorRecipes = (a["recipes"] as JArray ?? throw new FormatException("decals.anchors.recipes must be a list")).Select(r => (string)r).ToArray();
                result.AnchorKind = KindOf(a["kind"]);
                result.AnchorScale = (float)a["scale"];
                if (IsStrip(result.AnchorKind)) { problem = "decals.anchors: kind must be puddle or ash"; return false; }
                if (!(result.AnchorScale > 0f && result.AnchorScale <= 3f)) { problem = "decals.anchors: scale must be above 0 and at most 3"; return false; }
                foreach (string recipe in result.AnchorRecipes)
                {
                    if (clutter == null || !clutter.Recipes.ContainsKey(recipe ?? "")) { problem = $"decals.anchors: no clutter recipe '{recipe}'"; return false; }
                }

                data = result;
                return true;
            }
            catch (FormatException e) { problem = e.Message; return false; }
            catch (Exception e) when (e is NullReferenceException || e is ArgumentException || e is InvalidCastException
                || e is OverflowException || e is InvalidOperationException)   // e.g. a list entry that is not an object
            {
                problem = $"a decals field is missing or has the wrong type ({e.Message})";
                return false;
            }
        }

        /// <summary>
        /// The strips: each line cut into pieces of at most <see cref="Data.Segment"/>, one span at a time. At a bend each
        /// piece reaches past the corner by the half-width × tan(half the turn), at most half a metre, so the outer side of
        /// the bend has no gap; its V starts that much earlier.
        /// </summary>
        public static List<Placement> LinePlacements(Data data, Ground.Data ground)
        {
            var result = new List<Placement>();
            foreach (LineDecal decal in data.Lines)
            {
                Vector2[] pts = Distinct(ground.Lines.First(l => l.Id == decal.Line).Points);
                float covered = 0f;
                int index = 0;
                for (int s = 0; s < pts.Length - 1; s++)
                {
                    Vector2 a = pts[s], b = pts[s + 1];
                    float length = Vector2.Distance(a, b);
                    Vector2 dir = (b - a) / length;
                    float reachIn = s > 0 ? Reach(pts[s - 1], a, b, decal.Width) : 0f;
                    float reachOut = s < pts.Length - 2 ? Reach(a, b, pts[s + 2], decal.Width) : 0f;
                    int pieces = Mathf.Max(1, Mathf.CeilToInt(length / data.Segment - 1e-4f));
                    float piece = length / pieces;
                    for (int k = 0; k < pieces; k++)
                    {
                        float before = k == 0 ? reachIn : 0f, after = k == pieces - 1 ? reachOut : 0f;
                        Vector2 start = a + dir * (k * piece - before), end = a + dir * ((k + 1) * piece + after);
                        float along = piece + before + after;
                        result.Add(new Placement
                        {
                            Id = $"{KindNames[(int)decal.Kind]} {decal.Line} {index:00}",
                            Kind = decal.Kind,
                            Center = (start + end) * 0.5f,
                            Yaw = YawOf(dir),
                            Size = new Vector2(decal.Width, along),
                            UvScale = new Vector2(1f, along / decal.Tile),
                            UvBias = new Vector2(0f, (covered + k * piece - before) / decal.Tile),
                        });
                        index++;
                    }
                    covered += length;
                }
            }
            return result;
        }

        /// <summary>One square per spot of the chosen ground, turned and mirrored by a seeded hash of its id.</summary>
        public static List<Placement> SpotPlacements(Data data, Ground.Data ground)
        {
            var result = new List<Placement>();
            foreach (Ground.Spot spot in ground.Spots.Where(s => s.Ground == data.SpotGround))
            {
                string id = string.Format(CultureInfo.InvariantCulture, "{0} {1:0.00}_{2:0.00}", KindNames[(int)data.SpotKind], spot.Center.x, spot.Center.y);
                result.Add(Square(data, id, data.SpotKind, spot.Center, spot.Radius * 2f * data.SpotScale));
            }
            return result;
        }

        /// <summary>
        /// One square per clutter anchor whose recipe is listed, sized to the anchor's footprint and reach. Anchors that
        /// the scene lacks (not in <paramref name="found"/>) are named in <paramref name="missing"/>.
        /// </summary>
        public static List<Placement> AnchorPlacements(Data data, Clutter.Data clutter, IReadOnlyDictionary<string, AnchorSpot> found, List<string> missing)
        {
            var result = new List<Placement>();
            if (clutter == null) return result;
            foreach (Clutter.Anchor anchor in clutter.Anchors.Where(a => data.AnchorRecipes.Contains(a.Recipe)))
            {
                if (!found.TryGetValue(anchor.Id, out AnchorSpot spot)) { missing?.Add(anchor.Id); continue; }
                float footprint = anchor.Footprint > 0f ? anchor.Footprint : spot.Footprint;
                result.Add(Square(data, $"{KindNames[(int)data.AnchorKind]} {anchor.Id}", data.AnchorKind, spot.Center, (footprint + anchor.Radius) * 2f * data.AnchorScale));
            }
            return result;
        }

        /// <summary>A seeded value in [0, 1) for an id and a salt.</summary>
        public static float Random01(int seed, string id, int salt) =>
            (Clutter.StableHash($"{seed}|{id}|{salt}") & 0xFFFFFF) / (float)0x1000000;

        /// <summary>Yaw (degrees) that turns +Z onto a ground direction.</summary>
        public static float YawOf(Vector2 dir) => Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;

        private static Placement Square(Data data, string id, Kind kind, Vector2 center, float width)
        {
            float size = width * Mathf.Lerp(0.9f, 1.1f, Random01(data.Seed, id, 1));
            bool mirror = Random01(data.Seed, id, 2) < 0.5f;
            return new Placement
            {
                Id = id,
                Kind = kind,
                Center = center,
                Yaw = Random01(data.Seed, id, 0) * 360f,
                Size = new Vector2(size, size),
                UvScale = new Vector2(mirror ? -1f : 1f, 1f),
                UvBias = new Vector2(mirror ? 1f : 0f, 0f),
            };
        }

        /// <summary>The line's points without repeats: a point closer than 5 cm to the last kept one is dropped, so no
        /// span is too short to have a direction.</summary>
        private static Vector2[] Distinct(Vector2[] points)
        {
            var kept = new List<Vector2>(points.Length);
            foreach (Vector2 p in points)
            {
                if (kept.Count == 0 || Vector2.Distance(kept[kept.Count - 1], p) >= MIN_SPAN) kept.Add(p);
            }
            return kept.ToArray();
        }

        private static float Reach(Vector2 a, Vector2 b, Vector2 c, float width)
        {
            Vector2 d1 = (b - a).normalized, d2 = (c - b).normalized;
            float turn = Vector2.Angle(d1, d2) * Mathf.Deg2Rad;
            return Mathf.Min(0.5f, width * 0.5f * Mathf.Tan(turn * 0.5f));
        }

        private static Kind KindOf(JToken t)
        {
            int i = Array.IndexOf(KindNames, (string)t);
            if (i < 0) throw new FormatException($"unknown decal kind '{t}' (use {string.Join(", ", KindNames)})");
            return (Kind)i;
        }
    }
}
