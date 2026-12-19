using System.Collections.Generic;
using UnityEngine;

namespace Game.Audio
{
    /// <summary>
    /// Last play time of each cue for <see cref="SfxPlayer"/>'s cooldown (spec-npc-swing-whooshes). Keyed by (cue, emitter):
    /// requests naming an emitter have a cooldown of their own (two fighters' swings both play); requests without one share
    /// a single cooldown with each other — never with the emitter-keyed ones. Plain C#, tested in <c>SfxCooldownsTests</c>.
    /// </summary>
    public class SfxCooldowns
    {
        /// <summary>Past this many entries, <see cref="Record"/> drops the ones off cooldown (they no longer change anything).</summary>
        public const int PRUNE_THRESHOLD = 256;

        private readonly Dictionary<(SoundCueSO, Object), float> _lastPlays = new();
        private readonly List<(SoundCueSO, Object)> _expired = new();

        /// <summary>Entries kept: one per cue + emitter still on cooldown, plus any expired since the last prune.</summary>
        public int Count => _lastPlays.Count;

        /// <summary>True while <paramref name="now"/> is within the cue's cooldown of the last play by this emitter.</summary>
        public bool IsOnCooldown(SoundCueSO cue, Object emitter, float now)
        {
            if (cue == null) return false;
            float last = _lastPlays.TryGetValue((cue, emitter), out float played) ? played : -1f;
            return SoundCuePicker.IsOnCooldown(now, last, cue.cooldown);
        }

        /// <summary>Records a play of <paramref name="cue"/> by <paramref name="emitter"/> at <paramref name="now"/>.</summary>
        public void Record(SoundCueSO cue, Object emitter, float now)
        {
            if (cue == null) return;
            if (_lastPlays.Count >= PRUNE_THRESHOLD) Prune(now);
            _lastPlays[(cue, emitter)] = now;
        }

        // Drops every entry whose cooldown is over (one per emitter that ever played, destroyed NPCs included).
        private void Prune(float now)
        {
            _expired.Clear();
            foreach (KeyValuePair<(SoundCueSO, Object), float> entry in _lastPlays)
            {
                SoundCueSO cue = entry.Key.Item1;
                if (cue == null || !SoundCuePicker.IsOnCooldown(now, entry.Value, cue.cooldown)) _expired.Add(entry.Key);
            }
            foreach ((SoundCueSO, Object) key in _expired) _lastPlays.Remove(key);
        }

        /// <summary>Forgets every play.</summary>
        public void Clear() => _lastPlays.Clear();
    }
}
