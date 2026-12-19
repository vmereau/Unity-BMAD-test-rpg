using System.Collections.Generic;

namespace Game.Factions
{
    /// <summary>
    /// Pure rules of the witnessed murder and its fine (spec-faction-5-witnessed-murder-and-fine, spec-fine-records): which
    /// of the victim's factions saw it, who owns a death's fine record, and what a dialogue choice's
    /// <see cref="FactionActKind.PayFine"/> acts cost. No faction identity:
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
        /// The owners of one death's fine record (spec-fine-records): the victim's factions, then the area
        /// <paramref name="law"/>, each kept only when <paramref name="isListed"/> (catalog), no duplicates, order kept.
        /// Pass a null law when it owns nothing (no law, or a law hostile to the victim's factions).
        /// </summary>
        public static List<FactionSO> FineOwners(IReadOnlyList<FactionSO> victimFactions, FactionSO law,
            System.Func<FactionSO, bool> isListed)
        {
            var owners = new List<FactionSO>(3);
            if (isListed == null) return owners;
            for (int i = 0; victimFactions != null && i < victimFactions.Count; i++)
            {
                var faction = victimFactions[i];
                if (faction != null && !owners.Contains(faction) && isListed(faction)) owners.Add(faction);
            }
            if (law != null && !owners.Contains(law) && isListed(law)) owners.Add(law);
            return owners;
        }

        /// <summary>
        /// The area <paramref name="law"/> is the victim's enemy, so it owns no fine for the death (spec-fine-records): one
        /// of <paramref name="victimFactions"/> (combat + service, catalog or not) is hostile to it by the combat lists
        /// either way, or by <paramref name="catalogHostile"/> (the catalog pair relation; null = not read).
        /// </summary>
        public static bool IsLawEnemyOfVictim(FactionSO law, IReadOnlyList<FactionSO> victimFactions,
            System.Func<FactionSO, FactionSO, bool> catalogHostile)
        {
            if (law == null || victimFactions == null) return false;
            for (int i = 0; i < victimFactions.Count; i++)
            {
                var f = victimFactions[i];
                if (f == null || f == law) continue;
                if (law.IsHostileTo(f) || f.IsHostileTo(law)) return true;
                if (catalogHostile != null && catalogHostile(law, f)) return true;
            }
            return false;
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
