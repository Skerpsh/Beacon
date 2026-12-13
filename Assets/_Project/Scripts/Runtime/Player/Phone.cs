using System;
using System.Collections.Generic;
using System.Linq;
using Beacon.World;
using UnityEngine;

namespace Beacon.Player
{
    /// <summary>
    /// Oskar's own phone, a second-hand Kestrel K6 on AerieOS 7. The valley has no coverage except on the tower
    /// decks, where a weak EDGE cell from over the ridge gets through, and the texts that piled up arrive at once.
    /// The battery runs down, faster with the screen on and while it searches for a network; in the night cold it
    /// shuts off early, and it charges while Oskar sleeps in the hut.
    /// </summary>
    public sealed partial class Phone : MonoBehaviour
    {
        const float ColdCutoff = 0.15f, ChargePerHour = 0.25f;

        [Serializable]
        public sealed class Saved
        {
            public bool valid;
            public float battery, synced, norway = -1f;
            public bool flight;
            public string[] received = Array.Empty<string>(), read = Array.Empty<string>(), hearts = Array.Empty<string>();
            public string[] deleted = Array.Empty<string>();
            public SavedShot[] shots = Array.Empty<SavedShot>();
        }

        [Serializable]
        public sealed class SavedShot
        {
            public float time;
            public string png;
        }

        /// <summary>A picture in the gallery: one from home, or one taken in the valley. Pixels run bottom-up, as in Texture2D.</summary>
        public sealed class Photo
        {
            public const int Width = 72, Height = 96;
            public readonly string Id, Place;
            public readonly float Time;
            public readonly Color32[] Pixels;

            public Photo(string id, float time, string place, Color32[] pixels)
            {
                Id = id;
                Time = time;
                Place = place;
                Pixels = pixels;
            }
        }

        [SerializeField] DayNightCycle cycle;
        [SerializeField] AudioSource speaker;

        readonly List<Message> inbox = new();
        readonly HashSet<string> read = new(), hearts = new(), deleted = new();
        readonly List<Photo> shots = new();
        Fatigue fatigue;
        Bed bed;
        Tower west;
        AudioClip buzz;
        float synced = -100f, norway = -1f;
        int next;

        public float Battery { get; private set; } = 0.58f; // he forgot to charge it on the train
        public bool FlightMode { get; set; }
        /// <summary>Set by the hand holding it: a lit screen drains the battery.</summary>
        public bool ScreenOn { get; set; }
        /// <summary>Bars, 0 to 3. Only on and near the top of a tower.</summary>
        public int Signal { get; private set; }
        /// <summary>On the westernmost deck the phone finds a Norwegian network instead.</summary>
        public bool Roaming { get; private set; }
        /// <summary>Out on a tower deck, above the trees, the GPS can see the sky.</summary>
        public bool OnDeck { get; private set; }
        public bool On => Battery > 0f && !(Battery < ColdCutoff && Cold);
        /// <summary>Outdoors at night: the battery sags and dies early, and comes back once it is warm again.</summary>
        public bool Cold => cycle.IsNight && (bed == null || Vector3.Distance(transform.position, bed.transform.position) > 5f);
        /// <summary>Game time in hours (day × 24 + hour) of the last contact with the network, or below zero for none.</summary>
        public float Synced => synced;
        public IReadOnlyList<Message> Inbox => inbox;
        public event Action<int> Received;
        public AudioSource Speaker => speaker;

        /// <summary>Newest first. The storage is full of photos from home: each one deleted makes room for one more.</summary>
        public IEnumerable<Photo> Photos => PhonePhotos.Home.Where(p => !deleted.Contains(p.Id)).Concat(shots).OrderByDescending(p => p.Time);
        public int FreeShots => deleted.Count - shots.Count;

        float Now => cycle.Day * 24f + cycle.Hour;

        public bool IsRead(Message message) => read.Contains(message.Key);
        public bool IsHearted(Message message) => hearts.Contains(message.Key);
        public void Heart(Message message) => hearts.Add(message.Key);

        public bool TakePhoto(Color32[] pixels)
        {
            if (FreeShots <= 0 || pixels.Length != Photo.Width * Photo.Height) return false;
            shots.Add(new Photo("shot", Now, null, pixels));
            return true;
        }

        public void Delete(Photo photo)
        {
            if (!shots.Remove(photo)) deleted.Add(photo.Id);
        }

        public void MarkRead(string thread)
        {
            foreach (var message in inbox)
                if (message.Thread == thread) read.Add(message.Key);
        }

        void Awake()
        {
            fatigue = GetComponent<Fatigue>();
            bed = FindAnyObjectByType<Bed>();
            buzz = HutComputer.Synth("Buzz", 0.9f, t => t % 0.45f < 0.3f ? 0.18f * Mathf.Sign(HutComputer.Tone(t, 160f)) : 0f);
        }

