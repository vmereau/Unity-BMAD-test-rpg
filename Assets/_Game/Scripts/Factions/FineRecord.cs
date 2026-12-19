using System.Collections.Generic;

namespace Game.Factions
{
    /// <summary>
    /// One death of a final murder not paid for yet (spec-fine-records): who died and the factions that still ask a fine for
    /// it (the victim's catalog factions + the area law). Owned by <see cref="PlayerFactionState"/>: paying an owner removes
    /// it here, and a record with no owner left is gone. Read-only outside the state.
    /// </summary>
    public sealed class FineRecord
    {
        private readonly List<FactionSO> _owners;

        /// <summary>The victim's shown name (<c>NPCEntity.entityName</c>); null when unnamed (no NPC, an older save).</summary>
        public string VictimName { get; }

        /// <summary>The factions still owed a fine for this death, in recording order.</summary>
        public IReadOnlyList<FactionSO> Owners => _owners;

        internal FineRecord(string victimName, IEnumerable<FactionSO> owners)
        {
            VictimName = string.IsNullOrEmpty(victimName) ? null : victimName;
            _owners = new List<FactionSO>(owners);
        }

        public bool IsOwnedBy(FactionSO faction)
        {
            for (int i = 0; i < _owners.Count; i++)
                if (_owners[i] == faction) return true;
            return false;
        }

        internal bool RemoveOwner(FactionSO faction) => _owners.Remove(faction);

        internal FineRecord Clone() => new FineRecord(VictimName, _owners);
    }
}
