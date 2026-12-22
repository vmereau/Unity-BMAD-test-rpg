using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Math = Game.Editor.World.Area1TerrainMath;

namespace Game.Editor.World
{
    /// <summary>
    /// Pure rules for the Quarry Road Wilds (spec-area-1-design-quarry-road-wilds): the scarp, the Tooth, the cave stream
    /// (spec-area-1-design-cave-stream), the knolls, the ground noise, the forest and the cave's terrain holes. Positions and lines come from the
    /// <c>wild-*</c> features of layout.json; the numbers the planner would drop come from wilds.json, keyed by feature id.
    /// Every shape is an offset over the ground the terrain tool has already built, so two runs give the same result.
    /// </summary>
    public sealed class Area1WildsRules
    {
        public const string FILE = "docs/World/Areas/area-001/wilds.json";
        private const float FACE_WIDTH = 3f;    // plan width of a scarp's rock face
        private const float FOOT_SHELF = 2f;    // level ground at a scarp's foot
        private const float FOOT_APRON = 14f;   // then back to the old ground
        private const float END_FADE = 0.15f;   // share of a scarp's length over which each end sinks back
        private const float ZONE_EDGE = 10f;    // noise fades out over this distance inside the zone's edge
        private const float MOUTH_HOLE = 1.2f;   // how far into the face the mouth's hole reaches
        public const float CHIMNEY_HOLE = 4f;
        private const float HOLE_MARGIN = 0.7f;  // the last metres of the chimney's ramp are open to the sky
        private const float CUT_FADE = 1.5f;     // a stream's cut fades out over this much height past its max_cut
        private const float FORD_FADE = 7f;      // metres from the ford road's line over which its long ramps end
        private const float FORD_SMOOTH = 1.5f;  // a smoothstep's steepest grade over its mean
        private const float CAVE_ROCK = 1.5f;    // rock kept round the cave's passage, past its half width, that no stream cuts

        public sealed class Scarp { public string Id; public Vector2[] Line; public float Foot, Top, Crest, Blend; public Vector2 Low; }
        public sealed class Crag { public string Id; public Vector2 At; public float Height, Radius; }

        /// <summary>
        /// A walkable stream (wilds.json → stream): an absolute bed height and a water depth at each line point. The bed is
        /// set after the scarp and the crags, eased into the ground over <see cref="Bank"/> metres, and never cut more than
        /// <see cref="MaxCut"/> into higher ground, so it runs along a rock face's foot without eating the face. Where it
        /// crosses <see cref="FordRoad"/> the road eases down to the bed at <see cref="FordGrade"/>.
        /// </summary>
        /// <summary>
        /// The bed's relief (wilds.json → stream → relief): a deeper channel that winds from side to side and a gravel bar
        /// on the inside of each bend, so the water narrows and widens. Null: a flat bed.
        /// </summary>
        public sealed class StreamRelief
        {
            public float Meander;      // how far the channel swings either side of the line
            public float Wavelength;   // metres along the stream for one full swing
            public float Channel;      // how much deeper the channel is than the bed
            public float Bar;          // a bar's height over the bed at the bend's tightest
            public float BarAt;        // a bar's crest, metres from the line on the side away from the channel
            public float ClearRoad;    // no relief within this distance of the ford road's line
        }

        public sealed class Stream
        {
            public const float POOL = 0.4f;            // water this deep is a pool: the channel is not cut deeper there
            public const string CAVE = "wild-stream";
            private const float STEP_OVER = 2f;
            private const float RELIEF_HALF = 2.5f;    // the relief never reaches further from the line
            private const float RELIEF_EDGE = 1.7f;    // ... and fades out from here
            private const float RELIEF_ENDS = 3f;      // metres over which it eases in at each end
            private const float CHANNEL_HALF = 0.9f, BAR_HALF = 1f;
            private const float CALM = 0.05f, STEEP = 0.15f;   // bed drop per metre: full relief under the first, none over the second

            public string Id;
            public StreamRelief Relief;

            public float Length
            {
                get
                {
                    float total = 0f;
                    for (int i = 1; i < Line.Length; i++) total += Vector2.Distance(Line[i - 1], Line[i]);
                    return total;
                }
            }

            /// <summary>Where the deeper channel runs at this distance along: metres from the line, positive on the left of the flow.</summary>
            public float ChannelAt(float along) => Relief == null ? 0f : Relief.Meander * Mathf.Sin(along * 2f * Mathf.PI / Relief.Wavelength);

            /// <summary>
            /// The relief's offset over the flat bed at <paramref name="side"/> metres from the line (positive on the left of
            /// the flow) and <paramref name="along"/> metres down it. <paramref name="roadDistance"/> is the distance to the
            /// ford road's line (the crossing stays flat). Zero on a cascade and at both ends.
            /// </summary>
            public float ReliefAt(float side, float along, float roadDistance)
            {
                if (Relief == null || Mathf.Abs(side) >= RELIEF_HALF) return 0f;
                float total = Length;
                float k = Math.Ramp(along, 0f, RELIEF_ENDS) * (1f - Math.Ramp(along, total - RELIEF_ENDS, total))
                          * Math.Ramp(roadDistance, Relief.ClearRoad, Relief.ClearRoad + 2f)
                          * (1f - Math.Ramp(Mathf.Abs(BedAt(along - 1f) - BedAt(along + 1f)) * 0.5f, CALM, STEEP));
                if (k <= 0f) return 0f;
                float m = ChannelAt(along), bend = Relief.Meander > 0f ? Mathf.Abs(m) / Relief.Meander : 0f;
                float c = (side - m) / CHANNEL_HALF, b = (side + Mathf.Sign(m) * Relief.BarAt) / BAR_HALF;
                float channel = -Relief.Channel * Mathf.Exp(-c * c) * (1f - Math.Ramp(At(Depth, along), POOL - 0.1f, POOL));
                float bar = Relief.Bar * bend * Mathf.Exp(-b * b);
                return (channel + bar) * (1f - Math.Ramp(Mathf.Abs(side), RELIEF_EDGE, RELIEF_HALF)) * k;
            }

            /// <summary>The point <paramref name="along"/> metres down the line and <paramref name="side"/> metres to its left.</summary>
            public Vector2 PointAt(float along, float side)
            {
                float walked = 0f;
                for (int i = 1; i < Line.Length; i++)
                {
                    Vector2 ab = Line[i] - Line[i - 1];
                    float length = ab.magnitude;
                    if (length <= 0f) continue;
                    if (along <= walked + length || i == Line.Length - 1)
                    {
                        Vector2 dir = ab / length;
                        return Line[i - 1] + dir * (along - walked) + new Vector2(-dir.y, dir.x) * side;
                    }
                    walked += length;
                }
                return Line[0];
            }

