using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Beacon.Navigation;
using Beacon.World;
using UnityEngine;

namespace Beacon.Player
{
    /// <summary>AerieOS 7's screens: the lock screen, the home screen and the apps.</summary>
    public sealed partial class HeldPhone
    {
        static readonly Color32 Black = new(0, 0, 0, 255), White = new(255, 255, 255, 255), Paper = new(244, 244, 242, 255),
            Ink = new(33, 33, 33, 255), Grey = new(117, 117, 117, 255), Rule = new(224, 224, 224, 255), Bubble = new(230, 232, 236, 255),
            Teal = new(0, 137, 123, 255), Sky = new(52, 120, 196, 255), Indigo = new(63, 81, 181, 255), Slate = new(84, 110, 122, 255),
            Red = new(229, 57, 53, 255), Sun = new(255, 202, 40, 255), Pressed = new(128, 128, 128, 80), Shade = new(0, 0, 0, 140);

        static readonly Color32[] Avatars = { new(239, 108, 0, 255), new(142, 36, 170, 255), new(0, 137, 123, 255), new(57, 73, 171, 255), new(109, 76, 65, 255), new(216, 27, 96, 255) };

        static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        IEnumerable<string> Threads => phone.Inbox.GroupBy(m => m.Thread).OrderByDescending(g => g.Max(m => m.Time)).Select(g => g.Key);

        int SyncedDay => Mathf.FloorToInt(phone.Synced / 24f);

        static DateTime At(float hours) => DayNightCycle.FirstDay.AddHours(hours);

        string When(Message message) =>
            message.Day == cycle.Day ? DayNightCycle.Format(message.Hour) : DayNightCycle.FirstDay.AddDays(message.Day).ToString("d MMM", Invariant).ToUpperInvariant();

        void Header(string title, Color32 color, bool back = false)
        {
            canvas.Rect(0, StatusH, W, HeaderBottom - StatusH, color);
            Button(0, StatusH, W, HeaderBottom - StatusH, null);
            int x = 6;
            if (back)
            {
                BackArrow(6, 19, White);
                Button(0, StatusH, 22, HeaderBottom - StatusH, Back);
                x = 22;
            }
            canvas.Text(x, 16, title, White);
            statusBack = new Color32((byte)(color.r * 3 / 4), (byte)(color.g * 3 / 4), (byte)(color.b * 3 / 4), 255);
        }

        void BackArrow(int x, int y, Color32 color)
        {
            canvas.Line(x, y, x + 4, y - 4, color);
            canvas.Line(x, y, x + 4, y + 4, color);
            canvas.Rect(x, y, 9, 1, color);
        }

        void Wallpaper(byte shade)
        {
            canvas.Blit(PhonePhotos.Wallpaper, Phone.Photo.Width, Phone.Photo.Height, 0, 0, W, H, new RectInt(9, 0, 54, 96));
            canvas.Rect(0, 0, W, H, new Color32(0, 0, 0, shade));
        }

        void Avatar(int cx, int cy, string name)
        {
            canvas.Disc(cx, cy, 10, Avatars[Math.Abs(name.GetHashCode() % Avatars.Length)]);
            canvas.TextCentered(cx, cy - 3, name.Substring(0, 1), White);
        }

        // ------------------------------------------------------------------ lock, home, recents

        void LockScreen()
        {
            Wallpaper(120);
            Button(0, 0, W, H, () => Toast("SWIPE UP TO UNLOCK"));
            canvas.TextCentered(W / 2, 30, DayNightCycle.Format(cycle.Hour), White, 3);
            canvas.TextCentered(W / 2, 56, DayNightCycle.FormatDate(cycle.Date), White);
            int y = 74;
            foreach (string name in Threads)
            {
                var unread = phone.Inbox.Where(m => m.Thread == name && !phone.IsRead(m)).ToList();
                if (unread.Count == 0) continue;
                if (y > 180) break;
                canvas.RoundRect(6, y, W - 12, 26, 3, new Color32(250, 250, 250, 230));
                canvas.Disc(14, y + 8, 3, Teal);
                canvas.Text(21, y + 5, Shorten(unread.Count > 1 ? $"{name} ({unread.Count})" : name, 14), Ink);
                canvas.TextRight(W - 10, y + 5, DayNightCycle.Format(unread[^1].Hour), Grey);
                canvas.Text(11, y + 15, Shorten(unread[^1].Text, 20), Grey);
                string open = name;
                Button(6, y, W - 12, 26, () => OpenThread(open));
                y += 29;
            }
            // A padlock above the hint.
            canvas.Ring(W / 2, 208, 4, White);
            canvas.RoundRect(W / 2 - 6, 208, 13, 10, 2, White);
            canvas.TextCentered(W / 2, 226, "SWIPE UP TO UNLOCK", White);
        }

