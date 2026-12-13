using System;
using System.Collections.Generic;
using Beacon.World;
using UnityEngine;

namespace Beacon.Player
{
    /// <summary>
    /// The photos already on Oskar's phone: a summer and autumn in Gothenburg, drawn pixel by pixel. They fill the
    /// storage, so the camera only works once some of them are deleted. The first one is also the wallpaper.
    /// </summary>
    public static class PhonePhotos
    {
        const int W = Phone.Photo.Width, H = Phone.Photo.Height;

        static List<Phone.Photo> home;
        public static IReadOnlyList<Phone.Photo> Home => home ??= Build();
        /// <summary>The bridge at sunset; a copy, so deleting the photo keeps the wallpaper.</summary>
        public static Color32[] Wallpaper => wallpaper ??= Draw(Bridge);
        static Color32[] wallpaper;

        static List<Phone.Photo> Build()
        {
            var photos = new List<Phone.Photo>();
            void Add(int month, int day, float hour, string place, Action<PhoneCanvas> scene)
            {
                float time = (float)(new DateTime(2019, month, day) - DayNightCycle.FirstDay).TotalHours + hour;
                photos.Add(new Phone.Photo($"home/{month:00}{day:00}", time, place, Draw(scene)));
            }
            Add(6, 8, 15.3f, "JOHANNEBERG", Graduation);
            Add(6, 21, 16.1f, "ORUST", Midsummer);
            Add(7, 14, 21.8f, "GÖTEBORG", Bridge);
            Add(8, 3, 13.2f, "VRÅNGÖ", Skerries);
            Add(8, 23, 20.7f, "MAJORNA", CrayfishParty);
            Add(9, 14, 19.95f, "LISEBERG", Wheel);
            Add(10, 4, 10.4f, "HAGA", Fika);
            Add(10, 12, 18.5f, "MÖLNDAL", Birthday);
            Add(10, 19, 9.1f, "MÖLNDAL", Cat);
            Add(10, 26, 14.2f, "SLOTTSSKOGEN", Autumn);
            Add(10, 31, 7.9f, "JÄRNTORGET", Tram);
            Add(11, 3, 13.7f, "JÄMTLAND", Train);
            return photos;
        }

        static Color32[] Draw(Action<PhoneCanvas> scene)
        {
            var canvas = new PhoneCanvas(W, H);
            canvas.Clear(C(0, 0, 0));
            scene(canvas);
            // Sensor grain, so they read as photos rather than drawings.
            var pixels = canvas.Pixels;
            for (int i = 0; i < pixels.Length; i++)
            {
                int n = (int)((uint)(i * 2654435761u) >> 27) - 16;
                var p = pixels[i];
                pixels[i] = new Color32((byte)Mathf.Clamp(p.r + n / 3, 0, 255), (byte)Mathf.Clamp(p.g + n / 3, 0, 255), (byte)Mathf.Clamp(p.b + n / 3, 0, 255), 255);
            }
            return pixels;
        }

        static Color32 C(int r, int g, int b, int a = 255) => new((byte)r, (byte)g, (byte)b, (byte)a);

        static int Hash(int i) => (int)(((uint)i * 2246822519u ^ 0x9E3779B9u) * 3266489917u >> 16);

        static void Ridge(PhoneCanvas c, int baseY, float amplitude, float frequency, int bottom, Color32 color)
        {
            for (int x = 0; x < W; x++)
            {
                int top = baseY - Mathf.RoundToInt(amplitude * (Mathf.Sin(x * frequency) * 0.6f + Mathf.Sin(x * frequency * 2.7f + 1.3f) * 0.4f + 1f));
                c.Rect(x, top, 1, bottom - top, color);
            }
        }

        static void Spruce(PhoneCanvas c, int x, int baseY, int height, Color32 color)
        {
            for (int j = 0; j < height; j++) c.Rect(x - j / 3, baseY - height + j, 2 * (j / 3) + 1, 1, color);
        }

