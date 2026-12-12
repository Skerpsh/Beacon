using Beacon.Interaction;
using Beacon.Player;
using UnityEngine;

namespace Beacon.World
{
    /// <summary>Lie down to sleep: the clock runs fast until Oskar wakes (see <see cref="Fatigue"/>). Lying down saves.</summary>
    public sealed class Bed : MonoBehaviour, IInteractable
    {
        [SerializeField] AlarmClock alarm;

        public AlarmClock Alarm => alarm;

        public string Prompt => "Sleep";
        public bool CanInteract => true;
        public float HoldDuration => 1f;

        public void Interact(GameObject user)
        {
            if (user.TryGetComponent(out Fatigue fatigue)) fatigue.FallAsleep(this);
        }
    }
}
