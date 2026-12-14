using System;
using System.IO;
using System.Linq;
using Beacon.Navigation;
using Beacon.Player;
using UnityEngine;

namespace Beacon.World
{
    /// <summary>
    /// One save, as JSON in the player's data folder. Written each time Oskar lies down in the bed; read at
    /// start, which puts him back in that bed, asleep.
    /// </summary>
    [DefaultExecutionOrder(1000)] // Start after everyone else's, so nothing resets what was loaded
    public sealed class SaveGame : MonoBehaviour
    {
        const int Version = 1;

        [Serializable]
        sealed class Data
        {
            public int version;
            public int day;
            public float hour, fatigue, alarm, torch;
            public int spareLamps, batteries;
            public string[] failedTowers = Array.Empty<string>();
            public string[] emptiedCaches = Array.Empty<string>();
            public WorkOrder[] orders = Array.Empty<WorkOrder>();
            public int plannedDay, nextTicket, callDay = -1;
            public float callHour;
            public PaperMap.SavedMark[] marks = Array.Empty<PaperMap.SavedMark>();
            public Phone.Saved phone;
            public WorkPda.Saved pda;
        }

        public static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");
        /// <summary>Where the save lived while the game was called Beacon (until 0.4): a sibling of today's data folder.</summary>
        static string OldFilePath => Path.Combine(Path.GetDirectoryName(Application.persistentDataPath) ?? "", "Beacon", "save.json");
        public static event Action Saved;

        DayNightCycle cycle;
        Dispatcher dispatcher;
        Fatigue fatigue;
        Phone handset;
        WorkPda pda;
        PlayerInventory inventory;
        Flashlight torch;
        PaperMap map;
        Bed bed;

        void Start()
        {
            cycle = FindAnyObjectByType<DayNightCycle>();
            dispatcher = FindAnyObjectByType<Dispatcher>();
            fatigue = FindAnyObjectByType<Fatigue>();
            handset = FindAnyObjectByType<Phone>();
            pda = FindAnyObjectByType<WorkPda>();
            inventory = FindAnyObjectByType<PlayerInventory>();
            torch = FindAnyObjectByType<Flashlight>();
            map = FindAnyObjectByType<PaperMap>();
            bed = FindAnyObjectByType<Bed>();

            Adopt(OldFilePath, FilePath);
            if (File.Exists(FilePath)) Load();
            fatigue.FellAsleep += OnFellAsleep;
        }

        void OnDestroy()
        {
            if (fatigue != null) fatigue.FellAsleep -= OnFellAsleep;
        }

        void OnFellAsleep(Bed inBed)
        {
            if (inBed != null) Save();
        }

        public void Save()
        {
            var (orders, plannedDay, nextTicket, callDay, callHour) = dispatcher.State;
            var data = new Data
            {
                version = Version,
                day = cycle.Day,
                hour = cycle.Hour,
                fatigue = fatigue.Level,
                alarm = bed.Alarm.Hour,
                torch = torch.Charge,
                spareLamps = inventory.Count(Item.SpareLamp),
                batteries = inventory.Count(Item.Battery),
                failedTowers = Tower.All.Where(t => t.State == TowerState.Failed).Select(t => t.Id).ToArray(),
                emptiedCaches = FindObjectsByType<SupplyCache>(FindObjectsSortMode.None).Where(c => c.Emptied).Select(c => c.Key).ToArray(),
                orders = orders,
                plannedDay = plannedDay,
                nextTicket = nextTicket,
                callDay = callDay,
                callHour = callHour,
                marks = map.SaveMarks(),
                phone = handset.Save(),
                pda = pda.State,
            };

            // Write beside the old save first, so a crash mid-write never leaves a broken one.
            string temp = FilePath + ".tmp";
            try
            {
                File.WriteAllText(temp, JsonUtility.ToJson(data));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(temp, FilePath);
                Saved?.Invoke();
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"[Beacon] Could not save to {FilePath}: {e.Message}");
            }
        }

        /// <summary>
        /// Copies a save from the game's old name over once, if there is none under the new one yet. The old file
        /// is left where it was. Returns whether it copied.
        /// </summary>
        public static bool Adopt(string from, string to)
        {
            if (File.Exists(to) || !File.Exists(from)) return false;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(to) ?? ".");
                File.Copy(from, to, overwrite: false);
                Debug.Log($"[Beacon] Copied the save from {from} to {to}.");
                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"[Beacon] Could not copy the old save from {from}: {e.Message}");
                return false;
            }
        }

        void Load()
        {
            Data data;
            try
            {
                data = JsonUtility.FromJson<Data>(File.ReadAllText(FilePath));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Beacon] Ignoring an unreadable save at {FilePath}: {e.Message}");
                return;
            }
            if (data == null || data.version != Version)
            {
                Debug.LogWarning($"[Beacon] Ignoring a save from another version at {FilePath}.");
                return;
            }
            data.failedTowers ??= Array.Empty<string>();
            data.emptiedCaches ??= Array.Empty<string>();
            data.orders ??= Array.Empty<WorkOrder>();
            data.marks ??= Array.Empty<PaperMap.SavedMark>();

            // Asleep first: the screen is dark while the valley is put back as it was.
            fatigue.FallAsleep(bed);
            cycle.SetTime(data.day, data.hour);
            fatigue.Level = data.fatigue;
            bed.Alarm.Hour = data.alarm;
            torch.Charge = Mathf.Clamp01(data.torch);
            inventory.Restore(data.spareLamps, data.batteries);
            foreach (var tower in Tower.All.ToArray())
                tower.SetState(data.failedTowers.Contains(tower.Id) ? TowerState.Failed : TowerState.Operational);
            foreach (var cache in FindObjectsByType<SupplyCache>(FindObjectsSortMode.None))
                cache.Emptied = data.emptiedCaches.Contains(cache.Key);
            // After the towers: an old save's dark towers become its open orders.
            dispatcher.Restore(data.orders, data.plannedDay, data.nextTicket, data.callDay, data.callHour);
            map.LoadMarks(data.marks);
            handset.Restore(data.phone);
            pda.Restore(data.pda);
        }
    }
}
