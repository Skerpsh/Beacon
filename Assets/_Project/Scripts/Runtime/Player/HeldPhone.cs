using System;
using System.Collections.Generic;
using System.Linq;
using Beacon.Navigation;
using Beacon.World;
using UnityEngine;

namespace Beacon.Player
{
    /// <summary>
    /// The phone held up in front of the face, running AerieOS 7. P takes it out and puts it away. While it is up
    /// the mouse moves a pointer over the screen: the left button taps, dragging scrolls (and swipes the lock screen
    /// open), the wheel scrolls or zooms, the right button is Back. It always wakes on the lock screen.
    /// </summary>
    public sealed partial class HeldPhone : MonoBehaviour
    {
        const int W = 144, H = 256, StatusH = 10, HeaderBottom = 28, NavTop = 240;

        enum Page { Lock, Home, Recents, Threads, Thread, Weather, Photos, Viewer, Camera, Maps, Settings }

        static readonly (string name, Page page)[] Apps =
        {
            ("MESSAGES", Page.Threads), ("WEATHER", Page.Weather), ("PHOTOS", Page.Photos),
            ("CAMERA", Page.Camera), ("MAPS", Page.Maps), ("SETTINGS", Page.Settings),
        };

        [SerializeField] PlayerInputReader input;
        [SerializeField] Phone phone;
        [SerializeField] DayNightCycle cycle;
        [SerializeField] Transform body;
        [SerializeField] Renderer screen;
        [Tooltip("The camera on the phone's back, enabled only while the camera app is open.")]
        [SerializeField] Camera lens;
        [Tooltip("The player's eye, whose fog colour the lens copies.")]
        [SerializeField] Camera eye;
        [SerializeField] HeldMap map;
        [SerializeField] HeldCompass compass;
        [Header("Pose")]
        [SerializeField] Vector3 raisedPosition = new(0f, -0.01f, 0.165f);
        [SerializeField] Vector3 loweredPosition = new(0.06f, -0.45f, 0.2f);
        [SerializeField] Vector3 loweredEuler = new(60f, 0f, 0f);
        [SerializeField] float raiseSpeed = 4f;
        [Tooltip("Screen pixels per unit of mouse movement.")]
        [SerializeField] float cursorSpeed = 0.09f;
        [Tooltip("Degrees the phone turns (yaw, pitch) as the pointer goes from one edge to the other, bringing that part of the screen towards the eye. Level with the pointer in the middle.")]
        [SerializeField] Vector2 followDegrees = new(12f, 10f);

        Texture2D texture;
        PhoneCanvas canvas;
        Page page;
        float raise, scroll, flash;
        Vector2 tilt;
        string thread;
        readonly List<Page> recent = new();
        readonly List<(RectInt rect, Action action)> hits = new();
        Vector2 cursor, pressAt, lastDrag;
        bool pressing, dragging;
        Dialog dialog;
        string toast;
        float toastTime;
        Color32 statusBack;

        RenderTexture lensTarget;
        Texture2D lensRead;
        readonly Color32[] viewfinder = new Color32[Phone.Photo.Width * Phone.Photo.Height];
        AudioClip shutter;
        float gpsSearch;
        Vector3? fix;
        float fixHour;

        sealed class Dialog
        {
            public string Title, Text, Confirm;
            public Action Action;
        }

        public bool IsRaised { get; private set; }
        public void Lower() => IsRaised = false;

        /// <summary>A GPS fix needs the open sky of a tower deck and a few seconds to find the satellites.</summary>
        bool HasFix => phone.OnDeck && gpsSearch >= 4f;

        void Awake()
        {
            texture = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, // PixelScreen keeps the texels sharp
                wrapMode = TextureWrapMode.Clamp };
            canvas = new PhoneCanvas(W, H);
            screen.material.SetTexture("_BaseMap", texture);
            body.gameObject.SetActive(false);
            lensTarget = new RenderTexture(Phone.Photo.Width, Phone.Photo.Height, 24) { name = "PhoneLens", filterMode = FilterMode.Point };
            lensRead = new Texture2D(Phone.Photo.Width, Phone.Photo.Height, TextureFormat.RGBA32, false);
            lens.targetTexture = lensTarget;
            lens.aspect = Phone.Photo.Width / (float)Phone.Photo.Height;
            lens.enabled = false;
            shutter = HutComputer.Synth("Shutter", 0.16f, t => (t < 0.03f || t is > 0.09f and < 0.12f ? 0.35f : 0f) * HutComputer.Noise());
        }

