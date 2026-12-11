using System.Collections.Generic;
using System.IO;
using Beacon.Navigation;
using UnityEditor;
using UnityEngine;

namespace Beacon.EditorTools
{
    /// <summary>What the 1979 survey map shows. Collected while the scene is built so map and world agree.</summary>
    public sealed class MapFeatures
    {
        public readonly List<(string id, Vector3 position)> Towers = new();
        public readonly List<Vector3> Pines = new();
        public readonly List<Vector3> PowerPoles = new();
        public Vector3 Hut;
    }

    /// <summary>
    /// Prints the district survey map (contours, hill shading, forest, grid, towers) and the compass card
    /// into PNG assets. Both are regenerated on every scene build.
    /// </summary>
    public static class MapBaker
    {
        public const float WorldSize = 900f;
        const int MapSize = 1024;
        const string Folder = "Assets/_Project/Art/Map";

        static readonly Color32 Paper = new(226, 214, 184, 255);
        static readonly Color32 Contour = new(160, 112, 72, 255);
        static readonly Color32 IndexContour = new(122, 80, 48, 255);
        static readonly Color32 Forest = new(118, 138, 100, 255);
        static readonly Color32 Grid = new(150, 162, 172, 255);
        static readonly Color32 Ink = new(52, 46, 42, 255);
        static readonly Color32 Red = new(176, 42, 30, 255);