        // ------------------------------------------------------------------ the pictures

        static void Graduation(PhoneCanvas c)
        {
            c.Gradient(0, 22, C(110, 165, 225), C(180, 210, 235));
            c.Rect(0, 17, W, 3, C(70, 66, 64));
            c.Rect(0, 20, W, 50, C(150, 72, 52));
            for (int y = 25; y < 64; y += 11)
            for (int x = 4; x < W - 4; x += 9)
            {
                c.Rect(x - 1, y - 1, 7, 9, C(214, 206, 190));
                c.Rect(x, y, 5, 7, C(64, 74, 96));
            }
            c.Gradient(70, H, C(90, 150, 70), C(60, 110, 50));
            for (int i = 0; i < 15; i++)
            {
                int x = i * 5 + Hash(i) % 4, y = 78 + Hash(i + 40) % 6;
                c.Rect(x - 2, y + 2, 5, 14, new[] { C(30, 30, 40), C(200, 60, 60), C(40, 60, 120), C(230, 230, 230) }[Hash(i + 7) % 4]);
                c.Disc(x, y, 2, C(230, 190, 160));
                if (Hash(i + 3) % 3 == 0) c.Rect(x - 2, y - 3, 5, 2, C(250, 250, 250)); // student caps
            }
        }

        static void Midsummer(PhoneCanvas c)
        {
            c.Gradient(0, 58, C(140, 190, 240), C(225, 235, 245));
            c.Disc(14, 14, 4, C(255, 255, 255, 200));
            c.Disc(19, 13, 5, C(255, 255, 255, 200));
            Ridge(c, 58, 2f, 0.15f, 62, C(70, 110, 80));
            c.Gradient(60, H, C(110, 170, 70), C(70, 130, 50));
            var leaves = C(60, 110, 40);
            c.Rect(35, 12, 3, 52, leaves);
            c.Rect(20, 22, 33, 3, leaves);
            c.Ring(24, 31, 5, leaves);
            c.Ring(49, 31, 5, leaves);
            for (int i = 0; i < 30; i++) c.Plot(20 + Hash(i) % 33, 12 + Hash(i + 9) % 52, C(250, 240, 120));
            for (int i = 0; i < 60; i++)
                c.Plot(Hash(i + 100) % W, 64 + Hash(i + 200) % 32, new[] { C(250, 250, 250), C(250, 220, 60), C(170, 110, 210) }[i % 3]);
        }

        static void Bridge(PhoneCanvas c)
        {
            c.Gradient(0, 62, C(46, 52, 112), C(246, 150, 84));
            c.Disc(50, 57, 5, C(255, 226, 150));
            Ridge(c, 58, 2.5f, 0.12f, 62, C(58, 40, 72));
            c.Gradient(62, H, C(70, 58, 96), C(22, 26, 48));
            for (int y = 63; y < H; y += 2)
            {
                int w = 3 + (y - 62) / 4;
                c.Rect(50 - w / 2 + Hash(y) % 5 - 2, y, w, 1, C(255, 190, 120, 140));
            }
            var dark = C(24, 20, 34);
            c.Rect(0, 49, W, 2, dark);
            c.Rect(17, 28, 3, 34, dark);
            c.Rect(53, 28, 3, 34, dark);
            for (int x = 0; x < W; x++)
            {
                float y = x < 18 ? 29 + (18 - x) * 1.1f : x > 54 ? 29 + (x - 54) * 1.1f : 45 - 16 * Mathf.Pow((x - 36) / 18f, 2);
                int top = Mathf.RoundToInt(y);
                c.Plot(x, top, dark);
                if (x % 3 == 0) c.Rect(x, top, 1, Mathf.Max(0, 49 - top), C(24, 20, 34, 150));
            }
        }

