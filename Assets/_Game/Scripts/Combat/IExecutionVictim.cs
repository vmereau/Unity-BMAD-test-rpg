namespace Game.Combat
{
    /// <summary>
    /// A body that can lie downed for execution (spec-murder-fight): the player after a murder witness's 0-HP blow.
    /// Implemented by <c>PlayerHealth</c> beside <see cref="IExecutable"/> (the stomp kills through it).
    /// </summary>
    public interface IExecutionVictim
    {
        /// <summary>Lying at 0 HP waiting for an executioner: no recovery until <see cref="RecoverFromExecution"/>.</summary>
        bool IsAwaitingExecution { get; }

        /// <summary>No one can come: the downing becomes a normal knockout (health returns, then the get-up).</summary>
        void RecoverFromExecution();
    }
}
