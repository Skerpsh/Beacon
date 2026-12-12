using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Beacon.World
{
    /// <summary>A scripted call on a fixed day: its briefing and the towers it raises work orders for.</summary>
    [Serializable]
    public sealed class Assignment
    {
        [Min(0)] public int day;
        [TextArea(3, 8)] public string briefing;
        public string[] towerIds = Array.Empty<string>();
    }

    /// <summary>One lamp fault to fix. It closes by itself once the tower is lit again: the alarm clears.</summary>
    [Serializable]
    public struct WorkOrder
    {
        public int ticket;
        public string site;
        public int issued, due;
        /// <summary>Its order sheet came off the hut printer: the satchel shows the site's grid square.</summary>
        public bool printed;
    }

    /// <summary>
    /// The voice on the hut phone. Overnight the network breaks on its own and the faults become work
    /// orders; at 07:30 the phone rings with them, and a missed call waits as a voicemail. On a free day
    /// nothing broke and, with nothing left open, the phone stays silent.
    /// </summary>
    public sealed class Dispatcher : MonoBehaviour
    {
        public const int FirstTicket = 4417;
        public const float CallHour = 7.5f;
        /// <summary>How long the phone rings before the call goes to the voicemail, in game hours.</summary>
        public const float RingHours = 0.25f;

        [SerializeField] DayNightCycle cycle;
        [SerializeField] Assignment[] assignments = Array.Empty<Assignment>();
        [TextArea(2, 4)]
        [SerializeField] string nothingNew = "Dispatch, District 7. No open work orders. Stay warm.";

        readonly List<WorkOrder> orders = new();
        int plannedDay = -1, nextTicket = FirstTicket, callDay = -1;
        float callHour = CallHour;
        bool wasRinging;

        /// <summary>Fired when the phone starts to ring, loud enough to wake a sleeper.</summary>
        public static event Action Rang;
        /// <summary>Fired with the line spoken on the phone.</summary>
        public event Action<string> Spoke;

        /// <summary>Orders whose tower is still dark, overdue first.</summary>
        public IEnumerable<WorkOrder> Open => Sorted(orders.Where(o => Tower.Find(o.site) is { State: TowerState.Failed }), cycle.Day);

        bool CallDue => callDay >= 0 && (cycle.Day > callDay || cycle.Hour >= callHour);
        public bool Ringing => CallDue && cycle.Day == callDay && cycle.Hour < callHour + RingHours;
        public bool HasVoicemail => CallDue && !Ringing;
        /// <summary>Set while the hut computer is online: a call that finds the line busy goes to voicemail.</summary>
        public bool LineBusy { get; set; }
        public event Action SheetPrinted;

        /// <summary>Everything the save file needs to put dispatch back as it was.</summary>
        public (WorkOrder[] orders, int plannedDay, int nextTicket, int callDay, float callHour) State =>
            (Open.ToArray(), plannedDay, nextTicket, callDay, callHour);

        public void Restore(WorkOrder[] savedOrders, int savedPlannedDay, int savedNextTicket, int savedCallDay, float savedCallHour)
        {
            orders.Clear();
            if (savedNextTicket < FirstTicket)
            {
                // A save from before work orders: take the dark towers as open orders, plan from today on.
                plannedDay = cycle.Day;
                nextTicket = FirstTicket;
                callDay = -1;
                foreach (var tower in Tower.All.Where(t => t.Listed && t.State == TowerState.Failed).OrderBy(t => t.Id))
                    orders.Add(new WorkOrder { ticket = nextTicket++, site = tower.Id, issued = plannedDay, due = plannedDay + 1 });
                return;
            }
            orders.AddRange(savedOrders.Where(o => !string.IsNullOrEmpty(o.site)));
            plannedDay = savedPlannedDay;
            nextTicket = savedNextTicket;
            callDay = savedCallDay;
            callHour = savedCallHour;
        }

        void Update()
        {
            while (plannedDay < cycle.Day) PlanDay(++plannedDay);

            if (LineBusy && Ringing) callHour = cycle.Hour - RingHours; // busy tone: straight to voicemail
            bool ringing = Ringing;
            if (ringing && !wasRinging) Rang?.Invoke();
            wasRinging = ringing;
        }

        void PlanDay(int day)
        {
            orders.RemoveAll(o => Tower.Find(o.site) is not { State: TowerState.Failed });
            var story = Array.Find(assignments, a => a.day == day);
            var sites = story?.towerIds ?? Faults(day, Tower.All.Where(t => t.Listed && t.State == TowerState.Operational)
                .Select(t => t.Id).OrderBy(id => id, StringComparer.Ordinal).ToList());
            foreach (string id in sites)
            {
                var tower = Tower.Find(id);
                if (tower == null || orders.Any(o => o.site == id)) continue;
                tower.SetState(TowerState.Failed);
                orders.Add(new WorkOrder { ticket = nextTicket++, site = id, issued = day, due = day + 1 });
            }
            callDay = story != null || orders.Count > 0 ? day : -1;
            // The first evening's call comes as Oskar walks in; every other one at half past seven.
            callHour = day == 0 ? cycle.Hour : CallHour;
        }

        /// <summary>Pick up the phone: the day's call or its voicemail, else what is still open.</summary>
        public void MarkPrinted(IEnumerable<int> tickets)
        {
            var printed = new HashSet<int>(tickets);
            for (int i = 0; i < orders.Count; i++)
            {
                if (!printed.Contains(orders[i].ticket)) continue;
                var order = orders[i];
                order.printed = true;
                orders[i] = order;
            }
            SheetPrinted?.Invoke();
        }

        public void Call()
        {
            if (callDay >= 0)
            {
                var story = Array.Find(assignments, a => a.day == callDay);
                Spoke?.Invoke(Brief(story?.briefing, Open, cycle.Day));
                callDay = -1;
                return;
            }
            var open = Open.ToList();
            Spoke?.Invoke(open.Count == 0 ? nothingNew : Brief(null, open, cycle.Day));
        }

        /// <summary>The line read out: the briefing, then each order, overdue first.</summary>
        public static string Brief(string briefing, IEnumerable<WorkOrder> open, int today)
        {
            var text = new StringBuilder(string.IsNullOrEmpty(briefing) ? "Dispatch, District 7." : briefing);
            foreach (var order in Sorted(open, today))
                text.Append($" Work order {order.ticket}. Site {order.site}, lamp fault. {Due(order.due, today)}.");
            return text.ToString();
        }

        static IEnumerable<WorkOrder> Sorted(IEnumerable<WorkOrder> open, int today) =>
            open.OrderBy(o => o.due >= today).ThenBy(o => o.ticket);

        public static string Due(int due, int today) => due < today
            ? $"Overdue since {DayName(due)}"
            : due == today ? "Due today" : due == today + 1 ? "Due tomorrow" : $"Due {DayName(due)}";

        static string DayName(int day) => DayNightCycle.FirstDay.AddDays(day).ToString("dddd", CultureInfo.InvariantCulture);

        /// <summary>
        /// The night's faults, the same in every game: none on a free day, else one to three of
        /// <paramref name="candidates"/>.
        /// </summary>
        public static string[] Faults(int day, IReadOnlyList<string> candidates)
        {
            if (IsFreeDay(day) || candidates.Count == 0) return Array.Empty<string>();
            var pool = candidates.ToList();
            var picked = new string[Mathf.Min(1 + (int)(Roll(day, 1) * 3f), pool.Count)];
            for (int i = 0; i < picked.Length; i++)
            {
                int k = (int)(Roll(day, 2 + i) * pool.Count);
                picked[i] = pool[k];
                pool.RemoveAt(k);
            }
            return picked;
        }

        /// <summary>A calm night every three to six days, one day in four or five on average.</summary>
        public static bool IsFreeDay(int day)
        {
            for (int free = 2 + (int)(Roll(0, 3) * 4f); free <= day; free += 3 + (int)(Roll(free, 3) * 4f))
                if (free == day) return true;
            return false;
        }

        /// <summary>A repeatable number in [0, 1) for a day and a purpose.</summary>
        internal static float Roll(int day, int salt)
        {
            uint x = (uint)(day * 31 + salt) + 0x9e3779b9u;
            x ^= x >> 16; x *= 0x7feb352du; x ^= x >> 15; x *= 0x846ca68bu; x ^= x >> 16;
            return (x >> 8) / 16777216f; // 24 bits, so a float never rounds it up to 1
        }
    }
}