        static void Skerries(PhoneCanvas c)
        {
            c.Gradient(0, 50, C(90, 150, 220), C(190, 220, 240));
            c.Disc(50, 12, 4, C(255, 255, 255, 220));
            c.Disc(56, 11, 5, C(255, 255, 255, 220));
            c.Disc(61, 13, 3, C(255, 255, 255, 220));
            Ridge(c, 48, 1.5f, 0.2f, 50, C(120, 128, 118));
            c.Gradient(50, H, C(50, 110, 160), C(20, 60, 100));
            for (int i = 0; i < 24; i++) c.Rect(Hash(i) % W, 54 + Hash(i + 50) % 30, 3 + Hash(i + 5) % 4, 1, C(255, 255, 255, 90));
            c.Rect(39, 52, 12, 2, C(250, 250, 250));
            c.Rect(45, 36, 1, 16, C(240, 240, 240));
            for (int j = 0; j < 14; j++) c.Rect(46, 37 + j, j * 2 / 3, 1, C(245, 245, 245));
            c.Disc(12, 100, 28, C(196, 150, 140));
            c.Disc(66, 104, 22, C(176, 134, 126));
            c.Line(0, 82, 26, 76, C(150, 110, 104));
            c.Line(4, 90, 34, 84, C(150, 110, 104));
            c.Line(50, 90, 71, 86, C(140, 100, 96));
        }

        static void CrayfishParty(PhoneCanvas c)
        {
            c.Gradient(0, 62, C(16, 22, 52), C(46, 40, 80));
            c.Line(0, 8, 71, 14, C(10, 10, 20));
            foreach (var (x, y) in new[] { (12, 15), (36, 19), (60, 17) })
            {
                c.Disc(x, y, 9, C(255, 200, 80, 50));
                c.Disc(x, y, 7, C(250, 210, 90));
                c.Plot(x - 2, y - 2, C(120, 80, 20));
                c.Plot(x + 2, y - 2, C(120, 80, 20));
                c.Line(x - 3, y + 2, x + 3, y + 2, C(120, 80, 20));
            }
            c.Rect(0, 62, W, 34, C(235, 232, 224));
            for (int x = 0; x < W; x += 8) c.Rect(x, 62, 4, 34, C(200, 60, 60, 60));
            c.Disc(36, 78, 15, C(250, 250, 250));
            c.Ring(36, 78, 15, C(210, 210, 210));
            foreach (var (x, y) in new[] { (30, 72), (42, 76), (33, 84) })
            {
                c.Rect(x - 5, y, 10, 3, C(210, 50, 30));
                c.Rect(x + 5, y, 2, 2, C(190, 40, 25));
                c.Plot(x - 7, y - 1, C(210, 50, 30));
                c.Plot(x - 7, y + 3, C(210, 50, 30));
            }
            c.Rect(8, 70, 4, 14, C(200, 220, 230, 160)); // a snaps glass
        }

        static void Wheel(PhoneCanvas c)
        {
            c.Gradient(0, H, C(8, 10, 30), C(50, 32, 64));
            c.Line(36, 40, 20, 90, C(110, 110, 130), 2);
            c.Line(36, 40, 52, 90, C(110, 110, 130), 2);
            for (int a = 0; a < 12; a++)
                c.Line(36, 40, 36 + Mathf.RoundToInt(24 * Mathf.Cos(a * Mathf.PI / 6)), 40 + Mathf.RoundToInt(24 * Mathf.Sin(a * Mathf.PI / 6)), C(120, 120, 150));
            c.Ring(36, 40, 24, C(200, 200, 225));
            var lights = new[] { C(255, 230, 90), C(255, 110, 180), C(110, 230, 255) };
            for (int a = 0; a < 24; a++)
            {
                int x = 36 + Mathf.RoundToInt(24 * Mathf.Cos(a * Mathf.PI / 12)), y = 40 + Mathf.RoundToInt(24 * Mathf.Sin(a * Mathf.PI / 12));
                c.Disc(x, y, 2, new Color32(lights[a % 3].r, lights[a % 3].g, lights[a % 3].b, 70));
                c.Plot(x, y, lights[a % 3]);
            }
            c.Rect(0, 88, W, 8, C(20, 18, 30));
            for (int x = 2; x < W; x += 5) c.Plot(x, 88 + Hash(x) % 3, lights[x % 3]);
        }

