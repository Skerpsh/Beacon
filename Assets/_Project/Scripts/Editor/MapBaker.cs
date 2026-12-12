using System.Collections.Generic;
using System.IO;
using Beacon.Navigation;
using Beacon.World;
using UnityEditor;
using UnityEngine;

namespace Beacon.EditorTools
{
    /// <summary>What the 1979 survey map shows. Collected while the scene is built so map and world agree.</summary>
    public sealed class MapFeatures
    {
        public readonly List<(string id, Vector3 position)> Towers = new();
        public readonly List<Footprint> Houses = new();
        public Vector3 Hut;
    }

    /// <summary>
    /// Prints the district survey map (contours, hill shading, cover, water, roads, names, grid, towers) and
    /// the compass card into PNG assets. Both are regenerated on every scene build.
    /// </summary>
    public static class MapBaker
    {
        public const float WorldSize = Valley.Size;
        const float GridStep = 200f;
        const int MapSize = 1024;
        const string Folder = "Assets/_Project/Art/Map";

        static readonly Color32 Paper = new(226, 214, 184, 255);
        static readonly Color32 Contour = new(160, 112, 72, 255);
        static readonly Color32 IndexContour = new(122, 80, 48, 255);
        static readonly Color32 Forest = new(206, 214, 176, 255);
        static readonly Color32 Plantation = new(176, 192, 150, 255);
        static readonly Color32 Open = new(236, 220, 170, 255);
        static readonly Color32 WaterFill = new(168, 196, 206, 255);
        static readonly Color32 WaterInk = new(52, 98, 140, 255);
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
                heights[y * MapSize + x] = Valley.Height(world.x, world.y);
            }
            float metresPerPixel = WorldSize / MapSize;

            // Paper, hill shading from the north-west, contours every 5 m (bold every 25 m).
            for (int y = 0; y < MapSize; y++)
            for (int x = 0; x < MapSize; x++)
            {
                int i = y * MapSize + x;
                float h = heights[i];
                float hx = heights[y * MapSize + Mathf.Min(x + 1, MapSize - 1)] - h;
                float hy = heights[Mathf.Min(y + 1, MapSize - 1) * MapSize + x] - h;
                float shade = 1f + (hx - hy) * 0.35f / (metresPerPixel / 0.88f);
                float fiber = 1f + ((float)random.NextDouble() - 0.5f) * 0.05f;
                var world = ToWorld(x, y);
                var cover = Valley.CoverAt(world.x, world.y);
                var c = (Color)CoverColor(cover, x, y) * Mathf.Clamp(shade * fiber, 0.8f, 1.08f);
                c.a = 1f;
                pixels[i] = c;
                if (cover == Cover.Water) continue;

                // Gråberget's faces: dense ink hatching where the ground is steeper than ~45 degrees.
                if (Mathf.Max(Mathf.Abs(hx), Mathf.Abs(hy)) / metresPerPixel > 1f && (x + y) % 3 == 0)
                {
                    pixels[i] = Ink;
                    continue;
                }

                int band = Mathf.FloorToInt(h / 5f);
                int right = Mathf.FloorToInt(heights[y * MapSize + Mathf.Min(x + 1, MapSize - 1)] / 5f);
                int up = Mathf.FloorToInt(heights[Mathf.Min(y + 1, MapSize - 1) * MapSize + x] / 5f);
                if (band != right || band != up)
                    pixels[i] = Mathf.Max(band, Mathf.Max(right, up)) % 5 == 0 ? IndexContour : Contour;
            }

            // The 200 m grid, printed under everything else.
            int cells = Mathf.RoundToInt(WorldSize / GridStep);
            for (int i = 1; i < cells; i++)
            {
                int line = Mathf.RoundToInt(i * MapSize / (float)cells);
                for (int k = 0; k < MapSize; k += 2)
                {
                    Plot(pixels, line, k, Grid);
                    Plot(pixels, k, line, Grid);
                }
            }

