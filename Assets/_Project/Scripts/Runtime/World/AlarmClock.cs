using System;
using Beacon.Interaction;
using UnityEngine;

namespace Beacon.World
{
    /// <summary>
    /// Wind-up alarm clock by the bed. Each press moves the alarm on by half an hour, from 05:00 to 10:00
    /// and then off. It rings at its hour whether anyone is in bed or not.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class AlarmClock : MonoBehaviour, IInteractable
    {
        const float Earliest = 5f, Latest = 10f, Step = 0.5f;

        [SerializeField] DayNightCycle cycle;
        [Tooltip("Alarm hour, or negative for off.")]
        [SerializeField] float alarm = 7f;

        AudioSource bell;
        float lastHour;

        public static event Action Rang;

        /// <summary>Alarm hour, or negative for off.</summary>
        public float Hour
        {
            get => alarm;
            set => alarm = value;
        }

        public bool IsSet => alarm >= 0f;

        public string Prompt => IsSet ? $"Alarm {DayNightCycle.Format(alarm)}. Set later" : "Alarm off. Set for 05:00";
        public bool CanInteract => true;
        public float HoldDuration => 0f;

        public void Interact(GameObject user) => alarm = !IsSet ? Earliest : alarm + Step > Latest ? -1f : alarm + Step;

        /// <summary>True if the clock went past <paramref name="mark"/> between two readings, midnight included.</summary>
        public static bool Passed(float from, float to, float mark) => Mathf.Repeat(to - mark, 24f) < Mathf.Repeat(to - from, 24f);

        void Awake()
        {
            bell = GetComponent<AudioSource>();
            bell.clip = BuildBellClip();
            bell.spatialBlend = 1f;
            bell.maxDistance = 30f;
        }

        void Start() => lastHour = cycle.Hour;

        void Update()
        {
            float now = cycle.Hour;
            if (IsSet && Passed(lastHour, now, alarm))
            {
                bell.Play();
                Rang?.Invoke();
            }
            lastHour = now;
        }

        /// <summary>A hammer trilling between two small bells for a few seconds.</summary>
        static AudioClip BuildBellClip()
        {
            const int rate = 22050;
            const float length = 3f, ringing = 2.6f;
            var samples = new float[(int)(rate * length)];
            for (int i = 0; i < samples.Length && i < rate * ringing; i++)
            {
                float t = i / (float)rate;
                float sinceStrike = Mathf.Repeat(t, 0.05f);
                float pitch = Mathf.Repeat(t, 0.1f) < 0.05f ? 2400f : 2150f;
                samples[i] = 0.2f * Mathf.Exp(-sinceStrike * 60f) * Mathf.Sin(t * Mathf.PI * 2f * pitch);
            }
            var clip = AudioClip.Create("AlarmBell", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