        void HomeScreen()
        {
            Wallpaper(70);
            canvas.TextCentered(W / 2, 24, DayNightCycle.Format(cycle.Hour), White, 3);
            canvas.TextCentered(W / 2, 50, DayNightCycle.FormatDate(cycle.Date), White);
            if (phone.Synced >= 0f)
            {
                var (temperature, _, _, sky) = Forecast.For(cycle.Day);
                canvas.TextCentered(W / 2, 61, Shorten($"{temperature} C  {sky}", 23), White);
            }
            int unread = phone.Inbox.Count(m => !phone.IsRead(m));
            for (int i = 0; i < Apps.Length; i++)
            {
                int cx = 24 + i % 3 * 48, y = 132 + i / 3 * 50;
                var app = Apps[i].page;
                Icon(app, cx - 14, y);
                canvas.TextCentered(cx + 1, y + 33, Apps[i].name, Shade);
                canvas.TextCentered(cx, y + 32, Apps[i].name, White);
                if (app == Page.Threads && unread > 0)
                {
                    canvas.Disc(cx + 13, y + 1, 6, Red);
                    canvas.TextCentered(cx + 13, y - 2, Math.Min(unread, 99).ToString(), White);
                }
                Button(cx - 24, y - 3, 48, 46, () => Go(app));
            }
        }

        void RecentsPage()
        {
            canvas.Clear(new Color32(48, 48, 52, 255));
            if (recent.Count == 0) canvas.TextCentered(W / 2, 120, "NO RECENT ITEMS", new Color32(190, 190, 190, 255));
            for (int i = 0; i < recent.Count; i++)
            {
                int y = 22 + i * 48;
                var app = recent[i];
                canvas.RoundRect(10, y, W - 20, 42, 4, Paper);
                Icon(app, 18, y + 7);
                canvas.Text(54, y + 18, Apps.First(a => a.page == app).name, Ink);
                Button(10, y, W - 20, 42, () => Go(app));
            }
            if (recent.Count == 0) return;
            canvas.TextCentered(W / 2, 226, "CLEAR ALL", White);
            Button(36, 220, 72, 16, recent.Clear);
        }

