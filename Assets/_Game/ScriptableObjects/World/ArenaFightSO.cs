using Game.Core;
using Game.Dialogue;
using Game.NPC;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// One arena fight (spec-arena-fights-4-one-fight): who the opponent is and the dialogue signals and facts that
    /// drive it. One rung of an <see cref="ArenaLadderSO"/>, run by the scene's <see cref="ArenaMatch"/>. The fee is
    /// the organiser's sign-up choice <c>goldCost</c>, the purse a <c>PlayerRewardSO</c> on the organiser's purse topic:
    /// nothing about a fighter lives in code.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/World/Arena Fight", fileName = "ArenaFight_")]
    public class ArenaFightSO : ScriptableObject
    {
        [Tooltip("The opponent. His scene instance (PersistentID with this entity) is found when the player signs up.")]
        public NPCEntity fighter;

        [Tooltip("Raised by the organiser's sign-up choice, after the fee is paid.")]
        public DialogueSignalSO signUpSignal;

        [Tooltip("Raised by the fighter's \"fight\" choice: the fight starts once the dialogue closes.")]
        public DialogueSignalSO challengeSignal;

        [Tooltip("Set when the player knocks the fighter out in this fight. Opens the purse topic and the next fight.")]
        public WorldFact wonFact;

        [Tooltip("True from the sign-up for THIS fight to its end (spec-arena-fights-6-full-ladder). The fighter's fight / " +
                 "not-ready topics unlock on it, so they never show for another man's sign-up.")]
        public WorldFact signedUpFact;

        [Tooltip("The organiser's purse topic fact (DialogueFact_Silas_Purse_<Fighter>), played once the purse is claimed. " +
                 "The next rung is reached only after it (spec-arena-silas-dialogue-pass). Null = no purse to wait for.")]
        public DialogueFact purseFact;

        /// <summary>The fighter's killed fact (<see cref="NPCEntity.KilledFact"/>): a dead man's rung is skipped.</summary>
        public KilledFact DeadFact => fighter != null ? fighter.KilledFact : null;

        /// <summary>Why this fight can't run, or null when it is complete.</summary>
        public string Problem()
        {
            if (fighter == null) return "has no fighter";
            if (signUpSignal == null || challengeSignal == null) return "is missing a sign-up or challenge signal";
            if (signUpSignal == challengeSignal) return "uses the same signal to sign up and to challenge";
            if (wonFact == null) return "has no won fact";
            if (signedUpFact == null) return "has no signed-up fact";
            if (signedUpFact == wonFact) return "uses the same fact for signed up and won";
            if (fighter.KilledFact == null) return "has a fighter with no killed fact (a dead man couldn't be skipped)";
            return null;
        }
    }
}
