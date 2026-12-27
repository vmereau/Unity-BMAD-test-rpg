using System.Collections.Generic;
using Game.Core;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// What stands and lies among the Old Beeches (spec-area-1-design-old-beeches): the watchtower's massing, the split beech, the
    /// fallen giants, and the hunter's snares along the loop, which stop having stakes on the way to the plateau. Built by
    /// <see cref="Area1SitesBuilder"/> under its root <see cref="ROOT"/>. Optional: a missing feature or prefab is named in one
    /// warning and only its part is left out. Every place here has its own <c>clear</c> in wilds.json's <c>old-beeches</c> region.
    /// </summary>
    public static class Area1OldBeeches
    {
        private const string TAG = "[OldBeeches]";
        internal const string ROOT = "OldBeeches";
        internal const string LOOP = "wild-high-loop", TOWER = "wild-watchtower", SPLIT = "wild-split-beech";
        internal const string GIANT_PREFAB = "Wood_FallenGiant", SPLIT_PREFAB = "Wood_SplitBeech";
        private const string ANCIENT = "Assets/_Game/Art/Materials/Blockout_AncientDark.mat";   // darker than the ruins: at 100 to 370 m the pale blockout stone is the haze's own grey
        private const float GIANT_LENGTH = 19f;
        internal const string QUEST_SNARES = "/Quests/SnareLine/";

        /// <summary>The middle of each fallen trunk and its turn; at 0 the roots lie to the west. Along the slope, off every path.</summary>
        public static readonly (Vector2 at, float yaw)[] Giants =
        {
            (new Vector2(-44f, 226f), 75f), (new Vector2(-78f, 296f), 150f), (new Vector2(-22f, 306f), 0f),
            (new Vector2(-196f, 304f), 15f), (new Vector2(-56f, 196f), 30f), (new Vector2(-22f, 172f), 255f),
        };

        /// <summary>
        /// The hunter's line of snares: metres along the loop from the camp, metres to its right. Set near the camp, sprung and
        /// empty as far as the split beech, then only the holes their stakes stood in.
        /// </summary>
        public static readonly (string name, float along, float side, string prefab)[] Snares =
        {
            ("Snare_Set_0", 12f, 2.2f, "Wood_Snare_Set"), ("Snare_Set_1", 25f, -2.4f, "Wood_Snare_Set"), ("Snare_Set_2", 38f, 2.3f, "Wood_Snare_Set"),
            ("Snare_Empty_0", 62f, -2.3f, "Wood_Snare_Empty"), ("Snare_Empty_1", 88f, 2.2f, "Wood_Snare_Empty"), ("Snare_Empty_2", 116f, 2.4f, "Wood_Snare_Empty"),
            ("Snare_Gone_0", 150f, -2.0f, "Wood_Snare_Gone"), ("Snare_Gone_1", 200f, 1.9f, "Wood_Snare_Gone"), ("Snare_Gone_2", 250f, -2.0f, "Wood_Snare_Gone"),
            ("Snare_Gone_3", 300f, 1.9f, "Wood_Snare_Gone"),
        };

        internal static void Build(IReadOnlyDictionary<string, JObject> features, Terrain terrain, Material stone, Transform root)
        {
            var missing = new List<string>();
            if (features.TryGetValue(TOWER, out JObject tower) && Area1BlockoutBuilder.HasPosition(tower))
            {
                var ancient = AssetDatabase.LoadAssetAtPath<Material>(ANCIENT);
                BuildTower(Area1BlockoutBuilder.Position(tower), terrain, ancient != null ? ancient : stone, root);
            }
            else missing.Add($"layout feature '{TOWER}'");

            Vector2[] loop = features.TryGetValue(LOOP, out JObject path) && Area1BlockoutBuilder.HasPoints(path) ? Area1BlockoutBuilder.Points(path) : null;
            if (loop == null) missing.Add($"layout feature '{LOOP}'");

            if (!features.TryGetValue(SPLIT, out JObject split) || !Area1BlockoutBuilder.HasPosition(split)) missing.Add($"layout feature '{SPLIT}'");
            else if (Place(SPLIT_PREFAB, "SplitBeech", root, missing) is Transform beech)
            {
                Vector2 at = Area1BlockoutBuilder.Position(split);
                // Its opening, along the model's z, looks at the nearest corner of the loop.
                Vector2 look = loop == null ? Vector2.up : Nearest(loop, at) - at;
                beech.SetPositionAndRotation(Area1Wilds.At(at, Area1BlockoutBuilder.Ground(terrain, at) - 0.08f), Area1BlockoutBuilder.Yaw(look));
            }

            Transform giants = Holder("FallenGiants", root), snares = Holder("Snares", root);
            for (int i = 0; i < Giants.Length; i++)
                if (Place(GIANT_PREFAB, $"FallenGiant_{i}", giants, missing) is Transform giant)
                {
                    (Vector3 position, Quaternion turn) = Lying(Giants[i].at, Giants[i].yaw, p => Area1BlockoutBuilder.Ground(terrain, p));
                    giant.SetPositionAndRotation(position, turn);
                }
            if (loop != null)
                foreach ((string name, float along, float side, string prefab) in Snares)
                {
                    if (GameObject.Find(QUEST_SNARES + name) != null) continue;   // Esteban's six (quest SnareLine) stand under their quest: the player checks them
                    if (!Area1BlackFirs.TryBeside(loop, along, side, out Vector2 at, out Vector2 toPath)) { missing.Add($"{name} (past the loop's end)"); continue; }
                    if (Place(prefab, name, snares, missing) is Transform snare)
                        // The noose hangs across the model's x, which runs along the path: it is seen open by whoever walks there.
                        snare.SetPositionAndRotation(Area1Wilds.At(at, Area1BlockoutBuilder.Ground(terrain, at)), Area1BlockoutBuilder.Yaw(toPath));
                }
            if (missing.Count > 0) GameLog.Warn(TAG, $"Left out, missing: {string.Join(", ", missing)}.");
        }

        /// <summary>Where a trunk of <see cref="GIANT_LENGTH"/> whose middle is <paramref name="at"/> starts, and its turn: laid along the ground from its roots to its top.</summary>
        public static (Vector3 position, Quaternion turn) Lying(Vector2 at, float yaw, System.Func<Vector2, float> ground)
        {
            Vector3 way = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            var flat = new Vector2(way.x, way.z);
            Vector2 roots = at - flat * (GIANT_LENGTH * 0.5f), top = at + flat * (GIANT_LENGTH * 0.5f);
            Vector3 from = Area1Wilds.At(roots, ground(roots)), to = Area1Wilds.At(top, ground(top));
            return (from, Quaternion.LookRotation(Vector3.Cross(to - from, Vector3.up), Vector3.Cross(Vector3.Cross(to - from, Vector3.up), to - from)));
        }

        private static Vector2 Nearest(Vector2[] line, Vector2 at)
        {
            Vector2 best = line[0];
            foreach (Vector2 p in line) if ((p - at).sqrMagnitude < (best - at).sqrMagnitude) best = p;
            return best;
        }

        private static Transform Holder(string name, Transform parent)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            return holder;
        }

        private static Transform Place(string prefab, string name, Transform parent, List<string> missing)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Area1WoodPlanter.TREES + prefab + ".prefab");
            if (model == null) { missing.Add($"{name} ({prefab}: Tools/World/Build Area 1 Old Beeches)"); return null; }
            var placed = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            placed.name = name;
            return placed.transform;
        }

        // ----------------------------------------------------------------------------------- the watchtower

        // 8 m square, its north-west corner 20 m high (L7: what the hunting camp and the arrival road see); a stair of the
        // player's own step height winds up the inside to an open platform at 12 m, whose broken parapet looks over the valley.
        internal const float TOWER_TOP = 20f, PLATFORM = 12.1f;
        private const float HALF = 4f, WALL = 1f, INNER = HALF - WALL, STAIR = 1.4f, SLAB = 0.35f, FLOOR = 0.1f, FOOT = -2.2f;
        private const float PAVING = 0.22f, DOORSTEP = 0.02f;   // the floor lies over the ground's highest point inside; a step in the doorway, each rise under the player's 0.3 m
        private const float DOOR = 2.7f, RISE = 0.25f, PARAPET = 1f, KERB = 0.3f, NOTCH = 1.4f;
        private const int STEPS = 10;

        /// <summary>Heights of the eight metre-wide stretches of each wall, clockwise seen from above: north from the west, east from the north, south from the east, west from the south.</summary>
        private static readonly float[][] Tops =
        {
            new[] { 20f, 20f, 19.2f, 17.4f, 15.8f, 14.4f, 13.6f, 13.3f },
            new[] { 13.3f, 13.1f, 13.1f, 13.1f, 13.1f, 13.1f, 13.6f, 14.1f },
            new[] { 14.1f, 13.4f, 13.1f, 13.1f, 13.1f, 13.1f, 13.3f, 13.8f },
            new[] { 13.8f, 13.2f, 13.1f, 13.6f, 15.2f, 17.1f, 18.8f, 20f },
        };

        private static void BuildTower(Vector2 centre, Terrain terrain, Material stone, Transform root)
        {
            Transform tower = Area1Stoneworks.Group("Watchtower", root, centre, 0f, terrain);
            Area1RemoteSites.Local("Floor", tower, stone, new Vector3(0f, (PAVING + FOOT) * 0.5f, 0f), new Vector3(INNER * 2f, PAVING - FOOT, INNER * 2f));
            Area1RemoteSites.Local("Doorstep", tower, stone, new Vector3(HALF - 0.1f, (DOORSTEP + FOOT) * 0.5f, 0f), new Vector3(WALL + 0.8f, DOORSTEP - FOOT, 2f));

            string[] names = { "North", "East", "South", "West" };
            for (int side = 0; side < 4; side++)
            {
                Transform wall = Holder("Wall_" + names[side], tower);
                wall.localRotation = Quaternion.Euler(0f, side * 90f, 0f);   // each wall is laid as the north one, west to east
                for (int i = 0; i < 8; i++)
                {
                    if (i == 7) continue;   // a corner belongs to the wall that starts there
                    float x = -HALF + i + 0.5f, top = Tops[side][i];
                    bool door = side == 1 && (i == 3 || i == 4);
                    float bottom = door ? DOOR : FOOT;
                    Area1RemoteSites.Local($"Wall_{i}", wall, stone, new Vector3(x, (top + bottom) * 0.5f, HALF - WALL * 0.5f), new Vector3(1f, top - bottom, WALL));
                }
            }

            // Five flights round the inside: along the south wall, then west, north, east (over the door) and south again.
            Transform stair = Holder("Stair", tower);
            Vector2[] corners = { new Vector2(1f, -1f), new Vector2(-1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f) };
            float at = INNER - STAIR * 0.5f, run = (INNER - STAIR) * 2f / STEPS, y = FLOOR;
            for (int flight = 0; flight < 5; flight++)
            {
                Vector2 a = corners[flight % 4] * at, b = corners[(flight + 1) % 4] * at, way = (b - a).normalized;
                Transform group = Holder($"Flight_{flight}", stair);
                bool last = flight == 4;
                for (int i = 0; i < STEPS; i++)
                {
                    y = last ? Mathf.Min(y + RISE, PLATFORM) : y + RISE;
                    Vector2 p = a + way * (STAIR * 0.5f + run * (i + 0.5f));
                    float under = flight == 0 ? FOOT : y - RISE - SLAB;
                    Area1RemoteSites.Local($"Step_{i}", group, stone, new Vector3(p.x, (y + under) * 0.5f, p.y), Size(way, run, y - under));
                }
                if (last) break;
                float slab = flight == 0 ? y - FOOT : SLAB;
                Area1RemoteSites.Local($"Landing_{flight}", stair, stone, new Vector3(b.x, y - slab * 0.5f, b.y), new Vector3(STAIR, slab, STAIR));
            }

            // The platform covers all but the last flight's strip, the landing it starts from and, for the head of whoever
            // comes up the flight before, a notch over that flight's last steps.
            float edge = -INNER + STAIR, notch = edge + NOTCH, side0 = INNER - STAIR;
            Transform platform = Holder("Platform", tower);
            void Slab(string name, float x0, float x1, float z0, float z1) =>
                Area1RemoteSites.Local(name, platform, stone, new Vector3((x0 + x1) * 0.5f, PLATFORM - SLAB * 0.5f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, SLAB, z1 - z0));
            void Kerb(string name, float x0, float x1, float z0, float z1) =>
                Area1RemoteSites.Local(name, platform, stone, new Vector3((x0 + x1) * 0.5f, PLATFORM + PARAPET * 0.5f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, PARAPET, z1 - z0));
            Slab("Slab", -INNER, INNER, notch, INNER);
            Slab("Slab_South", -INNER, side0, edge, notch);
            Slab("Slab_Stairhead", -INNER, edge, -INNER, edge);
            Kerb("Kerb", edge, side0, edge, edge + KERB);
            Kerb("Kerb_Side", side0 - KERB, side0, edge + KERB, notch);
            Kerb("Kerb_Notch", side0 - KERB, INNER, notch, notch + KERB);

            // What fell from the open corner lies at the foot, on the side the loop does not use.
            (Vector3 local, Vector3 size, Vector3 euler)[] rubble =
            {
                (new Vector3(-6.4f, 0.5f, 2.4f), new Vector3(1.9f, 1.2f, 1.3f), new Vector3(8f, 25f, 12f)),
                (new Vector3(-5.6f, 0.3f, -1.2f), new Vector3(1.2f, 0.9f, 1.0f), new Vector3(-10f, 60f, 5f)),
                (new Vector3(-3.0f, 0.4f, 6.1f), new Vector3(2.3f, 1.0f, 1.2f), new Vector3(6f, -15f, -14f)),
                (new Vector3(-7.9f, 0.1f, 4.9f), new Vector3(1.1f, 0.7f, 0.9f), new Vector3(15f, 40f, 0f)),
            };
            Transform fallen = Holder("Rubble", tower);
            for (int i = 0; i < rubble.Length; i++)
            {
                Vector3 local = rubble[i].local;
                local.y += Area1BlockoutBuilder.Ground(terrain, centre + new Vector2(local.x, local.z)) - tower.position.y;
                Area1RemoteSites.Local($"Block_{i}", fallen, stone, local, rubble[i].size).localRotation = Quaternion.Euler(rubble[i].euler);
            }
        }

        private static Vector3 Size(Vector2 way, float along, float high) =>
            Mathf.Abs(way.x) > 0.5f ? new Vector3(along, high, STAIR) : new Vector3(STAIR, high, along);
    }
}