        /// <summary>A 28-pixel launcher icon.</summary>
        void Icon(Page app, int x, int y)
        {
            switch (app)
            {
                case Page.Threads:
                    canvas.RoundRect(x, y, 28, 28, 6, Teal);
                    canvas.RoundRect(x + 6, y + 7, 16, 11, 3, White);
                    for (int j = 0; j < 3; j++) canvas.Rect(x + 9, y + 18 + j, 3 - j, 1, White);
                    for (int k = 0; k < 3; k++) canvas.Rect(x + 10 + k * 3, y + 12, 2, 2, Teal);
                    break;
                case Page.Weather:
                    canvas.RoundRect(x, y, 28, 28, 6, Sky);
                    WeatherIcon("PARTLY CLOUDY", x + 2, y + 2, 24);
                    break;
                case Page.Photos:
                    canvas.RoundRect(x, y, 28, 28, 6, White);
                    canvas.Disc(x + 10, y + 10, 5, new Color32(234, 67, 53, 255));
                    canvas.Disc(x + 18, y + 10, 5, new Color32(251, 188, 5, 255));
                    canvas.Disc(x + 10, y + 18, 5, new Color32(66, 133, 244, 255));
                    canvas.Disc(x + 18, y + 18, 5, new Color32(52, 168, 83, 255));
                    break;
                case Page.Camera:
                    canvas.RoundRect(x, y, 28, 28, 6, new Color32(69, 79, 90, 255));
                    canvas.Rect(x + 10, y + 7, 7, 3, White);
                    canvas.RoundRect(x + 5, y + 9, 18, 13, 2, White);
                    canvas.Disc(x + 14, y + 15, 4, new Color32(40, 44, 52, 255));
                    canvas.Disc(x + 14, y + 15, 2, new Color32(120, 170, 220, 255));
                    break;
                case Page.Maps:
                    canvas.RoundRect(x, y, 28, 28, 6, new Color32(76, 175, 80, 255));
                    canvas.Rect(x + 6, y + 8, 5, 14, new Color32(232, 240, 226, 255));
                    canvas.Rect(x + 11, y + 6, 6, 14, new Color32(200, 218, 196, 255));
                    canvas.Rect(x + 17, y + 8, 5, 14, new Color32(232, 240, 226, 255));
                    canvas.Disc(x + 17, y + 10, 3, Red);
                    canvas.Rect(x + 17, y + 12, 1, 5, Red);
                    break;
                case Page.Settings:
                    canvas.RoundRect(x, y, 28, 28, 6, Slate);
                    for (int k = 0; k < 8; k++)
                        canvas.Disc(x + 14 + Mathf.RoundToInt(7 * Mathf.Cos(k * Mathf.PI / 4)), y + 14 + Mathf.RoundToInt(7 * Mathf.Sin(k * Mathf.PI / 4)), 2, White);
                    canvas.Disc(x + 14, y + 14, 6, White);
                    canvas.Disc(x + 14, y + 14, 2, Slate);
                    break;
            }
        }

        // ------------------------------------------------------------------ messages

        void OpenThread(string name)
        {
            thread = name;
            phone.MarkRead(name);
            Go(Page.Thread);
            scroll = float.MaxValue; // the latest text, at the bottom
        }

        void ThreadList()
        {
            canvas.Clear(Paper);
            var threads = Threads.ToList();
            int top = HeaderBottom - Scroll(threads.Count * 32);
            if (threads.Count == 0) canvas.TextCentered(W / 2, 110, "NO MESSAGES", Grey);
            for (int i = 0; i < threads.Count; i++)
            {
                int y = top + i * 32;
                if (y > NavTop || y + 32 < HeaderBottom) continue;
                string name = threads[i];
                var last = phone.Inbox.Last(m => m.Thread == name);
                int unread = phone.Inbox.Count(m => m.Thread == name && !phone.IsRead(m));
                Avatar(16, y + 16, name);
                canvas.Text(32, y + 7, Shorten(name, 12), unread > 0 ? Teal : Ink);
                canvas.TextRight(W - 4, y + 7, When(last), Grey);
                canvas.Text(32, y + 18, Shorten(last.Text, unread > 0 ? 15 : 18), unread > 0 ? Ink : Grey);
                if (unread > 0)
                {
                    canvas.Disc(W - 9, y + 21, 5, Teal);
                    canvas.TextCentered(W - 9, y + 18, Math.Min(unread, 9).ToString(), White);
                }
                canvas.Rect(32, y + 31, W - 32, 1, Rule);
                Button(0, y, W, 31, () => OpenThread(name));
            }
            Header("MESSAGES", Teal);
        }

