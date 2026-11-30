using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// A two-line HUD toast in the quest-progress look: brass caps title over a parchment body (spec-pickpocket-core,
    /// e.g. "PICKPOCKETED · KETCH" / "12 coins, Rusty key"). Consumed by <c>NotificationToastUI</c>.
    /// </summary>
    [System.Serializable]
    public struct TitledToast
    {
        public string title;
        public string body;
    }

    [CreateAssetMenu(menuName = "Game/Events/Titled Toast", fileName = "NewTitledToastEvent")]
    public class GameEventSO_TitledToast : GameEventSO<TitledToast> { }
}
