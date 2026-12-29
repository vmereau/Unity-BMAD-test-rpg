using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Game.Core;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The Company yard between the inner gate, the store, the Stoneworks and the fort, a generated prefab built round a Blender model
    /// (<c>Art/Environment/Camp/models/company yard</c>): the muster board, the well and its trough, the tailor's house, its wash tub and
    /// cloth frames, the convoy shed with its wagon and goods, and the rocks, dead wood and low plants at the fort's foot (kit prefabs, placed by
    /// the same parts file). The farm's contract and code (<see cref="FarmBuilder"/>): one object per piece under <c>Pieces</c>, its root at the
    /// world's origin and not turned. The scene's root is hand-owned: <see cref="Place"/> stands it once and no build tool replaces it.
    /// </summary>
    public static class CompanyYardBuilder
    {
        private const string TAG = "[CompanyYardBuilder]";
        internal const string MODEL_FOLDER = "Assets/_Game/Art/Environment/Camp/models/company yard/";
        /// <summary>A constant, for <see cref="SiteInteriors"/>: reading <see cref="Yard"/> there would start this class before its own lists.</summary>
        internal const string PARTS = MODEL_FOLDER + "CompanyYard.json";
        internal const string GROUND_PATH = MODEL_FOLDER + "Source~/company_yard_ground.json";
        internal const string ROOT = "CompanyYard", SEATED = "/Area1_Blockout/" + ROOT, HOUSE = "TailorHouse", SHED = "ConvoyShed";
        private const string MATERIALS = "Assets/_Game/Art/Environment/Camp/Materials/";
        private const string STONES = "Assets/Hivemind/HDRP(Default)/MedievalFantasyVillage/Art/Prefabs/", FERNS = "Assets/_Game/Art/Environment/Wilds/Undergrowth/";

        // The terrain grid the model stands on, world x, z.
        private const float GRID_MIN_X = -10f, GRID_MIN_Z = -28f, GRID_STEP = 0.5f;
        private const int GRID_COLUMNS = 63, GRID_ROWS = 75;

        public static readonly FarmBuilder.Site Yard = new FarmBuilder.Site
        {
            Name = ROOT, Root = ROOT, Script = "build_company_yard.py",
            Graybox = System.Array.Empty<string>(),   // nothing stood here
            Needed = new[] { "MusterBoard", "Well", HOUSE, SHED, "ConvoyWagon", "CarterBunk" },
            Anchors = new[]
            {
                ("musterBoard", 4), ("well", 4), ("roomShop", 6), ("roomLoft", 6), ("doorShop", 6), ("doorBack", 6), ("window", 6),
                ("counterOutside", 4), ("counterInside", 4), ("loom", 4), ("bed", 4), ("wagon", 4), ("bunk", 4),
            },
            Lights = new[] { ("TailorLantern", new Color(1f, 0.7f, 0.42f), 3.5f, 6f), ("ShedLantern", new Color(1f, 0.7f, 0.42f), 3.5f, 7f) },
            PrefabFolder = "Assets/_Game/Prefabs/World/CompanyYard/", ModelFolder = MODEL_FOLDER, Under = "/Area1_Blockout/", Command = "Tools/World/Build Company Yard Prefab",
            OwnSlots = new[]
            {
                ("Cy_RoofMoss", MATERIALS + "M_Camp_RoofMoss.mat"), ("Cy_RustCloth", InteriorKitBuilder.MATERIALS + "M_Int_WoolRust.mat"),
                ("Cy_WoolWorn", MATERIALS + "M_Camp_WoolPale.mat"), ("Cy_WoolGrey", InteriorKitBuilder.MATERIALS + "M_Int_WoolGrey.mat"),
            },
            Kit = new[]
            {
                ("SM_Rock_08", FortSideEntranceBuilder.ROCK_FOLDER + "SM_Rock_08.prefab"), ("SM_Rock_09", FortSideEntranceBuilder.ROCK_FOLDER + "SM_Rock_09.prefab"),
                ("SM_bigRockA_a1", STONES + "SM_bigRockA_a1.prefab"), ("SM_bigRockB_a1", STONES + "SM_bigRockB_a1.prefab"),
                ("SM_smallStoneA_a1", STONES + "SM_smallStoneA_a1.prefab"), ("SM_smallStoneB_a1", STONES + "SM_smallStoneB_a1.prefab"), ("SM_smallStoneC_a1", STONES + "SM_smallStoneC_a1.prefab"),
                ("SM_smallStoneD_a1", STONES + "SM_smallStoneD_a1.prefab"), ("SM_smallStoneE_a1", STONES + "SM_smallStoneE_a1.prefab"),
                ("Under_FernBrown", FERNS + "Under_FernBrown.prefab"), ("Under_FernGreen", FERNS + "Under_FernGreen.prefab"),
            },
        };

        /// <summary>The terrain's heights under the yard. Run after sculpting there, then rerun the model script and rebuild the prefab.</summary>
        [MenuItem("Tools/World/Capture Company Yard Ground")]
        internal static void CaptureGround()
        {
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null || GameObject.Find("/Area1_Blockout") == null)
            {
                GameLog.Error(TAG, "Open StartingTown first: no terrain or no Area1_Blockout; nothing written.");
                return;
            }
            float y = terrain.transform.position.y;
            var text = new StringBuilder();
            text.Append(string.Format(CultureInfo.InvariantCulture, "{{\"minX\": {0}, \"minZ\": {1}, \"step\": {2}, \"columns\": {3}, \"rows\": {4}, \"heights\": [\n",
                GRID_MIN_X, GRID_MIN_Z, GRID_STEP, GRID_COLUMNS, GRID_ROWS));
            for (int row = 0; row < GRID_ROWS; row++)
            {
                text.Append('[');
                for (int column = 0; column < GRID_COLUMNS; column++)
                    text.Append((terrain.SampleHeight(new Vector3(GRID_MIN_X + column * GRID_STEP, 0f, GRID_MIN_Z + row * GRID_STEP)) + y).ToString("F3", CultureInfo.InvariantCulture)).Append(column < GRID_COLUMNS - 1 ? "," : "");
                text.Append(row < GRID_ROWS - 1 ? "],\n" : "]\n");
            }
            text.Append("]}\n");
            File.WriteAllText(GROUND_PATH, text.ToString());
            GameLog.Info(TAG, $"Wrote {GROUND_PATH}. Rerun {Yard.Script}, then {Yard.Command}.");
        }

        [MenuItem("Tools/World/Build Company Yard Prefab")]
        private static void BuildMenu() => FarmBuilder.Build(Yard);

        [MenuItem("Tools/World/Place Company Yard")]
        private static void PlaceMenu() => Place();

        /// <summary>
        /// Stands the prefab under <c>Area1_Blockout</c> when it isn't there yet. A rerun leaves the root and every piece moved by hand as
        /// they are. It never saves and never bakes. False, with nothing changed, when something is missing.
        /// </summary>
        internal static bool Place()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                GameLog.Error(TAG, "Leave Play mode and close Prefab Mode first; nothing changed.");
                return false;
            }
            GameObject area = GameObject.Find("/Area1_Blockout");
            string problem = null;
            if (area == null) problem = "open StartingTown first (Area1_Blockout is needed)";
            else FarmBuilder.CanSeat(Yard, new Dictionary<string, JObject>(), out problem);   // it stands on no plot of the layout
            if (problem != null)
            {
                GameLog.Error(TAG, $"{problem}; nothing changed.");
                return false;
            }
            Transform root = area.transform.Find(ROOT);
            if (root != null)
            {
                if (!root.gameObject.activeInHierarchy || root.position.sqrMagnitude > 0.0001f || Quaternion.Angle(root.rotation, Quaternion.identity) > 0.1f || root.lossyScale != Vector3.one)
                    GameLog.Warn(TAG, $"{SEATED} is switched off, or not unturned at the world's origin: its pieces, goods and light no longer stand where the parts file says. Left as it is.");
                else GameLog.Info(TAG, $"{SEATED} already stands: left as it is.");
                return true;
            }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Yard.Prefab), area.transform);
            instance.name = ROOT;
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Undo.RegisterCreatedObjectUndo(instance, "Place Company Yard");
            EditorSceneManager.MarkSceneDirty(instance.scene);
            GameLog.Info(TAG, "Company yard placed. Run Furnish Area 1 Interiors and Place Interior Daylight, bake the NavMesh, then paint, scatter and decals.");
            return true;
        }
    }
}
