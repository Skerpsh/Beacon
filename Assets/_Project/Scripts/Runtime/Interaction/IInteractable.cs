namespace Beacon.Interaction
{
    /// <summary>Anything the player can use by looking at it and holding the interact button.</summary>
    public interface IInteractable
    {
        string Prompt { get; }
        bool CanInteract { get; }
        /// <summary>Seconds the button must be held. Zero means instant.</summary>
        float HoldDuration { get; }
        void Interact();
    }
}
