using System;
using System.Collections.Generic;
using Beacon.Navigation;
using UnityEngine;

namespace Beacon.World
{
    public enum ObjectiveKind
    {
        /// <summary>Done as soon as it is briefed.</summary>
        None,
        /// <summary>Every listed tower must be operational.</summary>
        RepairTowers,
        /// <summary>Bearings on the target tower taken from at least two different towers.</summary>
        Triangulate,
    }

    [Serializable]
    public sealed class Assignment
    {
        [TextArea(3, 8)] public string briefing;
        public ObjectiveKind kind;
        public string[] towerIds = Array.Empty<string>();
    }

    /// <summary>
    /// The voice on the hut phone: hands out assignments one at a time and notices when they are done.
    /// </summary>
    public sealed class Dispatcher : MonoBehaviour
    {
        [SerializeField] Assignment[] assignments = Array.Empty<Assignment>();
        [TextArea(2, 4)]
        [SerializeField] string nothingNew = "Dispatch. Nothing new for you. Stay warm.";

        readonly HashSet<string> triangulatedFrom = new();
        int index = -1;

        public Assignment Current => index >= 0 && index < assignments.Length ? assignments[index] : null;
        public bool CurrentComplete { get; private set; }
        /// <summary>True while the phone has something new to say.</summary>
        public bool CallWaiting => index < 0 || (CurrentComplete && index < assignments.Length - 1);

        /// <summary>Progress for the save file: which assignment, whether it is done, the sightings towards it.</summary>
        public (int index, bool complete, string[] sightings) Progress => (index, CurrentComplete, new List<string>(triangulatedFrom).ToArray());

        public void Restore(int savedIndex, bool complete, string[] sightings)
        {
            index = Mathf.Clamp(savedIndex, -1, assignments.Length - 1);
            CurrentComplete = complete;
            triangulatedFrom.Clear();
            triangulatedFrom.UnionWith(sightings);
        }

        /// <summary>Fired with the line spoken on the phone.</summary>
        public event Action<string> Spoke;
        public event Action<Assignment> Completed;

        void OnEnable()
        {
            Tower.AnyStateChanged += OnTowerChanged;
            HeldCompass.BearingTaken += OnBearingTaken;
        }

        void OnDisable()
        {
            Tower.AnyStateChanged -= OnTowerChanged;
            HeldCompass.BearingTaken -= OnBearingTaken;
        }

        /// <summary>Pick up the phone: brief the next assignment, or repeat the current one.</summary>
        public void Call()
        {
            if (CallWaiting)
            {
                index++;
                CurrentComplete = false;
                triangulatedFrom.Clear();
                Spoke?.Invoke(Current.briefing);
                Evaluate();
                return;
            }
            Spoke?.Invoke(Current == null || CurrentComplete ? nothingNew : Current.briefing);
        }

        void OnTowerChanged(Tower _) => Evaluate();

        void OnBearingTaken(BearingReading reading)
        {
            if (reading.Origin == null || reading.Sighted == null) return;
            triangulatedFrom.Add(reading.Origin.Id + ">" + reading.Sighted.Id);
            Evaluate();
        }

        void Evaluate()
        {
            var current = Current;
            if (current == null || CurrentComplete) return;

            bool done = current.kind switch
            {
                ObjectiveKind.None => true,
                ObjectiveKind.RepairTowers => Array.TrueForAll(current.towerIds,
                    id => Tower.Find(id) is { State: TowerState.Operational }),
                ObjectiveKind.Triangulate => Array.TrueForAll(current.towerIds, CountSightings),
                _ => false,
            };
            if (!done) return;
            CurrentComplete = true;
            Completed?.Invoke(current);
        }

        bool CountSightings(string targetId)
        {
            int origins = 0;
            foreach (var entry in triangulatedFrom)
                if (entry.EndsWith(">" + targetId)) origins++;
            return origins >= 2;
        }
    }
}
