using UnityEngine;

namespace Game.Core
{
    /// <summary>The player asks to climb <see cref="ladder"/> (Ladder.Interact → PlayerClimbing).</summary>
    [System.Serializable]
    public struct LadderRequestData
    {
        public Game.World.Ladder ladder;
        public Game.World.LadderEnd end;
    }

    [CreateAssetMenu(menuName = "Game/Events/Ladder Request", fileName = "NewLadderRequestEvent")]
    public class GameEventSO_LadderRequest : GameEventSO<LadderRequestData> { }
}
