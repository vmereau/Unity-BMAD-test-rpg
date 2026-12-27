using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.World;
using Newtonsoft.Json.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The Halt, the Free Workers' hidden camp, as graybox massing (spec-area-1-design-the-halt): the stone piles that lead to it,
    /// the barred door in its cleft, the camp on the plateau, the lookout and its ladder, the old way under its rockfall. Its ground
    /// and stream come from <see cref="Area1HollowRules"/>. Built under <see cref="ROOT"/> by <see cref="Area1SitesBuilder"/>, or alone
    /// by the menu command, until /world:build-site takes it to its final look.
    /// </summary>
    public static class Area1Halt
    {
        private const string TAG = "[Halt]";
        internal const string ROOT = "Halt";
        internal const string SITE = "wild-halt", DOOR = "wild-halt-door", LOOKOUT = "wild-halt-lookout", TRAIL = "wild-halt-trail", LOST_MAN = "wild-lost-man";
        private const string STEPS = "steps", LOOKOUT_WAY = "lookout-way", LEDGE = "lookout";   // the walks of the hollow the pieces stand on
        private const string LADDER_CONFIG = "Assets/_Game/Data/Config/LadderConfig.asset", LADDER_EVENT = "Assets/_Game/Data/Events/OnLadderRequested.asset";
        private const float BURY = 0.4f, DOOR_HEIGHT = 3f, DOOR_LEAF = 1.8f, LADDER_GAP = 0.18f, ROCK_LEAN = 3f, STAGE_REACH = 1.6f;
        private const float HALO_TALL = 3f;   // no higher than the flame: with every tree gone, the fort tower would see more than that over the rim

        private static readonly Vector2 Fire = new Vector2(-57f, -365f);

        /// <summary>The stone huts: middle, size (door side first), turn, beds. Thirteen beds: the eleven men, the lost man's, and one free.</summary>
        internal static readonly (string name, Vector2 at, Vector2 size, float yaw, int beds)[] Huts =
        {
            ("Hut_Rowan", new Vector2(-63.4f, -375.3f), new Vector2(5.2f, 4.6f), 10f, 3),
            ("Hut_Back", new Vector2(-48.6f, -377.2f), new Vector2(6f, 4.6f), 0f, 4),
            ("Hut_Middle", new Vector2(-46.6f, -365f), new Vector2(5f, 4.4f), 180f, 3),
            ("Hut_Spring", new Vector2(-34.8f, -365.4f), new Vector2(4.6f, 3.6f), -90f, 3),
        };

        [MenuItem("Tools/World/Place Area 1 Halt")]
        public static void Place()
        {
            if (EditorApplication.isPlaying) { GameLog.Error(TAG, "Leave play mode first; nothing changed."); return; }
            GameObject blockout = GameObject.Find(Area1SitesBuilder.BLOCKOUT_ROOT);
            Terrain terrain = Terrain.activeTerrain;
            if (blockout == null || terrain == null) { GameLog.Error(TAG, $"Need {Area1SitesBuilder.BLOCKOUT_ROOT} and an active terrain; nothing changed."); return; }
            if (!Area1BlockoutBuilder.TryReadLayout(out Dictionary<string, JObject> features, out string problem)) { GameLog.Error(TAG, $"{problem}; nothing changed."); return; }
            var warnings = new List<string>();
            Area1HollowRules hollow = Area1HollowRules.Load(features, warnings).FirstOrDefault(h => h.Id == SITE);
            foreach (string warning in warnings) GameLog.Warn(TAG, $"{warning}.");
            if (hollow == null) { GameLog.Error(TAG, $"No usable '{SITE}' in {Area1WildsRules.FILE}; nothing changed."); return; }
            if (!Area1HandEdits.TryLoad(out Area1HandEdits edits, out problem) || !CanBuild(hollow, terrain, out problem)) { GameLog.Error(TAG, $"{problem.TrimEnd('.')}; nothing changed."); return; }
            Transform old = blockout.transform.Find(ROOT);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            Transform root = Area1Wilds.Group(ROOT, blockout.transform);
            Build(features, hollow, terrain, root);
            edits.Apply(blockout.transform, path => path == ROOT || path.StartsWith(ROOT + "/", System.StringComparison.Ordinal));
            EditorSceneManager.MarkSceneDirty(blockout.scene);
            GameLog.Info(TAG, $"{ROOT} placed: {root.childCount} pieces. Rebake the NavMesh, then save.");
        }

        /// <summary>What <see cref="Build"/> can't do without. Ask before the old root goes: a build has no undo.</summary>
        internal static bool CanBuild(Area1HollowRules hollow, Terrain terrain, out string problem)
        {
            string absent = new[] { Area1SitesBuilder.TIMBER, Area1SitesBuilder.STONE, Area1SitesBuilder.CANVAS, Area1SitesBuilder.WATER, Area1SitesBuilder.GLOW }
                .FirstOrDefault(path => AssetDatabase.LoadAssetAtPath<Material>(path) == null);
            if (absent == null && AssetDatabase.LoadAssetAtPath<DayNightConfigSO>(Area1SitesBuilder.DAY_NIGHT) == null) absent = Area1SitesBuilder.DAY_NIGHT;
            // The camp stands on its plateau: on a terrain without it, every piece would hang on the mountain's face.
            float floor = Area1BlockoutBuilder.Ground(terrain, Fire);
            problem = absent != null ? $"{absent} is missing"
                : Mathf.Abs(floor - hollow.Floor) > 0.5f ? $"The ground at the fire is at {floor:0.0} m, not {hollow.Floor:0.0}: run Tools/World/Build Area 1 Terrain first"
                : null;
            return problem == null;
        }

        /// <summary>Builds into the empty <paramref name="root"/>, once <see cref="CanBuild"/> said yes. With <paramref name="scan"/> (a hand-edit scan's clone) no asset is written.</summary>
        internal static void Build(IReadOnlyDictionary<string, JObject> features, Area1HollowRules hollow, Terrain terrain, Transform root, bool scan = false)
        {
            Material timber = AssetDatabase.LoadAssetAtPath<Material>(Area1SitesBuilder.TIMBER), stone = AssetDatabase.LoadAssetAtPath<Material>(Area1SitesBuilder.STONE),
                canvas = AssetDatabase.LoadAssetAtPath<Material>(Area1SitesBuilder.CANVAS), water = AssetDatabase.LoadAssetAtPath<Material>(Area1SitesBuilder.WATER),
                glow = AssetDatabase.LoadAssetAtPath<Material>(Area1SitesBuilder.GLOW);
            var dayNight = AssetDatabase.LoadAssetAtPath<DayNightConfigSO>(Area1SitesBuilder.DAY_NIGHT);
            var missing = new List<string>();
            if (features.TryGetValue(TRAIL, out JObject trail) && Area1BlockoutBuilder.HasPoints(trail)) BuildPiles(Area1BlockoutBuilder.Points(trail), terrain, stone, root);
            else missing.Add($"layout feature '{TRAIL}'");

            Area1HollowRules.Walk steps = hollow.Walks.FirstOrDefault(w => w.Id == STEPS), way = hollow.Walks.FirstOrDefault(w => w.Id == LOOKOUT_WAY),
                ledge = hollow.Walks.FirstOrDefault(w => w.Id == LEDGE);
            if (steps != null && features.TryGetValue(DOOR, out JObject door) && Area1BlockoutBuilder.HasPosition(door))
                BuildDoor(Area1BlockoutBuilder.Position(door), steps, terrain, timber, root);
            else missing.Add($"layout feature '{DOOR}' or the walk '{STEPS}'");

            BuildCamp(hollow, terrain, timber, stone, canvas, water, glow, dayNight, root);
            if (way != null && ledge != null && features.TryGetValue(LOOKOUT, out JObject lookout) && Area1BlockoutBuilder.HasPosition(lookout))
                BuildLookout(Area1BlockoutBuilder.Position(lookout), way, ledge.Heights[0], terrain, timber, stone, root, missing, scan);
            else missing.Add($"layout feature '{LOOKOUT}' or the walk '{LOOKOUT_WAY}' or '{LEDGE}'");

            if (features.TryGetValue(LOST_MAN, out JObject man) && Area1BlockoutBuilder.HasPosition(man))
            {
                Transform body = Area1Stoneworks.Group("LostMan", root, Area1BlockoutBuilder.Position(man), 70f, terrain);
                Area1RemoteSites.Thin("Body", body, canvas, new Vector3(0f, 0.14f, 0f), new Vector3(0.5f, 0.28f, 1.75f));
            }
            else missing.Add($"layout feature '{LOST_MAN}'");

            // Without its numbers the reader has already said why.
            if (hollow.Stream != null) Area1Wilds.BuildStream(hollow.Stream, features, terrain, timber, stone, water, null, Area1Wilds.Group("Stream", root));
            if (missing.Count > 0) GameLog.Warn(TAG, $"Left out, missing: {string.Join(", ", missing)}.");
        }

        /// <summary>Knee-high piles of old stones, each in sight of the last: low enough to miss from anywhere else.</summary>
        private static void BuildPiles(Vector2[] points, Terrain terrain, Material stone, Transform root)
        {
            Transform piles = Area1Wilds.Group("StonePiles", root);
            for (int i = 0; i < points.Length; i++)
            {
                Transform pile = Area1Stoneworks.Group($"Pile_{i}", piles, points[i], i * 67f, terrain);
                Area1RemoteSites.Local("Low", pile, stone, new Vector3(0f, 0.02f, 0f), new Vector3(0.8f, 0.36f, 0.7f));
                Area1RemoteSites.Local("Mid", pile, stone, new Vector3(0.05f, 0.3f, 0f), new Vector3(0.52f, 0.2f, 0.48f)).localRotation = Quaternion.Euler(0f, 25f, 0f);
                Area1RemoteSites.Local("Top", pile, stone, new Vector3(0f, 0.47f, 0.03f), new Vector3(0.3f, 0.14f, 0.34f)).localRotation = Quaternion.Euler(0f, -15f, 0f);
            }
        }

        /// <summary>
        /// A wall of logs from rock to rock across the cleft, a leaf in it barred from inside, and cut branches leaning on its outer face.
        /// The leaf is left out of the bake, so the way behind it is walkable the day the quest opens it; until then agents path through it.
        /// </summary>
        private static void BuildDoor(Vector2 at, Area1HollowRules.Walk steps, Terrain terrain, Material timber, Transform root)
        {
            Vector2 up = Along(steps.Line, at);
            Transform door = Area1Stoneworks.Group("Door", root, at, Quaternion.LookRotation(new Vector3(up.x, 0f, up.y)).eulerAngles.y, terrain);   // forward: up the steps
            float reach = steps.Half + steps.SideRun + 0.7f, side = reach - DOOR_LEAF * 0.5f;
            foreach (float s in new[] { -1f, 1f })
                Area1RemoteSites.Local(s < 0f ? "Logs_West" : "Logs_East", door, timber, new Vector3(s * (DOOR_LEAF * 0.5f + side * 0.5f), (DOOR_HEIGHT + 0.8f - BURY) * 0.5f, 0f),
                    new Vector3(side, DOOR_HEIGHT + 0.8f + BURY, 0.35f));
            Area1RemoteSites.Local("Lintel", door, timber, new Vector3(0f, 2.75f + 0.5f, 0f), new Vector3(DOOR_LEAF, 1.1f, 0.35f));
            Transform leaf = Area1RemoteSites.Local("Leaf", door, timber, new Vector3(0f, 1.2f, 0.05f), new Vector3(DOOR_LEAF, 3f, 0.16f));
            leaf.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            Area1RemoteSites.Thin("Bar", door, timber, new Vector3(0f, 1.2f, 0.28f), new Vector3(DOOR_LEAF + 0.7f, 0.16f, 0.16f)).gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            for (int i = 0; i < 7; i++)
            {
                Transform branch = Area1RemoteSites.Thin($"Branch_{i}", door, timber, new Vector3(-1.5f + i * 0.5f, 1.15f, -0.55f), new Vector3(0.09f, 2.9f, 0.09f));
                branch.localRotation = Quaternion.Euler(14f, 0f, (i % 3 - 1) * 16f);
                branch.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            }
            // Nye's shelter: across the pool from the door, its back to the rock.
            Area1RemoteSites.BuildLeanTo("NyeShelter", at + new Vector2(6.1f, 1.6f), new Vector2(-1f, 0f), terrain, timber, root);
        }

        private static void BuildCamp(Area1HollowRules hollow, Terrain terrain, Material timber, Material stone, Material canvas, Material water, Material glow, DayNightConfigSO dayNight, Transform root)
        {
            Transform fire = Area1Stoneworks.Group("Fire", root, Fire, 0f, terrain);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI * 0.25f;
                Area1RemoteSites.Local($"Stone_{i}", fire, stone, new Vector3(Mathf.Cos(angle) * 0.8f, 0.12f, Mathf.Sin(angle) * 0.8f), new Vector3(0.35f, 0.25f, 0.35f));
            }
            for (int i = 0; i < 3; i++)
                Area1RemoteSites.Thin($"Log_{i}", fire, timber, new Vector3(0f, 0.3f, 0f), new Vector3(0.14f, 0.14f, 1.3f)).localRotation = Quaternion.Euler(35f, i * 120f, 0f);
            foreach ((string name, Vector3 at, float yaw) in new[] { ("Seat_0", new Vector3(-2.3f, 0.2f, 0.4f), 80f), ("Seat_1", new Vector3(0.6f, 0.2f, -2.4f), 5f), ("Seat_2", new Vector3(2.4f, 0.2f, 0.6f), 100f) })
                Area1RemoteSites.Local(name, fire, timber, at, new Vector3(1.8f, 0.42f, 0.42f)).localRotation = Quaternion.Euler(0f, yaw, 0f);
            Area1SitesBuilder.NightFire(fire, glow, dayNight);
            Transform halo = fire.Find("Glow/Halo");
            halo.localScale = new Vector3(halo.localScale.x, HALO_TALL, 1f);

            foreach ((string name, Vector2 at, Vector2 size, float yaw, int beds) in Huts)
                BuildHut(Area1Stoneworks.Group(name, root, at, yaw, terrain), size, beds, timber, stone, canvas);

            Transform bench = Area1Stoneworks.Group("Workbench", root, new Vector2(-55.4f, -373.6f), 0f, terrain);
            Area1RemoteSites.Local("Top", bench, timber, new Vector3(0f, 0.82f, 0f), new Vector3(2f, 0.1f, 0.8f));
            foreach (float s in new[] { -1f, 1f }) Area1RemoteSites.Local(s < 0f ? "Leg_0" : "Leg_1", bench, timber, new Vector3(s * 0.8f, 0.3f, 0f), new Vector3(0.12f, 0.96f, 0.7f));
            Transform store = Area1Stoneworks.Group("Store", root, new Vector2(-41.6f, -374.6f), 20f, terrain);
            foreach ((Vector3 at, Vector3 size) in new[] { (new Vector3(-0.7f, 0.4f, 0f), new Vector3(1f, 1f, 0.8f)), (new Vector3(0.5f, 0.35f, 0.1f), new Vector3(0.9f, 0.9f, 0.9f)), (new Vector3(-0.6f, 1.2f, 0f), new Vector3(0.7f, 0.6f, 0.6f)) })
                Area1RemoteSites.Local("Crate", store, timber, at, size);

            // The spring comes out of the east wall six metres up and runs to the stream's first point.
            Transform spring = Area1Stoneworks.Group("Spring", root, new Vector2(-32.6f, -374f), 0f, terrain);
            Vector3 foot = new Vector3(-32.6f, hollow.Floor, -374f);
            spring.position = foot;
            foreach (Transform fall in new[] { Area1RemoteSites.Thin("Fall", spring, water, new Vector3(0.1f, 3f, 0f), new Vector3(0.25f, 6f, 0.9f)),
                         Area1RemoteSites.Thin("Run", spring, water, new Vector3(-2.7f, 0.04f, 0f), new Vector3(5.6f, 0.06f, 0.8f)) })
                fall.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;

            // The explorers' road over the mountain: eight steps that go nowhere since the rock came down.
            Transform old = Area1Stoneworks.Group("OldWay", root, new Vector2(-56f, -377.2f), 180f, terrain);   // forward: into the back wall
            for (int i = 0; i < 8; i++)
                Area1RemoteSites.Local($"Step_{i}", old, stone, new Vector3(0f, (0.22f * (i + 1) - BURY) * 0.5f, i * 0.34f), new Vector3(1.8f, 0.22f * (i + 1) + BURY, 0.36f));
            (Vector3 at, Vector3 size, Vector3 turn)[] fallen =
            {
                (new Vector3(-0.6f, 2.2f, 3f), new Vector3(2.2f, 2.6f, 2f), new Vector3(12f, 20f, 8f)), (new Vector3(0.9f, 3f, 3.3f), new Vector3(2f, 2.4f, 1.8f), new Vector3(-10f, 45f, 14f)),
                (new Vector3(0.2f, 4.6f, 3.5f), new Vector3(2.4f, 1.8f, 1.8f), new Vector3(6f, 70f, -12f)), (new Vector3(1.6f, 0.6f, 1.7f), new Vector3(1.2f, 1.2f, 1.4f), new Vector3(20f, 10f, 30f)),
            };
            for (int i = 0; i < fallen.Length; i++)
                Area1RemoteSites.Local($"Rock_{i}", old, stone, fallen[i].at, fallen[i].size).localRotation = Quaternion.Euler(fallen[i].turn);
        }

        /// <summary>Half-fallen stone walls, one side open to the fire, roofed again with branches. Local +Z is the open side.</summary>
        private static void BuildHut(Transform hut, Vector2 size, int beds, Material timber, Material stone, Material canvas)
        {
            const float thick = 0.6f, eave = 2.3f, back = 1.9f, doorway = 1.4f;
            float hx = size.x * 0.5f, hz = size.y * 0.5f, front = (size.x - doorway) * 0.5f;
            void Wall(string name, Vector3 at, Vector3 box) => Area1RemoteSites.Local(name, hut, stone, new Vector3(at.x, (at.y - BURY) * 0.5f, at.z), new Vector3(box.x, at.y + BURY, box.z));
            Wall("Wall_Back", new Vector3(0f, back, -hz + thick * 0.5f), new Vector3(size.x, 0f, thick));
            Wall("Wall_Left", new Vector3(-hx + thick * 0.5f, back, 0f), new Vector3(thick, 0f, size.y - thick * 2f));
            Wall("Wall_Right", new Vector3(hx - thick * 0.5f, back, 0f), new Vector3(thick, 0f, size.y - thick * 2f));
            Wall("Wall_FrontLeft", new Vector3(-hx + front * 0.5f, back, hz - thick * 0.5f), new Vector3(front, 0f, thick));
            Wall("Wall_FrontRight", new Vector3(hx - front * 0.5f, back, hz - thick * 0.5f), new Vector3(front, 0f, thick));
            Transform roof = Area1RemoteSites.Local("Roof", hut, timber, new Vector3(0f, (eave + back) * 0.5f + 0.35f, 0f), new Vector3(size.x + 0.5f, 0.2f, size.y + 0.6f));
            roof.localRotation = Quaternion.Euler(-6f, 0f, 0f);   // up towards the doorway
            float inside = size.x - thick * 2f, step = inside / beds;
            for (int i = 0; i < beds; i++)
                Area1RemoteSites.Local($"Bed_{i}", hut, canvas, new Vector3(-inside * 0.5f + step * (i + 0.5f), 0.1f, -hz + thick + 1f), new Vector3(Mathf.Min(0.85f, step - 0.1f), 0.24f, 1.9f));
        }

        /// <summary>The ladder up the last rock, the stage that carries its head to the ledge, and on the ledge a stone seat and a small find. Never a light.</summary>
        private static void BuildLookout(Vector2 at, Area1HollowRules.Walk way, float ledgeAt, Terrain terrain, Material timber, Material stone, Transform root, List<string> missing, bool scan)
        {
            Vector2 foot = way.Line[way.Line.Length - 1], into = (at - foot).normalized;
            float ledge = Area1BlockoutBuilder.Ground(terrain, at), climb = ledge - way.Heights[way.Heights.Length - 1];
            if (into == Vector2.zero || Mathf.Abs(ledge - ledgeAt) > 0.5f || climb < 2f)
            {
                missing.Add($"a ledge for the lookout: the ground at '{LOOKOUT}' is at {ledge:0.0} m, its walk at {ledgeAt:0.0}, {climb:0.0} m over the way up");
                return;
            }
            var config = AssetDatabase.LoadAssetAtPath<LadderConfigSO>(LADDER_CONFIG);
            var request = AssetDatabase.LoadAssetAtPath<GameEventSO_LadderRequest>(LADDER_EVENT);
            var skin = AssetDatabase.LoadAssetAtPath<LadderSkinSO>(LadderVisualBuilder.PALISADE_SKIN);
            if (config == null || request == null || skin == null) { missing.Add("the lookout: the ladder's config, event or skin"); return; }
            Transform lookout = Area1Stoneworks.Group("Lookout", root, at, 0f, terrain);
            Area1RemoteSites.Local("Seat", lookout, stone, new Vector3(-1f, 0.2f, -0.9f), new Vector3(1.4f, 0.5f, 0.5f));
            Area1RemoteSites.Local("Find", lookout, timber, new Vector3(-1.9f, 0.12f, -0.4f), new Vector3(0.45f, 0.3f, 0.35f));

            // The rock leans out past the walk's last point: the ladder stands where, coming along the walk, the rock begins to rise.
            float away = Vector2.Distance(at, foot) + ROCK_LEAN;
            while (away > 1f && Area1BlockoutBuilder.Ground(terrain, at - into * (away - 0.1f)) < way.Heights[way.Heights.Length - 1] + 0.4f) away -= 0.1f;
            Vector2 rungs = at - into * (away + LADDER_GAP);
            float ground = Area1BlockoutBuilder.Ground(terrain, rungs), height = Mathf.Round((ledge - ground) * 20f) / 20f;   // steps of 5 cm: the mesh is an asset named by its height

            float edge = 0f;
            while (edge < away && Area1BlockoutBuilder.Ground(terrain, at - into * edge) > ledge - 0.05f) edge += 0.1f;
            Transform stage = Area1Wilds.Group("Stage", root);
            Vector2 a = at - into * (edge - 0.6f), b = rungs + into * 0.1f, middle = (a + b) * 0.5f;
            stage.SetPositionAndRotation(new Vector3(middle.x, ledge, middle.y), Quaternion.LookRotation(new Vector3(into.x, 0f, into.y)));
            float length = Vector2.Distance(a, b);
            Area1RemoteSites.Local("Planks", stage, timber, new Vector3(0f, -0.04f, 0f), new Vector3(STAGE_REACH, 0.12f, length));
            foreach (float s in new[] { -1f, 1f })
                Area1RemoteSites.Local(s < 0f ? "Pole_0" : "Pole_1", stage, timber, new Vector3(s * (STAGE_REACH * 0.5f - 0.1f), -height * 0.5f - 0.1f, -length * 0.5f + 0.1f), new Vector3(0.16f, height + BURY, 0.16f));

            var ladder = new GameObject("Ladder") { layer = LayerMask.NameToLayer("Interactable") };
            ladder.transform.SetParent(root, false);
            ladder.transform.SetPositionAndRotation(new Vector3(rungs.x, ground, rungs.y), Quaternion.LookRotation(new Vector3(into.x, 0f, into.y)));
            LadderVisualBuilder.Fit(LadderVisualBuilder.Add(ladder, height, skin, config, request), save: !scan);
        }

        /// <summary>The way a line runs at its nearest point to <paramref name="at"/>.</summary>
        internal static Vector2 Along(Vector2[] line, Vector2 at)
        {
            Vector2 way = Vector2.up;
            float best = float.PositiveInfinity;
            for (int i = 1; i < line.Length; i++)
            {
                float d = Area1TerrainMath.PolylineDistance(at, new[] { line[i - 1], line[i] }, out _);
                if (d >= best) continue;
                best = d;
                way = (line[i] - line[i - 1]).normalized;
            }
            return way;
        }
    }
}
