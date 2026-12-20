using UnityEngine;

namespace Game.Core
{
    /// <summary>The player asks to sit on <see cref="seat"/> (Seat.Interact → PlayerSeating).</summary>
    [System.Serializable]
    public struct SeatRequestData
    {
        public Game.World.Seat seat;
    }

    [CreateAssetMenu(menuName = "Game/Events/Seat Request", fileName = "NewSeatRequestEvent")]
    public class GameEventSO_SeatRequest : GameEventSO<SeatRequestData> { }
}
