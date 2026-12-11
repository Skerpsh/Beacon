using Beacon.Interaction;
using Beacon.Player;
using UnityEngine;

namespace Beacon.World
{
    /// <summary>A crate or box with supplies. Can be emptied once.</summary>
    public sealed class SupplyCache : MonoBehaviour, IInteractable
    {
        [SerializeField] string label = "supply crate";
        [SerializeField] int spareLamps;
        [SerializeField] int batteries;

        bool emptied;

        public string Prompt => emptied ? null : $"Search the {label}";
        public bool CanInteract => !emptied;
        public float HoldDuration => 0.6f;

        public void Interact(GameObject user)
        {
            if (emptied || !user.TryGetComponent(out PlayerInventory inventory)) return;
            inventory.Add(Item.SpareLamp, spareLamps);
            inventory.Add(Item.Battery, batteries);
            emptied = true;
        }
    }
}
