using System.Collections.Generic;
using UnityEngine;

namespace Beacon.World
{
    /// <summary>What covers the ground at a point, as the survey map prints it.</summary>
    public enum Cover
    {
        Forest,
        Open,
        Bog,
        Water,
    }

    /// <summary>One scattered object: a tree, a young spruce or a boulder.</summary>
    public struct Scatter
    {
        public byte Kind;
        public Vector3 Position;
        public float Scale;
        public float Yaw;
    }

    /// <summary>A building's outline on the ground. Its front (local +Z) faces <see cref="Yaw"/> degrees clockwise from north.</summary>
    public readonly struct Footprint
    {
        public readonly string Name;
        public readonly Vector2 Center;
        /// <summary>Width along the front, depth front to back.</summary>
        public readonly Vector2 Size;
        public readonly float Yaw;

        public Footprint(string name, Vector2 center, Vector2 size, float yaw)
        {
            Name = name;
            Center = center;
            Size = size;
            Yaw = yaw;
        }

        /// <summary>World position of a point in the building's own frame (x along the front, y toward the front).</summary>
        public Vector2 ToWorld(Vector2 local) => Center + Valley.Rotate(local, -Yaw);

        public bool Contains(Vector2 point, float margin)
        {
            var local = Valley.Rotate(point - Center, Yaw);
            return Mathf.Abs(local.x) < Size.x * 0.5f + margin && Mathf.Abs(local.y) < Size.y * 0.5f + margin;
        }
    }

    /// <summary>
    /// Rödådalen as pure math: terrain height, water, bog, roads, sites, buildings and the forest scatter.
    /// The editor builds the terrain and prints the map from it, the runtime grows the forest from it,
    /// so world and map always agree. Origin is T-01 by the hut; +X is east, +Z is north.
    /// Bounds: Gråberget cliffs north and west, Rödån and its steep far bank east, Mörkvattnet and Stormyren south.
    /// <see cref="Height"/> is the smooth shape; <see cref="SurfaceHeight"/> is the terrain mesh actually built
    /// from it, and everything placed on the ground uses that.
    /// </summary>
    public static partial class Valley
    {
        public const float Size = 2000f;
        public const float Half = Size * 0.5f;

        /// <summary>The square of the map's 200 m grid that holds a point: letters west to east, numbers north to south.</summary>
        public static string GridRef(float x, float z)
        {
            int column = Mathf.FloorToInt((x + Half) / 200f), row = Mathf.FloorToInt((Half - z) / 200f) + 1;
            return column is >= 0 and < 10 && row is >= 1 and <= 10 ? $"{(char)('A' + column)}{row}" : "off map";
        }
        /// <summary>Terrain is built a little past the playable square so the horizon is never empty.</summary>
        public const float TerrainSize = 2400f;
        /// <summary>The terrain mesh is a grid of this many cells a side.</summary>
        public const int TerrainCells = 300;
        public const float TerrainCell = TerrainSize / TerrainCells;
        public const float LakeLevel = 2f;
        /// <summary>Mörkvattnet's basin lies south of this line; low ground further north stays dry.</summary>
        public const float LakeNorth = -380f;
        /// <summary>Water deeper than this is blocked by the shore walls.</summary>
        public const float WadeDepth = 0.6f;

        public const byte Spruce = 0, Pine = 1, YoungSpruce = 2, Boulder = 3, BogPine = 4;
        public const int KindCount = 5;

        public static readonly (string id, Vector2 position)[] TowerSites =
        {
            ("T-01", new Vector2(0f, 0f)),
            ("T-02", new Vector2(-420f, -160f)),
            ("T-03", new Vector2(150f, -430f)),
            ("T-04", new Vector2(330f, 390f)),
            ("T-05", new Vector2(-80f, 620f)),
            ("T-06", new Vector2(-560f, 470f)),
            ("T-07", new Vector2(-700f, -60f)),
            ("T-08", new Vector2(-470f, -420f)),
            ("T-09", new Vector2(600f, -260f)),
            ("T-10", new Vector2(480f, 760f)),
        };

        /// <summary>The mast on no chart, below Gråberget in the north-west.</summary>
        public static readonly Vector2 UnlistedSite = new(-760f, 740f);

        /// <summary>The keeper's hut beside T-01; its door faces the tower.</summary>
        public static readonly Vector2 Hut = new(-8.5f, 12f);

        /// <summary>Lillsela's yard, where the village road ends.</summary>
        public static readonly Vector2 Village = new(690f, 540f);