        public static Texture2D BakeMap(MapFeatures features)
        {
            var pixels = new Color32[MapSize * MapSize];
            var random = new System.Random(7);
            var heights = new float[MapSize * MapSize];
            for (int y = 0; y < MapSize; y++)
            for (int x = 0; x < MapSize; x++)
            {
                var world = ToWorld(x, y);
                heights[y * MapSize + x] = ArtLibrary.Height(world.x, world.y);
            }

            // Paper, hill shading from the north-west, contours every 5 m (bold every 25 m).
            for (int y = 0; y < MapSize; y++)
            for (int x = 0; x < MapSize; x++)
            {
                int i = y * MapSize + x;
                float h = heights[i];
                float hx = heights[y * MapSize + Mathf.Min(x + 1, MapSize - 1)] - h;
                float hy = heights[Mathf.Min(y + 1, MapSize - 1) * MapSize + x] - h;
                float shade = 1f + (hx - hy) * 0.35f;
                float fiber = 1f + ((float)random.NextDouble() - 0.5f) * 0.05f;
                var c = (Color)Paper * Mathf.Clamp(shade * fiber, 0.8f, 1.08f);
                c.a = 1f;
                pixels[i] = c;

                int band = Mathf.FloorToInt(h / 5f);
                int right = Mathf.FloorToInt(heights[y * MapSize + Mathf.Min(x + 1, MapSize - 1)] / 5f);
                int up = Mathf.FloorToInt(heights[Mathf.Min(y + 1, MapSize - 1) * MapSize + x] / 5f);
                if (band != right || band != up)
                    pixels[i] = Mathf.Max(band, Mathf.Max(right, up)) % 5 == 0 ? IndexContour : Contour;
            }

            foreach (var pine in features.Pines)
            {
                var p = ToPixel(pine);
                Disc(pixels, p.x, p.y, 2, Forest);
            }

            // 100 m grid with letters across the top and numbers down the left.
            int cells = Mathf.RoundToInt(WorldSize / 100f);
            for (int i = 1; i < cells; i++)
            {
                int line = Mathf.RoundToInt(i * MapSize / (float)cells);
                for (int k = 0; k < MapSize; k += 2)
                {
                    Plot(pixels, line, k, Grid);
                    Plot(pixels, k, line, Grid);
                }
            }
            for (int i = 0; i < cells; i++)
            {
                int center = Mathf.RoundToInt((i + 0.5f) * MapSize / cells);
                MapFont.DrawCentered(pixels, MapSize, MapSize, center, MapSize - 22, ((char)('A' + i)).ToString(), 2, Grid);
                MapFont.DrawCentered(pixels, MapSize, MapSize, 20, MapSize - center, (i + 1).ToString(), 2, Grid);
            }

            // Power line: dashes with cross ticks at each pole.
            for (int i = 1; i < features.PowerPoles.Count; i++)
                DashedLine(pixels, ToPixel(features.PowerPoles[i - 1]), ToPixel(features.PowerPoles[i]), Ink);
            foreach (var pole in features.PowerPoles)
            {
                var p = ToPixel(pole);
                Line(pixels, new Vector2Int(p.x - 3, p.y), new Vector2Int(p.x + 3, p.y), Ink);
            }

            var hut = ToPixel(features.Hut);
            Rect(pixels, hut.x - 5, hut.y - 5, 10, 10, Ink, fill: true);
            MapFont.Draw(pixels, MapSize, MapSize, hut.x + 9, hut.y - 6, "HUT", 2, Ink);

            foreach (var (id, position) in features.Towers)
            {
                var p = ToPixel(position);
                Triangle(pixels, p.x, p.y, 9, Red);
                Disc(pixels, p.x, p.y, 1, Red);
                MapFont.Draw(pixels, MapSize, MapSize, p.x + 12, p.y - 4, id, 2, Red);
            }

            // Title block, scale bar, north arrow, frame.
            Rect(pixels, 36, 36, 330, 92, Paper, fill: true);
            Rect(pixels, 36, 36, 330, 92, Ink, fill: false);
            MapFont.Draw(pixels, MapSize, MapSize, 50, 96, "DISTRICT 7", 3, Ink);
            MapFont.Draw(pixels, MapSize, MapSize, 50, 72, "RELAY NETWORK SURVEY 1979", 2, Ink);
            int bar = Mathf.RoundToInt(100f / WorldSize * MapSize);
            Rect(pixels, 50, 48, bar, 5, Ink, fill: true);
            MapFont.Draw(pixels, MapSize, MapSize, 58 + bar, 46, "100 M", 2, Ink);

            int nx = MapSize - 70, ny = MapSize - 120;
            Line(pixels, new Vector2Int(nx, ny), new Vector2Int(nx, ny + 60), Ink);
            Line(pixels, new Vector2Int(nx, ny + 60), new Vector2Int(nx - 10, ny + 42), Ink);
            Line(pixels, new Vector2Int(nx, ny + 60), new Vector2Int(nx + 10, ny + 42), Ink);
            MapFont.DrawCentered(pixels, MapSize, MapSize, nx, ny - 14, "N", 3, Ink);

            for (int b = 0; b < 3; b++) Rect(pixels, 8 + b, 8 + b, MapSize - 16 - 2 * b, MapSize - 16 - 2 * b, Ink, fill: false);

            return Save("DistrictMap", MapSize, pixels, FilterMode.Bilinear);
        }

        public static Texture2D BakeCompassCard()
        {
            const int size = 256;
            var pixels = new Color32[size * size];
            var face = new Color32(232, 226, 205, 255);
            var rim = new Color32(30, 30, 32, 255);
            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float r = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                pixels[y * size + x] = r < c - 6f ? face : rim;
            }

            for (int degrees = 0; degrees < 360; degrees += 10)
            {
                var direction = Bearing.MapDirection(degrees);
                float inner = degrees % 30 == 0 ? c - 30f : c - 20f;
                Line(pixels, size, ToCard(c, direction, inner), ToCard(c, direction, c - 8f), Ink);
            }
            string[] cardinals = { "N", "E", "S", "W" };
            for (int i = 0; i < 4; i++)
            {
                var at = ToCard(c, Bearing.MapDirection(i * 90f), c - 50f);
                MapFont.DrawCentered(pixels, size, size, at.x, at.y, cardinals[i], 3, i == 0 ? Red : Ink);
            }
            for (int degrees = 30; degrees < 360; degrees += 30)
            {
                if (degrees % 90 == 0) continue;
                var at = ToCard(c, Bearing.MapDirection(degrees), c - 46f);
                MapFont.DrawCentered(pixels, size, size, at.x, at.y, (degrees / 10).ToString(), 2, Ink);
            }
            return Save("CompassCard", size, pixels, FilterMode.Bilinear);
        }

