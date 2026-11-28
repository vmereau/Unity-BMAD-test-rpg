using System.Collections.Generic;
using Game.Core;
using Game.Inventory;
using UnityEngine;
using UnityEngine.AI;

namespace Game.World
{
    /// <summary>
    /// Runtime registry of the NavMesh areas door links use (spec-npc-door-traversal). Areas come from
    /// <c>ProjectSettings/NavMeshAreas</c>: <c>Door</c> (unlocked, every NPC), <c>LockedDoor</c> (no NPC), and
    /// <c>DoorKey1..8</c>, handed out first come to the key items of the scene's locks, so a new key needs no setup.
    /// </summary>
    public static class DoorNavAreas
    {
        private const string TAG = "[DoorNav]";
        public const int KEY_SLOT_COUNT = 8;

        private static readonly Dictionary<ItemSO, int> _keyAreas = new Dictionary<ItemSO, int>();
        private static readonly List<ItemSO> _keys = new List<ItemSO>();
        private static bool _overflowWarned;
        private static int _doorArea = -2, _lockedArea = -2, _firstKeyArea = -2;

        // Domain reload is off in this project: static state must be cleared on entering play mode.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _keyAreas.Clear();
            _keys.Clear();
            _overflowWarned = false;
            _doorArea = _lockedArea = _firstKeyArea = -2;
        }

        private static void Resolve()
        {
            if (_doorArea != -2) return;
            _doorArea = NavMesh.GetAreaFromName("Door");
            _lockedArea = NavMesh.GetAreaFromName("LockedDoor");
            _firstKeyArea = NavMesh.GetAreaFromName("DoorKey1");
            if (_doorArea < 0 || _lockedArea < 0 || _firstKeyArea < 0)
                GameLog.Error(TAG, "NavMesh areas Door / LockedDoor / DoorKey1..8 missing from ProjectSettings/NavMeshAreas");
        }

        public static int DoorArea { get { Resolve(); return _doorArea; } }
        public static int LockedArea { get { Resolve(); return _lockedArea; } }

        /// <summary>First door area (Door) and how many contiguous door areas follow it (Door, LockedDoor, 8 keys).</summary>
        public static int FirstArea { get { Resolve(); return _doorArea; } }
        public const int AREA_COUNT = 2 + KEY_SLOT_COUNT;

        /// <summary>The key's area, assigned on first use; -1 with no key or when the 8 slots are taken (warned once).</summary>
        public static int AreaForKey(ItemSO key)
        {
            if (key == null) return -1;
            Resolve();
            if (_keyAreas.TryGetValue(key, out int area)) return area;
            if (_keys.Count >= KEY_SLOT_COUNT || _firstKeyArea < 0)
            {
                if (!_overflowWarned)
                    GameLog.Warn(TAG, $"More than {KEY_SLOT_COUNT} door keys — '{key.name}' doors are closed to every NPC");
                _overflowWarned = true;
                return -1;
            }
            area = _firstKeyArea + _keys.Count;
            _keys.Add(key);
            _keyAreas[key] = area;
            return area;
        }

        /// <summary>Number of keys with an area; <see cref="KeyAt"/> / <see cref="KeyAreaAt"/> list them.</summary>
        public static int KeyCount => _keys.Count;
        public static ItemSO KeyAt(int index) => _keys[index];
        public static int KeyAreaAt(int index) => _keyAreas[_keys[index]];
    }
}
