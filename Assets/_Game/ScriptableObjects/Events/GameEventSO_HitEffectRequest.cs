using Game.Combat;
using UnityEngine;

namespace Game.Core
{
    /// <summary>Hit effect to play at a contact point (<see cref="HitEffectRequest"/>), played by <c>HitEffectPlayer</c>.</summary>
    [CreateAssetMenu(menuName = "Game/Events/Hit Effect Request", fileName = "NewHitEffectRequestEvent")]
    public class GameEventSO_HitEffectRequest : GameEventSO<HitEffectRequest> { }
}