        void Conversation()
        {
            const int inputH = 18;
            canvas.Clear(Paper);
            phone.MarkRead(thread); // new texts can arrive while it is open
            bool personal = Phone.Personal(thread);
            var items = new List<(Message message, List<string> lines, bool newDay)>();
            int height = 4, lastDay = int.MinValue;
            foreach (var message in phone.Inbox.Where(m => m.Thread == thread))
            {
                var lines = HutComputer.Wrap(message.Text.ToUpperInvariant(), 18).ToList();
                bool newDay = message.Day != lastDay;
                lastDay = message.Day;
                items.Add((message, lines, newDay));
                height += (newDay ? 14 : 0) + lines.Count * 9 + 5 + 13;
            }
            int y = HeaderBottom + 4 - Scroll(height, HeaderBottom, NavTop - inputH);
            foreach (var (message, lines, newDay) in items)
            {
                if (newDay)
                {
                    canvas.TextCentered(W / 2, y + 2, DayNightCycle.FormatDate(DayNightCycle.FirstDay.AddDays(message.Day)), Grey);
                    y += 14;
                }
                int w = lines.Max(l => l.Length) * 6 + 8, h = lines.Count * 9 + 5;
                canvas.RoundRect(4, y, w, h, 4, Bubble);
                for (int i = 0; i < lines.Count; i++) canvas.Text(8, y + 3 + i * 9, lines[i], Ink);
                canvas.Text(6, y + h + 2, DayNightCycle.Format(message.Hour), Grey);
                if (phone.IsHearted(message))
                {
                    canvas.Disc(2 + w, y + h - 1, 6, White);
                    canvas.Heart(2 + w, y + h - 1, Red);
                }
                else if (personal)
                {
                    var hearted = message;
                    Button(4, y, w, h, () => phone.Heart(hearted));
                }
                y += h + 13;
            }
            canvas.Rect(0, NavTop - inputH, W, inputH, White);
            canvas.Rect(0, NavTop - inputH, W, 1, Rule);
            canvas.Text(6, NavTop - inputH + 6, personal ? "TAP A TEXT TO SEND <3" : "CAN'T REPLY TO THIS", Grey);
            Button(0, NavTop - inputH, W, inputH, null);
            Header(Shorten(thread.ToUpperInvariant(), 19), Teal, back: true);
        }

        // ------------------------------------------------------------------ weather

        void WeatherApp()
        {
            canvas.Gradient(0, H, Sky, new Color32(24, 58, 112, 255));
            Header("WEATHER", Sky);
            var light = new Color32(200, 220, 245, 255);
            if (phone.Synced < 0f)
            {
                canvas.TextCentered(W / 2, 100, "NO DATA YET.", White);
                canvas.TextCentered(W / 2, 112, "CONNECT TO UPDATE.", light);
                return;
            }
            canvas.Text(4, 34, $"UPDATED {DayNightCycle.FormatDate(At(phone.Synced))} {DayNightCycle.Format(phone.Synced % 24f)}", light);
            int first = Mathf.Max(SyncedDay, cycle.Day), end = SyncedDay + 3; // SMHI sent three days
            if (first >= end)
            {
                canvas.TextCentered(W / 2, 100, "FORECAST OUT OF DATE.", White);
                return;
            }
            var (temperature, wind, from, sky) = Forecast.For(first);
            WeatherIcon(sky, 6, 48, 40);
            canvas.Text(56, 52, temperature.ToString(), White, 3);
            canvas.Text(58 + MapFont.Width(temperature.ToString(), 3), 52, "C", White);
            canvas.Text(56, 78, $"{from} {wind} M/S", White);
            canvas.Text(6, 96, Shorten(sky, 23), light);
            if (wind >= Forecast.StrongWind)
            {
                canvas.RoundRect(4, 108, W - 8, 14, 3, new Color32(255, 160, 0, 255));
                canvas.Text(8, 112, "WARNING: STRONG WIND", Ink);
            }
            for (int d = first + 1, row = 0; d < end; d++, row++)
            {
                int y = 132 + row * 26;
                var (t, w, f, s) = Forecast.For(d);
                canvas.Rect(4, y, W - 8, 1, new Color32(255, 255, 255, 60));
                canvas.Text(6, y + 9, DayNightCycle.FirstDay.AddDays(d).ToString("ddd", Invariant).ToUpperInvariant(), White);
                WeatherIcon(s, 34, y + 4, 18);
                canvas.Text(58, y + 9, $"{t} C", White);
                canvas.TextRight(W - 6, y + 9, $"{f} {w}", w >= Forecast.StrongWind ? Sun : light);
            }
            canvas.TextRight(W - 6, NavTop - 12, "SMHI", light);
        }

