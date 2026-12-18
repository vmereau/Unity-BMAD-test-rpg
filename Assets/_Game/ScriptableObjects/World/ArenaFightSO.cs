using Game.Core;
using Game.Dialogue;
using Game.NPC;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// One arena fight (spec-arena-fights-4-one-fight): who the opponent is and the dialogue signals and fact that
    /// drive it. Run by the scene's <see cref="ArenaMatch"/>, which takes the fights of its list in order. The fee is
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

        /// <summary>Why this fight can't run, or null when it is complete.</summary>
        public string Problem()
        {
            if (fighter == null) return "has no fighter";
            if (signUpSignal == null || challengeSignal == null) return "is missing a sign-up or challenge signal";
            if (signUpSignal == challengeSignal) return "uses the same signal to sign up and to challenge";
            if (wonFact == null) return "has no won fact";
            return null;
        }
    }
}
