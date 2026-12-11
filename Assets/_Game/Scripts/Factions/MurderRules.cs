using System.Collections.Generic;

namespace Game.Factions
{
    /// <summary>
    /// Pure rules of the witnessed murder and its fine (spec-faction-5-witnessed-murder-and-fine): which of the victim's
    /// factions saw it, and what a dialogue choice's <see cref="FactionActKind.PayFine"/> acts cost. No faction identity:
    /// everything comes from data.
    /// </summary>
    public static class MurderRules
    {
        /// <summary>
        /// The victim's factions (order kept, no duplicates) that at least one witness has among its own factions.
        /// <paramref name="witnessFactions"/> holds every witness's factions (combat + service) pooled together: only
        /// membership matters, not which witness saw it.
        /// </summary>
        public static List<FactionSO> WitnessedFactions(IReadOnlyList<FactionSO> victimFactions,
            ICollection<FactionSO> witnessFactions)
        {
            var witnessed = new List<FactionSO>();
            if (victimFactions == null || witnessFactions == null || witnessFactions.Count == 0) return witnessed;
            for (int i = 0; i < victimFactions.Count; i++)
            {
                var faction = victimFactions[i];
                if (faction != null && !witnessed.Contains(faction) && witnessFactions.Contains(faction))
                    witnessed.Add(faction);
            }
            return witnessed;
        }

        /// <summary>
        /// Gold the <see cref="FactionActKind.PayFine"/> acts of <paramref name="acts"/> charge now: each faction's current
        /// fine (<see cref="PlayerFactionState.GetFine"/>), once per faction. 0 without a state, or for a fine not owed
        /// (the act is then refused anyway, so the choice is disabled).
        /// </summary>
        public static int FineCost(IReadOnlyList<FactionAct> acts, PlayerFactionState state)
        {
            if (acts == null || state == null) return 0;
            int total = 0;
            for (int i = 0; i < acts.Count; i++)
            {
                var act = acts[i];
                if (act == null || act.kind != FactionActKind.PayFine || act.faction == null) continue;
                if (!state.IsEarnedShunned(act.faction) || AlreadyCounted(acts, i)) continue;
                total += state.GetFine(act.faction);
            }
            return total;
        }

        // True when an earlier PayFine act of the list names the same faction.
        private static bool AlreadyCounted(IReadOnlyList<FactionAct> acts, int index)
        {
            for (int j = 0; j < index; j++)
                if (acts[j] != null && acts[j].kind == FactionActKind.PayFine && acts[j].faction == acts[index].faction)
                    return true;
            return false;
        }
    }
}
