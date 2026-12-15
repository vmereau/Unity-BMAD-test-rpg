using System;
using System.Collections.Generic;
using Game.Dialogue;
using UnityEngine;

namespace Game.Audio
{
    /// <summary>
    /// Pure bookkeeping of a group reaction (spec-npc-voice-system): who may speak, when, and which lines were already
    /// said. The first bark opens the group and starts at once; the next ones are spaced; past the limit they are refused.
    /// Tested by <c>SpeechBurstTests</c>.
    /// </summary>
    public class SpeechBurst
    {
        private readonly HashSet<(ScriptableObject, int)> _usedLines = new();
        private readonly List<int> _candidates = new();
        private float _lastStart = float.NegativeInfinity;

        private int _priority = int.MinValue;

        public int Speakers { get; private set; }

        /// <summary>Forgets the group once its last speaker started more than <paramref name="window"/> seconds ago.</summary>
        public void Refresh(float now, float window)
        {
            if (now - _lastStart > window) Reset();
        }

        /// <summary>More important than everything said in this group ("Thief!" after sneak warnings): it opens a new one.</summary>
        public bool IsEscalation(int priority) => Speakers > 0 && priority > _priority;

        public void Reset()
        {
            Speakers = 0;
            _usedLines.Clear();
            _lastStart = float.NegativeInfinity;
            _priority = int.MinValue;
        }

        public bool HasRoom(int maxSpeakers) => Speakers < maxSpeakers;

        /// <summary>Takes a place and returns the time its line starts: now for the first, else spaced after the last.</summary>
        public float Join(float now, float gap, int priority = 0)
        {
            float start = Speakers == 0 ? now : Mathf.Max(now, _lastStart + gap);
            Speakers++;
            _lastStart = start;
            _priority = Mathf.Max(_priority, priority);
            return start;
        }

        public void MarkUsed(in SpokenLine line)
        {
            if (line.IsVoiced) _usedLines.Add((line.Source, line.Id));
        }

        /// <summary>A planned line that will not be said after all.</summary>
        public void Release(in SpokenLine line) => _usedLines.Remove((line.Source, line.Id));

        public bool IsUsed(in SpokenLine line) => line.IsVoiced && _usedLines.Contains((line.Source, line.Id));

        /// <summary>
        /// Index of a line of <paramref name="set"/> nobody said in this group, not <paramref name="lastIndex"/> when
        /// another is left. −1 when every line was said (or the set is empty).
        /// </summary>
        public int PickUnused(BarkSetSO set, int lastIndex, float random01)
        {
            _candidates.Clear();
            int count = set != null ? set.Count : 0;
            for (int i = 0; i < count; i++)
            {
                SpokenLine line = set.GetLine(i);
                if (line.HasText && !IsUsed(line)) _candidates.Add(i);
            }
            if (_candidates.Count > 1) _candidates.Remove(lastIndex);
            if (_candidates.Count == 0) return -1;
            return _candidates[Math.Min((int)(Mathf.Clamp01(random01) * _candidates.Count), _candidates.Count - 1)];
        }

        /// <summary>A new line replaces the one its speaker is saying when its priority is equal or higher.</summary>
        public static bool ShouldReplace(bool isSpeaking, int currentPriority, int newPriority) =>
            !isSpeaking || newPriority >= currentPriority;
    }
}
