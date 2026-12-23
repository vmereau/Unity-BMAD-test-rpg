using System;
using System.Collections.Generic;
using System.IO;

namespace Game.Editor.World
{
    /// <summary>
    /// The game's own prefabs a site's goods list can name beside the pack kit pieces: seats (<c>Seat_*</c>), beds (<c>Bed_*</c>),
    /// cooking stations (<c>CookingStation_*</c>) and the interior kit's furniture and dishes. <see cref="WorkerHutKitBuilder.Piece"/>
    /// looks here first, so every site builder can place them; they keep their colliders and scripts (a pack piece loses its
    /// colliders). Chests aren't here: a container needs its own save id in the scene (<see cref="ContainerPlacer"/>).
    /// </summary>
    internal static class SiteGoods
    {
        private const string CONTAINER_PREFIX = "Container_";
        private static readonly (string prefix, string folder)[] Families =
        {
            ("Seat_", SeatAndToolPrefabBuilder.SEAT_FOLDER + "/"),
            ("Bed_", InteriorKitBuilder.BED_FOLDER),
            ("CookingStation_", InteriorKitBuilder.STATION_FOLDER),
        };
        private static readonly HashSet<string> Furniture = new HashSet<string>(InteriorKitBuilder.StaticNames);

        /// <summary>Path of the game prefab called <paramref name="name"/>; null when it is a pack kit piece.</summary>
        internal static string Path(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (name.StartsWith(CONTAINER_PREFIX, StringComparison.Ordinal))
                throw new InvalidOperationException($"'{name}' can't stand in a goods list: a chest needs a save id in the scene. Place it with ContainerPlacer.");
            if (Furniture.Contains(name)) return InteriorKitBuilder.STATIC_FOLDER + name + ".prefab";
            foreach ((string prefix, string folder) in Families)
            {
                if (!name.StartsWith(prefix, StringComparison.Ordinal)) continue;
                string path = folder + name + ".prefab";
                if (File.Exists(path)) return path;
            }
            return null;
        }
    }
}
