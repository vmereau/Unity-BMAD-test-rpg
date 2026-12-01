using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Pure registry of enabled instances per key, in enable order; the first live one answers. When it goes away the
    /// next one takes over (e.g. a scene reload enables the new instance before the old one is disabled). Used by
    /// <c>PersistentID</c> (NPC instances by <c>NPCEntity</c>). Tested by <c>FirstActiveRegistryTests</c>.
    /// </summary>
    public sealed class FirstActiveRegistry<TKey, TValue> where TValue : class
    {
        private readonly Dictionary<TKey, List<TValue>> _map = new Dictionary<TKey, List<TValue>>();

        /// <summary>Adds <paramref name="value"/> (once). Returns false when another instance was already registered.</summary>
        public bool Add(TKey key, TValue value)
        {
            if (key == null || value == null) return true;
            if (!_map.TryGetValue(key, out var list)) _map[key] = list = new List<TValue>(1);
            if (!list.Contains(value)) list.Add(value);
            return list.Count == 1;
        }

        public void Remove(TKey key, TValue value)
        {
            if (key == null || !_map.TryGetValue(key, out var list)) return;
            list.Remove(value);
            if (list.Count == 0) _map.Remove(key);
        }

        /// <summary>The first registered value for which <paramref name="isAlive"/> holds; dead ones are pruned (a Unity
        /// object destroyed without its disable callback).</summary>
        public bool TryGetFirst(TKey key, Func<TValue, bool> isAlive, out TValue value)
        {
            value = null;
            if (key == null || !_map.TryGetValue(key, out var list)) return false;
            while (list.Count > 0)
            {
                if (isAlive == null || isAlive(list[0])) { value = list[0]; return true; }
                list.RemoveAt(0);
            }
            _map.Remove(key);
            return false;
        }

        public void Clear() => _map.Clear();
    }
}