        static void Fika(PhoneCanvas c)
        {
            c.Rect(0, 0, W, H, C(150, 104, 70));
            for (int y = 0; y < H; y += 7) c.Rect(0, y + Hash(y) % 3, W, 1, C(126, 86, 58));
            c.Disc(48, 28, 15, C(245, 245, 240));
            c.Disc(48, 28, 11, C(96, 58, 32));
            c.Disc(45, 25, 3, C(150, 110, 80));
            c.Rect(62, 26, 6, 4, C(245, 245, 240));
            c.Disc(26, 66, 17, C(196, 126, 62));
            for (float t = 0; t < 30f; t += 0.05f)
                c.Plot(26 + Mathf.RoundToInt(Mathf.Cos(t) * t * 0.5f), 66 + Mathf.RoundToInt(Mathf.Sin(t) * t * 0.5f), C(120, 66, 30));
            for (int i = 0; i < 26; i++)
            {
                float a = Hash(i) % 628 / 100f, r = Hash(i + 30) % 15;
                c.Plot(26 + Mathf.RoundToInt(Mathf.Cos(a) * r), 66 + Mathf.RoundToInt(Mathf.Sin(a) * r), C(250, 250, 250));
            }
        }

        static void Birthday(PhoneCanvas c)
        {
            c.Gradient(0, 60, C(30, 20, 18), C(76, 46, 30));
            c.Rect(0, 60, W, 36, C(110, 70, 45));
            c.Disc(36, 46, 30, C(255, 190, 110, 40));
            c.Rect(16, 48, 40, 18, C(240, 234, 224));
            c.Rect(16, 46, 40, 3, C(252, 248, 242));
            for (int x = 18; x < 56; x += 5) c.Plot(x, 47, C(200, 30, 50));
            for (int i = 0; i < 8; i++)
            {
                int x = 19 + i * 5;
                c.Rect(x, 39, 1, 7, new[] { C(140, 190, 240), C(240, 150, 190), C(250, 230, 120) }[i % 3]);
                c.Disc(x, 37, 2, C(255, 200, 100, 90));
                c.Plot(x, 37, C(255, 240, 160));
                c.Plot(x, 36, C(255, 170, 60));
            }
            c.Rect(0, 66, W, 2, C(80, 50, 32));
        }

        static void Cat(PhoneCanvas c)
        {
            c.Rect(0, 0, W, H, C(70, 64, 58));
            c.Gradient(6, 66, C(160, 172, 186), C(130, 140, 152));
            c.Rect(0, 0, 10, H, C(70, 64, 58));
            c.Rect(62, 0, 10, H, C(70, 64, 58));
            c.Rect(0, 0, W, 6, C(70, 64, 58));
            for (int i = 0; i < 30; i++) c.Rect(11 + Hash(i) % 50, 7 + Hash(i + 11) % 50, 1, 3 + Hash(i + 5) % 5, C(230, 236, 245, 110));
            c.Rect(35, 6, 2, 60, C(230, 228, 220));
            c.Rect(10, 34, 52, 2, C(230, 228, 220));
            c.Rect(6, 66, 60, 5, C(220, 216, 206));
            var fur = C(84, 84, 90);
            c.Disc(36, 58, 8, fur);
            c.Disc(36, 46, 5, fur);
            for (int j = 0; j < 4; j++)
            {
                c.Rect(32, 39 + j, 1 + j / 2, 1, fur);
                c.Rect(40 - j / 2, 39 + j, 1 + j / 2, 1, fur);
            }
            c.Line(43, 64, 52, 61, fur, 2);
            c.Plot(34, 46, C(200, 210, 90));
            c.Plot(38, 46, C(200, 210, 90));
        }

