using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// A scene object that writes its part of the fight record when the game is saved and takes it back on load
    /// (spec-save-in-combat). Register in <c>OnEnable</c>, unregister in <c>OnDisable</c> (<see cref="FightRecord"/>).
    /// </summary>
    public interface IFightRecordParticipant
    {
        /// <summary>Adds this object's fight state to <paramref name="record"/> (nothing when it isn't in a fight).</summary>
        void CaptureFight(FightSaveData record);

        /// <summary>
        /// Called once per load, after the player is placed. <paramref name="record"/> is never null: an empty record when
        /// the save holds none (older save), so a participant can clear state the save doesn't back. No reward events.
        /// </summary>
        void RestoreFight(FightSaveData record);
    }

    /// <summary>
    /// The participants of the fight record. Static, like the save blockers: region-scene objects can't be referenced
    /// from Core. <see cref="SaveSystem"/> captures it in every save and restores it at the end of every load.
    /// </summary>
    public static class FightRecord
    {
        private const string TAG = "[Save]";

        private static readonly List<IFightRecordParticipant> s_participants = new List<IFightRecordParticipant>();

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void Clear() => s_participants.Clear();

        internal static int Count => s_participants.Count;

        public static void Register(IFightRecordParticipant participant)
        {
            if (participant != null && !s_participants.Contains(participant)) s_participants.Add(participant);
        }

        public static void Unregister(IFightRecordParticipant participant)
        {
            if (participant != null) s_participants.Remove(participant);
        }

        /// <summary>A new record filled by every participant (always a record, empty when nothing fights).</summary>
        public static FightSaveData Capture()
        {
            var record = new FightSaveData();
            foreach (var participant in Snapshot())
            {
                try { participant.CaptureFight(record); }
                catch (Exception e) { GameLog.Error(TAG, $"Fight record capture failed ({participant}): {e}"); }
            }
            return record;
        }

        /// <summary>Hands <paramref name="record"/> (or an empty one) to every participant. A throw is logged, never raised.</summary>
        public static void Restore(FightSaveData record)
        {
            record ??= new FightSaveData();
            record.fighters ??= new List<FighterSaveData>();
            foreach (var participant in Snapshot())
            {
                try { participant.RestoreFight(record); }
                catch (Exception e) { GameLog.Error(TAG, $"Fight record restore failed ({participant}): {e}"); }
            }
        }

        // A participant may enable / disable others while restoring (a brawl, a crowd), or a fact it sets may lead to a
        // nested save: each call iterates its own copy (once per save / load, so the allocation is fine).
        private static IFightRecordParticipant[] Snapshot() => s_participants.ToArray();
    }
}
