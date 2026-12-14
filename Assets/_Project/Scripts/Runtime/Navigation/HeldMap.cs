using Beacon.Player;
using Beacon.Rendering;
using Beacon.World;
using UnityEngine;

namespace Beacon.Navigation
{
    /// <summary>
    /// The paper map held up in front of the face. While it is up the mouse moves a pencil over the sheet:
    /// left button draws, right button marks a cross, Z undoes, the wheel brings the sheet closer
    /// (and slides it so the spot under the pencil stays in view).
    /// There is no "you are here": the sheet only shows what was printed and what you wrote.
    /// </summary>
    public sealed class HeldMap : MonoBehaviour
    {
        [SerializeField] PlayerInputReader input;
        [SerializeField] PaperMap paper;
        [SerializeField] Transform sheet;
        [SerializeField] Transform pencilTip;
        [SerializeField] RetroCamera retroCamera;
        [SerializeField] Flashlight flashlight;
        [SerializeField] DayNightCycle cycle;
        [SerializeField] HeldCompass compass;
        [SerializeField] HeldPhone phone;
        [SerializeField] WorkPda pda;

        [Header("Pose")]
        [SerializeField] Vector3 raisedPosition = new(0f, 0.005f, 0.34f); // tilted, the lower edge comes closer: keep it on screen
        [SerializeField] Vector3 raisedEuler = new(8f, 0f, 0f);
        [SerializeField] Vector3 loweredPosition = new(0f, -0.5f, 0.25f);
        [SerializeField] Vector3 loweredEuler = new(70f, 0f, 0f);
        [Tooltip("Nearest and farthest the sheet can be held, in metres from the eye.")]
        [SerializeField] Vector2 zoomRange = new(0.14f, 0.34f);
        [Tooltip("Metres per notch of the wheel (the Input System reports about 1 per notch).")]
        [SerializeField] float zoomStep = 0.025f;
        [SerializeField] float raiseSpeed = 4f;

        [Header("Pencil")]
        [SerializeField] float pencilSensitivity = 0.0006f;

        float raise;
        float distance;
        Vector2 cursor = new(0.5f, 0.5f);
        Fatigue fatigue;

        public bool IsRaised { get; private set; }

        void Awake()
        {
            distance = raisedPosition.z;
            sheet.gameObject.SetActive(false);
            fatigue = GetComponentInParent<Fatigue>();
        }

        public void Lower() => IsRaised = false;

        void Update()
        {
            if (input.MapPressed)
            {
                IsRaised = !IsRaised;
                if (IsRaised)
                {
                    compass.Lower();
                    phone.Lower();
                }
            }

            input.LookSuppressed = IsRaised || phone.IsRaised || pda.IsRaised;
            retroCamera.Focus = IsRaised || input.Typing; // small print: the map, the computer's screen
            retroCamera.Native = phone.IsRaised || pda.IsRaised;
            raise = Mathf.MoveTowards(raise, IsRaised ? 1f : 0f, raiseSpeed * Time.deltaTime);
            float eased = Mathf.SmoothStep(0f, 1f, raise);
            sheet.gameObject.SetActive(raise > 0.001f);
            if (raise <= 0.001f) return;

            distance = Mathf.Clamp(distance - input.Zoom * zoomStep, zoomRange.x, zoomRange.y);
            // Held close, the sheet is wider than the view: slide it so the pencil's spot stays near the middle.
            float close = Mathf.InverseLerp(zoomRange.y, zoomRange.x, distance);
            var pan = (new Vector2(0.5f, 0.5f) - cursor) * (sheet.localScale.x * close);
            var raised = new Vector3(raisedPosition.x + pan.x, raisedPosition.y + pan.y, distance);
            sheet.localPosition = Vector3.Lerp(loweredPosition, raised, eased);
            sheet.localRotation = Quaternion.Slerp(Quaternion.Euler(loweredEuler), Quaternion.Euler(raisedEuler), eased);
            paper.SetBrightness(flashlight.IsOn ? PaperMap.LitBrightness : Mathf.Lerp(0.06f, PaperMap.LitBrightness, cycle.Daylight));

            pencilTip.gameObject.SetActive(IsRaised);
            if (!IsRaised) return;

            cursor += input.PointerDelta * pencilSensitivity;
            cursor = new Vector2(Mathf.Clamp01(cursor.x), Mathf.Clamp01(cursor.y));
            // Tired hands: the tip wanders off the spot the mouse holds.
            float tremor = fatigue != null ? fatigue.Tremor * 0.006f : 0f;
            var tip = cursor + tremor * new Vector2(Mathf.PerlinNoise(Time.time * 4f, 0.1f) * 2f - 1f, Mathf.PerlinNoise(0.7f, Time.time * 4f) * 2f - 1f);
            pencilTip.localPosition = new Vector3(tip.x - 0.5f, tip.y - 0.5f, -0.004f);

            if (input.PrimaryPressed) paper.BeginStroke(tip);
            else if (input.PrimaryHeld) paper.ExtendStroke(tip);
            if (input.SecondaryPressed) paper.Cross(tip);
            if (input.UndoPressed) paper.Undo();
        }
    }
}
