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

        public bool Emptied { get; set; }
        /// <summary>Names it in the save file: the generated scene gives each box a unique parent.</summary>
        public string Key => $"{transform.parent.name}/{name}";

        public string Prompt => Emptied ? null : $"Search the {label}";
        public bool CanInteract => !Emptied;
        public float HoldDuration => 0.6f;

        public void Interact(GameObject user)
        {
            if (Emptied || !user.TryGetComponent(out PlayerInventory inventory)) return;
            inventory.Add(Item.SpareLamp, spareLamps);
            inventory.Add(Item.Battery, batteries);
            Emptied = true;
        }
    }
}
