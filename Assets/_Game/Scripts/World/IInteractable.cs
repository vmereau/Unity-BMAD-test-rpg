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
    }
}