            /// <summary>As <see cref="Distance"/>, signed: positive on the left of the flow.</summary>
            public float Side(Vector2 p, out float along, out bool pastEnd)
            {
                float best = float.PositiveInfinity, walked = 0f, sign = 1f;
                along = 0f;
                pastEnd = false;
                for (int i = 1; i < Line.Length; i++)
                {
                    Vector2 a = Line[i - 1], ab = Line[i] - a;
                    float length = ab.magnitude;
                    if (length <= 0f) continue;
                    float raw = Vector2.Dot(p - a, ab) / (length * length), t = Mathf.Clamp01(raw);
                    float d = Vector2.Distance(p, a + ab * t);
                    if (d < best)
                    {
                        best = d;
                        along = walked + t * length;
                        pastEnd = (i == 1 && raw < 0f) || (i == Line.Length - 1 && raw > 1f);
                        sign = ab.x * (p.y - a.y) - ab.y * (p.x - a.x) >= 0f ? 1f : -1f;
                    }
                    walked += length;
                }
                return best * sign;
            }

            public Vector2[] Line;
            public float[] Bed, Depth;
            public float Width, Bank, TreeFree, WaterWidth, MaxCut, FordGrade, FordRoadWidth;
            public Vector2[] FordRoad;

            /// <summary>Narrow and crossed by no road: a run to step over, drawn as water and bed without the cave stream's pieces.</summary>
            public bool StepOver => Width < STEP_OVER && FordRoad == null;

            /// <summary>Its scene group. The cave stream keeps the plain name its hand edits are saved under; any other is named by its id.</summary>
            public string GroupName => Id == CAVE ? "Stream" : "Stream_" + (Id.StartsWith(CAVE + "-", StringComparison.Ordinal) ? Id.Substring(CAVE.Length + 1) : Id);

            /// <summary>How far from the line the water ribbon and the pebble strip may reach (each stops at its bank before that).</summary>
            public float WaterReach => Width * 0.5f + (StepOver ? 0.3f : 2f);
            public float BedReach => Width * 0.5f + (StepOver ? 1.4f : 3.5f);

            /// <summary>Distance to the line, the metres along it of the nearest point, and whether that point lies past an end.</summary>
            public float Distance(Vector2 p, out float along, out bool pastEnd)
            {
                float best = float.PositiveInfinity, walked = 0f;
                along = 0f;
                pastEnd = false;
                for (int i = 1; i < Line.Length; i++)
                {
                    Vector2 a = Line[i - 1], ab = Line[i] - a;
                    float length = ab.magnitude;
                    if (length <= 0f) continue;
                    float raw = Vector2.Dot(p - a, ab) / (length * length), t = Mathf.Clamp01(raw);
                    float d = Vector2.Distance(p, a + ab * t);
                    if (d < best)
                    {
                        best = d;
                        along = walked + t * length;
                        pastEnd = (i == 1 && raw < 0f) || (i == Line.Length - 1 && raw > 1f);
                    }
                    walked += length;
                }
                return best;
            }

            public float BedAt(float along) => At(Bed, along);
            public float SurfaceAt(float along) => At(Bed, along) + At(Depth, along);

            private float At(float[] values, float along)
            {
                float walked = 0f;
                for (int i = 1; i < Line.Length; i++)
                {
                    float length = Vector2.Distance(Line[i - 1], Line[i]);
                    if (along <= walked + length || i == Line.Length - 1)
                        return Mathf.Lerp(values[i - 1], values[i], length > 0f ? Mathf.Clamp01((along - walked) / length) : 0f);
                    walked += length;
                }
                return values[0];
            }
        }
        public sealed class Box { public float X, Z, W, D, H, Floor; }

        /// <summary>
        /// The lake shore (wilds.json → shore; spec-area-1-wilds-lake-shore, numbers from
        /// Art/Environment/Wilds/LAKE_SHORE_CONCEPTS.md → Build brief): the stream's inlet, gravel beaches, a level shelf
        /// under a cut bank, a rock headland, a low rise and a bank line that swings in and out. Applied after every other
        /// wilds shape, over the ground they left; nothing changes outside <see cref="Min"/> .. <see cref="Max"/>.
        /// </summary>
        public sealed class Shore
        {
            public struct Wave { public float Amplitude, Wavelength, Phase; }
            public struct Keep { public float X, Near, Far; }
            public struct Beach { public Vector2 At; public float Radius, Level, Fall; }
            public struct Shelf { public string Id; public Vector2 At, Half; public float Level, Bank, Ease; }
            public struct Headland { public string Id; public Vector2 At; public float Height, West, East, North, South, Plateau; }
            public struct Rise { public Vector2 At; public float Height, Radius; }

            private const float PAINT_EDGE = 2f;   // the waterline's paint fades in over this distance inside the zone

            public float Water;
            public Vector2 Min, Max;
            public readonly List<Wave> Waves = new List<Wave>();
            public readonly List<Keep> Keeps = new List<Keep>();
            public float WaveFromZ0, WaveFromZ1, WaveToZ0, WaveToZ1, WaveEdge;
            public readonly List<Beach> Beaches = new List<Beach>();
            public readonly List<Shelf> Shelves = new List<Shelf>();
            public readonly List<Headland> Headlands = new List<Headland>();
            public readonly List<Rise> Rises = new List<Rise>();
            public bool HasInlet;
            public Vector2 InletFrom, InletTo;
            public float InletHalfFrom, InletHalfTo, InletBedFrom, InletBedTo, InletBank;

            public bool Inside(Vector2 p) => p.x >= Min.x && p.x <= Max.x && p.y >= Min.y && p.y <= Max.y;

            /// <summary>How far north (+) or south (−) the ground at <paramref name="p"/> is taken from: the bank line's swing.</summary>
            public float WaveOffset(Vector2 p)
            {
                if (Waves.Count == 0 || !Inside(p)) return 0f;
                float share = Math.Ramp(p.x - Min.x, 0f, WaveEdge) * Math.Ramp(Max.x - p.x, 0f, WaveEdge)
                              * Math.Ramp(p.y, WaveFromZ0, WaveFromZ1) * (1f - Math.Ramp(p.y, WaveToZ0, WaveToZ1));
                foreach (Keep k in Keeps) share *= Math.Ramp(Mathf.Abs(p.x - k.X), k.Near, k.Far);
                if (share <= 0f) return 0f;
                float off = 0f;
                foreach (Wave w in Waves) off += w.Amplitude * Mathf.Sin(p.x * 2f * Mathf.PI / w.Wavelength + w.Phase);
                return off * share;
            }

