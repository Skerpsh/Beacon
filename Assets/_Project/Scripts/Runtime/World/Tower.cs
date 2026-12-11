using System;
using UnityEngine;

namespace Beacon.World
{
    public enum TowerState
    {
        Failed,
        Operational,
    }

    /// <summary>A tower in the valley network. Owns its beacon lights and their power.</summary>
    public sealed class Tower : MonoBehaviour
    {
        [SerializeField] string towerId = "T-00";
        [Tooltip("False for towers that are not on the maintenance list.")]
        [SerializeField] bool listed = true;
        [SerializeField] TowerState state = TowerState.Operational;

        BeaconLight[] lights;

        public static event Action<Tower> AnyStateChanged;

        public string Id => towerId;
        public bool Listed => listed;
        public TowerState State => state;

        void Awake()
        {
            lights = GetComponentsInChildren<BeaconLight>(true);
            ApplyPower();
        }

        public void SetState(TowerState next)
        {
            if (state == next) return;
            state = next;
            ApplyPower();
            AnyStateChanged?.Invoke(this);
        }

        void ApplyPower()
        {
            foreach (var light in lights) light.Powered = state == TowerState.Operational;
        }
    }
}
