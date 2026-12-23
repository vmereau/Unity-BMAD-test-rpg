using System.Collections.Generic;
using Game.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// Gives the camp's last graybox boxes a finished look without moving them: flag poles, the pillory, the latrine,
    /// the bridge and ramp rails, the moored boats, the rubble tip, the market hut's counter, the wretches' hovels.
    /// Each box keeps its name, pose and collider, so hand edits, NavMesh volumes and quests still find it; its renderer
    /// is switched off and a piece of <c>SmallSites.fbx</c> hangs in its place under a <c>Finish_*</c> child. The Sites
    /// and Camp Edge builders call <see cref="Finish"/> after their hand edits; the menu does the open scene alone.
    /// </summary>
    public static class CampSmallSites
    {
        private const string TAG = "[CampSmallSites]";
        private const string BLOCKOUT_ROOT = "Area1_Blockout";
        public const string MODEL_PATH = "Assets/_Game/Art/Environment/Camp/models/small sites/SmallSites.fbx";
        private const string SCRIPT = "Assets/_Game/Art/Environment/Camp/models/small sites/Source~/build_small_sites.py";
        private const string KIT_FIRE = "/Outskirts/SouthWestCamp/SM_FireCamp_01b";
        public const string PREFIX = "Finish_";
        private const float BAR_MODEL = 3f;      // length of the RailBar piece
        private const float FLAG_POLE = 6f;
        private const float FLAG_POLE_TALL = 11.3f;
        private const float SAME_POST = 0.02f;
        private const float POST_SET = 1.5f;     // rail post with its buried foot

        /// <summary>Whole objects drawn by one piece at their origin: every graybox renderer under them goes off.</summary>
        private static readonly (string Path, string Piece)[] Whole =
        {
            ("Latrine", "Latrine"),
            ("TentCamp/WretchesCorner/worker-hut-16", "Hovel_A"),
            ("TentCamp/WretchesCorner/worker-hut-17", "Hovel_B"),
            ("TentCamp/WretchesCorner/worker-hut-17 (1)", "Hovel_A"),
            ("TentCamp/WretchesCorner/worker-hut-18", "Hovel_B"),
            ("TentCamp/PlayersZone/worker-tarp-north (2)", "TarpBay"),
        };

        [MenuItem("Tools/World/Finish Area 1 Small Sites")]
        internal static void FinishScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                GameLog.Error(TAG, "Leave Play mode and close Prefab Mode first; nothing changed.");
                return;
            }
            GameObject root = GameObject.Find(BLOCKOUT_ROOT);
            if (root == null)
            {
                GameLog.Error(TAG, $"Need {BLOCKOUT_ROOT} in the open scene; nothing changed.");
                return;
            }
            GuardPostBuilder.Remap(MODEL_PATH);
            int done = Finish(root.transform);
            EditorSceneManager.MarkSceneDirty(root.scene);
            GameLog.Info(TAG, $"{done} graybox objects finished. Save the scene; rebake the NavMesh if a piece is new.");
        }

        /// <summary>Dresses what it finds under <paramref name="area"/> and returns how many objects that was. Run again, it gives the same result.</summary>
        public static int Finish(Transform area)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            if (model == null)
            {
                GameLog.Warn(TAG, $"No {MODEL_PATH} (run {SCRIPT}): the small sites stay graybox.");
                return 0;
            }
            int done = 0;
            foreach ((string path, string piece) in Whole)
            {
                Transform holder = area.Find(path);
                if (holder == null) continue;
                HideAll(holder);
                Hang(model, piece, holder, Vector3.zero, Vector3.one);
                done++;
            }
            done += FlagPoles(model, area.Find("CampCentre"));
            done += Pillory(model, area.Find("CampCentre/Stage"));
            done += Rails(model, area.Find("BridgeRails"), "Rail_");
            done += Rails(model, area.Find("CampEdge/RampRail"), "Bar_");
            done += Rails(model, area.Find("CampEdge/ShoreRail"), "Bar_");
            done += Boat(model, area.Find("Docks/Boat"));
            done += Boat(model, area.Find("GangDock/Boat"));
            done += Tip(model, area.Find("WorkshopYard/RubbleTip"));
            done += Counter(model, area.Find("TentCamp/MafiaZone/worker-hut-30/TradingCounter"));
            done += FireRing(area.Find("WorkGangTents/FireRing"));
            return done;
        }

        private static int FlagPoles(GameObject model, Transform centre)
        {
            if (centre == null) return 0;
            int done = 0;
            foreach (Transform flag in centre)
            {
                Transform pole = flag.name.StartsWith("Flag_") ? flag.Find("Pole") : null;
                if (pole == null) continue;
                float top = pole.localPosition.y + pole.localScale.y * 0.5f; // the box reaches below the ground
                bool tall = top > FLAG_POLE * 1.4f;
                Hide(pole);
                Hang(model, tall ? "FlagPole_Tall" : "FlagPole", flag, Vector3.zero, new Vector3(1f, top / (tall ? FLAG_POLE_TALL : FLAG_POLE), 1f));
                done++;
            }
            return done;
        }

        private static int Pillory(GameObject model, Transform stage)
        {
            Transform board = stage != null ? stage.Find("Pillory_Board") : null;
            if (board == null) return 0;
            foreach (string part in new[] { "Post", "Pillory_Board", "Pillory_Top", "Chain" })
                if (stage.Find(part) is Transform box && box != null) Hide(box);
            // The board's middle is 1.45 m over the deck.
            Hang(model, "Pillory", stage, board.localPosition - new Vector3(0f, 1.45f, 0f), Vector3.one);
            return 1;
        }

        /// <summary>Posts and bars of a rail: <paramref name="bar"/> starts the bars' names, along their local z.</summary>
        private static int Rails(GameObject model, Transform rail, string bar)
        {
            if (rail == null) return 0;
            int done = 0;
            Vector3 lastPost = Vector3.positiveInfinity; // two pieces of a line each stand a post on their joint
            foreach (Transform box in rail)
            {
                Vector3 size = box.localScale;
                if (box.name.StartsWith("Post_"))
                {
                    bool set = size.y > POST_SET * 0.75f;
                    Hide(box);
                    bool drawn = Vector3.Distance(lastPost, box.localPosition) < SAME_POST;
                    lastPost = box.localPosition;
                    if (drawn)
                    {
                        Clear(box);
                        continue;
                    }
                    HangInBox(model, set ? "RailPost_Set" : "RailPost", box, 0, new Vector3(0f, size.y * 0.5f, 0f), new Vector3(1f, set ? size.y / POST_SET : size.y, 1f));
                }
                else if (box.name.StartsWith(bar))
                {
                    int pieces = Mathf.Max(1, Mathf.RoundToInt(size.z / BAR_MODEL));
                    float length = size.z / pieces;
                    Hide(box);
                    for (int i = 0; i < pieces; i++)
                        HangInBox(model, "RailBar", box, i, new Vector3(0f, 0f, (i + 0.5f) * length - size.z * 0.5f), new Vector3(1f, 1f, length / BAR_MODEL));
                }
                else continue;
                done++;
            }
            return done;
        }

        /// <summary>The skiff takes the hull box's pose, which the user turned by hand, and its length.</summary>
        private static int Boat(GameObject model, Transform boat)
        {
            Transform hull = boat != null ? boat.Find("Hull") : null;
            if (hull == null) return 0;
            foreach (Transform part in boat) Hide(part);
            HangInBox(model, "Skiff", hull, 0, new Vector3(0f, -0.1f, 0f), new Vector3(1.04f, 1f, 1.19f));
            return 1;
        }

        private static int Tip(GameObject model, Transform heap)
        {
            if (heap == null) return 0;
            int index = 0;
            foreach (Transform rock in heap)
            {
                Hide(rock);
                Hang(model, $"TipStone_{index++ % 3}", rock, Vector3.zero, Vector3.one);
            }
            return index;
        }

        private static int Counter(GameObject model, Transform counter)
        {
            if (counter == null) return 0;
            Hide(counter);
            HangInBox(model, "Counter", counter, 0, Vector3.zero, Vector3.one);
            return 1;
        }

        /// <summary>The kit's campfire, a copy of the outskirts camp's, with the shared flames and the night's hours.</summary>
        private static int FireRing(Transform ring)
        {
            GameObject source = GameObject.Find(KIT_FIRE);
            if (ring == null || source == null) return 0;
            const string NAME = PREFIX + "Fire";
            HideAll(ring);
            if (ring.Find(NAME) is Transform old && old != null) Object.DestroyImmediate(old.gameObject);
            Transform fire = Object.Instantiate(source, ring).transform;
            fire.name = NAME;
            fire.localPosition = Vector3.zero;
            FireEffectBuilder.NightFireLight(fire);
            FireEffectBuilder.DressKitFire(fire);
            return 1;
        }

        private static void HideAll(Transform holder)
        {
            foreach (Renderer renderer in holder.GetComponentsInChildren<Renderer>(true))
                if (!UnderFinish(renderer.transform, holder)) renderer.enabled = false;
        }

        private static bool UnderFinish(Transform part, Transform holder)
        {
            for (Transform t = part; t != null && t != holder; t = t.parent)
                if (t.name.StartsWith(PREFIX)) return true;
            return false;
        }

        private static void Clear(Transform box)
        {
            for (int i = box.childCount - 1; i >= 0; i--)
                if (box.GetChild(i).name.StartsWith(PREFIX)) Object.DestroyImmediate(box.GetChild(i).gameObject);
        }

        private static void Hide(Transform box)
        {
            if (box.TryGetComponent(out Renderer renderer)) renderer.enabled = false;
        }

        /// <summary>Hangs a piece in a scaled box, in metres along the box's axes, whatever the box's own scale.</summary>
        private static void HangInBox(GameObject model, string piece, Transform box, int index, Vector3 at, Vector3 scale)
        {
            Vector3 size = box.localScale;
            Hang(model, piece, box, new Vector3(at.x / size.x, at.y / size.y, at.z / size.z), new Vector3(scale.x / size.x, scale.y / size.y, scale.z / size.z), index);
        }

        private static void Hang(GameObject model, string piece, Transform parent, Vector3 at, Vector3 scale, int index = 0)
        {
            Transform source = model.transform.Find(piece);
            string name = index == 0 ? PREFIX + piece : $"{PREFIX}{piece}_{index}";
            if (parent.Find(name) is Transform old && old != null) Object.DestroyImmediate(old.gameObject);
            if (source == null)
            {
                GameLog.Error(TAG, $"{MODEL_PATH} has no '{piece}'; {parent.name} shows nothing there.");
                return;
            }
            var child = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            child.GetComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
            child.GetComponent<MeshRenderer>().sharedMaterials = source.GetComponent<MeshRenderer>().sharedMaterials;
            child.layer = parent.gameObject.layer;
            GameObjectUtility.SetStaticEditorFlags(child, GameObjectUtility.GetStaticEditorFlags(parent.gameObject));
            child.transform.SetParent(parent, false);
            child.transform.localPosition = at;
            child.transform.localScale = scale;
        }

        /// <summary>The pieces the tables above ask for, for the tests.</summary>
        public static IEnumerable<string> Pieces()
        {
            foreach ((_, string piece) in Whole) yield return piece;
            foreach (string piece in new[] { "FlagPole", "FlagPole_Tall", "Pillory", "RailPost", "RailPost_Set", "RailBar", "Skiff", "TipStone_0", "TipStone_1", "TipStone_2", "Counter" })
                yield return piece;
        }
    }
}
