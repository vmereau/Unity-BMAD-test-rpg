using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The plan of the Area 1 east shore (<c>docs/World/Areas/area-001/east-shore.json</c>): the rocks of the lake shore
    /// and of the boss garden's wall, the bank's new shape with its gravel shelf and ramp, and the garden's invisible
    /// walls. Reads and checks the file, and works out heights; no scene, no asset.
    /// </summary>
    public static class EastShoreRules
    {
        public const string FILE = "docs/World/Areas/area-001/east-shore.json";
        public const int VERSION = 1;
        public const float MAX_RAMP_DEGREES = 30f;
        /// <summary>Metres inside the plot's border over which the new ground eases into the old.</summary>
        public const float PLOT_EASE = 3f;
        /// <summary>Names the place command gives its own children of EastBank: no group may take one.</summary>
        internal static readonly string[] Reserved = { "Layout_EastShore", "GardenWalls" };

        public struct Rock
        {
            public string Prefab;
            /// <summary>World x, z of the middle of its bounds, and the world height of its top.</summary>
            public Vector2 At;
            public float Top;
            public float Yaw;
            /// <summary>Degrees about x and z, before the yaw.</summary>
            public Vector2 Tilt;
            public float Scale;
        }

        public struct Group
        {
            public string Name;
            public Rock[] Rocks;
        }

        /// <summary>An upright box from one point to another, on the world's x, z.</summary>
        public struct Wall
        {
            public string Name;
            public Vector2 From, To;
            public float Bottom, Top, Thickness;
        }

        /// <summary>One point of the bank's edge: where the level ground ends, and how far out the slope meets the water.</summary>
        public struct BankPoint
        {
            public Vector2 At;
            public float Run;
        }

        public sealed class Plan
        {
            public float Water;
            /// <summary>Nothing outside this x, z window changes.</summary>
            public Rect Plot;
            public BankPoint[] Bank;
            public float BankTop, BankEase;
            public Vector2 ShelfCentre, ShelfHalf;
            public float ShelfYaw, ShelfLevel, ShelfSide, ApronDegrees, ApronTo;
            public Vector2 RampFrom, RampTo;
            public float RampHalf, RampTop, RampSide;
            public Group[] Groups;
            public Wall[] Walls;

            public float RampDegrees => Mathf.Atan2(RampTop - ShelfLevel, (RampTo - RampFrom).magnitude) * Mathf.Rad2Deg;

            public int RockCount
            {
                get
                {
                    int count = 0;
                    foreach (Group group in Groups) count += group.Rocks.Length;
                    return count;
                }
            }
        }

        /// <summary>Reads the plan. False, with what is wrong, when a field is missing or malformed.</summary>
        public static bool TryRead(JObject json, out Plan plan, out string problem)
        {
            plan = null;
            if (json == null) return Fail("no plan", out problem);
            if (!Whole(json["version"], out int version) || version != VERSION) return Fail($"'version' must be {VERSION}", out problem);
            var read = new Plan();
            if (!Number(json["water"], out read.Water)) return Fail("'water' must be a number", out problem);
            if (!(json["plot"] is JObject plot) || !Pair(plot["x"], out Vector2 px) || !Pair(plot["z"], out Vector2 pz) || px.x >= px.y || pz.x >= pz.y)
                return Fail("'plot' needs x and z as [from, to]", out problem);
            read.Plot = Rect.MinMaxRect(px.x, pz.x, px.y, pz.y);

            if (!(json["bank"] is JObject bank) || !Number(bank["top"], out read.BankTop) || !Number(bank["ease"], out read.BankEase) || read.BankEase <= 0f
                || !(bank["line"] is JArray line) || line.Count < 2)
                return Fail("'bank' needs top, ease (over 0) and a line of at least two points", out problem);
            if (read.BankTop <= read.Water) return Fail("'bank' top must be over the water", out problem);
            read.Bank = new BankPoint[line.Count];
            for (int i = 0; i < line.Count; i++)
            {
                if (!(line[i] is JArray point) || point.Count != 3 || !Finite(point) || (float)point[2] <= 0f)
                    return Fail("every 'bank' point must be [x, z, run], run over 0", out problem);
                read.Bank[i] = new BankPoint { At = new Vector2((float)point[0], (float)point[1]), Run = (float)point[2] };
                if (i > 0 && (read.Bank[i].At - read.Bank[i - 1].At).sqrMagnitude < 0.01f) return Fail("two 'bank' points are the same", out problem);
            }

            if (!(json["shelf"] is JObject shelf) || !Pair(shelf["centre"], out read.ShelfCentre) || !Pair(shelf["half"], out read.ShelfHalf)
                || !Number(shelf["yaw"], out read.ShelfYaw) || !Number(shelf["level"], out read.ShelfLevel) || !Number(shelf["side"], out read.ShelfSide)
                || !Number(shelf["apron"], out read.ApronDegrees) || !Number(shelf["apronTo"], out read.ApronTo))
                return Fail("'shelf' needs centre, half, yaw, level, side, apron and apronTo", out problem);
            if (read.ShelfLevel <= read.Water || read.ApronTo >= read.Water) return Fail("'shelf' must lie over the water and its apron end under it", out problem);
            if (read.ShelfHalf.x <= 0f || read.ShelfHalf.y <= 0f) return Fail("'shelf' half sizes must be over 0", out problem);
            if (!Slope(read.ShelfSide) || !Slope(read.ApronDegrees)) return Fail("'shelf' side and apron must be between 1 and 80 degrees", out problem);

            if (!(json["ramp"] is JObject ramp) || !Pair(ramp["from"], out read.RampFrom) || !Pair(ramp["to"], out read.RampTo) || !Number(ramp["half"], out read.RampHalf)
                || !Number(ramp["top"], out read.RampTop) || !Number(ramp["side"], out read.RampSide) || !Slope(read.RampSide) || read.RampHalf <= 0f
                || (read.RampTo - read.RampFrom).sqrMagnitude < 0.01f)
                return Fail("'ramp' needs from, to, half, top and side", out problem);
            if (read.RampTop <= read.ShelfLevel || read.RampDegrees > MAX_RAMP_DEGREES)
                return Fail(string.Format(System.Globalization.CultureInfo.InvariantCulture, "'ramp' climbs at {0:F1} degrees; at most {1}, and upward from the shelf", read.RampDegrees, MAX_RAMP_DEGREES), out problem);

            if (!TryGroups(json["groups"], read, out problem) || !TryWalls(json["walls"], read, out problem)) return false;

            plan = read;
            problem = null;
            return true;
        }

        private static bool TryGroups(JToken token, Plan read, out string problem)
        {
            if (!(token is JArray groups) || groups.Count == 0) return Fail("no list 'groups'", out problem);
            read.Groups = new Group[groups.Count];
            var names = new HashSet<string>();
            for (int g = 0; g < groups.Count; g++)
            {
                if (!(groups[g] is JObject group) || !Text(group["name"]) || !(group["rocks"] is JArray rocks) || rocks.Count == 0)
                    return Fail("every 'groups' entry needs a name and a list of rocks", out problem);
                string name = (string)group["name"];
                if (!names.Add(name)) return Fail($"two groups are called '{name}'", out problem);
                if (System.Array.IndexOf(Reserved, name) >= 0) return Fail($"a group may not be called '{name}': the command uses that name", out problem);
                var stones = new Rock[rocks.Count];
                for (int i = 0; i < stones.Length; i++)
                {
                    var stone = new Rock();
                    if (!(rocks[i] is JObject rock) || !Text(rock["prefab"]) || !Pair(rock["at"], out stone.At) || !Number(rock["top"], out stone.Top)
                        || !Number(rock["yaw"], out stone.Yaw) || !Pair(rock["tilt"], out stone.Tilt) || !Number(rock["scale"], out stone.Scale) || stone.Scale <= 0f)
                        return Fail($"group '{name}': every rock needs prefab, at [x, z], top, yaw, tilt [x, z] and scale (over 0)", out problem);
                    stone.Prefab = (string)rock["prefab"];
                    stones[i] = stone;
                }
                read.Groups[g] = new Group { Name = name, Rocks = stones };
            }
            problem = null;
            return true;
        }

        private static bool TryWalls(JToken token, Plan read, out string problem)
        {
            if (!(token is JArray walls) || walls.Count == 0) return Fail("no list 'walls'", out problem);
            read.Walls = new Wall[walls.Count];
            for (int i = 0; i < walls.Count; i++)
            {
                var wall = new Wall();
                if (!(walls[i] is JObject box) || !Text(box["name"]) || !Pair(box["from"], out wall.From) || !Pair(box["to"], out wall.To) || !Number(box["bottom"], out wall.Bottom)
                    || !Number(box["top"], out wall.Top) || !Number(box["thickness"], out wall.Thickness) || wall.Top <= wall.Bottom || wall.Thickness <= 0f
                    || (wall.To - wall.From).sqrMagnitude < 0.01f)
                    return Fail("every 'walls' entry needs name, from, to, bottom, top (over bottom) and thickness", out problem);
                wall.Name = (string)box["name"];
                read.Walls[i] = wall;
            }
            problem = null;
            return true;
        }

        /// <summary>
        /// The ground's new height at a point that stood at <paramref name="old"/>: the bank falls from its edge to the
        /// water over each point's run (and on at the same grade until it meets the old bed), then the ramp and the
        /// shelf are cut through it, their sides at their own grade. Eased into the old ground at the plot's border, unchanged outside.
        /// </summary>
        public static float Height(Plan plan, Vector2 p, float old)
        {
            if (!plan.Plot.Contains(p)) return old;
            float h = BankHeight(plan, p, old);
            h = RampHeight(plan, p, h);
            h = ShelfHeight(plan, p, h);
            float inside = Mathf.Min(Mathf.Min(p.x - plan.Plot.xMin, plan.Plot.xMax - p.x), Mathf.Min(p.y - plan.Plot.yMin, plan.Plot.yMax - p.y));
            return Mathf.Lerp(old, h, Mathf.SmoothStep(0f, 1f, inside / PLOT_EASE));
        }

        private static float BankHeight(Plan plan, Vector2 p, float old)
        {
            float best = float.MaxValue, out_ = 0f, run = 1f, along = 0f, total = 0f;
            for (int i = 0; i + 1 < plan.Bank.Length; i++)
            {
                Vector2 a = plan.Bank[i].At, b = plan.Bank[i + 1].At, d = b - a;
                float length = d.magnitude, t = Mathf.Clamp01(Vector2.Dot(p - a, d) / (length * length));
                Vector2 off = p - (a + d * t);
                if (off.sqrMagnitude < best)
                {
                    best = off.sqrMagnitude;
                    // the line runs from the north-west to the south-east: the lake is on its left
                    out_ = Mathf.Sign(d.x * off.y - d.y * off.x) * off.magnitude;
                    run = Mathf.Lerp(plan.Bank[i].Run, plan.Bank[i + 1].Run, t);
                    along = total + length * t;
                }
                total += length;
            }
            if (out_ <= 0f) return old;
            float grade = (plan.BankTop - plan.Water) / run;
            float slope = plan.BankTop - grade * out_;
            float target = out_ < run ? slope : Mathf.Max(old, slope);
            float ends = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(along, total - along) / plan.BankEase));
            return Mathf.Lerp(old, target, ends);
        }

        private static float RampHeight(Plan plan, Vector2 p, float h)
        {
            Vector2 d = plan.RampTo - plan.RampFrom;
            float t = Mathf.Clamp01(Vector2.Dot(p - plan.RampFrom, d) / d.sqrMagnitude);
            float beside = Mathf.Max(0f, (p - (plan.RampFrom + d * t)).magnitude - plan.RampHalf);
            float level = Mathf.Lerp(plan.RampTop, plan.ShelfLevel, t), reach = beside * Tan(plan.RampSide);
            return Mathf.Clamp(h, level - reach, level + reach);
        }

        private static float ShelfHeight(Plan plan, Vector2 p, float h)
        {
            Vector2 local = Turn(p - plan.ShelfCentre, plan.ShelfYaw);
            float beside = new Vector2(Mathf.Max(0f, Mathf.Abs(local.x) - plan.ShelfHalf.x), Mathf.Max(0f, Mathf.Abs(local.y) - plan.ShelfHalf.y)).magnitude;
            float apron = (plan.ShelfLevel - plan.ApronTo) / Tan(plan.ApronDegrees);
            float low = beside <= apron ? plan.ShelfLevel - beside * Tan(plan.ApronDegrees) : plan.ApronTo - (beside - apron) * Tan(plan.ShelfSide);
            return Mathf.Clamp(h, low, plan.ShelfLevel + beside * Tan(plan.ShelfSide));
        }

        private static Vector2 Turn(Vector2 v, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        private static float Tan(float degrees) => Mathf.Tan(degrees * Mathf.Deg2Rad);

        private static bool Slope(float degrees) => degrees >= 1f && degrees <= 80f;

        private static bool Fail(string what, out string problem)
        {
            problem = what;
            return false;
        }

        private static bool Text(JToken token) => token != null && token.Type == JTokenType.String && ((string)token).Length > 0;

        private static bool Number(JToken token, out float value)
        {
            bool ok = Finite(token);
            value = ok ? (float)token : 0f;
            return ok;
        }

        /// <summary>A number that is not NaN or infinite (Json.NET reads both): neither may reach a height or a pose.</summary>
        private static bool Finite(JToken token) => GuardPostBuilder.IsNumber(token) && !float.IsNaN((float)token) && !float.IsInfinity((float)token);

        private static bool Finite(JArray array)
        {
            foreach (JToken value in array)
                if (!Finite(value)) return false;
            return true;
        }

        private static bool Whole(JToken token, out int value)
        {
            bool ok = token != null && token.Type == JTokenType.Integer;
            value = ok ? (int)token : 0;
            return ok;
        }

        private static bool Pair(JToken token, out Vector2 value)
        {
            bool ok = token is JArray array && array.Count == 2 && Finite(array);
            value = ok ? new Vector2((float)token[0], (float)token[1]) : default;
            return ok;
        }
    }
}
