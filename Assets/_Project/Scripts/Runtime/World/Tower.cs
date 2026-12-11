using System;
using System.Collections.Generic;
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
        [Tooltip("Height of the climbable deck above the tower base. Zero for towers you cannot climb.")]
        [SerializeField] float deckHeight;

        static readonly List<Tower> all = new();
        BeaconLight[] lights;

        public static event Action<Tower> AnyStateChanged;
        public static IReadOnlyList<Tower> All => all;

        public string Id => towerId;
        public bool Listed => listed;
        public TowerState State => state;
        public bool Climbable => deckHeight > 0f;
        public float DeckY => transform.position.y + deckHeight;

        public static Tower Find(string id) => all.Find(tower => tower.towerId == id);

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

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