        void WeatherIcon(string sky, int x, int y, int size)
        {
            int cx = x + size / 2, cy = y + size / 2, r = size / 5;
            if (sky.Contains("FOG"))
            {
                for (int i = 0; i < 4; i++) canvas.Rect(x + size / 8 + i % 2 * 2, y + size / 4 + i * size / 6, size * 3 / 4, Mathf.Max(1, size / 14), new Color32(225, 230, 238, 255));
                return;
            }
            if (sky is "CLEAR" or "PARTLY CLOUDY") canvas.Disc(sky == "CLEAR" ? cx : cx - r, sky == "CLEAR" ? cy : cy - r, r + 2, Sun);
            if (sky == "CLEAR") return;
            var cloud = sky == "PARTLY CLOUDY" ? White : new Color32(214, 220, 228, 255);
            canvas.Disc(cx - r, cy + r / 2, r, cloud);
            canvas.Disc(cx + r / 2, cy, r + r / 2, cloud);
            canvas.Rect(cx - r, cy + r / 2, r * 3, r + 1, cloud);
        }

        // ------------------------------------------------------------------ photos and camera

        Phone.Photo viewing;
        Page viewerFrom = Page.Photos;

        void View(Phone.Photo photo, Page from)
        {
            viewing = photo;
            viewerFrom = from;
            Go(Page.Viewer);
        }

        void StepPhoto(int step)
        {
            var photos = phone.Photos.ToList();
            int i = photos.IndexOf(viewing);
            if (i >= 0) viewing = photos[Mathf.Clamp(i + step, 0, photos.Count - 1)];
        }

        void PhotosApp()
        {
            canvas.Clear(Paper);
            var headers = new List<(int y, string text)>();
            var placed = new List<(int x, int y, Phone.Photo photo)>();
            int height = 0, column = 0;
            string month = null;
            foreach (var photo in phone.Photos)
            {
                string name = At(photo.Time).ToString("MMMM yyyy", Invariant).ToUpperInvariant();
                if (name != month)
                {
                    if (column != 0) height += 48;
                    column = 0;
                    headers.Add((height + 6, name));
                    height += 18;
                    month = name;
                }
                placed.Add((column * 48, height, photo));
                if (++column == 3)
                {
                    column = 0;
                    height += 48;
                }
            }
            if (column != 0) height += 48;
            height += 36;
            int top = HeaderBottom - Scroll(height);
            foreach (var (y, text) in headers) canvas.Text(6, top + y, text, Grey);
            foreach (var (x, y, photo) in placed)
            {
                if (top + y > NavTop || top + y + 47 < HeaderBottom) continue;
                canvas.Blit(photo.Pixels, Phone.Photo.Width, Phone.Photo.Height, x, top + y, 47, 47, new RectInt(0, 12, 72, 72));
                Button(x, top + y, 47, 47, () => View(photo, Page.Photos));
            }
            int footer = top + height - 30;
            canvas.TextCentered(W / 2, footer, phone.FreeShots > 0 ? $"ROOM FOR {phone.FreeShots} MORE" : "STORAGE FULL", phone.FreeShots > 0 ? Grey : Red);
            canvas.TextCentered(W / 2, footer + 11, "BACKUP PAUSED: OFFLINE", Grey);
            Header("PHOTOS", Indigo);
        }

        void Viewer()
        {
            canvas.Clear(Black);
            if (viewing == null || !phone.Photos.Contains(viewing))
            {
                Go(viewerFrom);
                return;
            }
            canvas.Blit(viewing.Pixels, Phone.Photo.Width, Phone.Photo.Height, 0, 30, W, 192);
            var taken = At(viewing.Time);
            canvas.Rect(0, StatusH, W, 20, new Color32(20, 20, 20, 255));
            BackArrow(6, 20, White);
            Button(0, StatusH, 22, 20, Back);
            canvas.Text(22, 12, taken.ToString("ddd d MMM yyyy", Invariant).ToUpperInvariant(), White);
            string time = DayNightCycle.Format(taken.Hour + taken.Minute / 60f);
            canvas.Text(22, 21, viewing.Place == null ? time : $"{time}  {viewing.Place}", Grey);

            // The bin.
            int bx = W / 2, by = NavTop - 12;
            canvas.Rect(bx - 5, by - 5, 11, 1, White);
            canvas.Rect(bx - 2, by - 7, 5, 2, White);
            canvas.Rect(bx - 4, by - 3, 9, 9, White);
            for (int k = -2; k <= 2; k += 2) canvas.Rect(bx + k, by - 2, 1, 7, Black);
            Button(bx - 12, NavTop - 20, 24, 20, () => Ask("DELETE PHOTO?", "IT WILL BE GONE FROM THE PHONE FOR GOOD.", "DELETE", DeleteViewed));
        }