            /// <summary>Distance outside a shelf's rectangle (0 on it) and the run its edge eases over there: the bank on the south, the ease on the north.</summary>
            public static float ShelfDistance(Shelf s, Vector2 p, out float run)
            {
                float dz = p.y - s.At.y;
                var outside = new Vector2(Mathf.Max(0f, Mathf.Abs(p.x - s.At.x) - s.Half.x), Mathf.Max(0f, Mathf.Abs(dz) - s.Half.y));
                run = Mathf.Lerp(s.Bank, s.Ease, Math.Ramp(dz, -s.Half.y, s.Half.y));
                return outside.magnitude;
            }

            /// <summary>0 at a headland's top, 1 at its foot, more outside.</summary>
            public static float HeadlandRadius(Headland h, Vector2 p)
            {
                float dx = p.x - h.At.x, dz = p.y - h.At.y;
                float rx = dx < 0f ? h.West : h.East, rz = dz > 0f ? h.North : h.South;
                return Mathf.Sqrt(dx * dx / (rx * rx) + dz * dz / (rz * rz));
            }

            /// <summary>Distance to the inlet's centre line (round past its end), with its half width and bed there. False behind its start.</summary>
            public bool Inlet(Vector2 p, out float distance, out float half, out float bed)
            {
                distance = half = bed = 0f;
                if (!HasInlet) return false;
                Vector2 ab = InletTo - InletFrom;
                float t = Vector2.Dot(p - InletFrom, ab) / ab.sqrMagnitude;
                if (t < 0f) return false;
                float on = Mathf.Min(t, 1f);
                distance = Vector2.Distance(p, InletFrom + ab * on);
                half = Mathf.Lerp(InletHalfFrom, InletHalfTo, on);
                bed = Mathf.Lerp(InletBedFrom, InletBedTo, on);
                return true;
            }

            /// <summary>The ground at <paramref name="p"/> with the shore's shapes on it. <paramref name="ground"/> gives the ground before them.</summary>
            public float Height(Vector2 p, Func<Vector2, float> ground)
            {
                if (!Inside(p)) return ground(p);
                float off = WaveOffset(p);
                float h = off != 0f ? ground(p + new Vector2(0f, off)) : ground(p);

                foreach (Beach b in Beaches)
                {
                    float d = Vector2.Distance(p, b.At);
                    if (d >= b.Radius) continue;
                    float target = b.Level - b.Fall * (p.y - b.At.y);
                    h = Mathf.Min(h, Mathf.Lerp(target, h, Math.Ramp(d, b.Radius * 0.5f, b.Radius)));   // a beach only cuts
                }
                foreach (Shelf s in Shelves)
                {
                    float d = ShelfDistance(s, p, out float run);
                    if (d < run) h = Mathf.Lerp(s.Level, h, Math.Ramp(d, 0f, run));
                }
                foreach (Headland l in Headlands)
                {
                    float r = HeadlandRadius(l, p);
                    if (r < 1f) h += l.Height * (1f - Math.Ramp(r, l.Plateau, 1f));
                }
                foreach (Rise r in Rises)
                {
                    float d = Vector2.Distance(p, r.At);
                    if (d < r.Radius) h += r.Height * (1f - Math.Ramp(d, 0f, r.Radius));
                }
                if (Inlet(p, out float away, out float half, out float bed) && away < half + InletBank)
                    h = Mathf.Min(h, Mathf.Lerp(bed, h, Math.Ramp(away, half, half + InletBank)));       // the inlet only cuts
                return h;
            }

            /// <summary>
            /// Paint shares at <paramref name="p"/> for ground at <paramref name="height"/> sloping <paramref name="slope"/>
            /// degrees: gravel (beaches, shelves and the band at the waterline), wet earth (the banks just over the water),
            /// bare rock (a headland's steep sides).
            /// </summary>
            public (float stony, float wet, float rock) Paint(Vector2 p, float height, float slope)
            {
                if (!Inside(p)) return (0f, 0f, 0f);
                float edge = Math.Ramp(Mathf.Min(Mathf.Min(p.x - Min.x, Max.x - p.x), Mathf.Min(p.y - Min.y, Max.y - p.y)), 0f, PAINT_EDGE);
                // Under the water the bed is all gravel (it shows through the shallows); over it the gravel thins into wet earth.
                float stony = Math.Ramp(height, Water - 1.4f, Water - 0.5f) * (1f - Math.Ramp(height, Water + 0.15f, Water + 0.45f)) * 0.85f * edge;
                float wet = Math.Ramp(height, Water - 0.1f, Water + 0.3f) * (1f - Math.Ramp(height, Water + 1.3f, Water + 2.1f)) * 0.85f * edge;
                float rock = 0f;
                foreach (Beach b in Beaches) stony = Mathf.Max(stony, (1f - Math.Ramp(Vector2.Distance(p, b.At), b.Radius * 0.6f, b.Radius)) * 0.75f);
                foreach (Shelf s in Shelves) stony = Mathf.Max(stony, (1f - Math.Ramp(ShelfDistance(s, p, out _), 0f, 0.8f)) * 0.6f);
                foreach (Headland l in Headlands)
                    rock = Mathf.Max(rock, (1f - Math.Ramp(HeadlandRadius(l, p), 0.8f, 1.05f)) * Math.Ramp(slope, 20f, 32f));
                return (stony, wet, rock);
            }

            /// <summary>True where the shore keeps trees off: a headland's top, a shelf, a beach, the inlet.</summary>
            public bool TreeFree(Vector2 p)
            {
                if (!Inside(p)) return false;
                foreach (Headland l in Headlands) if (HeadlandRadius(l, p) < 0.55f) return true;
                foreach (Shelf s in Shelves) if (ShelfDistance(s, p, out _) < 1.5f) return true;
                foreach (Beach b in Beaches) if (Vector2.Distance(p, b.At) < b.Radius) return true;
                return Inlet(p, out float away, out float half, out _) && away < half + InletBank;
            }
        }

        /// <summary>The cave under the scarp, in world metres (see wilds.json → cave).</summary>
        public sealed class Cave
        {
            public float MouthWidth, MouthHeight, TunnelHeight, ChimneyWidth;
            public float PassageHalf;   // half the natural passage's width (the shell's, else the mouth's)
            public string ShellFbx;     // the stream-carved shell (null: the box tunnel and chamber)
            public string PartsFile;    // the shell's parts file (null: the bare shell and the tool's own blocks)
            public float ShellMouthFloor;
            public float BlockWidth, BlockFront;   // the ancient block in the chamber's north wall (0: none)
            public Vector2[] Tunnel;
            public Box Chamber, Ledge;
            public Vector2[] Chimney;   // from the ledge room's wall to the exit on the scarp top
            public Vector2 ChimneyFrom => Chimney[0];
            public Vector2 ChimneyExit => Chimney[Chimney.Length - 1];
            public Vector2 ChimneyDown => (Chimney[Chimney.Length - 2] - ChimneyExit).normalized;   // from the exit, back down the ramp
        }

