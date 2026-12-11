using Beacon.Interaction;
using UnityEngine;

namespace Beacon.World
{
    /// <summary>Lamp control box on a tower. Holding interact on a failed tower restores its lights.</summary>
    public sealed class TowerControlPanel : MonoBehaviour, IInteractable
    {
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] Tower tower;
        [SerializeField] float repairSeconds = 2.5f;
        [SerializeField] Renderer indicator;
        [SerializeField, ColorUsage(false, true)] Color faultColor = new(4f, 0.25f, 0.1f);
        [SerializeField, ColorUsage(false, true)] Color okColor = new(0.3f, 3f, 0.6f);

        MaterialPropertyBlock block;

        public string Prompt => $"Repair beacon {tower.Id}";
        public bool CanInteract => tower.State == TowerState.Failed;
        public float HoldDuration => repairSeconds;

        public void Interact() => tower.SetState(TowerState.Operational);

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
