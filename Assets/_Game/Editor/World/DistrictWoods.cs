using System.Collections.Generic;
using Game.Core;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The five districts' own woods (<c>Art/Environment/Camp/Textures/T_Camp_Wood*</c>): which material stands in for the
    /// camp's common one. The builders of the districts' own sites name the same materials, so a rebuild keeps them;
    /// <see cref="ApplyTo"/> sets them in a prefab in place, because a rebuild would renumber objects the scene points to.
    /// </summary>
    public static class DistrictWoods
    {
        private const string TAG = "[DistrictWoods]";
        private const string MATERIALS = "Assets/_Game/Art/Environment/Camp/Materials/";
        public const string KETTLE = "kettle-yard", WRETCHES = "wretches-corner", WARREN = "warren", EAST_COURT = "east-court", PITSIDE = "pitside";
        public const string BOARD = "M_Camp_HutShell", FRAME = "M_Camp_HutShellDark", POLE = "M_Camp_PoleWood", LOG = "M_Camp_PalisadeLog", BARK = "M_Camp_BarkSlab";

        /// <summary>District to the names of its board and frame materials.</summary>
        public static readonly IReadOnlyDictionary<string, (string board, string frame)> Woods = new Dictionary<string, (string, string)>
        {
            [KETTLE] = ("M_Camp_DryBoard", "M_Camp_DryFrame"),
            [WRETCHES] = ("M_Camp_BleachedBoard", "M_Camp_BleachedFrame"),
            [WARREN] = ("M_Camp_DampBoard", "M_Camp_DampFrame"),
            [EAST_COURT] = ("M_Camp_BarkBoard", "M_Camp_BarkFrame"),
            [PITSIDE] = ("M_Camp_TarBoard", "M_Camp_TarFrame"),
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
            ("Kettle_", KETTLE), ("Wretches_", WRETCHES), ("Warren_", WARREN), ("EastCourt_", EAST_COURT), ("Pitside_", PITSIDE),
        };

        /// <summary>The district a groundworks piece is named after, or null.</summary>
        public static string OfPiece(string piece)
        {
            foreach ((string prefix, string district) in Prefixes)
                if (piece != null && piece.StartsWith(prefix, System.StringComparison.Ordinal)) return district;
            return null;
        }

        /// <summary>The name of the material a district uses where the camp's common one is <paramref name="common"/>; the same name when it has no own.</summary>
        public static string For(string district, string common)
        {
            if (!Woods.TryGetValue(district, out (string board, string frame) wood)) return common;
            if (common == LOG && district == EAST_COURT) return BARK;
            return common == BOARD ? wood.board : common == FRAME || common == POLE || common == LOG ? wood.frame : common;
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
                    string name = For(district, materials[i].name);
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