        public readonly List<Scarp> Scarps = new List<Scarp>();
        public readonly List<Crag> Crags = new List<Crag>();
        public readonly List<Crag> Knolls = new List<Crag>();
        public readonly List<Stream> Streams = new List<Stream>();
        public readonly List<(Vector2 center, Vector2 size, float share)> Forests = new List<(Vector2, Vector2, float)>();
        public readonly List<(Vector2[] line, float half)> Corridors = new List<(Vector2[], float)>();
        public readonly List<(Vector2 center, float radius)> Clearings = new List<(Vector2, float)>();
        public Vector2[] VergeRoad;
        public float VergeBare, VergeThin;
        public Vector2 NoiseCenter, NoiseSize;
        public float NoiseAmplitude, NoiseWavelength;
        public Cave TheCave;
        public Shore TheShore;   // null: no shore block
        public List<Area1WoodRules> Woods = new List<Area1WoodRules>();   // the regions of designed forest
        /// <summary>The region that holds the wolf meadow; null without one.</summary>
        public Area1WoodRules TheWood => Woods.FirstOrDefault(w => w.HasDen) ?? Woods.FirstOrDefault(w => w.Trail != null);

        /// <summary>
        /// Reads the rules. False (with <paramref name="problem"/>) when the file is unusable; a shape whose feature or
        /// numbers are missing is skipped and named in <paramref name="warnings"/>.
        /// </summary>
        public static bool TryRead(IReadOnlyDictionary<string, JObject> features, string wildsJson, out Area1WildsRules rules, out string problem, List<string> warnings)
        {
            rules = null;
            problem = null;
            JObject file;
            try { file = JObject.Parse(wildsJson ?? ""); }
            catch (Exception e) { problem = $"{FILE} is not valid JSON ({e.Message})"; return false; }
            if ((int?)file["version"] != 1) { problem = $"{FILE}: version must be 1"; return false; }

            var r = new Area1WildsRules();
            try
            {
                foreach ((string id, JObject n) in Entries(file, "scarp"))
                {
                    if (!Line(features, id, out Vector2[] line)) { warnings?.Add($"scarp '{id}' has no line feature"); continue; }
                    r.Scarps.Add(new Scarp { Id = id, Line = line, Foot = F(n, "foot"), Top = F(n, "top"), Crest = F(n, "crest"), Blend = F(n, "blend"), Low = Facing((string)n["face"]) });
                }
                foreach ((string id, JObject n) in Entries(file, "crag"))
                {
                    if (!Point(features, id, out Vector2 at)) { warnings?.Add($"crag '{id}' has no point feature"); continue; }
                    r.Crags.Add(new Crag { Id = id, At = at, Height = F(n, "height"), Radius = F(n, "radius") });
                }
                foreach ((string id, JObject n) in Entries(file, "knoll"))
                {
                    if (!Point(features, id, out Vector2 at)) { warnings?.Add($"knoll '{id}' has no point feature"); continue; }
                    r.Knolls.Add(new Crag { Id = id, At = at, Height = F(n, "height"), Radius = F(n, "radius") });
                }
                foreach ((string id, JObject n) in Entries(file, "stream"))
                {
                    if (!Line(features, id, out Vector2[] line)) { warnings?.Add($"stream '{id}' has no line feature"); continue; }
                    try
                    {
                        float[] bed = Numbers(n, "bed"), depth = Numbers(n, "depth");
                        if (bed.Length != line.Length || depth.Length != line.Length)
                        { warnings?.Add($"stream '{id}' needs one bed and one depth per line point ({line.Length})"); continue; }
                        var stream = new Stream
                        {
                            Id = id, Line = line, Bed = bed, Depth = depth, Width = F(n, "width"), Bank = F(n, "bank"), TreeFree = F(n, "tree_free"),
                            WaterWidth = F(n, "water_width"), MaxCut = F(n, "max_cut"),
                        };
                        if (n["relief"] is JObject relief) stream.Relief = ReadRelief(id, relief, stream.Width, warnings);
                        if (n["ford"] is JObject ford)
                        {
                            if (Line(features, (string)ford["road"], out Vector2[] road))
                            {
                                stream.FordRoad = road;
                                stream.FordGrade = F(ford, "grade");
                                stream.FordRoadWidth = features[(string)ford["road"]]["width"] is JToken w && w.Type != JTokenType.Null ? (float)w : 4f;
                            }
                            else warnings?.Add($"stream '{id}': ford road '{(string)ford["road"]}' has no line feature");
                        }
                        r.Streams.Add(stream);
                    }
                    catch (Exception e) when (id != Stream.CAVE) { warnings?.Add($"stream '{id}' left out: {e.Message}"); }   // the cave's own holds the mouth and the ford: without it nothing is built
                }
                foreach ((string id, JObject n) in Entries(file, "forest"))
                {
                    if (!Rect(features, id, out Vector2 c, out Vector2 s)) { warnings?.Add($"forest '{id}' has no zone feature"); continue; }
                    r.Forests.Add((c, s, F(n, "share")));
                }
                foreach ((string id, JObject n) in Entries(file, "corridors"))
                {
                    var from = (JArray)n["from"];
                    if (from == null || from.Count != 2 || !Point(features, (string)n["to"], out Vector2 to)) { warnings?.Add($"corridor '{id}' has no usable ends"); continue; }
                    r.Corridors.Add((new[] { new Vector2((float)from[0], (float)from[1]), to }, F(n, "half_width")));
                }
                if (file["clearings"] is JObject clearings)
                    foreach (JProperty c in clearings.Properties())
                    {
                        if (c.Name.StartsWith("_", StringComparison.Ordinal)) continue;
                        if (!Point(features, c.Name, out Vector2 at)) { warnings?.Add($"clearing '{c.Name}' has no point feature"); continue; }
                        r.Clearings.Add((at, (float)c.Value));
                    }
                if (file["verge"] is JObject verge)
                {
                    if (Line(features, (string)verge["road"], out Vector2[] road)) { r.VergeRoad = road; r.VergeBare = F(verge, "bare"); r.VergeThin = F(verge, "thin"); }
                    else warnings?.Add($"verge road '{(string)verge["road"]}' has no line feature");
                }
                if (file["noise"] is JObject noise)
                {
                    if (Rect(features, (string)noise["zone"], out Vector2 c, out Vector2 s))
                    { r.NoiseCenter = c; r.NoiseSize = s; r.NoiseAmplitude = F(noise, "amplitude"); r.NoiseWavelength = Mathf.Max(1f, F(noise, "wavelength")); }
                    else warnings?.Add($"noise zone '{(string)noise["zone"]}' has no zone feature");
                }
                if (file["cave"] is JObject cave) r.TheCave = ReadCave(cave);
                if (file["shore"] is JObject shore) r.TheShore = ReadShore(shore, warnings);
                if (file["wood"] != null) r.Woods = Area1WoodRules.ReadAll(file["wood"], features, warnings);
            }
            catch (Exception e) { problem = $"{FILE}: {e.Message}"; return false; }

            // The shell's floor at the mouth meets the stream's first bed, or the mouth shows a lip the walk snags on.
            if (r.TheCave?.ShellFbx != null)
            {
                if (r.TheCave.BlockFront <= 0f) warnings?.Add("cave: a shell needs a block (the shell opens its vault only over the block, so without one the slot is shut)");
                foreach (Stream st in r.Streams)
                    if (r.TheCave.Tunnel.Length > 0 && Vector2.Distance(st.Line[0], r.TheCave.Tunnel[0]) < 0.5f && Mathf.Abs(st.Bed[0] - r.TheCave.ShellMouthFloor) > 0.05f)
                        warnings?.Add($"cave: shell mouth_floor {r.TheCave.ShellMouthFloor} differs from stream '{st.Id}' first bed {st.Bed[0]}");
            }

            // An entry that was left out has been named already.
            var named = new HashSet<string>(new[] { "scarp", "knoll", "stream", "crag" }.SelectMany(block => Entries(file, block)).Select(e => e.id));
            foreach (string id in features.Keys.Where(id => id.StartsWith("wild-scarp", StringComparison.Ordinal) || id.StartsWith("wild-knoll", StringComparison.Ordinal)
                                                            || id.StartsWith("wild-stream", StringComparison.Ordinal) || id == "wild-tooth"))
                if (!named.Contains(id))
                    warnings?.Add($"feature '{id}' has no numbers in {FILE}");

            rules = r;
            return true;
        }

