using System.Globalization;
using Beacon.Interaction;
using Beacon.Navigation;
using Beacon.Player;
using Beacon.World;
using System.Linq;
using UnityEngine.InputSystem;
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
        [SerializeField] Fatigue fatigue;
        [SerializeField] Phone phone;

        [Header("Widgets")]
        [SerializeField] Graphic crosshair;
        [SerializeField] Text prompt;
        [SerializeField] Text notice;
        [SerializeField] Text subtitle;
        [SerializeField] Text satchel;
        [SerializeField] Text bearing;
        [SerializeField] Image fade;

        [SerializeField] float noticeSeconds = 4f;
        [TextArea] [SerializeField] string startHint = "M  MAP     C  COMPASS     P  PHONE     F  TORCH     TAB  SATCHEL";

        float noticeTimer;
        float subtitleTimer;
        float fadeLevel;

        void OnEnable()
        {
            Tower.AnyStateChanged += OnTowerChanged;
            HeldCompass.BearingTaken += OnBearingTaken;
            SaveGame.Saved += OnSaved;
            inventory.Changed += OnInventoryChanged;
            dispatcher.Spoke += OnDispatcherSpoke;
            dispatcher.SheetPrinted += OnSheetPrinted;
            phone.Received += OnTextsReceived;
            fatigue.StageChanged += OnStageChanged;
            fatigue.FellAsleep += OnFellAsleep;
            fatigue.WokeUp += OnWokeUp;
        }

        void OnDisable()
        {
            Tower.AnyStateChanged -= OnTowerChanged;
            HeldCompass.BearingTaken -= OnBearingTaken;
            SaveGame.Saved -= OnSaved;
            inventory.Changed -= OnInventoryChanged;
            dispatcher.Spoke -= OnDispatcherSpoke;
            dispatcher.SheetPrinted -= OnSheetPrinted;
            phone.Received -= OnTextsReceived;
            fatigue.StageChanged -= OnStageChanged;
            fatigue.FellAsleep -= OnFellAsleep;
            fatigue.WokeUp -= OnWokeUp;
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
            crosshair.enabled = !input.LookSuppressed && !input.Typing; // nothing to aim at with the map or the phone up
            UpdatePrompt();
            Fade(notice, ref noticeTimer);
            Fade(subtitle, ref subtitleTimer);

            if (Keyboard.current is { } keys && keys.escapeKey.wasPressedThisFrame && keys.shiftKey.isPressed) Application.Quit();

            satchel.text = input.SatchelHeld
                ? $"WATCH  {DayNightCycle.FormatDate(cycle.Date)}  {DayNightCycle.Format(cycle.Hour)}\n" +
                  $"{fatigue.StageName.ToUpperInvariant()}\n" +
                  $"SPARE LAMPS  {inventory.Count(Item.SpareLamp)}\n" +
                  $"BATTERIES  {inventory.Count(Item.Battery)}\n" +
                  $"TORCH  {Mathf.RoundToInt(flashlight.Charge * 100f)}%" +
                  $"\nPHONE  {(phone.On ? $"{Mathf.CeilToInt(phone.Battery * 100f)}%" : phone.Battery > 0f ? "DEAD (COLD)" : "DEAD")}" +
                  string.Concat(dispatcher.Open.Select(o => $"\nWO {o.ticket}  {o.site}  {Grid(o)}{Dispatcher.Due(o.due, cycle.Day).ToUpperInvariant()}"))
                : string.Empty;
            bearing.text = compass.IsRaised ? $"BRG {Bearing.Format(compass.Heading)}" : string.Empty;

            // Eyes close fast and open slowly.
            float dark = fatigue.Blacked ? 1f : 0f;
            fadeLevel = Mathf.MoveTowards(fadeLevel, dark, Time.deltaTime * (dark > fadeLevel ? 3f : 0.4f));
            fade.color = new Color(0f, 0f, 0f, fadeLevel);
        }

        void UpdatePrompt()
        {
            if (fatigue.IsAsleep)
            {
                prompt.text = $"{DayNightCycle.Format(cycle.Hour)}\n[E] Get up";
                return;
            }
            if (input.Typing)
            {
                prompt.text = "[Esc] Stand up";
                return;
            }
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

        static string Grid(WorkOrder order)
        {
            if (!order.printed || Tower.Find(order.site) is not { } tower) return string.Empty;
            var p = tower.transform.position;
            return $"GRID {Valley.GridRef(p.x, p.z)}  ";
        }

        void OnTextsReceived(int count) => Notify(count == 1 ? "The phone buzzes. [P]" : $"The phone buzzes, {count} times. [P]");

        void OnSheetPrinted() => Notify("The order sheet goes into the satchel.");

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

        void OnTowerChanged(Tower tower)
        {
            // Asleep, it is the save putting the valley back, not a repair.
            if (tower.State == TowerState.Operational && !fatigue.IsAsleep) Notify($"BEACON {tower.Id} RESTORED");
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

        void OnStageChanged(int stage)
        {
            string line = stage switch
            {
                1 => "Getting tired.",
                2 => "Exhausted. You need sleep.",
                3 => "Your eyes keep closing.",
                _ => null,
            };
            if (line != null) Notify(line, 5f);
        }

        void OnFellAsleep(Bed bed)
        {
            if (bed == null) Notify("You drop where you stand.", 5f);
        }

        void OnWokeUp() =>
            Notify(cycle.Date.ToString("dddd d MMMM", CultureInfo.InvariantCulture) + ", " + DayNightCycle.Format(cycle.Hour), 5f);

        void OnSaved() => Notify("Saved", 2f);
    }
}
