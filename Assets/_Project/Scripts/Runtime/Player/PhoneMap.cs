using System.Collections.Generic;
using UnityEngine;

namespace Beacon.Player
{
    /// <summary>
    /// What the phone's maps app kept from the trip north: a corridor of tiles along the railway from Gothenburg to
    /// Östersund, loaded while there was still coverage. Everything else, the valley included, was never downloaded.
    /// Pixels are top-down here, (0, 0) the north-west corner, in an equirectangular projection squeezed east-west.
    /// </summary>
    public static class PhoneMap
    {
        const float North = 64.2f, South = 57.2f, West = 10.6f, East = 16.2f, PerDegree = 90f, LonScale = 0.5f, Corridor = 14f;
        /// <summary>The middle of the valley's map, as a GPS would put it: east of Storlien, a few kilometres from the border.</summary>
        const float ValleyLat = 63.42f, ValleyLon = 12.62f;

        public static readonly int Width = Mathf.RoundToInt((East - West) * PerDegree * LonScale), Height = Mathf.RoundToInt((North - South) * PerDegree);

        public static readonly Color32 Missing = new(214, 214, 210, 255), MissingGrid = new(198, 198, 194, 255);
        static readonly Color32 Land = new(242, 238, 226, 255), Norway = new(232, 230, 222, 255), Water = new(166, 198, 228, 255),
            Rail = new(96, 96, 108, 255), Border = new(170, 130, 170, 255);

        /// <summary>The train's stops, south to north.</summary>
        public static readonly (string name, float lat, float lon)[] Stops =
        {
            ("GÖTEBORG", 57.71f, 11.97f), ("TROLLHÄTTAN", 58.28f, 12.29f), ("KARLSTAD", 59.38f, 13.50f),
            ("MORA", 61.00f, 14.54f), ("SVEG", 62.03f, 14.36f), ("ÖSTERSUND", 63.18f, 14.64f),
        };

        static readonly (float lat, float lon)[] Coast = { (57.2f, 12.25f), (57.5f, 12.05f), (57.71f, 11.85f), (58.0f, 11.75f), (58.35f, 11.4f), (58.9f, 11.15f), (59.1f, 11.0f) };
        static readonly (float lat, float lon)[] Frontier =
        {
            (59.1f, 11.4f), (59.6f, 11.8f), (60.1f, 12.5f), (60.9f, 12.6f), (61.6f, 12.3f), (62.3f, 12.2f), (63.0f, 12.15f), (63.3f, 12.1f), (63.8f, 12.6f), (64.2f, 13.2f),
        };
        static readonly (float lat, float lon, float rLat, float rLon)[] Lakes =
        {
            (58.95f, 13.35f, 0.38f, 0.75f), (59.15f, 12.75f, 0.25f, 0.4f), (58.35f, 14.55f, 0.55f, 0.14f), (60.88f, 14.78f, 0.1f, 0.25f), (63.15f, 14.35f, 0.16f, 0.3f),
        };

        static Color32[] image;
        /// <summary>Top-down, Width × Height.</summary>
        public static Color32[] Image => image ??= Build();

        public static Vector2 ToPixel(float lat, float lon) => new((lon - West) * PerDegree * LonScale, (North - lat) * PerDegree);

        /// <summary>A point in the valley as latitude and longitude; the valley's map is centred on the world origin, north up.</summary>
        public static (float lat, float lon) LatLon(Vector3 world) =>
            (ValleyLat + world.z / 111320f, ValleyLon + world.x / (111320f * Mathf.Cos(ValleyLat * Mathf.Deg2Rad)));

        public static Color32 MissingAt(int x, int y) => x % 16 == 0 || y % 16 == 0 ? MissingGrid : Missing;

        public static bool Downloaded(Vector2 pixel)
        {
            var route = Route();
            for (int i = 1; i < route.Count; i++)
                if (DistanceToSegment(pixel, route[i - 1], route[i]) < Corridor) return true;
            return false;
        }

        static List<Vector2> route;
        static List<Vector2> Route()
        {
            if (route != null) return route;
            route = new List<Vector2>();
            foreach (var stop in Stops) route.Add(ToPixel(stop.lat, stop.lon));
            return route;
        }

        static Color32[] Build()
        {
            var pixels = new Color32[Width * Height];
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                var pixel = new Vector2(x + 0.5f, y + 0.5f);
                float lat = North - pixel.y / PerDegree, lon = West + pixel.x / (PerDegree * LonScale);
                Color32 color;
                if (!Downloaded(pixel)) color = MissingAt(x, y);
                else if (lat < 59.1f && lon < Along(Coast, lat)) color = Water;
                else if (InLake(lat, lon)) color = Water;
                else if (lat >= 59.1f && lon < Along(Frontier, lat)) color = Norway;
                else color = Land;
                pixels[y * Width + x] = color;
            }

            // The border, dashed, where it crosses the corridor.
            for (int i = 1; i < Frontier.Length; i++)
                Line(pixels, ToPixel(Frontier[i - 1].lat, Frontier[i - 1].lon), ToPixel(Frontier[i].lat, Frontier[i].lon), Border, dashed: true);
            var stops = Route();
            for (int i = 1; i < stops.Count; i++) Line(pixels, stops[i - 1], stops[i], Rail, dashed: false);
            return pixels;
        }

        static void Line(Color32[] pixels, Vector2 a, Vector2 b, Color32 color, bool dashed)
        {
            int steps = Mathf.CeilToInt(Vector2.Distance(a, b));
            for (int s = 0; s <= steps; s++)
            {
                if (dashed && s % 6 > 2) continue;
                var p = Vector2.Lerp(a, b, s / (float)Mathf.Max(1, steps));
                for (int dy = 0; dy < 2; dy++)
                for (int dx = 0; dx < 2; dx++)
                {
                    int x = (int)p.x + dx, y = (int)p.y + dy;
                    if (x < 0 || y < 0 || x >= Width || y >= Height) continue;
                    if (pixels[y * Width + x].Equals(Missing) || pixels[y * Width + x].Equals(MissingGrid)) continue;
                    pixels[y * Width + x] = color;
                }
            }
        }

        static bool InLake(float lat, float lon)
        {
            foreach (var lake in Lakes)
            {
                float dy = (lat - lake.lat) / lake.rLat, dx = (lon - lake.lon) / lake.rLon;
                if (dx * dx + dy * dy < 1f) return true;
            }
            return false;
        }

        /// <summary>The longitude of a south-to-north polyline at a latitude.</summary>
        static float Along((float lat, float lon)[] line, float lat)
        {
            if (lat <= line[0].lat) return line[0].lon;
            for (int i = 1; i < line.Length; i++)
                if (lat <= line[i].lat)
                    return Mathf.Lerp(line[i - 1].lon, line[i].lon, Mathf.InverseLerp(line[i - 1].lat, line[i].lat, lat));
            return line[^1].lon;
        }

        static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }
    }
}