        /// <summary>Lillsela around its yard, every front facing it: Per's house, two cottages, the barn and a woodshed.</summary>
        public static readonly Footprint[] Buildings =
        {
            Facing("Per's house", Village + new Vector2(-17f, 12f), new Vector2(10f, 7f)),
            Facing("Cottage", Village + new Vector2(6f, 21f), new Vector2(8f, 6f)),
            Facing("Cottage", Village + new Vector2(22f, 4f), new Vector2(7f, 5.5f)),
            Facing("Barn", Village + new Vector2(14f, -19f), new Vector2(14f, 8f)),
            Facing("Woodshed", Village + new Vector2(-22f, -4f), new Vector2(5f, 4f)),
        };

        static Footprint Facing(string name, Vector2 center, Vector2 size)
        {
            var toYard = Village - center;
            return new Footprint(name, center, size, Mathf.Atan2(toYard.x, toYard.y) * Mathf.Rad2Deg);
        }

        /// <summary>Levelled ground: the hut and T-01, Lillsela, and a small pad under every other mast.</summary>
        static readonly (Vector2 center, float radius, float blend)[] Pads = BuildPads();

        static (Vector2, float, float)[] BuildPads()
        {
            var pads = new List<(Vector2, float, float)> { (Vector2.zero, 35f, 45f), (Village, 42f, 30f), (UnlistedSite, 8f, 14f) };
            for (int i = 1; i < TowerSites.Length; i++) pads.Add((TowerSites[i].position, 8f, 14f));
            return pads.ToArray();
        }

        /// <summary>Gravel underfoot: the hut yard, Lillsela's yard and the foot of every mast.</summary>
        public static readonly (Vector2 center, float radius)[] GravelYards = BuildYards();

        static (Vector2, float)[] BuildYards()
        {
            var yards = new (Vector2, float)[TowerSites.Length + 3];
            yards[0] = (new Vector2(0f, 14f), 11f);
            yards[1] = (Village, 11f);
            yards[2] = (UnlistedSite, 4.5f);
            for (int i = 0; i < TowerSites.Length; i++) yards[i + 3] = (TowerSites[i].position, 4.5f);
            return yards;
        }

        static readonly (Vector2 center, Vector2 size, float angle)[] ClearCuts =
        {
            (new Vector2(-250f, 280f), new Vector2(170f, 110f), 20f),
            (new Vector2(260f, -220f), new Vector2(150f, 120f), -15f),
            (new Vector2(-620f, -240f), new Vector2(120f, 110f), 40f),
            (new Vector2(380f, 560f), new Vector2(110f, 150f), 5f),
        };


        static readonly Vector2 BogCenter = new(-300f, -620f);
        static readonly Vector2 BogRadii = new(330f, 130f);

        /// <summary>Wooded islets in Mörkvattnet: x, how far south of <see cref="Shore"/>, radius and height of the top.</summary>
        static readonly (float x, float offshore, float radius, float top)[] Islands =
        {
            (150f, 105f, 20f, 3f), (-120f, 150f, 38f, 6f), (-470f, 95f, 24f, 3.5f), (430f, 120f, 28f, 4.5f), (-760f, 120f, 26f, 4f),
        };

        // ---------------------------------------------------------------- water

        /// <summary>Centre line of Rödån, flowing south into Mörkvattnet.</summary>
        public static float RiverX(float z) => 785f + 35f * Mathf.Sin(z * 0.005f + 1f) + 15f * Mathf.Sin(z * 0.013f + 2f);

        public static float RiverLevel(float z) => Mathf.Lerp(LakeLevel, 7f, Mathf.InverseLerp(-760f, 1100f, z));

        /// <summary>Northern shore of Mörkvattnet.</summary>
        public static float Shore(float x) => -790f + 40f * Mathf.Sin(x * 0.004f + 0.7f) + 30f * (Mathf.PerlinNoise(x * 0.008f, 3.3f) - 0.5f);

        /// <summary>Inside the river's carved channel, where its surface is the water level.</summary>
        static bool InRiverReach(float x, float z) => z > Shore(x) - 20f && Mathf.Abs(x - RiverX(z)) < 20f;

        /// <summary>Surface height of whatever water could lie here: the river in its channel, the lake in its basin.</summary>
        public static float WaterLevel(float x, float z) =>
            InRiverReach(x, z) ? RiverLevel(z) : z < LakeNorth ? LakeLevel : float.NegativeInfinity;

        /// <summary>How deep the water stands over the terrain as built (negative on dry ground).</summary>
        public static float WaterDepth(float x, float z) => WaterLevel(x, z) - SurfaceHeight(x, z);