        /// <summary>
        /// Reads wilds.json and layout.json from disk. True with a null <paramref name="rules"/> when there is no
        /// wilds.json (no wilds); false only when a file is unusable.
        /// </summary>
        public static bool TryLoad(out Area1WildsRules rules, out string problem, List<string> warnings)
        {
            rules = null;
            problem = null;
            string root = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, ".."));
            string path = System.IO.Path.Combine(root, FILE), layout = System.IO.Path.Combine(root, "docs/World/Areas/area-001/layout.json");
            if (!System.IO.File.Exists(path)) return true;
            if (!System.IO.File.Exists(layout)) { problem = $"Layout not found at {layout}"; return false; }
            Dictionary<string, JObject> features;
            try
            {
                features = JObject.Parse(System.IO.File.ReadAllText(layout))["features"].Cast<JObject>().ToDictionary(f => (string)f["id"]);
            }
            catch (Exception e) { problem = $"layout.json is unusable ({e.Message})"; return false; }
            return TryRead(features, System.IO.File.ReadAllText(path), out rules, out problem, warnings);
        }

        /// <summary>The ground at <paramref name="p"/> once the wilds' shapes are on it. <paramref name="roadDistance"/> is the distance to the nearest carved road.</summary>
        public float Height(Vector2 p, float h, float roadDistance)
        {
            float offRoad = Math.Ramp(roadDistance, 4f, 14f);

            if (NoiseAmplitude > 0f)
            {
                float inside = Mathf.Min(NoiseSize.x * 0.5f - Mathf.Abs(p.x - NoiseCenter.x), NoiseSize.y * 0.5f - Mathf.Abs(p.y - NoiseCenter.y));
                if (inside > 0f)
                {
                    float f = 1f / NoiseWavelength;
                    float n = Mathf.PerlinNoise(p.x * f + 311.7f, p.y * f + 74.3f) * 0.7f + Mathf.PerlinNoise(p.x * f * 2.3f + 12.9f, p.y * f * 2.3f + 501.1f) * 0.3f;
                    h += (n - 0.5f) * 2f * NoiseAmplitude * Math.Ramp(inside, 0f, ZONE_EDGE) * offRoad * Math.Ramp(h, 0.3f, 1.5f);
                }
            }

            foreach (Crag k in Knolls)
            {
                float d = Vector2.Distance(p, k.At);
                if (d < k.Radius) h += k.Height * (1f - Math.Ramp(d, 0f, k.Radius)) * offRoad;
            }

            foreach (Scarp s in Scarps)
            {
                float d = Signed(p, s, out float along);
                if (d > s.Crest + s.Blend || d < -(FACE_WIDTH + FOOT_SHELF + FOOT_APRON)) continue;
                float shaped;
                if (d >= 0f) shaped = Mathf.Max(h, Mathf.Lerp(s.Top, h, Math.Ramp(d, s.Crest, s.Crest + s.Blend)));
                else if (d > -FACE_WIDTH) shaped = Mathf.Lerp(s.Foot, Mathf.Max(h, s.Top), (d + FACE_WIDTH) / FACE_WIDTH);
                else shaped = Mathf.Lerp(s.Foot, h, Math.Ramp(-d - FACE_WIDTH, FOOT_SHELF, FOOT_SHELF + FOOT_APRON));
                float ends = Math.Ramp(along, 0f, END_FADE) * (1f - Math.Ramp(along, 1f - END_FADE, 1f));
                h = Mathf.Lerp(h, shaped, ends);
            }

            foreach (Crag c in Crags)
            {
                float d = Vector2.Distance(p, c.At);
                if (d < c.Radius) h += c.Height * (1f - Math.Ramp(d, c.Radius * 0.3f, c.Radius));
            }

            if (Streams.Count > 0 && !InCaveRock(p))
                foreach (Stream st in Streams) h = StreamHeight(st, p, h);
            return h;
        }

        /// <summary>True in the rock round the cave's passage (not in front of the mouth): no stream cuts it, or the shell would show.</summary>
        private bool InCaveRock(Vector2 p)
        {
            if (TheCave?.Tunnel == null || TheCave.Tunnel.Length < 2) return false;
            Vector2 mouth = TheCave.Tunnel[0], into = (TheCave.Tunnel[1] - mouth).normalized;
            return Vector2.Dot(p - mouth, into) > 0f && Math.PolylineDistance(p, TheCave.Tunnel, out _) < TheCave.PassageHalf + CAVE_ROCK;
        }

        /// <summary>The ground once <paramref name="st"/>'s bed is cut into <paramref name="h"/>.</summary>
        private static float StreamHeight(Stream st, Vector2 p, float h)
        {
            float d = st.Distance(p, out float along, out bool past);
            // Behind the first point (the cave's face) nothing is cut. Past the last the bed runs out round its end point
            // and only cuts, never fills: it opens into the lake instead of stopping at a sill or building a spit into it.
            bool pastLast = past && along > 0f;
            if (past && !pastLast) return h;
            float half = st.Width * 0.5f, bed = st.BedAt(along), run = st.Bank;
            if (st.FordRoad != null && st.FordGrade > 0f)
            {
                // On the ford road the banks stretch into ramps no steeper than the grade (a smoothstep's middle is 1.5 times
                // its mean slope); off the road they ease back to the stream's own banks.
                float ford = 1f - Math.Ramp(Math.PolylineDistance(p, st.FordRoad, out _), 2f, 2f + FORD_FADE);
                if (ford > 0f) run = Mathf.Lerp(run, Mathf.Max(run, FORD_SMOOTH * Mathf.Abs(h - bed) / st.FordGrade), ford);
            }
            if (d >= half + run) return h;
            if (st.Relief != null && d < half)
                bed += st.ReliefAt(st.Side(p, out _, out _), along, st.FordRoad != null ? Math.PolylineDistance(p, st.FordRoad, out _) : float.MaxValue);
            float shaped = Mathf.Lerp(bed, h, Math.Ramp(d, half, half + run));
            // Ground far above the bed (a rock face) is left alone; the cut fades out instead of stopping at a step.
            float reach = 1f - Math.Ramp(h - bed, st.MaxCut, st.MaxCut + CUT_FADE);
            float result = Mathf.Lerp(h, shaped, reach);
            return pastLast ? Mathf.Min(h, result) : result;
        }

        /// <summary>Paint shares at <paramref name="p"/>: the stream's bed (stony) and its banks (wet mud).</summary>
        public (float bed, float bank) StreamPaint(Vector2 p)
        {
            float bed = 0f, bank = 0f;
            if (InCaveRock(p)) return (0f, 0f);   // the face over the passage is not cut, so not painted either
            foreach (Stream st in Streams)
            {
                float d = st.Distance(p, out _, out bool past);
                if (past) continue;
                float half = st.Width * 0.5f;
                bed = Mathf.Max(bed, 1f - Math.Ramp(d, half - 0.5f, half + 0.5f));
                bank = Mathf.Max(bank, 1f - Math.Ramp(d, half + st.Bank * 0.5f, half + st.Bank + 1f));
            }
            return (bed, bank);
        }

        /// <summary>True where no tree may grow: the road's bare verge, sight corridors and clearings.</summary>
        public bool TreeFree(Vector2 p)
        {
            if (VergeRoad != null && InNoiseZone(p) && Math.PolylineDistance(p, VergeRoad, out _) < VergeBare) return true;
            foreach ((Vector2[] line, float half) in Corridors)
                if (Math.PolylineDistance(p, line, out _) < half) return true;
            foreach ((Vector2 center, float radius) in Clearings)
                if (Vector2.Distance(p, center) < radius) return true;
            foreach (Stream st in Streams)
                if (st.Distance(p, out _, out bool past) < st.Width * 0.5f + st.Bank + st.TreeFree && !past) return true;
            foreach (Crag c in Crags)
                if (Vector2.Distance(p, c.At) < c.Radius) return true;
            return TheShore != null && TheShore.TreeFree(p);
        }

        /// <summary>True in the streams and on their wet banks: no undergrowth there, whatever forest it runs through.</summary>
        public bool InStream(Vector2 p)
        {
            foreach (Stream st in Streams)
                if (st.Distance(p, out _, out bool past) < st.Width * 0.5f + st.Bank * 0.5f && !past) return true;
            return false;
        }

        /// <summary>The chance a tree cell is kept: raised in the forest zones, thinned along the road's verge.</summary>
        public float TreeChance(Vector2 p, float chance)
        {
            foreach ((Vector2 center, Vector2 size, float share) in Forests)
                if (Math.InsideRect(p, center, size)) chance = Mathf.Max(chance, share);
            if (VergeRoad != null && InNoiseZone(p))
                chance *= Math.Ramp(Math.PolylineDistance(p, VergeRoad, out _), VergeBare, VergeThin);
            return chance;
        }

        /// <summary>The oriented strips of ground the cave opens: the scarp's face at the mouth, and the top of the chimney.</summary>
        public IEnumerable<(Vector2 from, Vector2 to, float half)> HoleStrips()
        {
            if (TheCave == null || TheCave.Tunnel == null || TheCave.Tunnel.Length < 2) yield break;
            Vector2 mouth = TheCave.Tunnel[0], into = (TheCave.Tunnel[1] - mouth).normalized;
            // Only the foot of the face: 1 m in, the rock is already above the tunnel's roof.
            yield return (mouth - into * 0.5f, mouth + into * MOUTH_HOLE, TheCave.MouthWidth * 0.5f);
            if (TheCave.Chimney == null || TheCave.Chimney.Length < 2) yield break;
            // Wider than the ramp: the hole's edge is a staircase of 1 m cells, and it must not pinch the way.
            Vector2 back = TheCave.ChimneyDown;
            yield return (TheCave.ChimneyExit - back * 1f, TheCave.ChimneyExit + back * CHIMNEY_HOLE, TheCave.ChimneyWidth * 0.5f + HOLE_MARGIN);
        }

        /// <summary>Clears the hole cells (false = hole) whose middle lies in a strip. Returns how many were cut.</summary>
        public int CutHoles(bool[,] holes, Vector2 terrainMin, float size)
        {
            if (holes == null) return 0;
            int res = holes.GetLength(0), cut = 0;
            float cell = size / res;
            foreach ((Vector2 from, Vector2 to, float half) in HoleStrips())
            {
                Vector2 lo = Vector2.Min(from, to) - Vector2.one * (half + cell), hi = Vector2.Max(from, to) + Vector2.one * (half + cell);
                int x0 = Mathf.Clamp(Mathf.FloorToInt((lo.x - terrainMin.x) / cell), 0, res - 1), x1 = Mathf.Clamp(Mathf.CeilToInt((hi.x - terrainMin.x) / cell), 0, res - 1);
                int z0 = Mathf.Clamp(Mathf.FloorToInt((lo.y - terrainMin.y) / cell), 0, res - 1), z1 = Mathf.Clamp(Mathf.CeilToInt((hi.y - terrainMin.y) / cell), 0, res - 1);
                Vector2 dir = (to - from).normalized;
                float length = Vector2.Distance(from, to);
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                    {
                        Vector2 mid = terrainMin + new Vector2((x + 0.5f) * cell, (z + 0.5f) * cell) - from;
                        float along = Vector2.Dot(mid, dir), across = Mathf.Abs(mid.x * dir.y - mid.y * dir.x);
                        if (along < 0f || along > length || across > half || !holes[z, x]) continue;
                        holes[z, x] = false;
                        cut++;
                    }
            }
            foreach (Area1WoodRules wood in Woods)   // the wolf den's passage
            {
                RectInt den = wood.DenHoleCells(terrainMin, size, res);
                for (int z = den.yMin; z < den.yMax; z++)
                    for (int x = den.xMin; x < den.xMax; x++)
                    {
                        if (!holes[z, x]) continue;
                        holes[z, x] = false;
                        cut++;
                    }
            }
            return cut;
        }

        private bool InNoiseZone(Vector2 p) => NoiseSize.x > 0f && Math.InsideRect(p, NoiseCenter, NoiseSize);

        /// <summary>Distance to the scarp's line: positive on the high side, negative on the low side.</summary>
        private static float Signed(Vector2 p, Scarp s, out float along)
        {
            float best = float.PositiveInfinity, total = 0f, at = 0f, sign = 1f;
            for (int i = 1; i < s.Line.Length; i++) total += Vector2.Distance(s.Line[i - 1], s.Line[i]);
            float walked = 0f;
            for (int i = 1; i < s.Line.Length; i++)
            {
                Vector2 a = s.Line[i - 1], ab = s.Line[i] - a;
                float length = ab.magnitude;
                float t = length > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / (length * length)) : 0f;
                Vector2 near = a + ab * t;
                float d = Vector2.Distance(p, near);
                if (d < best)
                {
                    best = d;
                    at = walked + t * length;
                    var normal = new Vector2(-ab.y, ab.x);
                    if (Vector2.Dot(normal, s.Low) < 0f) normal = -normal;   // the normal points to the low side
                    sign = Vector2.Dot(p - near, normal) > 0f ? -1f : 1f;
                }
                walked += length;
            }
            along = total > 0f ? at / total : 0f;
            return best * sign;
        }

        private static Vector2 Facing(string face)
        {
            switch (face)
            {
                case "west": return Vector2.left;
                case "east": return Vector2.right;
                case "north": return Vector2.up;
                case "south": return Vector2.down;
                default: throw new FormatException($"face must be west, east, north or south, not '{face}'");
            }
        }

        /// <summary>The relief block, or null with a warning when a number is missing or out of range (the bed then stays flat).</summary>
        private static StreamRelief ReadRelief(string id, JObject n, float width, List<string> warnings)
        {
            try
            {
                var r = new StreamRelief
                {
                    Meander = F(n, "meander"), Wavelength = F(n, "wavelength"), Channel = F(n, "channel"), Bar = F(n, "bar"),
                    BarAt = F(n, "bar_at"), ClearRoad = F(n, "clear_road"),
                };
                string bad = r.Meander < 0f || r.Meander > width * 0.5f - 1f ? "meander (0 .. half the width less 1 m)"
                    : r.Wavelength < 6f ? "wavelength (6 m or more)"
                    : r.Channel < 0f || r.Channel > 0.3f ? "channel (0 .. 0.3)"
                    : r.Bar < 0f || r.Bar > 0.4f ? "bar (0 .. 0.4)"
                    : r.BarAt < 0f || r.BarAt > width * 0.5f ? "bar_at (0 .. half the width)"
                    : r.ClearRoad < 0f ? "clear_road (0 or more)" : null;
                if (bad == null) return r;
                warnings?.Add($"stream '{id}': relief {bad} is out of range, the bed stays flat");
            }
            catch (FormatException e) { warnings?.Add($"stream '{id}': relief {e.Message}, the bed stays flat"); }
            return null;
        }

        /// <summary>The shore block, or null with a warning when a number is missing or a shape leaves the zone (the shore is then left as it is).</summary>
        private static Shore ReadShore(JObject n, List<string> warnings)
        {
            try
            {
                Vector2 V(JToken t) => new Vector2((float)t[0], (float)t[1]);
                Vector2 At(JObject o) => new Vector2(F(o, "x"), F(o, "z"));
                var zone = (JObject)n["zone"];
                var s = new Shore
                {
                    Water = F(n, "water"),
                    Min = new Vector2((float)zone["x"][0], (float)zone["z"][0]), Max = new Vector2((float)zone["x"][1], (float)zone["z"][1]),
                };
                if (n["bank"] is JObject bank)
                {
                    foreach (JToken w in (JArray)bank["waves"])
                        s.Waves.Add(new Shore.Wave { Amplitude = (float)w[0], Wavelength = Mathf.Max(1f, (float)w[1]), Phase = (float)w[2] });
                    foreach (JToken k in (JArray)bank["keep"]) s.Keeps.Add(new Shore.Keep { X = (float)k[0], Near = (float)k[1], Far = (float)k[2] });
                    s.WaveFromZ0 = (float)bank["from_z"][0]; s.WaveFromZ1 = (float)bank["from_z"][1];
                    s.WaveToZ0 = (float)bank["to_z"][0]; s.WaveToZ1 = (float)bank["to_z"][1];
                    s.WaveEdge = F(bank, "edge");
                }
                foreach (JObject b in n["beaches"] as JArray ?? new JArray())
                    s.Beaches.Add(new Shore.Beach { At = At(b), Radius = F(b, "radius"), Level = F(b, "level"), Fall = F(b, "fall") });
                foreach (JObject b in n["shelves"] as JArray ?? new JArray())
                    s.Shelves.Add(new Shore.Shelf { Id = (string)b["id"], At = At(b), Half = V(b["half"]), Level = F(b, "level"), Bank = F(b, "bank"), Ease = F(b, "ease") });
                foreach (JObject b in n["headlands"] as JArray ?? new JArray())
                    s.Headlands.Add(new Shore.Headland
                    {
                        Id = (string)b["id"], At = At(b), Height = F(b, "height"), West = F(b, "west"), East = F(b, "east"),
                        North = F(b, "north"), South = F(b, "south"), Plateau = F(b, "plateau"),
                    });
                foreach (JObject b in n["rises"] as JArray ?? new JArray())
                    s.Rises.Add(new Shore.Rise { At = At(b), Height = F(b, "height"), Radius = F(b, "radius") });
                if (n["inlet"] is JObject inlet)
                {
                    s.HasInlet = true;
                    s.InletFrom = V(inlet["from"]); s.InletTo = V(inlet["to"]);
                    s.InletHalfFrom = (float)inlet["half"][0]; s.InletHalfTo = (float)inlet["half"][1];
                    s.InletBedFrom = (float)inlet["bed"][0]; s.InletBedTo = (float)inlet["bed"][1];
                    s.InletBank = F(inlet, "bank");
                }

                string bad = s.Max.x - s.Min.x < 1f || s.Max.y - s.Min.y < 1f ? "zone (x and z as [from, to])"
                    : s.Waves.Any(w => Mathf.Abs(w.Amplitude) > 4f) ? "bank waves (4 m at most)"
                    : s.Beaches.Any(b => b.Radius <= 0f || !Fits(s, b.At, b.Radius, b.Radius)) ? "a beach (inside the zone)"
                    : s.Shelves.Any(b => b.Half.x <= 0f || b.Half.y <= 0f || b.Bank <= 0f || b.Ease <= 0f || b.Level <= s.Water
                                         || !Fits(s, b.At, b.Half.x + Mathf.Max(b.Bank, b.Ease), b.Half.y + Mathf.Max(b.Bank, b.Ease))) ? "a shelf (inside the zone, over the water)"
                    : s.Headlands.Any(b => b.West <= 0f || b.East <= 0f || b.North <= 0f || b.South <= 0f || b.Plateau < 0f || b.Plateau >= 1f || b.Height < 0f || b.Height > 6f
                                           || !Fits(s, b.At + new Vector2((b.East - b.West) * 0.5f, (b.North - b.South) * 0.5f), (b.East + b.West) * 0.5f, (b.North + b.South) * 0.5f))
                        ? "a headland (inside the zone, 6 m at most)"
                    : s.Rises.Any(b => b.Radius <= 0f || !Fits(s, b.At, b.Radius, b.Radius)) ? "a rise (inside the zone)"
                    : s.HasInlet && (Vector2.Distance(s.InletFrom, s.InletTo) < 1f || s.InletHalfFrom <= 0f || s.InletHalfTo <= 0f || s.InletBank <= 0f
                                     || s.InletBedFrom >= s.Water || s.InletBedTo >= s.Water || !s.Inside(s.InletFrom) || !s.Inside(s.InletTo)) ? "inlet (inside the zone, its bed under the water)"
                    : null;
                if (bad == null) return s;
                warnings?.Add($"shore: {bad} is out of range, the shore is left as it is");
            }
            catch (Exception e) { warnings?.Add($"shore: {e.Message}, the shore is left as it is"); }
            return null;
        }

        private static bool Fits(Shore s, Vector2 centre, float halfX, float halfZ) =>
            centre.x - halfX >= s.Min.x && centre.x + halfX <= s.Max.x && centre.y - halfZ >= s.Min.y && centre.y + halfZ <= s.Max.y;

        private static Cave ReadCave(JObject n)
        {
            Box ReadBox(JObject b) => new Box { X = F(b, "x"), Z = F(b, "z"), W = F(b, "w"), D = F(b, "d"), H = F(b, "h"), Floor = F(b, "floor") };
            Vector2 V(JToken t) => new Vector2((float)t[0], (float)t[1]);
            var chimney = (JObject)n["chimney"];
            float mouthWidth = F((JObject)n["mouth"], "width");
            return new Cave
            {
                PassageHalf = n["shell"] is JObject shell ? F(shell, "half_width") : mouthWidth * 0.5f,
                MouthWidth = mouthWidth, MouthHeight = F((JObject)n["mouth"], "height"),
                Tunnel = ((JArray)n["tunnel"]).Select(V).ToArray(), TunnelHeight = F(n, "tunnel_height"),
                Chamber = ReadBox((JObject)n["chamber"]), Ledge = ReadBox((JObject)n["ledge"]),
                Chimney = ((JArray)chimney["path"]).Select(V).ToArray(), ChimneyWidth = F(chimney, "width"),
                ShellFbx = n["shell"] is JObject s1 ? (string)s1["fbx"] : null,
                PartsFile = n["shell"] is JObject s3 ? (string)s3["parts"] : null,
                ShellMouthFloor = n["shell"] is JObject s2 ? F(s2, "mouth_floor") : 0f,
                BlockWidth = n["block"] is JObject b1 ? F(b1, "width") : 0f,
                BlockFront = n["block"] is JObject b2 ? F(b2, "front") : 0f,
            };
        }

        private static IEnumerable<(string id, JObject numbers)> Entries(JObject file, string block)
        {
            if (!(file[block] is JObject o)) yield break;
            foreach (JProperty p in o.Properties())
                if (!p.Name.StartsWith("_", StringComparison.Ordinal) && p.Value is JObject numbers) yield return (p.Name, numbers);
        }

        private static float[] Numbers(JObject n, string key)
        {
            if (!(n?[key] is JArray a) || a.Any(t => t.Type != JTokenType.Float && t.Type != JTokenType.Integer))
                throw new FormatException($"'{key}' must be a list of numbers");
            return a.Select(t => (float)t).ToArray();
        }

        private static float F(JObject n, string key)
        {
            JToken t = n?[key];
            if (t == null || (t.Type != JTokenType.Float && t.Type != JTokenType.Integer)) throw new FormatException($"'{key}' must be a number");
            return (float)t;
        }

        private static bool Point(IReadOnlyDictionary<string, JObject> features, string id, out Vector2 at)
        {
            at = default;
            if (id == null || !features.TryGetValue(id, out JObject f) || f["x"] == null || f["z"] == null) return false;
            at = new Vector2((float)f["x"], (float)f["z"]);
            return true;
        }

        private static bool Rect(IReadOnlyDictionary<string, JObject> features, string id, out Vector2 center, out Vector2 size)
        {
            size = default;
            if (!Point(features, id, out center) || features[id]["w"] == null || features[id]["d"] == null) return false;
            size = new Vector2((float)features[id]["w"], (float)features[id]["d"]);
            return true;
        }

        private static bool Line(IReadOnlyDictionary<string, JObject> features, string id, out Vector2[] line)
        {
            line = null;
            if (id == null || !features.TryGetValue(id, out JObject f) || !(f["points"] is JArray points) || points.Count < 2) return false;
            line = points.Select(p => new Vector2((float)p[0], (float)p[1])).ToArray();
            return true;
        }
    }
}
