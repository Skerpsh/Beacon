using System;
using Beacon.Rendering;
using Beacon.World;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Beacon.Player
{
    /// <summary>
    /// Tiredness, 0..1. Grows with game time awake, faster on ladders, running, wading or in the bog, and up
    /// in the wind; drains while asleep. Sleep runs the clock fast until Oskar wakes: when rested, when the
    /// alarm rings, or when the player gets up. Near the top he nods off for seconds at a time, and at the
    /// top he falls asleep where he stands. Shown as a word, never a bar.
    /// </summary>
    [RequireComponent(typeof(PlayerInputReader), typeof(FirstPersonController))]
    public sealed class Fatigue : MonoBehaviour
    {
        public const float Tired = 0.5f, Exhausted = 0.75f, Drowsy = 0.9f;
        static readonly string[] Names = { "Rested", "Tired", "Exhausted", "Falling asleep" };

        [SerializeField] DayNightCycle cycle;
        [SerializeField, Range(0f, 1f)] float level = 0.3f;
        [Tooltip("Gain per game hour awake at rest: a 16-hour day brings a rested man to 0.8.")]
        [SerializeField] float perHourAwake = 0.05f;
        [Tooltip("Loss per game hour asleep in the bed; half that anywhere else.")]
        [SerializeField] float perHourInBed = 0.1f;
        [Tooltip("How many times faster the clock runs while asleep.")]
        [SerializeField] float sleepSpeed = 60f;

        PlayerInputReader input;
        FirstPersonController body;
        RetroCamera retro;
        Bed bed;
        float blackout;
        int stage;

        public float Level
        {
            get => level;
            set
            {
                level = Mathf.Clamp01(value);
                stage = Stage;
            }
        }

        public int Stage => level < Tired ? 0 : level < Exhausted ? 1 : level < Drowsy ? 2 : 3;
        public string StageName => Names[Stage];
        public bool IsAsleep { get; private set; }
        /// <summary>Asleep or nodding off: the screen is dark.</summary>
        public bool Blacked => IsAsleep || blackout > 0f;
        /// <summary>0 until tired, 1 at the end: slower legs, heavier sway.</summary>
        public float Wear => Mathf.InverseLerp(Tired, 1f, level);
        /// <summary>0 until exhausted, 1 at the end: shaking hands on the compass and the pencil.</summary>
        public float Tremor => Mathf.Max(0f, Wear * 2f - 1f);

        /// <summary>The new stage, each time it changes.</summary>
        public event Action<int> StageChanged;
        /// <summary>The bed he lay down in, or null when he dropped where he stood.</summary>
        public event Action<Bed> FellAsleep;
        public event Action WokeUp;

        void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            body = GetComponent<FirstPersonController>();
            retro = GetComponentInChildren<RetroCamera>();
            stage = Stage;
        }

        void OnEnable() { AlarmClock.Rang += OnAlarm; Dispatcher.Rang += OnAlarm; }
        void OnDisable() { AlarmClock.Rang -= OnAlarm; Dispatcher.Rang -= OnAlarm; }

        void Update()
        {
            float hours = Time.deltaTime * cycle.HoursPerSecond;
            if (IsAsleep)
            {
                Rest(hours);
                return;
            }

            blackout -= Time.deltaTime;
            input.Blocked = blackout > 0f;
            level = Mathf.Min(1f, level + hours * perHourAwake * Exertion());
            if (Stage != stage)
            {
                stage = Stage;
                StageChanged?.Invoke(stage);
            }

            if (level >= 1f) FallAsleep(null);
            // Nodding off: a moment of black, and a few minutes are gone.
            else if (level >= Drowsy && blackout < -3f && Random.value < Time.deltaTime * (0.04f + 4f * (level - Drowsy)))
            {
                blackout = 1.2f;
                cycle.Advance(Random.Range(2f, 6f) / 60f);
            }

            body.Weariness = Wear;
            if (retro != null) retro.ExtraVignette = 0.6f * Wear * Wear;
        }

        float Exertion()
        {
            var feet = transform.position;
            float rate = 1f;
            if (body.IsClimbing) rate *= 6f;
            else if (input.Sprint && input.Move.sqrMagnitude > 0.1f) rate *= 2f;

            float height = feet.y - Valley.SurfaceHeight(feet.x, feet.z);
            if (height > 8f) rate *= 1.5f; // up in the wind on a ladder or a deck
            else if (height < 0.5f && Valley.CoverAt(feet.x, feet.z) is Cover.Bog or Cover.Water) rate *= 2f;
            return rate;
        }

        /// <summary>Lie down in a bed, or drop where he stands when <paramref name="inBed"/> is null.</summary>
        public void FallAsleep(Bed inBed)
        {
            if (IsAsleep) return;
            bed = inBed;
            IsAsleep = true;
            blackout = 0f;
            input.Blocked = true;
            cycle.TimeScale = sleepSpeed;
            FellAsleep?.Invoke(inBed);
        }

        public void WakeUp()
        {
            if (!IsAsleep) return;
            IsAsleep = false;
            input.Blocked = false;
            cycle.TimeScale = 1f;
            stage = Stage;
            WokeUp?.Invoke();
        }

        void Rest(float hours)
        {
            level = Mathf.Max(0f, level - hours * perHourInBed * (bed != null ? 1f : 0.5f));
            // In bed he sleeps until rested, or on until the alarm if it is due within 16 hours.
            // On the ground the cold wakes him long before that.
            bool rested = bed != null
                ? level <= 0f && !(bed.Alarm != null && bed.Alarm.IsSet && Mathf.Repeat(bed.Alarm.Hour - cycle.Hour, 24f) < 16f)
                : level <= 0.6f;
            if (rested || input.WakePressed) WakeUp();
        }

        void OnAlarm()
        {
            if (IsAsleep && bed != null) WakeUp();
        }
    }
}
