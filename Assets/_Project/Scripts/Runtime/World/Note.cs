using Beacon.Interaction;
using UnityEngine;

namespace Beacon.World
{
    /// <summary>Something written to be read where it is, like Per's sticky note on the monitor: its text shows under the crosshair.</summary>
    public sealed class Note : MonoBehaviour, IInteractable
    {
        [SerializeField, TextArea] string text;

        public string Prompt => text;
        public bool CanInteract => false;
        public float HoldDuration => 0f;
        public void Interact(GameObject user) { }
    }
}
