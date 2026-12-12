using UnityEngine;

namespace Beacon.Player
{
    /// <summary>
    /// Hand torch that trails the view slightly, so the beam sways instead of being glued to the screen.
    /// Runs on a battery that fades and stutters when low; R swaps in a fresh one from the satchel.
    /// </summary>
    public sealed class Flashlight : MonoBehaviour
    {
        [SerializeField] PlayerInputReader input;
        [SerializeField] PlayerInventory inventory;
        [SerializeField] Transform view;
        [SerializeField] Light beam;
        [SerializeField] float followSharpness = 14f;
        [SerializeField] bool startOn = true;
        [Tooltip("Minutes of continuous use per battery.")]
        [SerializeField] float batteryMinutes = 10f;
        [SerializeField, Range(0f, 1f)] float lowBatteryLevel = 0.15f;

        float baseIntensity;

        /// <summary>0..1 charge of the battery currently in the torch.</summary>
        public float Charge { get; internal set; } = 1f;
        public bool IsOn => beam.enabled;

        void Start()
        {
            baseIntensity = beam.intensity;
            beam.enabled = startOn;
        }

        void Update()
        {
            if (input.FlashlightPressed) beam.enabled = !beam.enabled && Charge > 0f;
            if (input.ReloadPressed && Charge < 0.99f && inventory.TryUse(Item.Battery)) Charge = 1f;

            if (beam.enabled)
            {
                Charge = Mathf.Max(0f, Charge - Time.deltaTime / (batteryMinutes * 60f));
                if (Charge <= 0f) beam.enabled = false;
            }

            float strength = Mathf.Clamp01(Charge / lowBatteryLevel);
            bool stutter = Charge < lowBatteryLevel && Mathf.PerlinNoise(Time.time * 9f, 0.3f) < 0.3f;
            beam.intensity = baseIntensity * Mathf.Lerp(0.25f, 1f, strength) * (stutter ? 0.2f : 1f);
        }

        void LateUpdate()
        {
            float t = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            transform.SetPositionAndRotation(view.position, Quaternion.Slerp(transform.rotation, view.rotation, t));
        }
    }
}
