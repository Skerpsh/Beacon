using Beacon.Interaction;
using Beacon.Player;
using UnityEngine;

namespace Beacon.World
{
    /// <summary>Lamp control box on a tower. Fitting a spare lamp here restores a failed tower's lights.</summary>
    public sealed class TowerControlPanel : MonoBehaviour, IInteractable
    {
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] Tower tower;
        [SerializeField] float repairSeconds = 2.5f;
        [SerializeField] Renderer indicator;
        [SerializeField, ColorUsage(false, true)] Color faultColor = new(4f, 0.25f, 0.1f);
        [SerializeField, ColorUsage(false, true)] Color okColor = new(0.3f, 3f, 0.6f);

        MaterialPropertyBlock block;
        PlayerInventory inventory;

        public string Prompt => tower.State != TowerState.Failed ? null
            : HasLamp ? $"Replace lamp on beacon {tower.Id}"
            : $"Beacon {tower.Id} is dead. Needs a spare lamp";
        public bool CanInteract => tower.State == TowerState.Failed && HasLamp;
        public float HoldDuration => repairSeconds;

        bool HasLamp
        {
            get
            {
                // shortcut: single player, so the first inventory found is the user's. Pass the user in once there is co-op.
                if (inventory == null) inventory = FindAnyObjectByType<PlayerInventory>();
                return inventory != null && inventory.Count(Item.SpareLamp) > 0;
            }
        }

        public void Interact(GameObject user)
        {
            if (!user.TryGetComponent(out PlayerInventory userInventory) || !userInventory.TryUse(Item.SpareLamp)) return;
            tower.SetState(TowerState.Operational);
        }

        void OnEnable()
        {
            Tower.AnyStateChanged += OnTowerChanged;
            UpdateIndicator();
        }

        void OnDisable() => Tower.AnyStateChanged -= OnTowerChanged;

        void OnTowerChanged(Tower changed)
        {
            if (changed == tower) UpdateIndicator();
        }

        void UpdateIndicator()
        {
            if (indicator == null) return;
            block ??= new MaterialPropertyBlock();
            block.SetColor(EmissionId, tower.State == TowerState.Operational ? okColor : faultColor);
            indicator.SetPropertyBlock(block);
        }
    }
}
