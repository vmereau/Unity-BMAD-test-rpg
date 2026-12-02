namespace Game.World
{
    public interface IInteractable
    {
        string InteractPrompt { get; }

        string NameTag { get; }
        bool CanInteract { get; }   // NEW — false suppresses the prompt & Interact() in InteractionSystem
        void Interact();

        /// <summary>
        /// True when the current verb is itself a theft with no <see cref="Ownership"/> behind it (an NPC's "Pickpocket"):
        /// <see cref="InteractionSystem"/> tints the prompt and outline as illegal. Raises no theft by itself.
        /// </summary>
        bool IsIllegalAction => false;

        /// <summary>
        /// Non-empty = the current verb is shown <b>disabled</b> with this reason under it (e.g. "Too far from target"), and
        /// <see cref="InteractionSystem"/> never calls <see cref="Interact"/> on E. Requires <see cref="CanInteract"/> so the
        /// target still takes focus.
        /// </summary>
        string DisabledReason => string.Empty;
    }
}
