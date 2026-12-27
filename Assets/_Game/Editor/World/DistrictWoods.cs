using System.Collections.Generic;
using Game.Core;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The camp's wood, by district. The whole camp is built of one common wood; only the East Court, whose timber workers bring
    /// home logs and bark, has its own. The other districts are told apart by who built their huts and how well they are kept
    /// (<c>build_district_huts.py</c>), never by a colour (spec-camp-districts-lore-looks). <see cref="ApplyTo"/> sets the wood in a
    /// site's prefab in place, because a rebuild would renumber objects the scene points to.
    /// </summary>
    public static class DistrictWoods
    {
        private const string TAG = "[DistrictWoods]";
        private const string MATERIALS = "Assets/_Game/Art/Environment/Camp/Materials/";
        public const string KETTLE = "kettle-yard", WRETCHES = "wretches-corner", WARREN = "warren", EAST_COURT = "east-court", PITSIDE = "pitside";
        /// <summary>No district: the Company's own ground, in the camp's common wood.</summary>
        public const string COMPANY = "company";
        public const string BOARD = "M_Camp_HutShell", FRAME = "M_Camp_HutShellDark", POLE = "M_Camp_PoleWood", LOG = "M_Camp_PalisadeLog", BARK = "M_Camp_BarkSlab";

        /// <summary>District to the names of its board and frame materials.</summary>
        public static readonly IReadOnlyDictionary<string, (string board, string frame)> Woods = new Dictionary<string, (string, string)>
        {
            [KETTLE] = (BOARD, FRAME),
            [WRETCHES] = (BOARD, FRAME),
            [WARREN] = (BOARD, FRAME),
            [EAST_COURT] = ("M_Camp_BarkBoard", "M_Camp_BarkFrame"),
            [PITSIDE] = (BOARD, FRAME),
        };

        /// <summary>The woods four districts wore before, to the common wood of the same use: a prefab still on one is put right by <see cref="Dress"/>.</summary>
        private static readonly IReadOnlyDictionary<string, string> Retired = new Dictionary<string, string>
        {
            ["M_Camp_DryBoard"] = BOARD, ["M_Camp_BleachedBoard"] = BOARD, ["M_Camp_DampBoard"] = BOARD, ["M_Camp_TarBoard"] = BOARD,
            ["M_Camp_DryFrame"] = FRAME, ["M_Camp_BleachedFrame"] = FRAME, ["M_Camp_DampFrame"] = FRAME, ["M_Camp_TarFrame"] = FRAME,
        };

        /// <summary>The districts' own sites. The huts and the groundworks take their wood when they are built.</summary>
        private static readonly (string district, string prefab)[] Sites =
        {
            (WRETCHES, "Assets/_Game/Prefabs/World/WretchesShelves/WretchesShelves.prefab"),
            (WARREN, "Assets/_Game/Prefabs/World/Warren/Warren.prefab"),
            (EAST_COURT, "Assets/_Game/Prefabs/World/EastCourt/EastCourt.prefab"),
            (PITSIDE, "Assets/_Game/Prefabs/World/GangCorner/GangCorner.prefab"),
        };

        private static readonly (string prefix, string district)[] Prefixes =
        {
            ("Kettle_", KETTLE), ("Wretches_", WRETCHES), ("Warren_", WARREN), ("EastCourt_", EAST_COURT), ("Pitside_", PITSIDE), ("Arrival_", COMPANY),
        };

        /// <summary>The district a groundworks piece is named after (<see cref="COMPANY"/> outside them), or null.</summary>
        public static string OfPiece(string piece)
        {
            foreach ((string prefix, string district) in Prefixes)
                if (piece != null && piece.StartsWith(prefix, System.StringComparison.Ordinal)) return district;
            return null;
        }

        /// <summary>The name of the material a district uses where <paramref name="common"/> stands; the same name when it has no own.</summary>
        public static string For(string district, string common)
        {
            if (common != null && Retired.TryGetValue(common, out string now)) common = now;
            if (district == null || !Woods.TryGetValue(district, out (string board, string frame) own) || own.board == BOARD) return common;
            if (common == LOG) return BARK;
            return common == BOARD ? own.board : common == FRAME || common == POLE ? own.frame : common;
        }

        /// <summary>Swaps the common woods for the district's on every renderer under <paramref name="root"/> that is not part of a nested prefab. Returns how many slots changed.</summary>
        internal static int Dress(Transform root, string district)
        {
            int changed = 0;
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (PrefabUtility.IsPartOfPrefabInstance(renderer)) continue;
                Material[] materials = renderer.sharedMaterials;
                bool touched = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] == null) continue;
                    string old = materials[i].name;
                    string name = For(district, renderer.name == "Bark" && Retired.ContainsKey(old) ? LOG : old);   // bark slabs wore the retired frame wood too
                    if (name == materials[i].name) continue;
                    Material own = Load(name);
                    if (own == null) continue;
                    materials[i] = own;
                    touched = true;
                    changed++;
                }
                if (touched) renderer.sharedMaterials = materials;
            }
            return changed;
        }

        internal static Material Load(string name)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MATERIALS + name + ".mat");
            if (material == null) GameLog.Error(TAG, $"{MATERIALS}{name}.mat is missing");
            return material;
        }

        [MenuItem("Tools/World/Set Area 1 District Woods")]
        private static void ApplyMenu()
        {
            foreach ((string district, string _) in Sites) ApplyTo(district);
        }

        /// <summary>Sets a district's wood in its own site's prefab, in place: no object is made, renamed or renumbered.</summary>
        internal static void ApplyTo(string district)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                GameLog.Error(TAG, "Leave Play mode and close Prefab Mode first; nothing changed.");
                return;
            }
            if (Load(Woods[district].board) == null || Load(Woods[district].frame) == null || Load(BARK) == null) return;   // each names what is missing
            foreach ((string of, string path) in Sites)
            {
                if (of != district) continue;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) { GameLog.Error(TAG, $"{path} is missing"); continue; }
                int changed = Dress(prefab.transform, district);
                if (changed > 0) PrefabUtility.SavePrefabAsset(prefab);
                GameLog.Info(TAG, $"{path}: {changed} material slot(s) set to the {district} wood.");
            }
        }
    }
}
