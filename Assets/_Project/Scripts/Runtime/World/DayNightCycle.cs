using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Beacon.World
{
    /// <summary>
    /// Game clock. Drives the single sky light (sun by day, moon by night), ambient light and fog.
    /// The ambient probe is rebuilt by hand because Unity does not recompute it at runtime.
    /// </summary>
    public sealed class DayNightCycle : MonoBehaviour
    {
        [SerializeField, Range(0f, 24f)] float hour = 19.5f;
        [Tooltip("Real minutes for one full in-game day.")]
        [SerializeField] float minutesPerDay = 30f;
        [SerializeField] Light sky;
        [SerializeField] Camera worldCamera;
        [Tooltip("Evaluated over the day, 0 = midnight, 0.5 = noon.")]
        [SerializeField] Gradient fogColor = new();
        [SerializeField] Gradient skyLightColor = new();
        [SerializeField] Gradient ambientSky = new();
        [SerializeField] Gradient ambientGround = new();
        [SerializeField] AnimationCurve skyLightIntensity = AnimationCurve.Constant(0f, 1f, 0.3f);
        [SerializeField] AnimationCurve fogDensity = AnimationCurve.Constant(0f, 1f, 0.02f);

        public float Hour => hour;
        public bool IsNight => hour < 6.5f || hour >= 19.5f;
        /// <summary>0 at night, 1 in full daylight.</summary>
        public float Daylight => Mathf.Clamp01(Mathf.Sin((hour - 6f) / 24f * Mathf.PI * 2f) * 2f + 0.2f);

        public static event Action<float> HourSkipped;

        void Update()
        {
            hour = Mathf.Repeat(hour + Time.deltaTime * 24f / (minutesPerDay * 60f), 24f);
            Apply();
        }

        void OnValidate() => Apply();

        /// <summary>Sleeping: jumps the clock and tells listeners (the screen fades, the HUD says so).</summary>
        public void SkipTo(float targetHour)
        {
            SetHour(targetHour);
            HourSkipped?.Invoke(hour);
        }

        /// <summary>Jumps the clock silently.</summary>
        public void SetHour(float targetHour)
        {
            hour = Mathf.Repeat(targetHour, 24f);
            Apply();
        }

        public static string Format(float hour)
        {
            int minutes = Mathf.FloorToInt(hour * 60f) % (24 * 60);
            return $"{minutes / 60:00}:{minutes % 60:00}";
        }

        void Apply()
        {
            if (sky == null) return;
            float t = hour / 24f;

            // The sun circles from east (6:00) through south (12:00); the moon takes the opposite arc.
            float sunAngle = (hour - 6f) / 24f * 360f;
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