            // Roads as on a Swedish terrain map: the main road heavy, the village road lighter, forest tracks dashed.
            // Lillsela's buildings as they stand. (The power line runs beside the main road, too close to print apart.)
            foreach (var road in Valley.Roads)
            {
                float radius = road.Kind switch { RoadKind.Main => 1.6f, RoadKind.Village => 1.1f, _ => 0.7f };
                for (int i = 1; i < road.Points.Length; i++)
                {
                    // Tracks: 12 m dashes with 8 m gaps.
                    if (road.Kind == RoadKind.Track && road.Distances[i - 1] % 20f > 12f) continue;
                    Stroke(pixels, ToMap(road.Points[i - 1]), ToMap(road.Points[i]), radius, Ink);
                }
            }
            var across = new Vector2(-Valley.BridgeAxis.y, Valley.BridgeAxis.x) * 6f;
            var span = Valley.BridgeAxis * (Valley.BridgeHalfLength + 4f) * MapSize / WorldSize;
            foreach (float side in new[] { -1f, 1f })
                Stroke(pixels, ToMap(Valley.Bridge) - span + across * side, ToMap(Valley.Bridge) + span + across * side, 0.7f, Ink);
            foreach (var house in features.Houses) Footprint(pixels, house, Ink);

            // Place names, Swedish, as surveyed. Water names in blue.
            Label(pixels, new Vector2(Valley.Village.x - 60f, Valley.Village.y + 60f), "LILLSELA", Ink, 3);
            Label(pixels, new Vector2(Valley.RiverX(-100f) - 110f, -100f), "RÖDÅN", WaterInk, 3); // the far bank is too narrow for it
            Label(pixels, new Vector2(-420f, 845f), "GRÅBERGET", Ink, 3); // under the cliffs: the grid letters run along the top
            Label(pixels, new Vector2(-300f, -600f), "STORMYREN", Ink, 3);
            Label(pixels, new Vector2(150f, -905f), "MÖRKVATTNET", WaterInk, 3);

            // Letters across the top and numbers down the left of the 200 m grid.
            for (int i = 0; i < cells; i++)
            {
                int center = Mathf.RoundToInt((i + 0.5f) * MapSize / cells);
                Text(pixels, center, MapSize - 30, ((char)('A' + i)).ToString(), 3, Ink, centered: true);
                Text(pixels, 30, MapSize - center, (i + 1).ToString(), 3, Ink, centered: true);
            }

            var hut = ToPixel(features.Hut);
            Rect(pixels, hut.x - 4, hut.y - 4, 8, 8, Ink, fill: true);
            Text(pixels, hut.x - 10 - MapFont.Width("HUT", 3), hut.y + 2, "HUT", 3, Ink); // left: T-01 is right beside it

            foreach (var (id, position) in features.Towers)
            {
                var p = ToPixel(position);
                Triangle(pixels, p.x, p.y, 9, Red);
                Disc(pixels, p.x, p.y, 1, Red);
                Text(pixels, p.x + 13, p.y - 8, id, 3, Red);
            }

            // Title block, scale bar, north arrow, frame.
            // (Clear of the row numbers down the left edge.)
            Rect(pixels, 60, 36, 400, 92, Paper, fill: true);
            Rect(pixels, 60, 36, 400, 92, Ink, fill: false);
            MapFont.Draw(pixels, MapSize, MapSize, 74, 96, "DISTRICT 7  RÖDÅDALEN", 3, Ink);
            MapFont.Draw(pixels, MapSize, MapSize, 74, 72, "RELAY NETWORK SURVEY 1979", 2, Ink);
            int bar = Mathf.RoundToInt(GridStep / WorldSize * MapSize);
            Rect(pixels, 74, 48, bar, 5, Ink, fill: true);
            MapFont.Draw(pixels, MapSize, MapSize, 82 + bar, 46, "200 M", 2, Ink);

            int nx = MapSize - 70, ny = MapSize - 120;
            Line(pixels, new Vector2Int(nx, ny), new Vector2Int(nx, ny + 60), Ink);
            Line(pixels, new Vector2Int(nx, ny + 60), new Vector2Int(nx - 10, ny + 42), Ink);
            Line(pixels, new Vector2Int(nx, ny + 60), new Vector2Int(nx + 10, ny + 42), Ink);
            MapFont.DrawCentered(pixels, MapSize, MapSize, nx, ny - 14, "N", 3, Ink);

            for (int b = 0; b < 3; b++) Rect(pixels, 8 + b, 8 + b, MapSize - 16 - 2 * b, MapSize - 16 - 2 * b, Ink, fill: false);