        // ---------------------------------------------------------------- height

        /// <summary>The smooth shape of the valley. Place things with <see cref="SurfaceHeight"/> instead.</summary>
        public static float Height(float x, float z)
        {
            float h = Settled(x, z);

            float shore = z - Shore(x);
            h = Mathf.Lerp(LakeLevel - 6f, h, Smooth(-40f, 120f, shore));

            // Stormyren's peat ends at the lake in a low bank rather than sliding gently under it.
            float bog = Smooth(1f, 0.75f, Ellipse(x, z, BogCenter, BogRadii)) * Smooth(40f, 48f, shore);
            if (bog > 0f) h = Mathf.Lerp(h, BogSurface(x, z), bog);

            // Mörkvattnet's far shore, out of reach past the playable square: forested ground closes the view south.
            float farShore = z + 1060f - 25f * Mathf.Sin(x * 0.006f + 2f);
            if (farShore < 25f) h = Mathf.Lerp(h, LakeLevel + 2.5f + Mathf.PerlinNoise(x * 0.012f + 8f, z * 0.012f) * 9f, Smooth(25f, -25f, farShore));
            if (z < LakeNorth) h = Mathf.Max(h, Islet(x, z));

            // The walls that close the valley stand up out of whatever lies below them, the lake included.
            h += Walls(x, z);

            if (TryNearestRoad(x, z, out var road))
            {
                float flat = road.Road.FlatAt(road.Index);
                h = Mathf.Lerp(road.Height, h, Smooth(flat, flat + road.Road.ShoulderAt(road.Index), road.Distance));
            }

            float river = Mathf.Abs(x - RiverX(z));
            if (river < 22f && shore > -60f)
            {
                float level = RiverLevel(z);
                float bank = shore > 0f ? Mathf.Max(h, level + 1.2f) : h; // no banks out in the lake
                h = Mathf.Lerp(level - 2.5f, bank, Smooth(7f, 20f, river));
            }
            return h;
        }

        /// <summary>Hills, cliffs and levelled yards, before roads and water cut in.</summary>
        static float Settled(float x, float z)
        {
            float h = Raw(x, z);
            foreach (var (center, radius, blend) in Pads)
            {
                float dx = x - center.x, dz = z - center.y;
                if (dx * dx + dz * dz >= (radius + blend) * (radius + blend)) continue;
                h = Mathf.Lerp(Raw(center.x, center.y), h, Smooth(radius, radius + blend, Mathf.Sqrt(dx * dx + dz * dz)));
            }
            return h;
        }

        static float Raw(float x, float z)
        {
            float h = (z + Half) * 0.012f; // the valley falls gently south to the lake
            h += (Mathf.PerlinNoise(x * 0.0035f + 11f, z * 0.0035f + 7f) - 0.5f) * 36f;
            h += (Mathf.PerlinNoise(x * 0.011f + 3f, z * 0.011f + 19f) - 0.5f) * 10f;
            h += (Mathf.PerlinNoise(x * 0.045f + 5f, z * 0.045f + 9f) - 0.5f) * 1.4f;

            // Towers stand on knolls, so their decks see far.
            for (int i = 1; i < TowerSites.Length; i++) h += Knoll(x, z, TowerSites[i].position);
            h += Knoll(x, z, UnlistedSite);

            // Gråberget along the north and west edges, all but its main face (see Walls).
            h += Escarpment(x, z);

            // Hollows level out into flats above the river, so Rödån always runs below its banks.
            const float floor = 8.5f;
            return (h + floor + Mathf.Sqrt((h - floor) * (h - floor) + 9f)) * 0.5f;
        }

        static float NorthEdge(float x, float z) => Half - z + (Mathf.PerlinNoise(x * 0.006f, 51f) - 0.5f) * 70f;
        static float WestEdge(float x, float z) => x + Half + (Mathf.PerlinNoise(z * 0.006f, 77f) - 0.5f) * 70f;

        static float Knoll(float x, float z, Vector2 site)
        {
            float dx = x - site.x, dz = z - site.y;
            return 14f * Mathf.Exp(-(dx * dx + dz * dz) / (70f * 70f));
        }

        // ---------------------------------------------------------------- rock

        /// <summary>Distance from the edge of the world at which Gråberget's scree begins.</summary>
        const float Foot = 118f;
        const float LowerFace = Foot - 14f;

        /// <summary>How far a point lies from the foot of Gråberget's scree (negative on the scree and above it).</summary>
        public static float CliffFoot(float x, float z) => Rugged(x, z) - Foot;

