using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// The short walk to a ladder's end before the climb (spec-ladder-walk-up): a <see cref="WalkUp"/> that ends facing the
    /// rungs, with the ladder's own tuning (<see cref="LadderConfigSO"/> → <i>Walking up to it</i>).
    /// </summary>
    public sealed class LadderApproach : WalkUp
    {
        public Ladder Ladder { get; }
        public LadderEnd End { get; }

        /// <param name="corners">Points to walk through, the last one being where the climb starts. Not copied.</param>
        public LadderApproach(Ladder ladder, LadderEnd end, Vector3[] corners)
            : base(corners, ladder.ClimbRotation * Vector3.forward, ladder.Config.WalkUp)
        {
            Ladder = ladder;
            End = end;
        }
    }
}
