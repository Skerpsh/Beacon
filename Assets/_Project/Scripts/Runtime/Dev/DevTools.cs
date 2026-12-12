using System.Collections.Generic;
using System.IO;
using Beacon.Player;
using Beacon.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Beacon.Dev
{
    /// <summary>
    /// Development shortcuts for checking the valley quickly. Only active in the editor and development builds.
    /// F1 help, F2 fly (noclip), F3 day/night, F4 next day, F5 new game, F6 more tired, 1-9 jump to places,
    /// 0 next tower deck. A status line shows FPS, the date and time, fatigue and the map cell you are in.
    /// </summary>
    public sealed class DevTools : MonoBehaviour
    {
        [SerializeField] FirstPersonController controller;
        [SerializeField] DayNightCycle cycle;

        static readonly (string name, Vector2 position)[] Places =
        {
            ("Hut yard", new Vector2(-2f, 22f)),
            ("Bridge over Rödån", Valley.Bridge - Valley.BridgeAxis * 40f),
            ("Lillsela", Valley.VillageRoad.At(Valley.VillageRoad.Length - 45f).point),
            ("Stormyren", new Vector2(-300f, -600f)),
            ("Mörkvattnet shore", DryShore(150f)),
            ("Gråberget, north", new Vector2(-200f, 820f)),
            ("Gråberget, west", new Vector2(-820f, 100f)),
            ("T-??", Valley.UnlistedSite + new Vector2(12f, -12f)),
            ("Road out (far bank)", Valley.MainRoad.At(RoadOut()).point),
        };

        /// <summary>A few metres inland from the lake, walking south down a line of longitude.</summary>
        static Vector2 DryShore(float x)
        {
            float z = -500f;
            while (z > -950f && Valley.WaterDepth(x, z - 1f) < -0.3f) z -= 1f;
            return new Vector2(x, z + 6f);
        }

        static float RoadOut()
        {
            var road = Valley.MainRoad;
            float best = 0f, nearest = float.MaxValue;
            for (int i = 0; i < road.Points.Length; i++)
            {
                float d = (road.Points[i] - Valley.Bridge).sqrMagnitude;
                if (d < nearest) { nearest = d; best = road.Distances[i]; }
            }
            return best + 80f;
        }

        static readonly Key[] PlaceKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };

        Fatigue fatigue;
        bool help = true;
        int towerIndex = -1;
        string lastJump = "";
        float fps;

        void Awake()
        {
            if (!Debug.isDebugBuild) enabled = false;
            fatigue = controller.GetComponent<Fatigue>();
        }

        void Update()
        {
            fps = Mathf.Lerp(fps, 1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f), 0.05f);
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.f1Key.wasPressedThisFrame) help = !help;
            if (keyboard.f2Key.wasPressedThisFrame) controller.Noclip = !controller.Noclip;
            bool shift = keyboard.shiftKey.isPressed;
            if (keyboard.f3Key.wasPressedThisFrame) cycle.SetHour(cycle.IsNight ? 12f : 0f);
            if (keyboard.f4Key.wasPressedThisFrame) cycle.SetTime(cycle.Day + (shift ? 7 : 1), cycle.Hour);
            if (keyboard.f5Key.wasPressedThisFrame)
            {
                File.Delete(SaveGame.FilePath);
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
            if (keyboard.f6Key.wasPressedThisFrame) fatigue.Level = shift ? 0f : fatigue.Level + 0.25f;

            for (int i = 0; i < PlaceKeys.Length; i++)
                if (keyboard[PlaceKeys[i]].wasPressedThisFrame)
                {
                    var p = Places[i].position;
                    controller.Teleport(new Vector3(p.x, Valley.SurfaceHeight(p.x, p.y) + 0.3f, p.y));
                    lastJump = Places[i].name;
                }

            if (keyboard.digit0Key.wasPressedThisFrame) NextDeck();
        }

        void NextDeck()
        {
            var towers = new List<Tower>();
            foreach (var tower in Tower.All)
                if (tower.Climbable)
                    towers.Add(tower);
            if (towers.Count == 0) return;
            towers.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            towerIndex = (towerIndex + 1) % towers.Count;
            var target = towers[towerIndex];
            // A corner of the deck, clear of the mast in the middle.
            var corner = target.transform.TransformPoint(new Vector3(1.4f, 0f, -1.2f));
            controller.Teleport(new Vector3(corner.x, target.DeckY + 0.1f, corner.z));
            lastJump = $"{target.Id} deck";
        }

        void OnGUI()
        {
            var position = controller.transform.position;
            int column = Mathf.FloorToInt((position.x + Valley.Half) / 200f);
            int row = Mathf.FloorToInt((Valley.Half - position.z) / 200f) + 1;
            string cell = column is >= 0 and < 10 && row is >= 1 and <= 10 ? $"{(char)('A' + column)}{row}" : "off map";
            string status = $"DEV {Application.version}  {fps:0} fps  {DayNightCycle.FormatDate(cycle.Date)} {DayNightCycle.Format(cycle.Hour)}" +
                            $"  fatigue {fatigue.Level * 100f:0}%  {cell}  ({position.x:0}, {position.z:0})" +
                            (controller.Noclip ? "  FLYING" : "") + (lastJump.Length > 0 ? $"  last jump: {lastJump}" : "");

            var style = new GUIStyle(GUI.skin.label) { fontSize = 14 };
            style.normal.textColor = Color.white;
            GUI.Label(new Rect(10, 6, 900, 24), status, style);
            if (!help) return;

            var lines = new List<string>
            {
                "F1  hide this help",
                "F2  fly / noclip (look to climb, Shift = 4x faster)",
                "F3  day / night",
                "F4  next day (Shift: a week)",
                "F5  new game (deletes the save)",
                "F6  more tired (Shift: rested)",
                "0   next tower deck",
            };
            for (int i = 0; i < Places.Length; i++) lines.Add($"{i + 1}   {Places[i].name}");
            GUI.Label(new Rect(10, 28, 500, 20 * lines.Count + 10), string.Join("\n", lines), style);
        }
    }
}
