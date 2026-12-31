using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Facts an older save can't hold because what sets them was built later. Added while the save is read, before any fact is restored:
    /// a fact set after the load would raise its quests' started / completed events, and their rewards, a second time.
    /// Tested by <c>SaveMigrationsTests</c>.
    /// </summary>
    public static class SaveMigrations
    {
        /// <summary>Key of <c>WorldFact_Arrival_Done</c>.</summary>
        public const string ARRIVAL_DONE = "World.Arrival_Done";
        /// <summary>Key of <c>WorldFact_Pass_Done</c>, true for every player who has reached the camp (spec-pass-evening-playtest-fixes).</summary>
        public const string PASS_DONE = "World.Pass_Done";

        /// <summary>The save's facts with the missing ones added: a copy when something is added, the loaded data is never changed.</summary>
        public static Dictionary<string, bool> Facts(Dictionary<string, bool> saved)
        {
            if (saved == null || !saved.TryGetValue(ARRIVAL_DONE, out bool arrived) || !arrived) return saved;
            if (saved.TryGetValue(PASS_DONE, out bool passed) && passed) return saved;
            return new Dictionary<string, bool>(saved) { [PASS_DONE] = true };
        }
    }
}
