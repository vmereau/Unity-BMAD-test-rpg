using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.Dialogue
{
    /// <summary>One line of a <see cref="BarkSetSO"/>.</summary>
    [Serializable]
    public class BarkLine
    {
        [Tooltip("Number voice clips are tied to. Assigned once, never reused: reordering lines keeps their clips.")]
        [HideInInspector] public int id;
        [TextArea] public string text;
        [Tooltip("How the line is said: sets its loudness and how far it carries.")]
        public BarkDelivery delivery;
    }

    /// <summary>
    /// A reusable set of short one-liners ("barks") an NPC can say. Each line has a stable id (its voice clips follow it,
    /// spec-npc-voice-system) and a delivery. Holds no runtime state: the caller owns the last picked index so the same
    /// line is never said twice in a row.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Dialogue/Bark Set", fileName = "Barks_")]
    public class BarkSetSO : ScriptableObject
    {
        private const string TAG = "[Dialogue]";

        [SerializeField] private BarkLine[] _entries;
        [SerializeField, HideInInspector] private int _nextId = 1;

        public int Count => _entries != null ? _entries.Length : 0;

        /// <summary>The line at list position <paramref name="index"/>; default (no text) when out of range.</summary>
        public SpokenLine GetLine(int index)
        {
            if (index < 0 || index >= Count || _entries[index] == null) return default;
            BarkLine line = _entries[index];
            return new SpokenLine(this, line.id, line.text, line.delivery);
        }

        /// <summary>Random line that differs from <paramref name="lastIndex"/> (updated); no text when empty.</summary>
        public SpokenLine GetRandomLine(ref int lastIndex)
        {
            int index = PickIndex(Count, lastIndex, Random.value);
            if (index < 0) return default;
            lastIndex = index;
            return GetLine(index);
        }

        /// <summary>
        /// Index in <c>[0, count)</c> from <paramref name="random01"/> (0..1 inclusive), never equal to a valid
        /// <paramref name="lastIndex"/> when count ≥ 2. −1 when count ≤ 0.
        /// </summary>
        public static int PickIndex(int count, int lastIndex, float random01)
        {
            if (count <= 0) return -1;
            if (count == 1) return 0;
            random01 = Mathf.Clamp01(random01);
            if (lastIndex < 0 || lastIndex >= count)
                return Mathf.Min((int)(random01 * count), count - 1);
            int i = Mathf.Min((int)(random01 * (count - 1)), count - 2);
            return i >= lastIndex ? i + 1 : i;
        }

        /// <summary>
        /// Gives an id to every line without one and to every copy of an earlier line; ids already given never change and
        /// are never handed out again (<paramref name="nextId"/> only grows). True when something changed.
        /// </summary>
        public static bool AssignIds(IReadOnlyList<BarkLine> lines, ref int nextId)
        {
            if (lines == null) return false;
            int before = nextId;
            nextId = Mathf.Max(1, nextId);
            foreach (BarkLine line in lines)
                if (line != null) nextId = Mathf.Max(nextId, line.id + 1);

            bool changed = nextId != before;
            var seen = new HashSet<int>();
            foreach (BarkLine line in lines)
            {
                if (line == null || (line.id > 0 && seen.Add(line.id))) continue;
                line.id = nextId++;
                seen.Add(line.id);
                changed = true;
            }
            return changed;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (AssignIds(_entries, ref _nextId)) UnityEditor.EditorUtility.SetDirty(this);
            if (Count == 0)
            {
                GameLog.Warn(TAG, $"'{name}': bark set has no lines");
                return;
            }
            for (int i = 0; i < _entries.Length; i++)
                if (_entries[i] == null || string.IsNullOrWhiteSpace(_entries[i].text))
                    GameLog.Warn(TAG, $"'{name}': line {i} is empty");
        }
#endif
    }
}
