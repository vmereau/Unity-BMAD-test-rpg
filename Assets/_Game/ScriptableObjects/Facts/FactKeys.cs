namespace Game.Core
{
    /// <summary>Matching an <c>OnFactChanged</c> key to a fact, for readers that filter the event by key.</summary>
    public static class FactKeys
    {
        /// <summary>
        /// True when <paramref name="key"/> is <paramref name="fact"/>'s change key: its <c>ToString()</c>, or for a
        /// faction fact the per-faction key every faction change raises (<see cref="FactionFact.KeyFor"/>).
        /// </summary>
        public static bool Matches(Fact fact, string key)
        {
            if (fact == null || key == null) return false;
            if (key == fact.ToString()) return true;
            return fact is FactionFact faction && key == FactionFact.KeyFor(faction.Faction);
        }
    }
}
