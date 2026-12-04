using Game.Combat;
using UnityEngine;

namespace Game.Core
{
    /// <summary>Melee contact (hit / block / parry) for hit-stop and camera impulse — see <see cref="CombatImpact"/>.</summary>
    [CreateAssetMenu(menuName = "Game/Events/Combat Impact", fileName = "NewCombatImpactEvent")]
    public class GameEventSO_CombatImpact : GameEventSO<CombatImpact> { }
}
