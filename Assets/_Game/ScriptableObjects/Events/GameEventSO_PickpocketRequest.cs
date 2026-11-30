using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// The player pressed E on a mark showing "Pickpocket" (spec-pickpocket-core). Raised by <c>NPCPresence</c>, handled
    /// by the player's <c>PlayerPickpocket</c>, which re-checks the gate and runs the attempt.
    /// </summary>
    [System.Serializable]
    public struct PickpocketRequest
    {
        /// <summary>The mark's root (brain, perception, inventory, optional pockets). Runtime scene ref — never stored in an SO.</summary>
        public Transform mark;
    }

    [CreateAssetMenu(menuName = "Game/Events/Pickpocket Request", fileName = "NewPickpocketRequestEvent")]
    public class GameEventSO_PickpocketRequest : GameEventSO<PickpocketRequest> { }
}
