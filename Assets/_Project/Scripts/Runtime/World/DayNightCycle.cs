using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;

namespace Beacon.World
{
    /// <summary>
    /// Game clock and calendar. Drives the single sky light (sun by day, moon by night), ambient light and fog.
    /// The look is drawn once over an even day (the gradients) and stretched to each date's real sunrise and
    /// sunset near Östersund, so the days shrink towards Christmas. The clock never jumps by itself: sleep
    /// only runs it faster (<see cref="TimeScale"/>).
    /// The ambient probe is rebuilt by hand because Unity does not recompute it at runtime.
    /// </summary>
    public sealed class DayNightCycle : MonoBehaviour
    {
        /// <summary>Day 0 of the contract: Monday 4 November 2019.</summary>
        public static readonly DateTime FirstDay = new(2019, 11, 4);

        // Where the gradients put night's end, sunrise, sunset and nightfall, as fractions of the day.
        public const float NightEnds = 0.24f, Sunrise = 0.29f, Sunset = 0.78f, NightFalls = 0.83f;

        [Tooltip("Days since the first day of the contract.")]
        [SerializeField, Min(0)] int day;
        [SerializeField, Range(0f, 24f)] float hour = 19.5f;
        [Tooltip("Real minutes for one full in-game day.")]
        [SerializeField] float minutesPerDay = 60f;
        [SerializeField] Light sky;
        [SerializeField] Camera worldCamera;
        [Tooltip("Evaluated over an even day, 0 = midnight, 0.5 = noon; stretched to each date's daylight.")]
        [SerializeField] Gradient fogColor = new();
        [SerializeField] Gradient skyLightColor = new();
        [SerializeField] Gradient ambientSky = new();
        [SerializeField] Gradient ambientGround = new();
        [SerializeField] AnimationCurve skyLightIntensity = AnimationCurve.Constant(0f, 1f, 0.3f);
        [SerializeField] AnimationCurve fogDensity = AnimationCurve.Constant(0f, 1f, 0.02f);

        public int Day => day;
        public DateTime Date => FirstDay.AddDays(day);
        public float Hour => hour;
        /// <summary>Multiplier on the clock's speed; sleep runs it fast.</summary>
        public float TimeScale { get; set; } = 1f;
        public float HoursPerSecond => TimeScale * 24f / (minutesPerDay * 60f);

        /// <summary>The hour on the even day the gradients were drawn for.</summary>
        float Solar
        {
            get
            {
                var (rise, set) = SunTimes(Date);
                return SolarHour(hour, rise, set);
            }
        }

        public bool IsNight => Solar < 6.5f || Solar >= 19.5f;
        /// <summary>0 at night, 1 in full daylight.</summary>
        public float Daylight => Mathf.Clamp01(Mathf.Sin((Solar - 6f) / 24f * Mathf.PI * 2f) * 2f + 0.2f);

        void Update() => Advance(Time.deltaTime * HoursPerSecond);

        void OnValidate() => Apply();

        /// <summary>Moves the clock forward; the date turns at midnight.</summary>
        public void Advance(float hours)
        {
            hour += hours;
            while (hour >= 24f)
            {
                hour -= 24f;
                day++;
            }
            Apply();
        }

        public void SetTime(int newDay, float newHour)
        {
            day = Mathf.Max(0, newDay);
            hour = Mathf.Repeat(newHour, 24f);
            Apply();
        }

        public void SetHour(float targetHour) => SetTime(day, targetHour);

        public static string Format(float hour)
        {
            int minutes = Mathf.FloorToInt(hour * 60f) % (24 * 60);
            return $"{minutes / 60:00}:{minutes % 60:00}";
        }

        /// <summary>"MON 4 NOV", for the watch.</summary>
        public static string FormatDate(DateTime date) =>
            date.ToString("ddd d MMM", CultureInfo.InvariantCulture).ToUpperInvariant();