        /// <summary>
        /// Distance from the north and west edges of the world, rounded where they meet in the north-west corner and
        /// roughened, so Gråberget's faces run in bays, buttresses and broken crags rather than along one line.
        /// </summary>
        static float Rugged(float x, float z)
        {
            float north = NorthEdge(x, z), west = WestEdge(x, z);
            float corner = Mathf.Max(80f - Mathf.Abs(north - west), 0f) / 80f;
            return Mathf.Min(north, west) - corner * corner * 20f
                   + (Mathf.PerlinNoise(x * 0.03f + 17f, z * 0.03f + 23f) - 0.5f) * 14f
                   + (Mathf.PerlinNoise(x * 0.13f + 5f, z * 0.13f + 9f) - 0.5f) * 8f;
        }

        /// <summary>
        /// Gråberget, all but its main face: forested foothills, a scree apron, in most places a lower face of up to 19 m
        /// and a ledge; above the main face a second ledge, an upper face in places, and the forested top.
        /// </summary>
        static float Escarpment(float x, float z)
        {
            float e = Rugged(x, z);
            if (e > Foot + 110f) return 0f;
            float along = x - z; // runs round the edge: up the west side, then east along the north
            float h = 14f * Smooth(Foot + 110f, Foot, e) + 7f * Smooth(Foot, LowerFace, e);
            if (e < LowerFace) h += Mathf.Max(0f, 24f * EdgeNoise(along, 1f) - 5f) + 0.08f * (LowerFace - e);
            float upper = MainFaceAt(along) - 10f - 20f * EdgeNoise(along, 4f);
            if (e < upper)
                h += Mathf.Max(0f, EdgeNoise(along, 5f) - 0.35f) * 30f + 0.06f * (upper - e)
                     + (Mathf.PerlinNoise(x * 0.02f, z * 0.02f) - 0.5f) * 10f * Smooth(upper, upper - 30f, e);
            return h;
        }

        /// <summary>Where Gråberget's main face stands: 6 to 28 m behind the lower face.</summary>
        static float MainFaceAt(float along) => LowerFace - 6f - 22f * EdgeNoise(along, 2f);

        static float EdgeNoise(float along, float row) => Mathf.PerlinNoise(along * (0.008f + 0.002f * row), row * 3.7f);

        /// <summary>
        /// The rock that closes the valley, each wall rising in a single step of at least 13 m: Gråberget's main face north
        /// and west, and the bluff over Rödån's far bank with its wooded ridge. Terrain vertices land either at the foot of a
        /// step or on top of it, so every triangle across one is steeper than anyone can climb (above 9.5 m over an 8 m cell).
        /// </summary>
        static float Walls(float x, float z)
        {
            float h = 0f;
            float along = x - z;
            if (Rugged(x, z) < MainFaceAt(along)) h += 14f + 10f * EdgeNoise(along, 3f);

            // The far bank: rock 14 to 18 m over the water's edge, then wooded ground at that height. The road's cutting
            // through it keeps to the lie of the land below, so its walls stay the bluff's height.
            float east = x - RiverX(z) - 23f - 3f * Mathf.PerlinNoise(z * 0.05f, 31f);
            if (east > 0f)
                h += 14f + 4f * Mathf.PerlinNoise(z * 0.012f, 41f)
                     + (Mathf.PerlinNoise(x * 0.02f + 5f, z * 0.02f + 9f) - 0.5f) * 2f * Smooth(0f, 30f, east);
            return h;
        }

        // ---------------------------------------------------------------- bog and lake

        /// <summary>
        /// Stormyren: hummocks of moss and sedge half a metre proud of the water, and pools sunk half a metre into it.
        /// The lake's surface runs under the whole bog, so no ground may lie level with it or the two flicker.
        /// </summary>
        static float BogSurface(float x, float z)
        {
            float hummocks = LakeLevel + 0.5f + (Mathf.PerlinNoise(x * 0.09f + 40f, z * 0.09f) - 0.5f) * 0.4f;
            float pool = Mathf.PerlinNoise(x * 0.02f + 70f, z * 0.02f + 30f);
            return Mathf.Lerp(hummocks, LakeLevel - 0.5f, Smooth(0.63f, 0.67f, pool));
        }

