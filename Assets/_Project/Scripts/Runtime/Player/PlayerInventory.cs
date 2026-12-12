using System;
using UnityEngine;

namespace Beacon.Player
{
    public enum Item
    {
        SpareLamp,
        Battery,
    }

    /// <summary>What the technician carries in the satchel.</summary>
    public sealed class PlayerInventory : MonoBehaviour
    {
        [SerializeField] int spareLamps;
        [SerializeField] int batteries = 1;

        /// <summary>Item and signed change.</summary>
        public event Action<Item, int> Changed;

        public int Count(Item item) => item switch
        {
            Item.SpareLamp => spareLamps,
            Item.Battery => batteries,
            _ => 0,
        };

        public void Add(Item item, int amount)
        {
            if (amount == 0) return;
            switch (item)
            {
                case Item.SpareLamp: spareLamps = Mathf.Max(0, spareLamps + amount); break;
                case Item.Battery: batteries = Mathf.Max(0, batteries + amount); break;
            }
            Changed?.Invoke(item, amount);
        }

        /// <summary>Sets the contents from a save, without announcing them.</summary>
        public void Restore(int lamps, int spareBatteries)
        {
            spareLamps = Mathf.Max(0, lamps);
            batteries = Mathf.Max(0, spareBatteries);
        }

        public bool TryUse(Item item)
        {
            if (Count(item) <= 0) return false;
            Add(item, -1);
            return true;
        }

        public static string Name(Item item, int count) => item switch
        {
            Item.SpareLamp => count == 1 ? "spare lamp" : "spare lamps",
            Item.Battery => count == 1 ? "battery" : "batteries",
            _ => item.ToString(),
        };
    }
}
