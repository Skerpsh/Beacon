using Beacon.Player;
using UnityEngine;

namespace Beacon.Interaction
{
    /// <summary>Finds the interactable under the crosshair and drives hold-to-use.</summary>
    [RequireComponent(typeof(PlayerInputReader))]
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] Transform view;
        [SerializeField] float reach = 2.2f;

        PlayerInputReader input;
        bool waitForRelease;

        public IInteractable Focus { get; private set; }
        /// <summary>0..1 progress of the current hold.</summary>
        public float HoldProgress { get; private set; }

        void Awake() => input = GetComponent<PlayerInputReader>();

        void Update()
        {
            var next = Physics.Raycast(view.position, view.forward, out var hit, reach, ~0, QueryTriggerInteraction.Ignore)
                ? hit.collider.GetComponentInParent<IInteractable>()
                : null;
            if (next != null && next.Prompt == null) next = null;

            if (next != Focus)
            {
                Focus = next;
                HoldProgress = 0f;
            }

            if (!input.InteractHeld) waitForRelease = false;
            if (Focus == null || !Focus.CanInteract || waitForRelease || !input.InteractHeld)
            {
                HoldProgress = 0f;
                return;
            }

            HoldProgress = Focus.HoldDuration <= 0f ? 1f : HoldProgress + Time.deltaTime / Focus.HoldDuration;
            if (HoldProgress < 1f) return;

            Focus.Interact(gameObject);
            HoldProgress = 0f;
            waitForRelease = true;
        }
    }
}