        void DeleteViewed()
        {
            var photos = phone.Photos.ToList();
            int i = photos.IndexOf(viewing);
            phone.Delete(viewing);
            photos.Remove(viewing);
            if (photos.Count == 0) Go(viewerFrom);
            else viewing = photos[Mathf.Clamp(i, 0, photos.Count - 1)];
        }

        void CameraApp()
        {
            canvas.Clear(Black);
            statusBack = Black;
            canvas.Blit(viewfinder, Phone.Photo.Width, Phone.Photo.Height, 0, 16, W, 192);
            if (phone.FreeShots <= 0)
            {
                canvas.RoundRect(W / 2 - 40, 20, 80, 13, 4, new Color32(0, 0, 0, 160));
                canvas.TextCentered(W / 2, 23, "STORAGE FULL", new Color32(255, 130, 120, 255));
            }
            canvas.Ring(W / 2, 224, 12, White);
            canvas.Disc(W / 2, 224, 9, White);
            Button(W / 2 - 14, 210, 28, 28, Shoot);
            var last = phone.Photos.FirstOrDefault();
            if (last == null) return;
            canvas.Blit(last.Pixels, Phone.Photo.Width, Phone.Photo.Height, 14, 214, 20, 20, new RectInt(0, 12, 72, 72));
            Button(14, 214, 20, 20, () => View(last, Page.Camera));
        }

        void Shoot()
        {
            if (!phone.TakePhoto((Color32[])viewfinder.Clone()))
            {
                Ask("STORAGE FULL", "DELETE SOME PHOTOS TO MAKE ROOM FOR NEW ONES.", "PHOTOS", () => Go(Page.Photos));
                return;
            }
            flash = 0.15f;
            phone.Speaker.PlayOneShot(shutter);
        }

        // ------------------------------------------------------------------ maps

        Vector2 mapCenter = new(-1000f, -1000f);
        int mapZoom = 1;

        Vector2 OnScreen(Vector2 mapPixel) => new Vector2(W / 2f, (StatusH + NavTop) / 2f) + (mapPixel - mapCenter) * mapZoom;

