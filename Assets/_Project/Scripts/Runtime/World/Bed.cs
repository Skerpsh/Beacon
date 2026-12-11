using Beacon.Interaction;
using UnityEngine;

namespace Beacon.World
{
    /// <summary>Sleep through to the next morning or evening.</summary>
    public sealed class Bed : MonoBehaviour, IInteractable
    {
        [SerializeField] DayNightCycle cycle;
        [SerializeField] float morningHour = 7f;
        [SerializeField] float eveningHour = 19.5f;

        public string Prompt => cycle.IsNight ? "Sleep until morning" : "Sleep until evening";
        public bool CanInteract => true;
        public float HoldDuration => 1f;

        public void Interact(GameObject user) => cycle.SkipTo(cycle.IsNight ? morningHour : eveningHour);
    }
}