        /// <summary>
        /// Sunrise and sunset in clock hours (CET) near Östersund, 63° N, by the NOAA approximation:
        /// within a few minutes, which is all a game day needs.
        /// </summary>
        public static (float rise, float set) SunTimes(DateTime date)
        {
            const double latitude = 63.18 * Math.PI / 180.0, longitude = 14.64, utcOffset = 1.0;
            double g = 2.0 * Math.PI / 365.0 * (date.DayOfYear - 1);
            double equation = 229.18 * (0.000075 + 0.001868 * Math.Cos(g) - 0.032077 * Math.Sin(g)
                                        - 0.014615 * Math.Cos(2 * g) - 0.040849 * Math.Sin(2 * g));
            double declination = 0.006918 - 0.399912 * Math.Cos(g) + 0.070257 * Math.Sin(g) - 0.006758 * Math.Cos(2 * g)
                                 + 0.000907 * Math.Sin(2 * g) - 0.002697 * Math.Cos(3 * g) + 0.00148 * Math.Sin(3 * g);
            // -0.833°: the sun's upper edge on the horizon, refraction included.
            double cosine = (Math.Sin(-0.833 * Math.PI / 180.0) - Math.Sin(latitude) * Math.Sin(declination))
                            / (Math.Cos(latitude) * Math.Cos(declination));
            double halfDay = Math.Acos(Math.Clamp(cosine, -1.0, 1.0)) * 180.0 / Math.PI / 15.0;
            double noon = (720.0 - 4.0 * longitude - equation) / 60.0 + utcOffset;
            return ((float)(noon - halfDay), (float)(noon + halfDay));
        }

        /// <summary>
        /// Maps a clock hour onto the even day the gradients were drawn for: sunrise and sunset land on the
        /// dawn and dusk keys, with an hour of twilight either side, and the night takes the rest.
        /// </summary>
        public static float SolarHour(float hour, float rise, float set)
        {
            const float twilight = 1f;
            float nightEnds = NightEnds * 24f, sunrise = Sunrise * 24f, sunset = Sunset * 24f, nightFalls = NightFalls * 24f;
            float dawn = rise - twilight, dark = set + twilight;
            if (hour < dawn) return hour / dawn * nightEnds;
            if (hour < rise) return Mathf.Lerp(nightEnds, sunrise, (hour - dawn) / twilight);
            if (hour < set) return Mathf.Lerp(sunrise, sunset, (hour - rise) / (set - rise));
            if (hour < dark) return Mathf.Lerp(sunset, nightFalls, (hour - set) / twilight);
            return Mathf.Lerp(nightFalls, 24f, (hour - dark) / (24f - dark));
        }

        void Apply()
        {
            if (sky == null) return;
            float solar = Solar;
            float t = solar / 24f;

            // The sun circles from east (6:00) through south (12:00); the moon takes the opposite arc.
            float sunAngle = (solar - 6f) / 24f * 360f;
            bool sunUp = sunAngle is > 0f and < 180f;
            float elevation = Mathf.Max(8f, Mathf.Sin(sunAngle * Mathf.Deg2Rad) * (sunUp ? 55f : -40f));
            float azimuth = sunUp ? 90f + sunAngle : sunAngle - 90f;
            sky.transform.rotation = Quaternion.Euler(elevation, azimuth + 180f, 0f);
            sky.color = skyLightColor.Evaluate(t);
            sky.intensity = skyLightIntensity.Evaluate(t);

            var fog = fogColor.Evaluate(t);
            RenderSettings.fogColor = fog;
            RenderSettings.fogDensity = fogDensity.Evaluate(t);
            if (worldCamera != null) worldCamera.backgroundColor = fog;

            var skyAmbient = ambientSky.Evaluate(t);
            var groundAmbient = ambientGround.Evaluate(t);
            RenderSettings.ambientSkyColor = skyAmbient;
            RenderSettings.ambientEquatorColor = Color.Lerp(skyAmbient, groundAmbient, 0.5f);
            RenderSettings.ambientGroundColor = groundAmbient;
            var probe = new SphericalHarmonicsL2();
            probe.AddAmbientLight(Color.Lerp(skyAmbient, groundAmbient, 0.5f));
            probe.AddDirectionalLight(Vector3.up, (skyAmbient - groundAmbient) * 0.5f, 1f);
            RenderSettings.ambientProbe = probe;
        }
    }
}
