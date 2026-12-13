using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// The name the player reads for each region scene (spec-esc-menu-save-load-slate-and-bone): the save list never shows
    /// a scene name. Read by <c>SaveSystem</c> (written into each save) and by the slot list (older saves without a name).
    /// </summary>
    [CreateAssetMenu(menuName = "Game/World/Region Catalog", fileName = "RegionCatalog")]
    public class RegionCatalogSO : ScriptableObject
    {
        /// <summary>Shown for a scene the catalog does not list (or no catalog at all).</summary>
        public const string UNKNOWN_PLACE = "Unknown place";

        [Serializable]
        public struct Entry
        {
            [Tooltip("Region scene name, as SceneLoader loads it (e.g. StartingTown).")]
            public string sceneName;
            [Tooltip("The name the player reads (e.g. Alderath Camp).")]
            public string displayName;
        }

        [SerializeField] private List<Entry> _regions = new();

        public IReadOnlyList<Entry> Regions => _regions;

        /// <summary>The display name of <paramref name="sceneName"/>, or <see cref="UNKNOWN_PLACE"/>.</summary>
        public string DisplayName(string sceneName)
        {
            if (!string.IsNullOrEmpty(sceneName))
                foreach (var entry in _regions)
                    if (entry.sceneName == sceneName && !string.IsNullOrEmpty(entry.displayName))
                        return entry.displayName;
            return UNKNOWN_PLACE;
        }

        /// <summary>Same as <see cref="DisplayName"/>, null-safe on the catalog.</summary>
        public static string DisplayName(RegionCatalogSO catalog, string sceneName) =>
            catalog != null ? catalog.DisplayName(sceneName) : UNKNOWN_PLACE;

        /// <summary>Editor / test setup: replaces the list.</summary>
        public void SetRegions(IEnumerable<Entry> regions)
        {
            _regions = new List<Entry>(regions);
        }
    }
}
