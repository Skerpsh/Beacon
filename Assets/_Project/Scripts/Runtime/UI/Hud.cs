using Beacon.Interaction;
using Beacon.Navigation;
using Beacon.Player;
using Beacon.World;
using UnityEngine;
using UnityEngine.UI;

namespace Beacon.UI
{
    /// <summary>
    /// Minimal diegetic-leaning HUD: crosshair prompt, short notices, the dispatcher's voice as subtitles,
    /// the satchel contents while Tab is held, the compass reading, and a fade for sleeping.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        const int ProgressCells = 12;

        [Header("Sources")]
        [SerializeField] PlayerInteractor interactor;
        [SerializeField] PlayerInputReader input;
        [SerializeField] PlayerInventory inventory;
        [SerializeField] Flashlight flashlight;
        [SerializeField] DayNightCycle cycle;
        [SerializeField] Dispatcher dispatcher;
        [SerializeField] HeldCompass compass;

        [Header("Widgets")]
        [SerializeField] Text prompt;
        [SerializeField] Text notice;
        [SerializeField] Text subtitle;
        [SerializeField] Text satchel;
        [SerializeField] Text bearing;
        [SerializeField] Image fade;

        [SerializeField] float noticeSeconds = 4f;
        [TextArea] [SerializeField] string startHint = "M  MAP     C  COMPASS     F  TORCH     TAB  SATCHEL";

        float noticeTimer;
        float subtitleTimer;
        float fadeLevel;

        void OnEnable()
        {
            Tower.AnyStateChanged += OnTowerChanged;
            HeldCompass.BearingTaken += OnBearingTaken;
            DayNightCycle.HourSkipped += OnHourSkipped;
            inventory.Changed += OnInventoryChanged;
            dispatcher.Spoke += OnDispatcherSpoke;
            dispatcher.Completed += OnAssignmentCompleted;
        }

        void OnDisable()
        {
            Tower.AnyStateChanged -= OnTowerChanged;
            HeldCompass.BearingTaken -= OnBearingTaken;
            DayNightCycle.HourSkipped -= OnHourSkipped;
            inventory.Changed -= OnInventoryChanged;
            dispatcher.Spoke -= OnDispatcherSpoke;
            dispatcher.Completed -= OnAssignmentCompleted;
        }

        void Start()
        {
            subtitle.text = string.Empty;
            satchel.text = string.Empty;
            bearing.text = string.Empty;
            Notify(startHint, 8f);
        }

        void Update()
        {
            UpdatePrompt();
            Fade(notice, ref noticeTimer);
            Fade(subtitle, ref subtitleTimer);

            satchel.text = input.SatchelHeld
                ? $"WATCH  {DayNightCycle.Format(cycle.Hour)}\n" +
                  $"SPARE LAMPS  {inventory.Count(Item.SpareLamp)}\n" +
                  $"BATTERIES  {inventory.Count(Item.Battery)}\n" +
                  $"TORCH  {Mathf.RoundToInt(flashlight.Charge * 100f)}%"
                : string.Empty;
            bearing.text = compass.IsRaised ? $"BRG {Bearing.Format(compass.Heading)}" : string.Empty;

            fadeLevel = Mathf.MoveTowards(fadeLevel, 0f, Time.deltaTime * 0.4f);
            fade.color = new Color(0f, 0f, 0f, fadeLevel);
        }

        void UpdatePrompt()
        {
            var focus = interactor.Focus;
            if (focus == null) prompt.text = string.Empty;
            else if (!focus.CanInteract) prompt.text = focus.Prompt;
            else if (interactor.HoldProgress <= 0f) prompt.text = $"[E] {focus.Prompt}";
            else
            {
                int filled = Mathf.RoundToInt(interactor.HoldProgress * ProgressCells);
                prompt.text = $"{focus.Prompt}\n[{new string('#', filled)}{new string('.', ProgressCells - filled)}]";
            }
        }

        static void Fade(Text text, ref float timer)
        {
            if (timer <= 0f) return;
            timer -= Time.deltaTime;
            var color = text.color;
            color.a = Mathf.Clamp01(timer);
            text.color = color;
        }

        void Notify(string text, float seconds = -1f)
        {
            notice.text = text;
            noticeTimer = seconds > 0f ? seconds : noticeSeconds;
        }

        void OnDispatcherSpoke(string line)
        {
            subtitle.text = "DISPATCH:  " + line;
            subtitleTimer = 4f + line.Length * 0.05f;
        }

        void OnAssignmentCompleted(Assignment _)
        {
            if (dispatcher.CallWaiting) Notify("Job done. Call dispatch from the hut.");
        }

        void OnTowerChanged(Tower tower)
        {
            if (tower.State == TowerState.Operational) Notify($"BEACON {tower.Id} RESTORED");
        }

        void OnInventoryChanged(Item item, int amount)
        {
            if (amount > 0) Notify($"+{amount} {PlayerInventory.Name(item, amount)}");
            else if (item == Item.Battery) Notify("Fresh battery in the torch");
        }

        void OnBearingTaken(BearingReading reading)
        {
            string heading = Bearing.Format(reading.Heading);
            Notify(reading.Origin != null
                ? $"Bearing {heading} from {reading.Origin.Id} drawn on the map"
                : $"Bearing {heading}. Take it from a charted tower's deck to plot it.");
        }

        void OnHourSkipped(float hour)
        {
            fadeLevel = 1f;
            Notify($"Slept until {DayNightCycle.Format(hour)}", 5f);
        }
    }
}
