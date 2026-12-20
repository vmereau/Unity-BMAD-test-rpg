using System.Collections.Generic;
using UnityEngine;

namespace Game.AI
{
    /// <summary>
    /// Pure rules of the routine activities (spec-npc-activities-seats): when a working NPC may start, who has the word in a
    /// silent talk group, which gesture comes next. Tested by <c>NpcActivityRulesTests</c>.
    /// </summary>
    public static class NpcActivityRules
    {
        /// <summary>
        /// Start the work clip? Already playing = keep it (no flicker on a small turn); else only once the turn is over and
        /// the NPC faces its spot within <paramref name="settleAngle"/> degrees.
        /// </summary>
        public static bool CanWork(bool alreadyWorking, bool turning, float facingError, float settleAngle) =>
            alreadyWorking || (!turning && Mathf.Abs(facingError) <= settleAngle);

        /// <summary>
        /// Index (into the group sorted by a stable id) of the member who speaks at <paramref name="time"/>: the word passes
        /// on every <paramref name="turnSeconds"/>. Every member computes the same answer from the shared clock. -1 = no group.
        /// </summary>
        public static int SpeakerIndex(float time, float turnSeconds, int groupSize)
        {
            if (groupSize < 2) return -1;
            if (turnSeconds <= 0f) return 0;
            long turn = (long)Mathf.Floor(Mathf.Max(0f, time) / turnSeconds);
            return (int)(turn % groupSize);
        }

        /// <summary>
        /// A gesture out of <paramref name="names"/>, never <paramref name="last"/> again when there is another one;
        /// <paramref name="roll"/> in [0, 1). Null when there is none.
        /// </summary>
        public static string PickGesture(IReadOnlyList<string> names, string last, float roll)
        {
            if (names == null) return null;
            var candidates = new List<string>(names.Count);
            foreach (string name in names)
                if (!string.IsNullOrEmpty(name)) candidates.Add(name);
            if (candidates.Count == 0) return null;
            if (candidates.Count > 1) candidates.Remove(last);
            int index = Mathf.Clamp((int)(Mathf.Clamp01(roll) * candidates.Count), 0, candidates.Count - 1);
            return candidates[index];
        }

        /// <summary>Flat direction from <paramref name="self"/> to the middle of <paramref name="others"/>; zero when none.</summary>
        public static Vector3 FacingToGroup(Vector3 self, IReadOnlyList<Vector3> others)
        {
            if (others == null || others.Count == 0) return Vector3.zero;
            Vector3 sum = Vector3.zero;
            foreach (Vector3 other in others) sum += other;
            Vector3 direction = sum / others.Count - self;
            direction.y = 0f;
            return direction.sqrMagnitude < 0.0001f ? Vector3.zero : direction.normalized;
        }
    }
}