        void MapsApp()
        {
            var last = PhoneMap.Stops[^1];
            if (mapCenter.x < -500f) mapCenter = PhoneMap.ToPixel(last.lat, last.lon);
            var image = PhoneMap.Image;
            int cy = (StatusH + NavTop) / 2;
            var pixels = canvas.Pixels;
            for (int y = StatusH; y < NavTop; y++)
            for (int x = 0; x < W; x++)
            {
                int ix = Mathf.FloorToInt(mapCenter.x + (x - W / 2) / (float)mapZoom), iy = Mathf.FloorToInt(mapCenter.y + (y - cy) / (float)mapZoom);
                pixels[(H - 1 - y) * W + x] = ix >= 0 && iy >= 0 && ix < PhoneMap.Width && iy < PhoneMap.Height
                    ? image[iy * PhoneMap.Width + ix]
                    : PhoneMap.MissingAt(ix + 1024, iy + 1024);
            }
            foreach (var stop in PhoneMap.Stops)
            {
                var at = Vector2Int.RoundToInt(OnScreen(PhoneMap.ToPixel(stop.lat, stop.lon)));
                canvas.Disc(at.x, at.y, 2, Ink);
                canvas.Text(at.x + 5, at.y - 3, stop.name, Ink);
            }
            if (!PhoneMap.Downloaded(mapCenter))
            {
                canvas.RoundRect(W / 2 - 57, cy + 14, 114, 15, 3, new Color32(60, 60, 60, 210));
                canvas.TextCentered(W / 2, cy + 18, "MAP NOT DOWNLOADED", White);
            }
            if (fix is Vector3 position)
            {
                var (lat, lon) = PhoneMap.LatLon(position);
                var at = Vector2Int.RoundToInt(OnScreen(PhoneMap.ToPixel(lat, lon)));
                var dot = HasFix ? new Color32(66, 133, 244, 255) : Grey;
                canvas.Disc(at.x, at.y, 8, new Color32(dot.r, dot.g, dot.b, 50));
                canvas.Disc(at.x, at.y, 3, White);
                canvas.Disc(at.x, at.y, 2, dot);
            }

            canvas.RoundRect(6, 14, W - 12, 15, 3, White);
            canvas.Text(12, 18, "SEARCH HERE", Grey);
            Button(6, 14, W - 12, 15, () => Toast("NO CONNECTION"));

            string gps;
            if (HasFix)
            {
                var (lat, lon) = PhoneMap.LatLon(fix.Value);
                gps = FormattableString.Invariant($"{lat:0.0000}N {lon:0.0000}E");
            }
            else gps = fix != null ? $"LAST FIX {DayNightCycle.Format(fixHour)}" : "SEARCHING FOR GPS..";
            canvas.RoundRect(4, NavTop - 22, MapFont.Width(gps, 1) + 8, 15, 3, new Color32(255, 255, 255, 230));
            canvas.Text(8, NavTop - 18, gps, HasFix ? Ink : Grey);

            canvas.Disc(W - 15, NavTop - 15, 10, White);
            canvas.Ring(W - 15, NavTop - 15, 4, HasFix ? new Color32(66, 133, 244, 255) : Grey);
            canvas.Disc(W - 15, NavTop - 15, 1, HasFix ? new Color32(66, 133, 244, 255) : Grey);
            Button(W - 26, NavTop - 26, 22, 22, Locate);
        }

        void Locate()
        {
            if (fix is Vector3 position)
            {
                var (lat, lon) = PhoneMap.LatLon(position);
                mapCenter = PhoneMap.ToPixel(lat, lon);
                mapZoom = 4;
            }
            if (!HasFix) Toast("SEARCHING FOR GPS..");
        }

        // ------------------------------------------------------------------ settings

        void SettingsApp()
        {
            canvas.Clear(Paper);
            int y = HeaderBottom;
            Section(ref y, "NETWORK");
            Row(ref y, "FLIGHT MODE", null, () => phone.FlightMode = !phone.FlightMode, phone.FlightMode);
            Row(ref y, "NETWORK", phone.FlightMode ? "OFF" : phone.Signal == 0 ? "NO SERVICE" : phone.Roaming ? "TELENOR NO" : "TELIA");
            Section(ref y, "DEVICE");
            Row(ref y, "BATTERY", $"{Mathf.CeilToInt(phone.Battery * 100f)}%");
            Row(ref y, "STORAGE", phone.FreeShots > 0 ? $"{phone.FreeShots} PHOTOS FREE" : "FULL");
            Section(ref y, "ABOUT PHONE");
            Row(ref y, "MODEL", "KESTREL K6");
            Row(ref y, "AERIEOS", "7.0.2");
            Row(ref y, "PATCH", "1 JUNE 2017");
            Header("SETTINGS", Slate);
        }

        void Section(ref int y, string title)
        {
            canvas.Text(6, y + 6, title, Teal);
            y += 16;
        }

        void Row(ref int y, string label, string detail, Action toggle = null, bool on = false)
        {
            canvas.Text(6, y + 7, label, Ink);
            if (detail != null) canvas.TextRight(W - 6, y + 7, detail, Grey);
            if (toggle != null)
            {
                canvas.RoundRect(W - 26, y + 6, 18, 9, 4, on ? new Color32(128, 203, 196, 255) : new Color32(189, 189, 189, 255));
                canvas.Disc(on ? W - 13 : W - 21, y + 10, 5, on ? Teal : White);
                Button(0, y, W, 20, toggle);
            }
            canvas.Rect(6, y + 19, W - 12, 1, Rule);
            y += 20;
        }
    }
}
