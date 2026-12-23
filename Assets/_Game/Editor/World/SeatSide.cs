namespace Game.Editor.World
{
    /// <summary>Which side of the sitter the approach of a seat is on (<see cref="SeatAndToolPrefabBuilder.SetApproach"/>).</summary>
    public enum SeatSide
    {
        Front,
        Behind,
        Left,
        Right,
        /// <summary>Past the nearer end of a long bench (a bench between a table and a wall).</summary>
        Ends,
    }
}
