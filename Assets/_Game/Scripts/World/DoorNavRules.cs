using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Pure rules for NPC door use (spec-npc-door-traversal): which NavMesh area a door's link carries, which areas an
    /// agent may path through, what a door must do to return to the state an NPC found it in, and where its leaf is.
    /// Tested by <c>DoorNavRulesTests</c>.
    /// </summary>
    public static class DoorNavRules
    {
        /// <summary>
        /// Area of a door's link: <paramref name="doorArea"/> when unlocked; the key's own area when locked with a key;
        /// <paramref name="lockedArea"/> (no NPC holds it) when locked with no key, or when the key got no area.
        /// </summary>
        public static int LinkArea(bool locked, int keyArea, int doorArea, int lockedArea)
        {
            if (!locked) return doorArea;
            return keyArea >= 0 ? keyArea : lockedArea;
        }

        /// <summary>Mask with every door area removed: the mask of an agent that never uses doors.</summary>
        public static int WithoutDoorAreas(int mask, int firstDoorArea, int doorAreaCount)
        {
            for (int i = 0; i < doorAreaCount; i++)
            {
                int area = firstDoorArea + i;
                if (area >= 0 && area < 32) mask &= ~(1 << area);
            }
            return mask;
        }

        /// <summary>Adds <paramref name="area"/> to <paramref name="mask"/> (ignored when out of range).</summary>
        public static int With(int mask, int area) => area >= 0 && area < 32 ? mask | (1 << area) : mask;

        /// <summary>True when an NPC may cross: the door is unlocked, or it holds the lock's key.</summary>
        public static bool CanPass(bool locked, bool hasKey) => !locked || hasKey;

        /// <summary>
        /// What the door must do once the last NPC is through, given the state found (<paramref name="foundOpen"/>,
        /// <paramref name="foundLocked"/>) and its state now: close it if it was found closed, relock it if it was found
        /// locked. A door found open stays open.
        /// </summary>
        public static void RestoreActions(bool foundOpen, bool foundLocked, bool nowOpen, bool nowLocked,
            out bool close, out bool relock)
        {
            close = !foundOpen && nowOpen;
            relock = foundLocked && !nowLocked;
        }

        /// <summary>
        /// Leaf of a door from its closed box collider (local <paramref name="size"/> in the collider's frame): the
        /// width runs along the larger horizontal axis, so the crossing runs along the other one.
        /// Returns the local width axis (X or Z) and the width.
        /// </summary>
        public static Vector3 LeafWidthAxis(Vector3 size, out float width)
        {
            if (size.x >= size.z)
            {
                width = size.x;
                return Vector3.right;
            }
            width = size.z;
            return Vector3.forward;
        }
    }
}
