using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The two terrains of Area 1. Unity's <c>Terrain.activeTerrain</c> is whichever was switched on first, so a tool that means the
    /// valley's asks here.
    /// </summary>
    public static class Area1Terrain
    {
        public const string VALLEY = "Terrain_StartingArea", PASS = "Terrain_MountainPass";

        /// <summary>The valley's terrain in the open scene, or null.</summary>
        public static Terrain Valley => Find(VALLEY);

        /// <summary>The mountain pass's terrain, west of x -500, or null.</summary>
        public static Terrain Pass => Find(PASS);

        private static Terrain Find(string name)
        {
            foreach (Terrain terrain in Terrain.activeTerrains) if (terrain.name == name) return terrain;
            return null;
        }
    }
}