        void OnDestroy()
        {
            if (lensTarget != null) lensTarget.Release();
        }

        void Update()
        {
            if (input.PhonePressed)
            {
                IsRaised = !IsRaised;
                if (IsRaised)
                {
                    map.Lower();
                    compass.Lower();
                    Go(Page.Lock);
                    cursor = new Vector2(W / 2f, H / 2f);
                    pressing = false;
                }
            }
            if (input.Blocked || input.Typing) IsRaised = false;
            phone.ScreenOn = IsRaised && phone.On;

            gpsSearch = phone.OnDeck ? gpsSearch + Time.deltaTime : 0f;
            if (HasFix)
            {
                fix = phone.transform.position;
                fixHour = cycle.Hour;
            }

            raise = Mathf.MoveTowards(raise, IsRaised ? 1f : 0f, raiseSpeed * Time.deltaTime);
            body.gameObject.SetActive(raise > 0.001f);
            lens.enabled = IsRaised && phone.On && page == Page.Camera;
            if (raise <= 0.001f) return;
            float eased = Mathf.SmoothStep(0f, 1f, raise);
            body.localPosition = Vector3.Lerp(loweredPosition, raisedPosition, eased);
            var follow = IsRaised ? new Vector2((cursor.x / W - 0.5f) * followDegrees.x, (cursor.y / H - 0.5f) * followDegrees.y) : Vector2.zero;
            tilt = Vector2.Lerp(tilt, follow, 1f - Mathf.Exp(-8f * Time.deltaTime));
            body.localRotation = Quaternion.Slerp(Quaternion.Euler(loweredEuler), Quaternion.Euler(tilt.y, tilt.x, 0f), eased);

            if (lens.enabled) ReadLens();
            if (IsRaised && phone.On) Touch();
            Draw();
        }

        void ReadLens()
        {
            lens.backgroundColor = eye.backgroundColor;
            var active = RenderTexture.active;
            RenderTexture.active = lensTarget;
            lensRead.ReadPixels(new Rect(0, 0, lensTarget.width, lensTarget.height), 0, 0, false);
            RenderTexture.active = active;
            lensRead.GetPixelData<Color32>(0).CopyTo(viewfinder);
        }

        // ------------------------------------------------------------------ touch

        void Touch()
        {
            var delta = input.PointerDelta * cursorSpeed;
            cursor = new Vector2(Mathf.Clamp(cursor.x + delta.x, 0f, W - 1), Mathf.Clamp(cursor.y - delta.y, 0f, H - 1));
            float wheel = input.Zoom;
            if (Mathf.Abs(wheel) > 0.01f) Wheel(wheel > 0f ? 1 : -1);
            if (input.SecondaryPressed) Back();

            if (input.PrimaryPressed)
            {
                pressing = true;
                dragging = false;
                pressAt = lastDrag = cursor;
            }
            if (!pressing) return;
            if (input.PrimaryHeld)
            {
                if (!dragging && (cursor - pressAt).sqrMagnitude > 16f) dragging = true;
                if (dragging) Drag(cursor - lastDrag);
                lastDrag = cursor;
                return;
            }
            pressing = false;
            if (dragging) Swiped(cursor - pressAt);
            else Tap(cursor);
        }

        /// <summary>The topmost button under the point, as the last frame drew them.</summary>
        void Tap(Vector2 point)
        {
            var at = Vector2Int.FloorToInt(point);
            for (int i = hits.Count - 1; i >= 0; i--)
            {
                if (!hits[i].rect.Contains(at)) continue;
                hits[i].action?.Invoke();
                return;
            }
        }

        void Drag(Vector2 delta)
        {
            switch (page)
            {
                case Page.Maps:
                    mapCenter -= delta / mapZoom;
                    mapCenter = new Vector2(Mathf.Clamp(mapCenter.x, -60f, PhoneMap.Width + 60f), Mathf.Clamp(mapCenter.y, -60f, PhoneMap.Height + 60f));
                    break;
                case Page.Lock or Page.Viewer or Page.Camera or Page.Home:
                    break;
                default:
                    scroll -= delta.y;
                    break;
            }
        }

        void Swiped(Vector2 total)
        {
            if (page == Page.Lock && total.y < -30f) Go(Page.Home);
            else if (page == Page.Viewer && Mathf.Abs(total.x) > 20f) StepPhoto(total.x < 0f ? 1 : -1);
        }

