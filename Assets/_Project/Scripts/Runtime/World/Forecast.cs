using UnityEngine;

namespace Beacon.World
{
    /// <summary>SMHI's forecast for a day, the same wherever it is read: on the hut computer or on the phone.</summary>
    // shortcut: the forecast is flavour, the game has no weather yet; drive it from the weather once there is one.
    public static class Forecast
    {
        /// <summary>Wind in m/s at which SMHI issues a class 1 warning for the mountains.</summary>
        public const int StrongWind = 14;

        static readonly string[] Winds = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        static readonly string[] Skies = { "CLEAR", "PARTLY CLOUDY", "OVERCAST", "LOW CLOUD, FOG", "FOG IN THE VALLEYS" };

        public static (int temperature, int wind, string from, string sky) For(int day) => (
            Mathf.RoundToInt(-1f - day * 0.25f + Dispatcher.Roll(day, 101) * 8f - 4f),
            2 + (int)(Dispatcher.Roll(day, 102) * 15f),
            Winds[(int)(Dispatcher.Roll(day, 104) * Winds.Length)],
            Skies[(int)(Dispatcher.Roll(day, 103) * Skies.Length)]);
    }
}
