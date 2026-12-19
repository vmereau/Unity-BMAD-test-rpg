using Game.World;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Computed fact (spec-arena-fights-6-full-ladder): true once every rung of <see cref="_ladder"/> before
    /// <see cref="_fight"/> is closed out: won and its purse claimed (spec-arena-silas-dialogue-pass), or its fighter dead
    /// unbeaten. Stays true after <see cref="_fight"/> itself is won, so a
    /// topic gated on it closes on the fight's own won / killed facts. The organiser's sign-up (with the hour window) and
    /// "he's dead" topics unlock on it. NOT stored and raises no change event (pull-only, like <see cref="HourWindowFact"/>):
    /// memory / choice conditions only, never quest parts or event-driven scene readers (Quest Explorer V27). False when
    /// <see cref="_fight"/> isn't in the ladder or there is no <see cref="WorldStateManager"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Facts/Arena Rung Reached Fact", fileName = "ArenaRungReachedFact_")]
    public class ArenaRungReachedFact : Fact
    {
        [Tooltip("The arena's ladder (Data/Arena/ArenaLadder_*).")]
        [SerializeField] private ArenaLadderSO _ladder;
        [Tooltip("The rung: true once every rung before it is won and paid, or its fighter dead unbeaten.")]
        [SerializeField] private ArenaFightSO _fight;

        public ArenaLadderSO Ladder => _ladder;
        public ArenaFightSO Fight => _fight;

        /// <summary>Why this fact can't be evaluated, or null (Quest Explorer V19).</summary>
        public string Problem()
        {
            if (_ladder == null) return "has no ladder";
            if (_fight == null) return "has no fight";
            if (_ladder.IndexOf(_fight) < 0) return $"names '{_fight.name}', which isn't in ladder '{_ladder.name}'";
            return null;
        }

        /// <summary>Reads the ladder's won and killed facts now.</summary>
        public bool IsTrueNow(WorldStateManager wsm)
        {
            if (wsm == null || _ladder == null) return false;
            int index = _ladder.IndexOf(_fight);
            if (index < 0) return false;
            _ladder.ReadState(wsm, out bool[] won, out bool[] dead, out bool[] paid);
            return ArenaRules.IsReached(index, won, dead, paid);
        }

        /// <summary>For debugging only — not a stored key.</summary>
        public override string ToString() => $"Arena.Reached.{(_fight != null ? _fight.name : "none")}";
    }
}