        static Vector2Int ToCard(float center, Vector2 direction, float radius) =>
            new(Mathf.RoundToInt(center + direction.x * radius), Mathf.RoundToInt(center + direction.y * radius));

        static Vector2 ToWorld(int x, int y) => new((x / (float)MapSize - 0.5f) * WorldSize, (y / (float)MapSize - 0.5f) * WorldSize);

        static Vector2Int ToPixel(Vector3 world) =>
            new(Mathf.RoundToInt((world.x / WorldSize + 0.5f) * MapSize), Mathf.RoundToInt((world.z / WorldSize + 0.5f) * MapSize));

        static Texture2D Save(string name, int size, Color32[] pixels, FilterMode filter)
        {
            Directory.CreateDirectory(Folder);
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            string path = $"{Folder}/{name}.png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.isReadable = true; // PaperMap copies the printed pixels to draw pencil marks over them
            importer.mipmapEnabled = false;
            importer.filterMode = filter;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = size;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ---------------------------------------------------------------- raster helpers

        static void Plot(Color32[] pixels, int x, int y, Color32 color) => Plot(pixels, MapSize, x, y, color);

        static void Plot(Color32[] pixels, int size, int x, int y, Color32 color)
        {
            if (x < 0 || y < 0 || x >= size || y >= size) return;
            pixels[y * size + x] = color;
        }

        static void Line(Color32[] pixels, Vector2Int a, Vector2Int b, Color32 color) => Line(pixels, MapSize, a, b, color);

        static void Line(Color32[] pixels, int size, Vector2Int a, Vector2Int b, Color32 color)
        {
            int steps = Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y), 1);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int x = Mathf.RoundToInt(Mathf.Lerp(a.x, b.x, t)), y = Mathf.RoundToInt(Mathf.Lerp(a.y, b.y, t));
                Plot(pixels, size, x, y, color);
                Plot(pixels, size, x + 1, y, color);
            }
        }

        static void DashedLine(Color32[] pixels, Vector2Int a, Vector2Int b, Color32 color)
        {
            int steps = Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y), 1);
            for (int i = 0; i <= steps; i++)
            {
                if (i / 6 % 2 == 1) continue;
                float t = i / (float)steps;
                Plot(pixels, Mathf.RoundToInt(Mathf.Lerp(a.x, b.x, t)), Mathf.RoundToInt(Mathf.Lerp(a.y, b.y, t)), color);
            }
        }

        static void Disc(Color32[] pixels, int cx, int cy, int radius, Color32 color)
        {
            for (int y = -radius; y <= radius; y++)
            for (int x = -radius; x <= radius; x++)
                if (x * x + y * y <= radius * radius) Plot(pixels, cx + x, cy + y, color);
        }

        static void Triangle(Color32[] pixels, int cx, int cy, int size, Color32 color)
        {
            var top = new Vector2Int(cx, cy + size);
            var left = new Vector2Int(cx - size, cy - size * 2 / 3);
            var right = new Vector2Int(cx + size, cy - size * 2 / 3);
            Line(pixels, top, left, color);
            Line(pixels, left, right, color);
            Line(pixels, right, top, color);
        }

        static void Rect(Color32[] pixels, int x, int y, int width, int height, Color32 color, bool fill)
        {
            for (int j = 0; j < height; j++)
            for (int i = 0; i < width; i++)
                if (fill || i == 0 || j == 0 || i == width - 1 || j == height - 1)
                    Plot(pixels, x + i, y + j, color);
        }
    }
}