        void Wheel(int up)
        {
            switch (page)
            {
                case Page.Maps: mapZoom = Mathf.Clamp(up > 0 ? mapZoom * 2 : mapZoom / 2, 1, 4); break;
                case Page.Viewer: StepPhoto(-up); break;
                default: scroll -= up * 14f; break;
            }
        }

        void Back()
        {
            if (dialog != null)
            {
                dialog = null;
                return;
            }
            switch (page)
            {
                case Page.Lock or Page.Home: break;
                case Page.Thread: Go(Page.Threads); break;
                case Page.Viewer: Go(viewerFrom); break;
                default: Go(Page.Home); break;
            }
        }

        void Go(Page next)
        {
            page = next;
            scroll = 0f;
            dialog = null;
            var app = next == Page.Thread ? Page.Threads : next == Page.Viewer ? Page.Photos : next;
            if (!Apps.Any(a => a.page == app)) return;
            recent.Remove(app);
            recent.Insert(0, app);
            if (recent.Count > 4) recent.RemoveAt(4);
        }

        void Ask(string title, string text, string confirm, Action action) =>
            dialog = new Dialog { Title = title, Text = text, Confirm = confirm, Action = action };

        void Toast(string text)
        {
            toast = text;
            toastTime = Time.time;
        }

        /// <summary>Registers a tappable rectangle and shows it pressed while the button is down on it. A null action just blocks taps.</summary>
        void Button(int x, int y, int w, int h, Action action)
        {
            var rect = new RectInt(x, y, w, h);
            hits.Add((rect, action));
            if (action != null && pressing && !dragging && rect.Contains(Vector2Int.FloorToInt(cursor)))
                canvas.Rect(x, y, w, h, Pressed);
        }

        /// <summary>Clamps the scroll to the content and returns it in whole pixels.</summary>
        int Scroll(int content, int top = HeaderBottom, int bottom = NavTop)
        {
            scroll = Mathf.Clamp(scroll, 0f, Mathf.Max(0, content - (bottom - top)));
            return Mathf.RoundToInt(scroll);
        }

        // ------------------------------------------------------------------ frame

        void Draw()
        {
            hits.Clear();
            statusBack = new Color32(0, 0, 0, 90);
            if (!phone.On)
            {
                canvas.Clear(Black);
                DeadBattery();
            }
            else
            {
                switch (page)
                {
                    case Page.Lock: LockScreen(); break;
                    case Page.Home: HomeScreen(); break;
                    case Page.Recents: RecentsPage(); break;
                    case Page.Threads: ThreadList(); break;
                    case Page.Thread: Conversation(); break;
                    case Page.Weather: WeatherApp(); break;
                    case Page.Photos: PhotosApp(); break;
                    case Page.Viewer: Viewer(); break;
                    case Page.Camera: CameraApp(); break;
                    case Page.Maps: MapsApp(); break;
                    case Page.Settings: SettingsApp(); break;
                }
                StatusBar();
                if (page != Page.Lock) NavBar();
                if (dialog != null) DrawDialog();
                if (toast != null && Time.time - toastTime < 2.5f)
                {
                    int w = MapFont.Width(toast, 1) + 12;
                    canvas.RoundRect((W - w) / 2, NavTop - 26, w, 15, 6, new Color32(50, 50, 50, 235));
                    canvas.TextCentered(W / 2, NavTop - 22, toast, White);
                }
                if (flash > 0f)
                {
                    canvas.Rect(0, 0, W, H, new Color32(255, 255, 255, (byte)(Mathf.Clamp01(flash / 0.15f) * 255)));
                    flash -= Time.deltaTime;
                }
            }
            foreach (var (x0, y0, x1, y1) in Crack) canvas.Line(x0, y0, x1, y1, new Color32(255, 255, 255, 120));
            if (IsRaised && phone.On) Pointer();
            texture.SetPixels32(canvas.Pixels);
            texture.Apply(false);
        }

        /// <summary>The glass broke in the top corner the first winter; the lines are on the glass, over everything.</summary>
        static readonly (int, int, int, int)[] Crack =
        {
            (143, 0, 131, 9), (131, 9, 118, 12), (118, 12, 108, 11), (131, 9, 128, 22), (128, 22, 133, 34), (131, 9, 140, 17), (140, 17, 143, 19), (128, 22, 121, 27),
        };