        static void Autumn(PhoneCanvas c)
        {
            c.Gradient(0, 60, C(150, 170, 190), C(200, 205, 210));
            c.Gradient(60, H, C(120, 106, 64), C(90, 78, 48));
            for (int y = 60; y < H; y++)
            {
                int w = (y - 60) * 6 / 5 + 2;
                c.Rect(36 - w / 2, y, w, 1, C(176, 164, 140));
            }
            var crowns = new[] { C(220, 120, 40), C(230, 180, 50), C(190, 70, 40) };
            foreach (var (x, h) in new[] { (8, 26), (24, 32), (52, 28), (66, 34) })
            {
                c.Rect(x - 1, h, 3, 62 - h, C(60, 44, 34));
                for (int k = 0; k < 4; k++) c.Disc(x + Hash(x + k) % 9 - 4, h - 2 + Hash(x * 3 + k) % 7 - 3, 7, crowns[(x + k) % 3]);
            }
            for (int i = 0; i < 70; i++) c.Plot(Hash(i + 300) % W, 62 + Hash(i + 400) % 34, crowns[i % 3]);
        }

        static void Tram(PhoneCanvas c)
        {
            c.Gradient(0, 44, C(120, 126, 132), C(96, 100, 106));
            for (int x = 0; x < W; x += 12)
            {
                int top = 8 + Hash(x) % 14;
                c.Rect(x, top, 12, 44 - top, C(74, 76, 82));
                for (int y = top + 3; y < 40; y += 6) c.Rect(x + 3, y, 2, 3, Hash(x + y) % 3 == 0 ? C(250, 210, 120) : C(50, 52, 58));
            }
            c.Line(0, 34, 71, 37, C(30, 30, 34));
            c.Rect(0, 70, W, 26, C(48, 50, 56));
            c.Rect(4, 44, 64, 26, C(40, 108, 186));
            for (int x = 8; x < 64; x += 10) c.Rect(x, 48, 7, 9, C(170, 200, 222));
            c.Rect(4, 62, 64, 2, C(240, 240, 240));
            c.Line(36, 44, 31, 36, C(30, 30, 34));
            c.Rect(0, 72, W, 1, C(110, 110, 116));
            c.Rect(0, 78, W, 1, C(110, 110, 116));
            for (int y = 74; y < H; y += 3) c.Rect(6 + Hash(y) % 60, y, 6, 1, C(70, 130, 200, 90));
            for (int i = 0; i < 40; i++) c.Line(Hash(i) % W, Hash(i + 1) % H, Hash(i) % W - 2, Hash(i + 1) % H + 5, C(220, 225, 235, 70));
        }

        static void Train(PhoneCanvas c)
        {
            c.Rect(0, 0, W, H, C(44, 46, 52));
            for (int y = 10; y < 48; y++) c.Rect(6, y, 60, 1, Color32.Lerp(C(170, 176, 186), C(222, 226, 232), (y - 10) / 38f));
            c.Rect(6, 48, 60, 22, C(226, 230, 238));
            for (int i = 0; i < 14; i++)
            {
                int x = 8 + Hash(i) % 56, h = 14 + Hash(i + 20) % 16;
                Spruce(c, x, 52 + Hash(i + 40) % 6, h, C(36, 54, 44));
            }
            for (int y = 26; y < 58; y += 2) c.Rect(6, y, 60, 1, C(200, 206, 214, 60)); // motion blur
            c.Rect(0, 0, 6, H, C(44, 46, 52));
            c.Rect(66, 0, 6, H, C(44, 46, 52));
            c.Rect(0, 70, W, 26, C(96, 84, 72));
            c.Rect(50, 62, 8, 10, C(238, 236, 230));
            c.Rect(49, 61, 10, 2, C(40, 40, 44));
        }
    }
}