        /// <summary>Ground of Mörkvattnet's islets: rounded domes with ragged outlines, rising from the lake bed.</summary>
        static float Islet(float x, float z)
        {
            float h = float.NegativeInfinity;
            foreach (var (ix, offshore, radius, top) in Islands)
            {
                float dx = x - ix, dz = z - (Shore(ix) - offshore);
                if (dx * dx + dz * dz > radius * radius * 2f) continue;
                float r = Mathf.Sqrt(dx * dx + dz * dz) / radius * (1f + 0.4f * (Mathf.PerlinNoise(x * 0.06f + ix, z * 0.06f) - 0.5f));
                h = Mathf.Max(h, LakeLevel - 3f + (top + 3f) * (1f - r * r));
            }
            return h;
        }

        // ---------------------------------------------------------------- the terrain as built

        static float[] grid;

        /// <summary>X of terrain grid column <paramref name="i"/>; the mesh builder uses exactly this.</summary>
        public static float GridX(int i) => (i / (float)TerrainCells - 0.5f) * TerrainSize;
        public static float GridZ(int j) => GridX(j);

        /// <summary>Height of terrain vertex (i, j), cached on first use.</summary>
        public static float GridHeight(int i, int j) => (grid ??= BuildGrid())[j * (TerrainCells + 1) + i];

        static float[] BuildGrid()
        {
            int n = TerrainCells + 1;
            var heights = new float[n * n];
            for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
                heights[j * n + i] = Height(GridX(i), GridZ(j));
            return heights;
        }

        /// <summary>
        /// Height of the terrain mesh, triangle for triangle: what you see and walk on.
        /// Each grid cell is split along the diagonal from (i + 1, j) to (i, j + 1).
        /// </summary>
        public static float SurfaceHeight(float x, float z)
        {
            float u = (x / TerrainSize + 0.5f) * TerrainCells, v = (z / TerrainSize + 0.5f) * TerrainCells;
            int i = Mathf.Clamp(Mathf.FloorToInt(u), 0, TerrainCells - 1), j = Mathf.Clamp(Mathf.FloorToInt(v), 0, TerrainCells - 1);
            float fx = Mathf.Clamp01(u - i), fz = Mathf.Clamp01(v - j);
            float h10 = GridHeight(i + 1, j), h01 = GridHeight(i, j + 1);
            if (fx + fz <= 1f)
            {
                float h00 = GridHeight(i, j);
                return h00 + (h10 - h00) * fx + (h01 - h00) * fz;
            }
            float h11 = GridHeight(i + 1, j + 1);
            return h11 + (h01 - h11) * (1f - fx) + (h10 - h11) * (1f - fz);
        }

        /// <summary>Rise over run of the terrain as built, measured across a few metres.</summary>
        public static float Slope(float x, float z)
        {
            const float e = 2f;
            float dx = SurfaceHeight(x + e, z) - SurfaceHeight(x - e, z);
            float dz = SurfaceHeight(x, z + e) - SurfaceHeight(x, z - e);
            return Mathf.Sqrt(dx * dx + dz * dz) / (2f * e);
        }

        // ---------------------------------------------------------------- cover

        public static Cover CoverAt(float x, float z)
        {
            float depth = WaterDepth(x, z);
            if (depth > 0f) return InBog(x, z) && depth < WadeDepth ? Cover.Bog : Cover.Water;
            if (InBog(x, z)) return Cover.Bog;
            if (InAny(ClearCuts, x, z) || InPad(x, z, 0f) || TryNearestRoad(x, z, out var road) && road.Distance < road.Road.Flat) return Cover.Open;
            return Cover.Forest;
        }

        static bool InBog(float x, float z) => Ellipse(x, z, BogCenter, BogRadii) < 0.85f;

        static bool InPad(float x, float z, float margin)
        {
            foreach (var (center, radius, _) in Pads)
                if (Vector2.Distance(new Vector2(x, z), center) < radius + margin) return true;
            return false;
        }

        static bool InAny((Vector2 center, Vector2 size, float angle)[] areas, float x, float z)
        {
            foreach (var area in areas)
                if (InRect(area, x, z)) return true;
            return false;
        }

        static bool InRect((Vector2 center, Vector2 size, float angle) area, float x, float z)
        {
            var local = Rotate(new Vector2(x, z) - area.center, -area.angle);
            return Mathf.Abs(local.x) < area.size.x * 0.5f && Mathf.Abs(local.y) < area.size.y * 0.5f;
        }

        // ---------------------------------------------------------------- math

        static float Ellipse(float x, float z, Vector2 center, Vector2 radii)
        {
            float dx = (x - center.x) / radii.x, dz = (z - center.y) / radii.y;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>Rotates counter-clockwise by <paramref name="degrees"/> (map view, +Y north).</summary>
        internal static Vector2 Rotate(Vector2 v, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        static float Smooth(float from, float to, float value) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));
    }
}
