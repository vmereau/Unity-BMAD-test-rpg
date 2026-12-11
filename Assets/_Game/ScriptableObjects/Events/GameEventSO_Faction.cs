using Game.Factions;
using UnityEngine;

namespace Game.Core
{
    /// <summary>Faction channel. <c>OnPlayerFactionChanged</c>: the player's standing, membership or rank with this faction changed.</summary>
    [CreateAssetMenu(menuName = "Game/Events/Faction Event", fileName = "NewFactionEvent")]
    public class GameEventSO_Faction : GameEventSO<FactionSO> { }
}