        /// <summary>Where the thumb is: a small dot, ringed so it shows on white and on black, wider while pressing.</summary>
        void Pointer()
        {
            int x = Mathf.FloorToInt(cursor.x), y = Mathf.FloorToInt(cursor.y);
            if (pressing) canvas.Disc(x, y, 5, new Color32(128, 128, 128, 90));
            canvas.Disc(x, y, 2, new Color32(0, 0, 0, 150));
            canvas.Disc(x, y, 1, White);
        }

        void StatusBar()
        {
            canvas.Rect(0, 0, W, StatusH, statusBack);
            string network = phone.FlightMode ? "FLIGHT MODE" : phone.Signal == 0 ? "NO SERVICE" : phone.Roaming ? "TELENOR NO" : "TELIA";
            canvas.Text(2, 2, network, White);
            string time = DayNightCycle.Format(cycle.Hour);
            canvas.TextRight(W - 2, 2, time, White);
            int bx = W - 2 - MapFont.Width(time, 1) - 15;
            canvas.Rect(bx, 2, 11, 1, White);
            canvas.Rect(bx, 8, 11, 1, White);
            canvas.Rect(bx, 2, 1, 7, White);
            canvas.Rect(bx + 10, 2, 1, 7, White);
            canvas.Rect(bx + 11, 4, 1, 3, White);
            canvas.Rect(bx + 1, 3, Mathf.CeilToInt(phone.Battery * 9f), 5, phone.Battery < 0.2f ? Red : White);
            int sx = bx - 14;
            for (int i = 0; i < 3; i++)
                canvas.Rect(sx + i * 3, 8 - (i + 1) * 2, 2, (i + 1) * 2, i < phone.Signal ? White : new Color32(255, 255, 255, 70));
            if (phone.Signal > 0) canvas.Text(sx - 7, 2, phone.Roaming ? "R" : "E", White);
        }

        void NavBar()
        {
            canvas.Rect(0, NavTop, W, H - NavTop, Black);
            var grey = new Color32(200, 200, 200, 255);
            for (int i = 0; i <= 6; i++) canvas.Rect(21 + i, 248 - i * 2 / 3, 1, 1 + i * 4 / 3, grey);
            canvas.Ring(72, 248, 4, grey);
            canvas.Rect(116, 244, 8, 1, grey);
            canvas.Rect(116, 251, 8, 1, grey);
            canvas.Rect(116, 244, 1, 8, grey);
            canvas.Rect(123, 244, 1, 8, grey);
            Button(0, NavTop, 48, H - NavTop, Back);
            Button(48, NavTop, 48, H - NavTop, () => Go(Page.Home));
            Button(96, NavTop, 48, H - NavTop, () => Go(Page.Recents));
        }

        void DrawDialog()
        {
            canvas.Rect(0, 0, W, H, new Color32(0, 0, 0, 130));
            Button(0, 0, W, H, null);
            var lines = HutComputer.Wrap(dialog.Text, 18).ToList();
            int h = 40 + lines.Count * 9, y = (H - h) / 2;
            canvas.RoundRect(12, y, W - 24, h, 4, White);
            canvas.Text(20, y + 8, dialog.Title, Ink);
            for (int i = 0; i < lines.Count; i++) canvas.Text(20, y + 21 + i * 9, lines[i], Grey);
            int by = y + h - 13, confirmW = MapFont.Width(dialog.Confirm, 1), cancelX = W - 20 - confirmW - 14 - MapFont.Width("CANCEL", 1);
            canvas.TextRight(W - 20, by, dialog.Confirm, Teal);
            canvas.Text(cancelX, by, "CANCEL", Teal);
            var confirmed = dialog.Action;
            Button(W - 24 - confirmW, by - 4, confirmW + 8, 15, () =>
            {
                dialog = null;
                confirmed();
            });
            Button(cancelX - 4, by - 4, MapFont.Width("CANCEL", 1) + 8, 15, () => dialog = null);
        }

        void DeadBattery()
        {
            int x = W / 2 - 15, y = H / 2 - 7;
            canvas.Rect(x, y, 30, 14, Grey);
            canvas.Rect(x + 1, y + 1, 28, 12, Black);
            canvas.Rect(x + 30, y + 4, 2, 6, Grey);
            canvas.Rect(x + 2, y + 2, 2, 10, Red);
        }

        static string Shorten(string text, int width) => text.Length <= width ? text : text.Substring(0, width - 2) + "..";
    }
}
