using System;
using System.Linq;
using Beacon.Interaction;
using Beacon.Navigation;
using Beacon.Player;
using UnityEngine;

namespace Beacon.World
{
    /// <summary>The charging cradle stays on the desk; the receiver and its inbox travel with Oskar.</summary>
    public sealed partial class WorkPda : MonoBehaviour, IInteractable
    {
        [Serializable]
        public sealed class Saved
        {
            public bool carried, unread, initialized, announcePending;
            public float battery = 1f;
            public int bulletinDay = -1;
        }

        [SerializeField] Dispatcher dispatcher;
        [SerializeField] DayNightCycle cycle;
        [SerializeField] GameObject receiver;
        [SerializeField] AudioClip startupVoice, voice, unknownVoice;
        [SerializeField] Transform hands;
        [SerializeField] Renderer lcd;
        public bool IsRaised => raised;

        public Saved State { get; private set; } = new();
        public string Prompt => State.carried ? "Dock work PDA to charge" : $"Take work PDA ({Percent}%) [J: screen]";
        public bool CanInteract => true;
        public float HoldDuration => 0f;
        int Percent => Mathf.CeilToInt(State.battery * 100f);
        PlayerInputReader input;
        HeldPhone phone;
        HeldCompass compass;
        HeldMap map;
        AudioSource speaker;
        AudioClip beep;
        bool raised;
        Vector3 dockPosition;
        Quaternion dockRotation;
        Transform[] parts;
        float raise;
        Vector2 tilt;

        void Start()
        {
            input = FindAnyObjectByType<PlayerInputReader>();
            phone = FindAnyObjectByType<HeldPhone>();
            map = FindAnyObjectByType<HeldMap>();
            compass = FindAnyObjectByType<HeldCompass>();
            speaker = GetComponent<AudioSource>();
            dockPosition = receiver.transform.localPosition;
            dockRotation = receiver.transform.localRotation;
            parts = receiver.GetComponentsInChildren<Transform>();
            InitScreen();
            beep = HutComputer.Synth("PDA alert", 0.16f, t => 0.18f * Mathf.Sin(2 * Mathf.PI * 1200 * t) * Mathf.Exp(-18 * t));
            Restore(State);
        }

        public void Restore(Saved saved)
        {
            State = saved ?? new Saved();
            State.battery = Mathf.Clamp01(State.battery);
            raised = false;
            raise = 0;
            if (parts == null) return;
            receiver.transform.SetParent(State.carried ? hands : transform, false);
            foreach (var part in parts) part.gameObject.layer = State.carried ? hands.gameObject.layer : gameObject.layer;
            receiver.transform.SetLocalPositionAndRotation(dockPosition, dockRotation);
            receiver.SetActive(!State.carried);
            DrawScreen();
        }

        public void Interact(GameObject user)
        {
            State.carried = !State.carried;
            speaker.spatialBlend = State.carried ? 0f : 1f;
            Restore(State);
            if (State.carried) Show();
        }

        void Show()
        {
            map.Lower(); compass.Lower(); phone.Lower();
            raised = true;
            details = false;
            scroll = 0;
            cursor = new Vector2(W / 2, H / 2);
            tilt = Vector2.zero;
        }

        void ReadNotice()
        {
            if (State.battery <= 0f || speaker.isPlaying) return;
            speaker.spatialBlend = State.carried ? 0f : 1f;
            if (raised && !State.initialized)
            {
                State.initialized = true;
                speaker.clip = startupVoice;
                speaker.Play();
                return;
            }
            if (!State.announcePending) return;
            State.announcePending = false;
            speaker.clip = State.bulletinDay == 4 ? unknownVoice : voice;
            speaker.Play();
        }

        void Update()
        {
            float hours = cycle.HoursPerSecond * Time.deltaTime;
            State.battery = BatteryAfter(State.battery, hours, State.carried, raised);
            int day = State.battery > 0f ? dispatcher.TakeDelivery() : -1;
            if (day >= 0)
            {
                State.bulletinDay = day;
                State.unread = true;
                State.announcePending = true;
                if (!raised && !speaker.isPlaying)
                {
                    speaker.spatialBlend = State.carried ? 0f : 1f;
                    speaker.PlayOneShot(beep);
                }
            }
            if (raised && (input.PdaPressed || input.Blocked || input.Typing || input.PhonePressed || input.MapPressed || input.CompassPressed))
            {
                raised = false;
            }
            else if (State.carried && input.PdaPressed) Show();
            ReadNotice();
            if (raised && State.battery > 0f) { State.unread = false; Navigate(); }
            if (State.carried) Pose();
            if (receiver.activeSelf && (raised || Time.unscaledTime >= nextDraw)) DrawScreen();
        }

        void Pose()
        {
            raise = Mathf.MoveTowards(raise, raised ? 1 : 0, Time.deltaTime * 4);
            float eased = Mathf.SmoothStep(0, 1, raise);
            receiver.SetActive(raise > 0);
            receiver.transform.localPosition = Vector3.Lerp(new Vector3(.09f,-.43f,.25f), new Vector3(0f,-.01f,.206f), eased);
            var target = raised ? new Vector2((cursor.x / W - .5f) * 12f, (cursor.y / H - .5f) * 10f) : Vector2.zero;
            tilt = Vector2.Lerp(tilt, target, 1f - Mathf.Exp(-8f * Time.deltaTime));
            receiver.transform.localRotation = Quaternion.Slerp(Quaternion.Euler(58,0,-10), Quaternion.Euler(tilt.y, tilt.x, 0f), eased);
        }

        public static float BatteryAfter(float charge, float gameHours, bool carried, bool screenOn)
        {
            float rate = carried ? (screenOn ? -0.08f : -0.02f) : 0.25f;
            return Mathf.Clamp01(charge + Mathf.Max(0f, gameHours) * rate);
        }
    }
}
