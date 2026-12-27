using System.Collections.Generic;
using Game.NPC;
using Game.World;
using UnityEngine;

namespace Game.AI
{
    /// <summary>
    /// Pure rules of the routine activities (spec-npc-activities-seats): when a working NPC may start, who has the word in a
    /// silent talk group, which gesture comes next. Tested by <c>NpcActivityRulesTests</c>.
    /// </summary>
    public static class NpcActivityRules
    {
        /// <summary>The activities done sitting on the block's seat.</summary>
        public static bool UsesSeat(NpcActivity activity) => activity == NpcActivity.Sit || activity == NpcActivity.Eat;

        /// <summary>
        /// The place <paramref name="sitter"/> takes: the one he already sits on, else <paramref name="first"/>, else the first
        /// free one of <paramref name="others"/>. <paramref name="first"/> when they are all taken: he waits there.
        /// </summary>
        public static Seat ChooseSeat(Seat first, IReadOnlyList<Seat> others, GameObject sitter)
        {
            if (first == null || others == null || others.Count == 0) return first;
            if (first.Occupant == sitter) return first;
            for (int i = 0; i < others.Count; i++)
                if (others[i] != null && others[i].Occupant == sitter) return others[i];
            if (first.Occupant == null) return first;
            for (int i = 0; i < others.Count; i++)
                if (others[i] != null && others[i].IsUsable && others[i].Occupant == null) return others[i];
            return first;
        }

        /// <summary>
        /// Next course of a meal: any but <paramref name="last"/> when there is another; a course that needs a table is left
        /// out without one. <paramref name="roll"/> in [0, 1). -1 = nothing to eat.
        /// </summary>
        public static int NextCourse(IReadOnlyList<NpcActivityCatalogSO.EatCourse> courses, bool hasTable, int last, float roll)
        {
            if (courses == null) return -1;
            int count = 0;
            for (int i = 0; i < courses.Count; i++) if (CanEat(courses[i], hasTable)) count++;
            if (count == 0) return -1;
            bool skipLast = count > 1 && last >= 0 && last < courses.Count && CanEat(courses[last], hasTable);
            if (skipLast) count--;
            int pick = Mathf.Clamp((int)(Mathf.Clamp01(roll) * count), 0, count - 1);
            for (int i = 0; i < courses.Count; i++)
            {
                if (!CanEat(courses[i], hasTable) || (skipLast && i == last)) continue;
                if (pick-- == 0) return i;
            }
            return -1;
        }

        private static bool CanEat(NpcActivityCatalogSO.EatCourse course, bool hasTable) =>
            course != null && !string.IsNullOrEmpty(course.stateName) && (hasTable || !course.needsTable);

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

        /// <summary>The idle clips a man can play now: with something in his hands, only those that leave the arms down.</summary>
        public static void IdlesFor(IReadOnlyList<Game.NPC.NpcActivityCatalogSO.IdleClip> clips, bool handsFull, List<string> into)
        {
            into.Clear();
            if (clips == null) return;
            foreach (Game.NPC.NpcActivityCatalogSO.IdleClip clip in clips)
                if (clip != null && !string.IsNullOrEmpty(clip.stateName) && !(handsFull && clip.needsHands)) into.Add(clip.stateName);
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
