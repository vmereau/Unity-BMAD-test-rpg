using System.Collections.Generic;
using System.Linq;
using Game.AI;
using Game.Core;
using Game.Dialogue;
using Game.Editor.NPCs;
using Game.NPC;
using Game.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Game.Editor.World
{
    /// <summary>
    /// Puts the opening on the mountain pass into the open StartingTown (spec-area-1-design-mountain-pass), after the pass's ground and
    /// <c>Place Mountain Pass</c>. Two steps with a NavMesh bake between them: <see cref="PlaceCamp"/> (root <c>PassCamp</c>, built anew on
    /// every run: fire, wagon, bedrolls, lanterns; its chests are kept) and <see cref="PlaceOpening"/> (root <c>PassOpening</c>: spots, the
    /// road's points, gates, loose rock, the sequence; the convoy under <c>NPCs/Convoy</c>, whose bodies are kept). Neither saves the scene.
    /// People and lines: <see cref="PassCast"/>.
    /// </summary>
    public static class PassOpeningPlacer
    {
        private const string TAG = "[PassOpeningPlacer]", CAMP = "PassCamp", OPENING = "PassOpening", PASS = "MountainPass", CHESTS = "PassChests";
        internal const string RUINS_CHEST = CHESTS + "/RuinsChest";
        private const int FALL_POINTS = 8;   // between the ledge and the bed
        private const string BEDS = "Assets/_Game/Prefabs/World/Beds/", SEATS = "Assets/_Game/Prefabs/World/Seats/", EVENTS = "Assets/_Game/Data/Events/";
        private const string OX = "Assets/_Game/Prefabs/Entities/Monsters/Monster_OxStalled Variant.prefab";
        private const string GOBLIN = "Assets/_Game/Prefabs/Entities/Monsters/Monster_Goblin Variant.prefab", GOBLINS = "PassGoblins";
        private const string BODY = "Assets/_Game/Prefabs/Entities/Humanoids/NPC_base Variant.prefab";
        private const string DAY_NIGHT = "Assets/_Game/Data/Config/DayNightConfig.asset", GLOW = "Assets/_Game/Art/Materials/Blockout_FireGlow.mat";
        private const string LANTERN = "Assets/Hivemind/HDRP(Default)/Medieval_Docks/Art/Prefabs/SM_Lantern_Hanging.prefab";
        private const float SNAP = 2.5f, SPACING = 20f;

        private static readonly Vector3 Fire = new Vector3(-668f, 60f, 180.5f);

        // Bedrolls along the sleeping shelf, turned with its curve: who sleeps where. The player's has nobody.
        internal static readonly (string who, float x, float z, float yaw)[] Bedrolls =
        {
            (PassCast.MAN_1, -684.2f, 187.5f, 54f), (PassCast.MAN_2, -681.4f, 189.4f, 61f), (PassCast.FIGHTER, -678.3f, 190.8f, 64f), (null, -675.1f, 191.9f, 74f),
            (PassCast.WORKER, -671.9f, 192.8f, 73f), (PassCast.CARTER, -665.9f, 193.8f, 84f), (PassCast.SERGEANT, -662.7f, 194f, 88f),
        };

        private static readonly (float x, float y, float z)[] Lanterns =
        {
            (-690f, 60.9f, 176.5f), (-668.6f, 61.6f, 191.5f), (-692.9f, 65f, 180.1f), (-655.5f, 60f, 176f), (-612.5f, 58.2f, 149.5f), (-585.8f, 57.8f, 74.4f), (-334f, 48.9f, 24f),
        };

        // The road down: the ways of pass.json and the arrival road, camp to gate.
        private static readonly Vector3[] Road =
        {
            new Vector3(-652f, 60f, 170f), new Vector3(-635f, 59f, 162f), new Vector3(-614f, 58.3f, 146f), new Vector3(-608.7f, 58.1f, 137.5f), new Vector3(-589.8f, 58f, 85.4f),
            new Vector3(-588.2f, 57.9f, 83.6f), new Vector3(-583.4f, 57.6f, 77.2f), new Vector3(-576.8f, 57.2f, 68.4f), new Vector3(-545f, 56.1f, 48f), new Vector3(-500f, 54.5f, 34f),
            new Vector3(-440f, 52.5f, 28f), new Vector3(-380f, 50.4f, 26f), new Vector3(-342f, 49.2f, 26f), new Vector3(-331f, 48.6f, 36f), new Vector3(-342f, 48f, 48f),
            new Vector3(-380f, 43.4f, 51f), new Vector3(-430f, 37.3f, 54.5f), new Vector3(-474f, 32f, 57f), new Vector3(-484.2f, 31.2f, 67.5f), new Vector3(-474f, 30.5f, 78f),
            new Vector3(-440f, 26.3f, 82f), new Vector3(-380f, 19f, 86f), new Vector3(-300f, 9.2f, 90f), new Vector3(-262f, 4.5f, 91f), new Vector3(-250f, 4f, 92f),
            new Vector3(-140f, 3.5f, 84f), new Vector3(-85f, 3.5f, 66f), new Vector3(-48f, 3.4f, 42f),
        };

        /// <summary>Where the convoy stops or speaks: a lane point is put right there. In the order of <c>PassOpeningSO.beats</c>.</summary>
        private static readonly Vector2[] BeatPlaces = { new Vector2(-620f, 150.6f), new Vector2(-331f, 36f), new Vector2(-331f, 36f), new Vector2(-331f, 36f), new Vector2(-150f, 84.7f) };

        // Metres back along the road and to its left, in marching order.
        private static readonly (float back, float left)[] Order = { (0f, 0.4f), (2.4f, -0.8f), (4.2f, 0.9f), (6.2f, -0.6f), (9f, 0.3f) };

        // ------------------------------------------------------------------------------------------------------------------- camp

        [MenuItem("Tools/World/Place Pass Camp")]
        public static void PlaceCamp()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { GameLog.Error(TAG, "Stop Play first."); return; }
            var dayNight = AssetDatabase.LoadAssetAtPath<DayNightConfigSO>(DAY_NIGHT);
            GameObject wagon = GameObject.Find("CompanyYard/Pieces/ConvoyWagon");
            var ox = AssetDatabase.LoadAssetAtPath<GameObject>(OX);
            var roll = AssetDatabase.LoadAssetAtPath<GameObject>(BEDS + "Bed_FloorPallet_Light.prefab");
            if (dayNight == null || wagon == null || ox == null || roll == null || Area1Terrain.Pass == null) { GameLog.Error(TAG, "needs the pass's terrain, the Company yard's wagon, the ox, the light bedroll and the day's config"); return; }

            if (!PassRuinsBuilder.TrySpot("Chest", out Vector3 chestAt, out float chestYaw)) return;

            GameObject old = GameObject.Find(CAMP);
            if (old != null) Undo.DestroyObjectImmediate(old);
            Transform camp = new GameObject(CAMP).transform;
            Undo.RegisterCreatedObjectUndo(camp.gameObject, "Place Pass Camp");
            camp.position = Fire;

            Transform fire = Holder(camp, "Fire", Fire);
            HomeYardDresser.Prop("SM_FireCamp_01b", fire, Vector3.zero, 40f, 1f, "FireRing", solid: true);
            var holder = new GameObject("FireLight").transform;
            holder.SetParent(fire, false);
            holder.localPosition = new Vector3(0f, 0.9f, 0f);
            var light = holder.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.shadows = LightShadows.Soft;
            SiteLights.UseSiteShadowTier(light);
            FireEffectBuilder.NightFireLight(fire, 16f, 20f);
            // It burns for as long as the convoy is here, not from nightfall: they arrive in daylight.
            Object.DestroyImmediate(light.GetComponent<ClockNightLight>());
            light.enabled = true;
            FireEffectBuilder.DressKitFire(fire);

            // Logs around it, each turned to the flames. The way in from the road (south) stays open.
            Transform seats = Holder(camp, "Seats", Fire);
            foreach ((string name, float bearing) in new[] { ("Log_West", 180f), ("Log_North", 95f), ("Log_East", 10f) })
            {
                var seat = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(SEATS + "Seat_Log.prefab"), seats);
                seat.name = name;
                Vector3 away = Quaternion.Euler(0f, -bearing, 0f) * Vector3.right;
                Quaternion turn = Quaternion.LookRotation(Quaternion.Euler(0f, -90f, 0f) * -away);     // its sitters look along its +X
                seat.transform.SetPositionAndRotation(Fire + away * 2.15f - turn * new Vector3(0f, 0f, 0.82f), turn);
                Settle(seat.transform);
            }

            Transform beds = Holder(camp, "Bedrolls", Fire);
            foreach ((string who, float x, float z, float yaw) in Bedrolls)
            {
                var bed = (GameObject)PrefabUtility.InstantiatePrefab(roll, beds);
                bed.name = "Bedroll_" + (who ?? "Free");
                bed.transform.SetPositionAndRotation(new Vector3(x, 60f, z), Quaternion.Euler(0f, yaw, 0f));
                Settle(bed.transform);
            }

            // The wagon, its ox and its load.
            Transform load = Holder(camp, "Wagon", new Vector3(-650f, 60f, 181f));
            GameObject cart = Object.Instantiate(wagon, load);
            cart.name = "ConvoyWagon";
            cart.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 90f, 0f));
            Prop("SM_WoodBarrel_01a", load, -3.4f, 2.2f, 20f, "Barrel_Water");
            Prop("SM_WoodBarrel_01b", load, -2.6f, 2.7f, 75f, "Barrel_Salt");
            Prop("SM_WoodCrate_01a", load, 2.8f, 2.6f, 12f, "Crate_Tools");
            Prop("SM_burlapSackSetA_a1", load, 1.2f, 3.1f, 160f, "Sacks_Salt");
            Prop("SM_burlapSackSetA_a1", load, -4.6f, 3f, 30f, "Sacks_Turnips");
            Prop("SM_KettlePot_01", fire, 0.75f, -0.35f, 40f, "Pot");
            Prop("SM_firewoodA_a1", fire, 2.6f, 2.4f, 70f, "Firewood");
            Prop("SM_bucketA_a1", fire, 1.5f, 1.9f, 0f, "Bucket", 0.55f);
            var beast = (GameObject)PrefabUtility.InstantiatePrefab(ox, load);
            beast.name = "ConvoyOx";
            beast.transform.SetLocalPositionAndRotation(new Vector3(5.6f, 0f, 1.2f), Quaternion.Euler(0f, 200f, 0f));
            Settle(beast.transform);
            KilledBy(beast.transform, "ConvoyOx");

            var kit = AssetDatabase.LoadAssetAtPath<GameObject>(LANTERN);
            var glow = AssetDatabase.LoadAssetAtPath<Material>(GLOW);
            Transform posts = Holder(camp, "Lanterns", Fire);
            foreach ((float x, float y, float z) in Lanterns)
            {
                Transform post = Holder(posts, "Lantern", new Vector3(x, y, z));
                Transform wood = HomeYardDresser.Prop("SM_WoodSupportCylinder_02a", post, Vector3.zero, x * 37f, 1f, "Post", solid: true);
                Fit(wood, 2.1f, 0.13f);
                Settle(post);
                CookhouseBuilder.BuildLantern(post, new Newtonsoft.Json.Linq.JObject
                {
                    ["name"] = "Light", ["position"] = new Newtonsoft.Json.Linq.JArray(0.14f, 1.95f, 0f), ["out"] = new Newtonsoft.Json.Linq.JArray(1f, 0f, 0f),
                }, kit, dayNight, glow);
            }

            GameObject stores = GameObject.Find(CHESTS);
            if (stores == null)
            {
                stores = new GameObject(CHESTS);
                Undo.RegisterCreatedObjectUndo(stores, "Place Pass Camp");
            }
            var carter = AssetDatabase.LoadAssetAtPath<NPCEntity>($"{CampCast.NPCS}/{PassCast.CARTER}/NPC_{PassCast.CARTER}.asset");
            ContainerPlacer.Place(stores.transform, "LorenzBox", "Container_WorkerBox_A", OnGround(new Vector3(-653.6f, 60f, 183.3f)), 178f,
                new[] { ("Item_Beer", 2), ("Item_SaltPork", 1), ("Item_Health_Potion", 1), ("Item_Gold", 14) }, owner: carter,
                ownedFactPath: $"{CampCast.NPCS}/{PassCast.CARTER}/Facts/KilledFact_LorenzBox.asset", nameTag: "Wooden box");
            ContainerPlacer.Place(stores.transform, "RuinsChest", "Container_Strongbox", chestAt, chestYaw,
                new[] { ("Item_Gold", 35), ("Item_Health_Potion", 1), ("Item_Lockpick", 3) }, nameTag: "Old chest");
            Trample(Bedrolls.Select(b => (new Vector2(b.x, b.z), 1.6f)).Append((new Vector2(Fire.x, Fire.z), 9f)).Append((new Vector2(-667f, 165f), 4f)).Append((new Vector2(-650f, 181f), 4.5f)).Append((new Vector2(-676f, 176f), 3f)).ToArray());
            EditorSceneManager.MarkSceneDirty(camp.gameObject.scene);
            GameLog.Info(TAG, "Camp placed. Bake the NavMesh, then run Place Pass Opening.");
        }

        /// <summary>No grass where people lie, sit and cook. A run of the pass's terrain grows it again.</summary>
        private static void Trample((Vector2 at, float radius)[] places)
        {
            Terrain ground = Area1Terrain.Pass;
            TerrainData data = ground.terrainData;
            float step = data.size.x / data.detailResolution;
            Vector3 origin = ground.transform.position;
            for (int layer = 0; layer < data.detailPrototypes.Length; layer++)
            {
                foreach ((Vector2 at, float radius) in places)
                {
                    int x0 = Mathf.FloorToInt((at.x - radius - origin.x) / step), z0 = Mathf.FloorToInt((at.y - radius - origin.z) / step), n = Mathf.CeilToInt(2f * radius / step) + 1;
                    int[,] map = data.GetDetailLayer(x0, z0, n, n, layer);
                    for (int z = 0; z < n; z++)
                        for (int x = 0; x < n; x++)
                            if ((new Vector2(origin.x + (x0 + x + 0.5f) * step, origin.z + (z0 + z + 0.5f) * step) - at).magnitude < radius) map[z, x] = 0;
                    data.SetDetailLayer(x0, z0, layer, map);
                }
            }
            EditorUtility.SetDirty(data);
        }

        private static Transform Holder(Transform parent, string name, Vector3 at)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.position = OnGround(at);
            return t;
        }

        private static void Prop(string kit, Transform parent, float x, float z, float yaw, string name, float scale = 1f)
        {
            Transform prop = HomeYardDresser.Prop(kit, parent, new Vector3(x, 0f, z), yaw, scale, name, solid: true);
            Settle(prop);
        }

        private static void Settle(Transform t) => t.position = OnGround(t.position);

        private static Vector3 OnGround(Vector3 at)
        {
            Terrain ground = at.x < -500f ? Area1Terrain.Pass : Area1Terrain.Valley;
            at.y = Area1BlockoutBuilder.Ground(ground, new Vector2(at.x, at.z));
            return at;
        }

        /// <summary>A kit post stretched to a height and thickness, standing on its holder.</summary>
        private static void Fit(Transform post, float height, float thick)
        {
            Bounds b = Bounds(post);
            post.localScale = new Vector3(thick / Mathf.Max(b.size.x, 0.01f), height / Mathf.Max(b.size.y, 0.01f), thick / Mathf.Max(b.size.z, 0.01f));
            b = Bounds(post);
            post.position += new Vector3(post.parent.position.x - b.center.x, post.parent.position.y - 0.1f - b.min.y, post.parent.position.z - b.center.z);
        }

        private static Bounds Bounds(Transform t)
        {
            Renderer[] all = t.GetComponentsInChildren<Renderer>();
            Bounds b = all[0].bounds;
            foreach (Renderer r in all) b.Encapsulate(r.bounds);
            return b;
        }

        // ---------------------------------------------------------------------------------------------------------------- opening

        [MenuItem("Tools/World/Place Pass Opening")]
        public static void PlaceOpening()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { GameLog.Error(TAG, "Stop Play first."); return; }
            var warnings = new List<string>();
            Transform camp = Root(CAMP), pass = Root(PASS), npcs = Root("NPCs");
            var config = AssetDatabase.LoadAssetAtPath<PassOpeningSO>(PassCast.OPENING);
            var arrival = Object.FindFirstObjectByType<ArrivalSequence>(FindObjectsInactive.Include);
            if (camp == null || pass == null || npcs == null || config == null || arrival == null)
            {
                GameLog.Error(TAG, $"needs {CAMP} (Place Pass Camp), {PASS} (Place Mountain Pass), NPCs, the convoy's assets (Create Pass Cast) and the arrival sequence");
                return;
            }
            if (!PassRuinsBuilder.TrySpot("Terrace", out _, out _) || !PassRuinsBuilder.TrySpot("Den", out _, out _)) return;      // the goblins' places, before anything goes

            GameObject old = GameObject.Find(OPENING);
            if (old != null) Undo.DestroyObjectImmediate(old);
            Transform root = new GameObject(OPENING).transform;
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Place Pass Opening");
            Transform spots = new GameObject("Spots").transform, lane = new GameObject("Lane").transform, call = new GameObject("RollCall").transform, way = new GameObject("TheosWay").transform;
            foreach (Transform t in new[] { spots, lane, call, way }) t.SetParent(root, false);

            // The evening's places.
            Transform Spot(string name, float x, float y, float z, float yaw) => Point(spots, name, new Vector3(x, y, z), yaw, warnings);
            Transform start = Spot("PlayerStart", -757f, 64f, 162f, 92f);
            var days = new Dictionary<string, (Transform spot, Seat seat, bool sleeps)>
            {
                [PassCast.SERGEANT] = (Spot("Sergeant", -676f, 60f, 175.2f, 262f), null, true),
                [PassCast.CARTER] = (Spot("Carter", -666.7f, 60f, 178.6f, 325f), null, true),
                [PassCast.FIGHTER] = (Spot("Fighter", -680f, 60f, 179.5f, 120f), null, true),
                [PassCast.WORKER] = (Spot("Worker", -667.5f, 60f, 164f, 185f), null, true),
                [PassCast.GUARD_1] = (Spot("Guard_Passage", -760.5f, 64f, 159.4f, 80f), null, false),
                [PassCast.GUARD_2] = (Spot("Guard_Bridge", -585.8f, 57.7f, 78.2f, 325f), null, false),
                [PassCast.MAN_1] = (null, camp.Find("Seats/Log_West").GetComponentsInChildren<Seat>()[0], true),
                [PassCast.MAN_2] = (null, camp.Find("Seats/Log_North").GetComponentsInChildren<Seat>()[0], true),
            };

            // The convoy.
            Transform group = npcs.Find(PassCast.GROUP);
            if (group == null)
            {
                group = new GameObject(PassCast.GROUP).transform;
                Undo.RegisterCreatedObjectUndo(group.gameObject, "Place Pass Opening");
                group.SetParent(npcs, false);
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BODY);
            var skipped = AssetDatabase.LoadAssetAtPath<GameEventSO_Float>(EVENTS + "OnTimeSkipped.asset");
            var dayNight = AssetDatabase.LoadAssetAtPath<DayNightConfigSO>(DAY_NIGHT);
            var brains = new Dictionary<string, EntityBrain>();
            foreach (CampCast.Member man in PassCast.People)
            {
                (Transform spot, Seat seat, bool sleeps) = days[man.Name];
                Transform at = spot != null ? spot : seat.Approach;
                Transform body = group.Find(man.Name);
                if (body == null) body = CampCastScene.Body(man, AssetDatabase.LoadAssetAtPath<NPCEntity>(man.AssetPath), prefab, group, at);
                body.SetPositionAndRotation(OnNavMesh(at.position, warnings, man.Name), Quaternion.Euler(0f, at.eulerAngles.y, 0f));
                Bed bed = sleeps ? camp.Find("Bedrolls/Bedroll_" + man.Name).GetComponent<Bed>() : null;
                if (bed != null) CampCastScene.SettleBed(man.Name, bed, new List<string>(), warnings);
                Day(body.gameObject, spot, seat, bed, skipped, dayNight, torch: !sleeps);
                brains[man.Name] = body.GetComponentInChildren<EntityBrain>(true);
            }

            // Theo comes over by himself; Viktor fights on a word; the stew and the beer change hands.
            GameObject theo = brains[PassCast.WORKER].gameObject;
            Fill(GetOrAdd<NpcApproachTalk>(theo), so =>
            {
                so.FindProperty("_condition").objectReferenceValue = config.offerReadyFact;
                so.FindProperty("_played").objectReferenceValue = PassCast.World("Pass_TheoAsked");
                so.FindProperty("_topic").objectReferenceValue = Topic(PassCast.WORKER, "Offer");
                so.FindProperty("_noticeRadius").floatValue = 30f;
                so.FindProperty("_timeout").floatValue = 40f;
                so.FindProperty("_needsSight").boolValue = false;   // he stands with his back to the camp, looking at the ruins
            });
            DialogueWriter.Opener(theo.GetComponent<NPCPresence>(), config.offerReadyFact, Topic(PassCast.WORKER, "Offer"), PassCast.World("Pass_TheoAsked"));   // spoken to first
            Fill(GetOrAdd<DialogueBrawl>(brains[PassCast.FIGHTER].gameObject), so =>
            {
                so.FindProperty("_signal").objectReferenceValue = AssetDatabase.LoadAssetAtPath<DialogueSignalSO>($"{CampCast.NPCS}/{PassCast.FIGHTER}/Dialogues/Fight/Signal_Viktor_Fight.asset");
                so.FindProperty("_useFists").boolValue = true;
                so.FindProperty("_solo").boolValue = true;
                so.FindProperty("_onDialogueSignal").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Object>(EVENTS + "OnDialogueSignal.asset");
            });
            Handover(brains[PassCast.CARTER].gameObject, config.ateFact, "Item_WorkersSoup");
            Handover(brains[PassCast.FIGHTER].gameObject, PassCast.Talk(PassCast.FIGHTER, "Beer"), "Item_Beer");

            // Theo's last way: the hidden way in, the rock arch, the ledge. Then the loose rock and the gates.
            Transform[] steps =
            {
                Point(way, "Step_1", new Vector3(-690f, 60.9f, 171.5f), 260f, warnings), Point(way, "Step_2", new Vector3(-701.8f, 61.3f, 166.7f), 225f, warnings),
                Point(way, "Step_3", new Vector3(-709f, 59.6f, 156f), 180f, warnings), Point(way, "Step_4", new Vector3(-709f, 57.2f, 141f), 183f, warnings),
                Point(way, "Step_5", new Vector3(-711.2f, 58.5f, 113f), 180f, warnings), Point(way, "Step_6", new Vector3(-709f, 59.8f, 89f), 165f, warnings),
                Point(way, "Edge", new Vector3(-698.9f, 60f, 85.8f), 90f, warnings),
            };
            // Theo's landing and the trigger go with a rock moved by hand.
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MountainPassBuilder.PREFAB_PATH);
            Transform loose = pass.Find("Pieces/LooseRock"), home = model != null ? model.transform.Find("Pieces/LooseRock") : null;
            Vector3 moved = loose != null && home != null ? loose.position - pass.TransformPoint(home.localPosition) : Vector3.zero;
            Transform jump = Free(way, "JumpTo", new Vector3(-695.9f, 60f, 85.8f) + moved, 90f), end = Free(way, "FallEnd", OnGround(new Vector3(-680.5f, 0f, 105.2f)), 250f);
            // Straight down on the slope under the ledge, then down it to the stream's bed.
            var fall = new List<Transform>();
            for (int i = 0; i <= FALL_POINTS; i++) fall.Add(Free(way, $"Fall_{i}", OnGround(Vector3.Lerp(jump.position, end.position, i / (FALL_POINTS + 1f))), 90f));
            Transform slabAt = Free(way, "LooseRockTrigger", new Vector3(-695.9f, 61f, 85.8f) + moved, 0f);
            slabAt.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
            var box = slabAt.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(2.2f, 2f, 3.2f);
            var slab = slabAt.gameObject.AddComponent<BreakingSlab>();
            Fill(slab, so =>
            {
                so.FindProperty("_slab").objectReferenceValue = loose;
                List(so, "_wayDown", fall.Append(end));
                so.FindProperty("_breakCue").objectReferenceValue = Cue("StoneBreak");
                so.FindProperty("_landCue").objectReferenceValue = Cue("StoneCrash");
                so.FindProperty("_onSfxRequested").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Object>(EVENTS + "OnSfxRequested.asset");
            });
            if (loose == null) warnings.Add("no Pieces/LooseRock: nothing gives way under Theo");

            Goblins(warnings);

            // The road.
            List<Transform> points = Lane(lane, warnings);
            Transform[] roll =
            {
                Point(call, "Sergeant", new Vector3(-656f, 60f, 174.5f), 285f, warnings), Point(call, "Viktor", new Vector3(-660.5f, 60f, 176.4f), 105f, warnings),
                Point(call, "Worker_1", new Vector3(-660.8f, 60f, 174.9f), 100f, warnings), Point(call, "Worker_2", new Vector3(-660.7f, 60f, 173.4f), 95f, warnings),
                Point(call, "Guard", new Vector3(-654f, 60f, 172.6f), 300f, warnings),
            };
            for (int i = 0; i < config.beats.Length && i < BeatPlaces.Length; i++)
                config.beats[i].point = PassOpeningRules.Nearest(points.Select(p => p.position).ToArray(), new Vector3(BeatPlaces[i].x, 0f, BeatPlaces[i].y));
            EditorUtility.SetDirty(config);

            var opening = root.gameObject.AddComponent<PassOpening>();
            var arrivalData = new SerializedObject(arrival);
            Fill(opening, so =>
            {
                so.FindProperty("_config").objectReferenceValue = config;
                so.FindProperty("_arrivalDoneFact").objectReferenceValue = AssetDatabase.LoadAssetAtPath<WorldFact>("Assets/_Game/Data/Facts/WorldFact_Arrival_Done.asset");
                so.FindProperty("_sergeant").objectReferenceValue = brains[PassCast.SERGEANT];
                so.FindProperty("_worker").objectReferenceValue = brains[PassCast.WORKER];
                so.FindProperty("_fighter").objectReferenceValue = brains[PassCast.FIGHTER];
                List(so, "_marchers", new[] { PassCast.SERGEANT, PassCast.FIGHTER, PassCast.MAN_1, PassCast.MAN_2, PassCast.GUARD_1 }.Select(n => brains[n]));
                List(so, "_cast", PassCast.People.Select(p => brains[p.Name]));
                List(so, "_props", new Object[] { camp.Find("Fire/FireRing").gameObject, camp.Find("Fire/FireLight").gameObject, camp.Find("Fire/Pot").gameObject, camp.Find("Wagon").gameObject, Root(CHESTS).Find("LorenzBox").gameObject });
                so.FindProperty("_playerStart").objectReferenceValue = start;
                so.FindProperty("_gateSpot").objectReferenceValue = arrivalData.FindProperty("_playerStart").objectReferenceValue;
                List(so, "_rollCallSpots", roll);
                List(so, "_lane", points);
                List(so, "_workerWay", steps);
                so.FindProperty("_jumpTo").objectReferenceValue = jump;
                List(so, "_fallWay", fall);
                so.FindProperty("_fallEnd").objectReferenceValue = end;
                so.FindProperty("_slab").objectReferenceValue = slab;
                so.FindProperty("_bridgeGate").objectReferenceValue = Gate(pass, "BridgeGate", warnings);
            });
            arrivalData.FindProperty("_opening").objectReferenceValue = opening;
            arrivalData.ApplyModifiedProperties();

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            foreach (string warning in warnings) GameLog.Warn(TAG, warning);
            GameLog.Info(TAG, $"Opening placed: {brains.Count} people, {points.Count} road points, beats at {string.Join(", ", config.beats.Select(b => b.point))}, {warnings.Count} warning(s).");
        }

        /// <summary>One wanders before the ruins' gate, one sleeps in the window room by the chest with its back to the way in: too far apart to wake each other. Kept once placed (the names are older than these ruins).</summary>
        private static void Goblins(List<string> warnings)
        {
            Transform holder = Root(GOBLINS);
            if (holder == null)
            {
                holder = new GameObject(GOBLINS).transform;
                Undo.RegisterCreatedObjectUndo(holder.gameObject, "Place Pass Opening");
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GOBLIN);
            foreach ((string name, string spot, bool asleep) in new[] { ("Goblin_Arch", "Terrace", false), ("Goblin_Den", "Den", true) })
            {
                if (!PassRuinsBuilder.TrySpot(spot, out Vector3 at, out float yaw)) { warnings.Add($"{name}: the ruins have no spot '{spot}'"); continue; }
                Transform body = holder.Find(name);
                if (body == null)
                {
                    body = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, holder)).transform;
                    body.name = name;
                    KilledBy(body, name);
                }
                body.SetPositionAndRotation(OnNavMesh(at, warnings, name), Quaternion.Euler(0f, yaw, 0f));
                body.GetComponentInChildren<MonsterRest>(true).enabled = asleep;
            }
        }

        /// <summary>The fact a creature is saved under.</summary>
        private static void KilledBy(Transform body, string name)
        {
            var fact = CampCastAssets.Asset<KilledFact>($"Assets/_Game/Data/Enemies/StartingTown/Generic/KilledFact_{name}.asset", f => f.Init(System.Guid.NewGuid().ToString()), new List<string>());
            Fill(body.GetComponentInChildren<PersistentID>(true), so => so.FindProperty("_killedFact").objectReferenceValue = fact);
        }

        private static List<Transform> Lane(Transform holder, List<string> warnings)
        {
            var along = new List<float> { 0f };
            for (int i = 1; i < Road.Length; i++) along.Add(along[i - 1] + Vector3.Distance(Road[i - 1], Road[i]));
            float total = along[along.Count - 1];
            var stops = new List<float>();
            for (float d = SPACING; d < total - 5f; d += SPACING) stops.Add(d);
            foreach (Vector2 place in BeatPlaces)
            {
                float best = 0f, least = float.MaxValue;
                for (float d = 0f; d < total; d += 0.5f)
                {
                    Vector3 p = At(d);
                    float away = (new Vector2(p.x, p.z) - place).sqrMagnitude;
                    if (away < least) { least = away; best = d; }
                }
                stops.RemoveAll(s => Mathf.Abs(s - best) < 7f);
                stops.Add(best);
            }
            stops.Add(total);
            stops.Sort();
            var points = new List<Transform>();
            foreach (float d in stops)
            {
                Vector3 ahead = Flat(At(Mathf.Min(d + 1.5f, total)) - At(Mathf.Max(d - 1.5f, 0f)));
                float yaw = Quaternion.LookRotation(ahead).eulerAngles.y;
                Transform point = Point(holder, $"Point_{points.Count:00}", At(d), yaw, warnings);
                for (int i = 0; i < Order.Length; i++)
                {
                    float back = Mathf.Max(0f, d - Order[i].back);
                    Vector3 line = Flat(At(back + 1f) - At(Mathf.Max(0f, back - 1f))).normalized;
                    Point(point, $"Place_{i}", At(back) + Quaternion.Euler(0f, -90f, 0f) * line * Order[i].left, yaw, warnings);
                }
                points.Add(point);
            }
            return points;

            Vector3 At(float d)
            {
                int i = 1;
                while (i < along.Count - 1 && along[i] < d) i++;
                return Vector3.Lerp(Road[i - 1], Road[i], Mathf.InverseLerp(along[i - 1], along[i], d));
            }
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        private static void Day(GameObject body, Transform spot, Seat seat, Bed bed, GameEventSO_Float skipped, DayNightConfigSO dayNight, bool torch)
        {
            Fill(GetOrAdd<NpcRoutine>(body), so =>
            {
                so.FindProperty("_brain").objectReferenceValue = body.GetComponentInChildren<EntityBrain>(true);
                so.FindProperty("_onTimeSkipped").objectReferenceValue = skipped;
                so.FindProperty("_torchAtNight").boolValue = torch;
                so.FindProperty("_dayNight").objectReferenceValue = dayNight;
                SerializedProperty blocks = so.FindProperty("_blocks");
                blocks.arraySize = 0;
                blocks.arraySize = bed != null ? 2 : 1;
                Write(blocks.GetArrayElementAtIndex(0), "Evening", bed != null ? 5 : 0, bed != null ? 22 : 0, seat != null ? NpcActivity.Sit : NpcActivity.Stand, spot, seat, null);
                if (bed != null) Write(blocks.GetArrayElementAtIndex(1), "Sleep", 22, 5, NpcActivity.Sleep, null, null, bed);
            });

            static void Write(SerializedProperty block, string label, int from, int to, NpcActivity activity, Transform spot, Seat seat, Bed bed)
            {
                block.FindPropertyRelative("label").stringValue = label;
                block.FindPropertyRelative("startHour").intValue = from;
                block.FindPropertyRelative("endHour").intValue = to;
                block.FindPropertyRelative("activity").intValue = (int)activity;
                block.FindPropertyRelative("spot").objectReferenceValue = spot;
                block.FindPropertyRelative("seat").objectReferenceValue = seat;
                block.FindPropertyRelative("bed").objectReferenceValue = bed;
                block.FindPropertyRelative("waypoints").arraySize = block.FindPropertyRelative("otherSeats").arraySize = 0;
            }
        }

        private static SwingGate Gate(Transform pass, string piece, List<string> warnings)
        {
            Transform holder = pass.Find("Pieces/" + piece), left = holder != null ? holder.Find("Leaf_L") : null, right = holder != null ? holder.Find("Leaf_R") : null;
            if (left == null || right == null) { warnings.Add($"{piece}: no Leaf_L / Leaf_R"); return null; }
            left.localRotation = right.localRotation = Quaternion.identity;    // the sequence opens and shuts them from here
            var gate = GetOrAdd<SwingGate>(holder.gameObject);
            Fill(gate, so =>
            {
                so.FindProperty("_left").objectReferenceValue = left;
                so.FindProperty("_right").objectReferenceValue = right;
                so.FindProperty("_openAngle").floatValue = -90f;
                so.FindProperty("_openAtStart").boolValue = piece == "BridgeGate";
                so.FindProperty("_seconds").floatValue = 3f;
                so.FindProperty("_swingCue").objectReferenceValue = Cue("GateSwing");
                so.FindProperty("_onSfxRequested").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Object>(EVENTS + "OnSfxRequested.asset");
            });
            return gate;
        }

        private static Object Cue(string name) => AssetDatabase.LoadAssetAtPath<Object>($"Assets/_Game/Art/Sounds/SFX/Cue_{name}.asset");

        private static void Handover(GameObject body, DialogueFact fact, string item) => Fill(GetOrAdd<DialogueHandover>(body), so =>
        {
            SerializedProperty facts = so.FindProperty("_facts");
            facts.arraySize = 1;
            facts.GetArrayElementAtIndex(0).objectReferenceValue = fact;
            so.FindProperty("_item").objectReferenceValue = CampCastAssets.Item(item);
            so.FindProperty("_onFactChanged").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Object>(EVENTS + "OnWorldFactChanged.asset");
            so.FindProperty("_onItemReceived").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Object>(EVENTS + "OnRewardItemReceived.asset");
        });

        private static StartDialogueNode Topic(string npc, string topic) =>
            AssetDatabase.LoadAssetAtPath<StartDialogueNode>($"{CampCast.NPCS}/{npc}/Dialogues/{topic}/Start_{npc}_{topic}.asset");

        private static Transform Point(Transform parent, string name, Vector3 at, float yaw, List<string> warnings) =>
            Free(parent, name, OnNavMesh(at, warnings, name), yaw);

        private static Transform Free(Transform parent, string name, Vector3 at, float yaw)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            return t;
        }

        private static Vector3 OnNavMesh(Vector3 at, List<string> warnings, string what)
        {
            // Between two far road points the ground can lie well over the straight line: look again from the ground itself.
            Vector3 ground = OnGround(at);
            if (!NavMesh.SamplePosition(at, out NavMeshHit hit, SNAP, NavMesh.AllAreas) && !NavMesh.SamplePosition(ground, out hit, SNAP, NavMesh.AllAreas)) { warnings.Add($"{what}: no NavMesh within {SNAP} m of {at}"); return at; }
            if (Flat(hit.position - at).magnitude > 0.6f) warnings.Add($"{what}: moved {Flat(hit.position - at).magnitude:0.0} m to the NavMesh at {hit.position}");
            return hit.position;
        }

        private static Transform Root(string name) =>
            SceneManager.GetActiveScene().GetRootGameObjects().Where(g => g.name == name).Select(g => g.transform).FirstOrDefault();

        private static T GetOrAdd<T>(GameObject go) where T : Component => go.TryGetComponent(out T c) ? c : Undo.AddComponent<T>(go);

        private static void Fill(Object target, System.Action<SerializedObject> write)
        {
            var so = new SerializedObject(target);
            write(so);
            so.ApplyModifiedProperties();
        }

        private static void List(SerializedObject so, string name, IEnumerable<Object> values)
        {
            Object[] all = values.ToArray();
            SerializedProperty list = so.FindProperty(name);
            list.arraySize = all.Length;
            for (int i = 0; i < all.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = all[i];
        }
    }
}
