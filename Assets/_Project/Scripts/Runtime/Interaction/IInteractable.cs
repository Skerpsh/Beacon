namespace Beacon.Interaction
{
    /// <summary>Anything the player can use by looking at it and holding the interact button.</summary>
    public interface IInteractable
    {
        /// <summary>Text under the crosshair. Null hides the object from the interactor entirely.</summary>
        string Prompt { get; }
        /// <summary>False shows the prompt as information only (for example "Needs a spare lamp").</summary>
        bool CanInteract { get; }
        /// <summary>Seconds the button must be held. Zero means instant.</summary>
        float HoldDuration { get; }
        void Interact(UnityEngine.GameObject user);
    }
}