        void Update()
        {
            float hours = Time.deltaTime * cycle.HoursPerSecond;
            if (fatigue.IsAsleep) Battery = Mathf.Min(1f, Battery + hours * ChargePerHour); // on the charger by the bed
            else if (On) Battery = Mathf.Max(0f, Battery - hours * Drain);

            west ??= Tower.All.Where(t => t.Listed).OrderBy(t => t.transform.position.x).FirstOrDefault();
            bool roaming = false;
            Signal = On && !FlightMode ? SignalAt(transform.position, west, out roaming) : 0;
            OnDeck = On && Tower.All.Any(t => new Vector2(transform.position.x - t.transform.position.x, transform.position.z - t.transform.position.z).sqrMagnitude <= 16f
                && transform.position.y >= t.DeckY - 0.5f);
            Roaming = roaming;
            if (Signal > 0) Sync();
        }

        /// <summary>Per game hour: standby, the screen, and the radio hunting for a network that is not there.</summary>
        float Drain => (0.012f + (ScreenOn ? 0.15f : 0f) + (Signal == 0 && !FlightMode ? 0.012f : 0f)) * (Cold ? 1.6f : 1f);

        /// <summary>Bars at a player's feet: one near the top of a ladder, more on the deck, three on the western one.</summary>
        static int SignalAt(Vector3 feet, Tower west, out bool roaming)
        {
            roaming = false;
            int best = 0;
            foreach (var tower in Tower.All)
            {
                if (!tower.Listed) continue;
                var foot = tower.transform.position;
                if (new Vector2(feet.x - foot.x, feet.z - foot.z).sqrMagnitude > 16f || feet.y < tower.DeckY - 4f) continue;
                bool onDeck = feet.y >= tower.DeckY - 0.5f;
                if (onDeck && tower == west) roaming = true;
                best = Mathf.Max(best, !onDeck ? 1 : tower == west ? 3 : tower.DeckY - foot.y >= 33f ? 2 : 1);
            }
            return best;
        }

        /// <summary>Everything sent since the last contact arrives at once, with one buzz.</summary>
        void Sync()
        {
            int before = inbox.Count;
            bool mammaHearted = hearts.Any(key => key.EndsWith("/" + Mamma));
            while (next < Messages.Count && Messages[next].Time <= Now)
            {
                var message = Messages[next++];
                if (message.Heart == 0 || message.Heart > 0 == mammaHearted) inbox.Add(message);
            }
            if (Roaming && norway < 0f)
            {
                norway = Now;
                inbox.Add(Welcome(norway));
            }
            synced = Now;
            if (inbox.Count == before) return;
            speaker.PlayOneShot(buzz);
            Received?.Invoke(inbox.Count - before);
        }

        public Saved Save() => new()
        {
            valid = true,
            battery = Battery,
            flight = FlightMode,
            synced = synced,
            norway = norway,
            received = inbox.Where(m => m.Key != WelcomeKey).Select(m => m.Key).ToArray(),
            read = read.ToArray(),
            hearts = hearts.ToArray(),
            deleted = deleted.ToArray(),
            shots = shots.Select(p => new SavedShot { time = p.Time, png = Encode(p.Pixels) }).ToArray(),
        };

        static string Encode(Color32[] pixels)
        {
            var texture = new Texture2D(Photo.Width, Photo.Height, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            string png = Convert.ToBase64String(texture.EncodeToPNG());
            DestroyImmediate(texture);
            return png;
        }

        /// <summary>Null for a picture the save file mangled.</summary>
        static Photo Decode(SavedShot shot)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (shot?.png == null || !texture.LoadImage(Convert.FromBase64String(shot.png))) return null;
                if (texture.width != Photo.Width || texture.height != Photo.Height) return null;
                return new Photo("shot", shot.time, null, texture.GetPixels32());
            }
            catch (FormatException) { return null; }
            finally { DestroyImmediate(texture); }
        }

        public void Restore(Saved saved)
        {
            if (saved is not { valid: true }) return;
            Battery = Mathf.Clamp01(saved.battery);
            FlightMode = saved.flight;
            synced = saved.synced;
            norway = saved.norway;
            var received = new HashSet<string>(saved.received ?? Array.Empty<string>());
            inbox.Clear();
            inbox.AddRange(Messages.Where(m => received.Contains(m.Key)));
            if (norway >= 0f) inbox.Add(Welcome(norway));
            inbox.Sort((a, b) => a.Time.CompareTo(b.Time));
            next = Messages.Count(m => m.Time <= synced);
            read.Clear();
            read.UnionWith(saved.read ?? Array.Empty<string>());
            hearts.Clear();
            hearts.UnionWith(saved.hearts ?? Array.Empty<string>());
            deleted.Clear();
            deleted.UnionWith((saved.deleted ?? Array.Empty<string>()).Where(id => PhonePhotos.Home.Any(p => p.Id == id)));
            shots.Clear();
            shots.AddRange((saved.shots ?? Array.Empty<SavedShot>()).Select(Decode).Where(p => p != null));
        }
    }
}
