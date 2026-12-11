using Beacon.Player;
using Beacon.Rendering;
using Beacon.World;
using UnityEngine;

namespace Beacon.Navigation
{
    /// <summary>
    /// The paper map held up in front of the face. While it is up the mouse moves a pencil over the sheet:
    /// left button draws, right button marks a cross, Z undoes, the wheel brings the sheet closer.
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

        [Header("Pose")]
        [SerializeField] Vector3 raisedPosition = new(0f, -0.015f, 0.34f);
        [SerializeField] Vector3 raisedEuler = new(8f, 0f, 0f);
        [SerializeField] Vector3 loweredPosition = new(0f, -0.5f, 0.25f);
        [SerializeField] Vector3 loweredEuler = new(70f, 0f, 0f);
        [SerializeField] Vector2 zoomRange = new(0.2f, 0.42f);
        [SerializeField] float raiseSpeed = 4f;

        [Header("Pencil")]
        [SerializeField] float pencilSensitivity = 0.0006f;

        float raise;
        float distance;
        Vector2 cursor = new(0.5f, 0.5f);

        public bool IsRaised { get; private set; }

        void Awake()
        {
            distance = raisedPosition.z;
            sheet.gameObject.SetActive(false);
        }

        public void Lower() => IsRaised = false;

        void Update()
        {
            if (input.MapPressed)
            {
                IsRaised = !IsRaised;
                if (IsRaised) compass.Lower();
            }

            input.LookSuppressed = IsRaised;
            retroCamera.Focus = IsRaised;
            raise = Mathf.MoveTowards(raise, IsRaised ? 1f : 0f, raiseSpeed * Time.deltaTime);
            float eased = Mathf.SmoothStep(0f, 1f, raise);
            sheet.gameObject.SetActive(raise > 0.001f);
            if (raise <= 0.001f) return;

            distance = Mathf.Clamp(distance - input.Zoom * 0.0004f, zoomRange.x, zoomRange.y);
            var raised = new Vector3(raisedPosition.x, raisedPosition.y, distance);
            sheet.localPosition = Vector3.Lerp(loweredPosition, raised, eased);
            sheet.localRotation = Quaternion.Slerp(Quaternion.Euler(loweredEuler), Quaternion.Euler(raisedEuler), eased);
            paper.SetBrightness(flashlight.IsOn ? PaperMap.LitBrightness : Mathf.Lerp(0.06f, PaperMap.LitBrightness, cycle.Daylight));

            pencilTip.gameObject.SetActive(IsRaised);
            if (!IsRaised) return;

            cursor += input.PointerDelta * pencilSensitivity;
            cursor = new Vector2(Mathf.Clamp01(cursor.x), Mathf.Clamp01(cursor.y));
            pencilTip.localPosition = new Vector3(cursor.x - 0.5f, cursor.y - 0.5f, -0.004f);

            if (input.PrimaryPressed) paper.BeginStroke(cursor);
            else if (input.PrimaryHeld) paper.ExtendStroke(cursor);
            if (input.SecondaryPressed) paper.Cross(cursor);
            if (input.UndoPressed) paper.Undo();
        }
    }
}