            return Save("DistrictMap", MapSize, pixels, FilterMode.Trilinear);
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
            return Save("CompassCard", size, pixels, FilterMode.Trilinear);
        }

        static Color32 CoverColor(Cover cover, int x, int y) => cover switch
        {
            Cover.Water => WaterFill,
            Cover.Open => Open,
            // Bog: open ground with short blue dashes, as on Swedish terrain maps.
            Cover.Bog => y % 6 == 0 && x % 8 < 5 ? WaterInk : Open,
            Cover.Plantation => (x + y) % 5 == 0 ? Forest : Plantation,
            _ => Forest,
        };

        static void Label(Color32[] pixels, Vector2 world, string text, Color32 color, int scale)
        {
            var p = ToPixel(new Vector3(world.x, 0f, world.y));
            Text(pixels, p.x, p.y, text, scale, color, centered: true);
        }

        /// <summary>Lettering with a paper-coloured halo, so it stays readable over contours, hatching and grid.</summary>
        static void Text(Color32[] pixels, int x, int y, string text, int scale, Color32 color, bool centered = false)
        {
            if (centered)
            {
                x -= MapFont.Width(text, scale) / 2;
                y -= MapFont.GlyphHeight * scale / 2;
            }
            for (int dy = -2; dy <= 2; dy++)
            for (int dx = -2; dx <= 2; dx++)
                if (dx * dx + dy * dy <= 5) MapFont.Draw(pixels, MapSize, MapSize, x + dx, y + dy, text, scale, Paper);
            MapFont.Draw(pixels, MapSize, MapSize, x, y, text, scale, color);
        }

        static Vector2 ToMap(Vector2 world) => new((world.x / WorldSize + 0.5f) * MapSize, (world.y / WorldSize + 0.5f) * MapSize);

        /// <summary>A line of the given half width (in pixels), drawn with a round brush.</summary>
        static void Stroke(Color32[] pixels, Vector2 a, Vector2 b, float radius, Color32 color)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) * 2f));
            for (int i = 0; i <= steps; i++) Dot(pixels, Vector2.Lerp(a, b, i / (float)steps), radius, color);
        }

        static void Dot(Color32[] pixels, Vector2 center, float radius, Color32 color)
        {
            int r = Mathf.CeilToInt(radius);
            int cx = Mathf.RoundToInt(center.x), cy = Mathf.RoundToInt(center.y);
            for (int y = cy - r; y <= cy + r; y++)
            for (int x = cx - r; x <= cx + r; x++)
            {
                float dx = x - center.x, dy = y - center.y;
                if (dx * dx + dy * dy <= radius * radius + 0.25f) Plot(pixels, x, y, color);
            }
        }

        static void Footprint(Color32[] pixels, Footprint house, Color32 color)
        {
            var c = ToMap(house.Center);
            int r = Mathf.CeilToInt(Mathf.Max(house.Size.x, house.Size.y) * MapSize / WorldSize);
            float metres = WorldSize / MapSize;
            for (int y = (int)c.y - r; y <= (int)c.y + r; y++)
            for (int x = (int)c.x - r; x <= (int)c.x + r; x++)
            {
                var world = new Vector2((x + 0.5f) / MapSize - 0.5f, (y + 0.5f) / MapSize - 0.5f) * WorldSize;
                if (house.Contains(world, metres * 0.5f)) Plot(pixels, x, y, color);
            }
        }

        static Vector2Int ToCard(float center, Vector2 direction, float radius) =>
            new(Mathf.RoundToInt(center + direction.x * radius), Mathf.RoundToInt(center + direction.y * radius));

        static Vector2 ToWorld(int x, int y) => new((x / (float)MapSize - 0.5f) * WorldSize, (y / (float)MapSize - 0.5f) * WorldSize);

        static Vector2Int ToPixel(Vector3 world) =>
            new(Mathf.RoundToInt((world.x / WorldSize + 0.5f) * MapSize), Mathf.RoundToInt((world.z / WorldSize + 0.5f) * MapSize));

        static Texture2D Save(string name, int size, Color32[] pixels, FilterMode filter) => SaveTexture(name, size, size, pixels, filter);

        /// <summary>Writes pixels to a PNG under Art/Map (sub-folders allowed in the name) and imports it uncompressed.</summary>
        public static Texture2D SaveTexture(string name, int width, int height, Color32[] pixels, FilterMode filter)
        {
            string path = $"{Folder}/{name}.png";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.isReadable = true; // PaperMap copies the printed pixels to draw pencil marks over them
            importer.mipmapEnabled = true; // seen from across the hut or at arm's length, print would shimmer without
            importer.filterMode = filter;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = Mathf.Max(width, height);
            importer.npotScale = TextureImporterNPOTScale.None;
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
