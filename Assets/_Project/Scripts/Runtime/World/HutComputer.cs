using System;
using System.Collections.Generic;
using System.Text;
using Beacon.Interaction;
using Beacon.Navigation;
using Beacon.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Beacon.World
{
    /// <summary>
    /// The Fyrdata FD 520 on the hut desk: FYR/OS 4.2 running Halcrest's FIELD TERMINAL 2.1, 80 x 25 amber
    /// characters drawn into the screen's texture. Hold E to sit down, Esc to stand up. A dial-up fetches the work
    /// orders, the alarm board, the forecast and mail, and keeps the phone line busy while it runs. Nothing on it is
    /// saved: after a load the machine is off and has not called the gateway yet.
    /// </summary>
    public sealed partial class HutComputer : MonoBehaviour, IInteractable
    {
        public const int Columns = 80, Rows = 25;
        const int CellWidth = MapFont.GlyphWidth + 1, CellHeight = MapFont.GlyphHeight + 2, Margin = 8;
        const int Width = Columns * CellWidth + 2 * Margin, Height = Rows * CellHeight + 2 * Margin;
        const float SitSeconds = 0.6f, ScreenFill = 0.8f;

        static readonly Color32 Ink = new(255, 168, 56, 255), Glass = new(16, 11, 6, 255);
        static readonly System.Random Hiss = new(1);

        [SerializeField] Renderer screen;
        [SerializeField] Light glow;
        [SerializeField] AudioSource speaker, fan;
        [SerializeField] DayNightCycle cycle;
        [SerializeField] Dispatcher dispatcher;

        readonly List<string> lines = new();
        readonly StringBuilder entry = new();
        readonly Queue<(float at, Action action)> script = new();
        Texture2D texture;
        Color32[] pixels;
        string prompt;
        bool masked, dirty, cursorShown;
        float scriptEnd;

        FirstPersonController player;
        PlayerInputReader input;
        Transform view;
        Vector3 restPosition, eye;
        Quaternion restRotation, look;
        bool seated;
        float sit;

        AudioClip beep, key, seek, modem, printer;

        public bool Powered { get; private set; }
        bool Busy => script.Count > 0;

        public string Prompt => seated ? null : "Use the computer";
        public bool CanInteract => true;
        public float HoldDuration => 0.5f;

        public void Interact(GameObject user)
        {
            player = user.GetComponent<FirstPersonController>();
            input = user.GetComponent<PlayerInputReader>();
            var camera = user.GetComponentInChildren<Camera>();
            view = camera.transform;
            restPosition = view.localPosition;
            restRotation = view.localRotation;
            // Close enough that the screen fills most of the view: small print needs it.
            var face = screen.transform;
            float distance = face.lossyScale.y / ScreenFill / (2f * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad));
            eye = face.position - face.forward * distance;
            look = face.rotation;

            player.enabled = false;
            input.Typing = true;
            seated = true;
            if (Keyboard.current != null) Keyboard.current.onTextInput += OnText;
            if (!Powered) Boot();
        }

        void StandUp()
        {
            seated = false;
            if (Keyboard.current != null) Keyboard.current.onTextInput -= OnText;
        }

        void Awake()
        {
            // Mipmaps: from across the room the text blurs into a glow instead of crawling as the view turns.
            texture = new Texture2D(Width, Height, TextureFormat.RGBA32, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            pixels = new Color32[Width * Height];
            screen.material.SetTexture("_BaseMap", texture);

            beep = Synth("Beep", 0.25f, t => 0.12f * Mathf.Sign(Tone(t, 880f)));
            key = Synth("Key", 0.04f, t => 0.35f * Noise() * Mathf.Exp(-t * 180f));
            seek = Synth("Seek", 0.6f, t => 0.25f * Noise() * Mathf.Exp(-(t % 0.09f) * 120f));
            modem = Synth("Modem", 13f, Modem);
            printer = Synth("Printer", 3.6f, t => t % 0.6f < 0.45f
                ? 0.16f * Mathf.Sign(Tone(t, Tone(t, 23f) > 0f ? 370f : 330f)) * (0.6f + 0.4f * Noise())
                : 0.05f * Noise()); // a line of dots, then the carriage return
            fan.clip = Synth("Fan", 2f, t => 0.04f * Noise() + 0.03f * Tone(t, 100f) + 0.015f * Tone(t, 50f));
            fan.loop = true;
            foreach (var source in new[] { speaker, fan })
            {
                source.spatialBlend = 1f;
                source.minDistance = 0.5f;
                source.maxDistance = 8f;
            }
            Render();
        }

        void OnDestroy()
        {
            if (seated) StandUp();
            if (dispatcher != null) dispatcher.LineBusy = false;
        }

        void Update()
        {
            while (script.Count > 0 && script.Peek().at <= Time.time) script.Dequeue().action();

            if (seated && input.CursorLocked && Keyboard.current is { } keys)
            {
                if (keys.escapeKey.wasPressedThisFrame) StandUp();
                else if (!Busy && (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame))
                {
                    speaker.PlayOneShot(key);
                    Enter();
                }
                else if (!Busy && keys.backspaceKey.wasPressedThisFrame && entry.Length > 0)
                {
                    speaker.PlayOneShot(key);
                    entry.Length--;
                    dirty = true;
                }
            }

            if (Powered && !Busy && mode == Mode.Menu && Minute != shownMinute) ShowMenu(); // the menu's clock
            bool blink = Powered && prompt != null && Time.time % 1f < 0.5f;
            if (blink != cursorShown)
            {
                cursorShown = blink;
                dirty = true;
            }
            if (dirty) Render();
        }

        void LateUpdate()
        {
            if (view == null) return;
            sit = Mathf.MoveTowards(sit, seated ? 1f : 0f, Time.deltaTime / SitSeconds);
            float k = Mathf.SmoothStep(0f, 1f, sit);
            var parent = view.parent;
            view.SetPositionAndRotation(Vector3.Lerp(parent.TransformPoint(restPosition), eye, k),
                Quaternion.Slerp(parent.rotation * restRotation, look, k));
            if (seated || sit > 0f) return;

            // Back on his feet. Typing ends only now, so the Esc that stood him up does not also free the cursor.
            view.localPosition = restPosition;
            view.localRotation = restRotation;
            player.enabled = true;
            input.Typing = false;
            view = null;
        }

        void OnText(char c)
        {
            if (!seated || Busy || char.IsControl(c) || !input.CursorLocked) return;
            speaker.PlayOneShot(key);
            Type(char.ToUpperInvariant(c));
            dirty = true;
        }

        /// <summary>Adds a typed character to the entry line, where the current screen takes text.</summary>
        void Append(char c)
        {
            if (prompt != null && prompt.Length + entry.Length < Columns - 1) entry.Append(c);
        }

        void PowerOn()
        {
            Powered = true;
            glow.enabled = true;
            fan.Play();
        }

        // Screen output.

        void Show(IEnumerable<string> text)
        {
            lines.Clear();
            lines.AddRange(text);
            dirty = true;
        }

        void Print(string line)
        {
            lines.Add(line);
            if (lines.Count > 200) lines.RemoveAt(0);
            dirty = true;
        }

        void Ask(Mode next, string question, bool hide = false)
        {
            mode = next;
            prompt = question;
            masked = hide;
            entry.Clear();
            dirty = true;
        }

        /// <summary>Runs an action this many seconds after the last one queued: the machine is slow, and input waits.</summary>
        void Then(float delay, Action action)
        {
            scriptEnd = Mathf.Max(scriptEnd, Time.time) + delay;
            script.Enqueue((scriptEnd, action));
            prompt = null;
            dirty = true;
        }

        void Render()
        {
            dirty = false;
            Array.Fill(pixels, Glass);
            if (Powered)
            {
                string typed = prompt == null ? null : prompt + (masked ? new string('*', entry.Length) : entry.ToString());
                int total = lines.Count + (typed != null ? 1 : 0), first = Mathf.Max(0, total - Rows);
                for (int i = first; i < total; i++)
                {
                    int row = i - first, y = Height - Margin - row * CellHeight - MapFont.GlyphHeight;
                    string text = i < lines.Count ? lines[i] : typed;
                    MapFont.Draw(pixels, Width, Height, Margin, y, text, 1, Ink);
                    if (i == lines.Count && cursorShown && text.Length < Columns)
                        for (int dy = 0; dy < MapFont.GlyphHeight; dy++)
                        for (int dx = 0; dx < MapFont.GlyphWidth; dx++)
                            pixels[(y + dy) * Width + Margin + text.Length * CellWidth + dx] = Ink;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(true);
        }

        // Sound, made on the spot like the phone's ring.

        internal static float Tone(float t, float hz) => Mathf.Sin(t * hz * 2f * Mathf.PI);
        internal static float Noise() => (float)Hiss.NextDouble() * 2f - 1f;

        internal static AudioClip Synth(string name, float seconds, Func<float, float> wave)
        {
            const int rate = 22050;
            var samples = new float[Mathf.CeilToInt(rate * seconds)];
            for (int i = 0; i < samples.Length; i++) samples[i] = wave(i / (float)rate);
            var clip = AudioClip.Create(name, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static readonly float[] DtmfLow = { 697f, 770f, 852f, 941f }, DtmfHigh = { 1209f, 1336f, 1477f };

        /// <summary>Dial tone, ten digits, one ring, the gateway's answer tone, the training screech, then data.</summary>
        static float Modem(float t)
        {
            if (t < 0.8f) return 0.08f * (Tone(t, 350f) + Tone(t, 440f));
            if (t < 2.8f)
            {
                int digit = (int)((t - 0.8f) / 0.2f);
                return (t - 0.8f) % 0.2f < 0.12f ? 0.08f * (Tone(t, DtmfLow[digit * 7 % 4]) + Tone(t, DtmfHigh[digit * 5 % 3])) : 0f;
            }
            if (t < 4.8f) return t < 3.8f ? 0.07f * (Tone(t, 440f) + Tone(t, 480f)) : 0f;
            if (t < 6.8f) return 0.12f * Tone(t, 2100f) * ((int)((t - 4.8f) / 0.45f) % 2 == 0 ? 1f : -1f);
            if (t < 9.8f) return 0.1f * Tone(t, t * 7f % 1f < 0.5f ? 1200f : 2400f) + 0.07f * Noise();
            return 0.05f * Noise() * Mathf.Clamp01((13f - t) * 2f);
        }
    }
}
