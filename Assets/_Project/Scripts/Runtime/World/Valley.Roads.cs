using System.Collections.Generic;
using UnityEngine;

namespace Beacon.World
{
    public enum RoadKind
    {
        /// <summary>The gravel road from the hut over Rödån and out of the valley.</summary>
        Main,
        /// <summary>The gravel road up to Lillsela.</summary>
        Village,
        /// <summary>An old forest track out to a mast: two ruts and grass.</summary>
        Track,
    }

    /// <summary>A road or forest track: a smooth centre line and the height of its running surface along it.</summary>
    public sealed class Road
    {
        public readonly string Name;
        public readonly RoadKind Kind;
        /// <summary>Half the width of the running surface.</summary>
        public readonly float HalfWidth;
        /// <summary>Points about two metres apart along the centre line.</summary>
        public readonly Vector2[] Points;
        /// <summary>Distance along the road at each point.</summary>
        public readonly float[] Distances;
        /// <summary>Running surface height at each point.</summary>
        public float[] Heights { get; internal set; }
        /// <summary>The road this one leaves from, or null if it starts in a yard (or is the main road).</summary>
        public readonly Road Parent;
        /// <summary>Half width of the levelled ground at each point: <see cref="Flat"/>, or more where the road runs in a cutting.</summary>
        internal float[] Flats;
        /// <summary>How far beyond the levelled strip the cut or fill blends back into the land, at each point.</summary>
        internal float[] Shoulders;

        public Road(string name, RoadKind kind, float halfWidth, Vector2[] points, Road parent = null)
        {
            Name = name;
            Kind = kind;
            HalfWidth = halfWidth;
            Points = points;
            Parent = parent;
            Distances = new float[points.Length];
            for (int i = 1; i < points.Length; i++) Distances[i] = Distances[i - 1] + Vector2.Distance(points[i - 1], points[i]);
        }

        /// <summary>Half width of the levelled strip: running surface, verges and ditches.</summary>
        public float Flat => HalfWidth + (Kind == RoadKind.Track ? 4f : 6f);
        public float Length => Distances[^1];
        public float FlatAt(int index) => Flats[index];
        public float ShoulderAt(int index) => Shoulders[index];

        /// <summary>Point, direction of travel and surface height at a distance along the road.</summary>
        public (Vector2 point, Vector2 direction, float height) At(float distance)
        {
            int hi = System.Array.BinarySearch(Distances, Mathf.Clamp(distance, 0f, Length));
            if (hi < 0) hi = ~hi;
            hi = Mathf.Clamp(hi, 1, Points.Length - 1);
            int lo = hi - 1;
            float t = Mathf.InverseLerp(Distances[lo], Distances[hi], distance);
            var direction = (Points[hi] - Points[lo]).normalized;
            return (Vector2.Lerp(Points[lo], Points[hi], t), direction, Mathf.Lerp(Heights[lo], Heights[hi], t));
        }

        /// <summary>Distance from the centre line (unclamped ends count as the end points).</summary>
        public float DistanceTo(Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 1; i < Points.Length; i++) best = Mathf.Min(best, SegmentDistance(p, Points[i - 1], Points[i]));
            return best;
        }

        /// <summary>Surface height at the point of the centre line nearest <paramref name="p"/>, and how far that is.</summary>
        public float HeightNear(Vector2 p, out float distance)
        {
            distance = float.MaxValue;
            float height = Heights[0];
            for (int i = 1; i < Points.Length; i++)
            {
                var a = Points[i - 1];
                var ab = Points[i] - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
                float d = Vector2.Distance(p, a + ab * t);
                if (d >= distance) continue;
                distance = d;
                height = Mathf.Lerp(Heights[i - 1], Heights[i], t);
            }
            return height;
        }

        public static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            return Vector2.Distance(p, a + ab * t);
        }
    }

    /// <summary>The nearest road to a point: which, where along it and how high its surface is there.</summary>
    public struct RoadHit
    {
        public Road Road;
        public int Index;
        public float Distance;
        public float Along;
        public float Height;
        public Vector2 Point;
    }

    public static partial class Valley
    {
        const float RoadStep = 2f;
        /// <summary>Farthest any road reshapes the land from its centre line.</summary>
        const float RoadReach = 24f;
        const float IndexCell = 32f;

        /// <summary>Half the length of the bridge deck over Rödån.</summary>
        public const float BridgeHalfLength = 23f;
        public const float PowerLineOffset = 6.5f;
        const float PoleSpacing = 45f;
        /// <summary>
        /// Half the width of the cutting's floor beyond the bridge. No terrain triangle under the road may reach a wall
        /// (cells are 8 m, so 2.7 m of road plus a cell's diagonal), or the road would lean.
        /// </summary>
        const float CuttingHalfWidth = 14f;

        static Road[] roads;
        static Vector2 bridge, bridgeAxis;
        static float bridgeDeck;

        /// <summary>Main road first, then the village road and the forest tracks.</summary>
        public static IReadOnlyList<Road> Roads => roads ??= BuildRoads();
        public static Road MainRoad => Roads[0];
        public static Road VillageRoad => Roads[1];

        /// <summary>Where the main road crosses the middle of Rödån.</summary>
        public static Vector2 Bridge { get { _ = Roads; return bridge; } }
        /// <summary>Unit vector along the deck, pointing east (out of the valley).</summary>
        public static Vector2 BridgeAxis { get { _ = Roads; return bridgeAxis; } }
        /// <summary>Height of the top of the bridge deck.</summary>
        public static float BridgeDeck { get { _ = Roads; return bridgeDeck; } }

        static Road[] BuildRoads()
        {
            // The road meets Rödån square on, so the deck is straight and the crossing short.
            const float crossingZ = 160f;
            bridge = new Vector2(RiverX(crossingZ), crossingZ);
            float drift = (RiverX(crossingZ + 1f) - RiverX(crossingZ - 1f)) * 0.5f;
            bridgeAxis = new Vector2(1f, -drift).normalized;
            float lowerBank = Mathf.Min(Settled(bridge.x - bridgeAxis.x * 26f, bridge.y - bridgeAxis.y * 26f),
                Settled(bridge.x + bridgeAxis.x * 26f, bridge.y + bridgeAxis.y * 26f));
            bridgeDeck = Mathf.Max(RiverLevel(crossingZ) + 2.2f, lowerBank);

            var main = new Road("Main road", RoadKind.Main, 2.7f, Spline(
                new Vector2(8f, 22f), new Vector2(60f, 40f), new Vector2(180f, 70f), new Vector2(310f, 92f),
                new Vector2(452f, 113f), new Vector2(600f, 136f), new Vector2(705f, 150f),
                bridge - bridgeAxis * 55f, bridge - bridgeAxis * 20f, bridge + bridgeAxis * 20f, bridge + bridgeAxis * 55f,
                // The cutting swings north, so no view along it runs far; past the edge of the map it carries on out of sight.
                new Vector2(905f, 175f), new Vector2(945f, 190f), new Vector2(980f, 215f), new Vector2(1012f, 250f),
                new Vector2(1040f, 295f), new Vector2(1060f, 350f), new Vector2(1072f, 420f), new Vector2(1078f, 500f)));
            ProfileMain(main);

            var village = Branch("Village road", RoadKind.Village, 2.3f, main, new Vector2(452f, 113f),
                new Vector2(505f, 185f), new Vector2(560f, 290f), new Vector2(607f, 395f), new Vector2(650f, 478f), Village);
            var west = Branch("Track to T-02", RoadKind.Track, 1.6f, null, new Vector2(-6f, 24f),
                new Vector2(-70f, 18f), new Vector2(-170f, -20f), new Vector2(-270f, -80f), new Vector2(-360f, -130f), new Vector2(-415.5f, -157.8f));
            var fork = Branch("Track to T-07", RoadKind.Track, 1.6f, west, new Vector2(-330f, -115f),
                new Vector2(-420f, -105f), new Vector2(-520f, -90f), new Vector2(-620f, -70f), new Vector2(-695f, -60.6f));
            var south = Branch("Track to T-03", RoadKind.Track, 1.6f, null, new Vector2(14f, 10f),
                new Vector2(40f, -30f), new Vector2(70f, -120f), new Vector2(105f, -240f), new Vector2(135f, -350f), new Vector2(149.1f, -425.1f));
            var north = Branch("Track to T-04", RoadKind.Track, 1.6f, village, new Vector2(560f, 290f),
                new Vector2(500f, 320f), new Vector2(420f, 362f), new Vector2(334.8f, 388.5f));
            return new[] { main, village, west, fork, south, north };
        }

        /// <summary>
        /// The main road: level with the deck across the bridge, then through a cutting blasted in the far bank's rock;
        /// everywhere else the lie of the land smoothed and kept under 8%.
        /// </summary>
        static void ProfileMain(Road road)
        {
            int n = road.Points.Length;
            var target = Smoothed(road);
            var pinned = new bool[n];
            road.Flats = new float[n];
            road.Shoulders = new float[n];

            float atBridge = 0f, best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                float d = (road.Points[i] - bridge).sqrMagnitude;
                if (d < best) { best = d; atBridge = road.Distances[i]; }
            }

            for (int i = 0; i < n; i++)
            {
                float s = road.Distances[i] - atBridge;
                // Beyond the bridge the cutting's walls rise sheer from the edge of its floor (a shoulder of next to nothing).
                bool cutting = s > BridgeHalfLength;
                road.Flats[i] = cutting ? CuttingHalfWidth : road.Flat;
                road.Shoulders[i] = cutting ? 0.01f : 14f;
                if (Mathf.Abs(s) < BridgeHalfLength + 10f)
                {
                    target[i] = bridgeDeck - 0.05f; // a lip of a few centimetres onto the deck
                    pinned[i] = true;
                }
            }
            road.Heights = LimitGrade(road, target, pinned, 0.08f);
        }

        /// <summary>A road leaving <paramref name="parent"/> (or a yard, if null) at the point nearest <paramref name="start"/>.</summary>
        static Road Branch(string name, RoadKind kind, float halfWidth, Road parent, Vector2 start, params Vector2[] controls)
        {
            var from = start;
            float startHeight = Settled(start.x, start.y);
            if (parent != null)
            {
                float best = float.MaxValue;
                for (int i = 0; i < parent.Points.Length; i++)
                {
                    float d = (parent.Points[i] - start).sqrMagnitude;
                    if (d >= best) continue;
                    best = d;
                    from = parent.Points[i];
                    startHeight = parent.Heights[i];
                }
            }

            var all = new Vector2[controls.Length + 1];
            all[0] = from;
            controls.CopyTo(all, 1);
            var road = new Road(name, kind, halfWidth, Spline(all), parent);
            int n = road.Points.Length;
            var target = Smoothed(road);
            var pinned = new bool[n];
            road.Flats = new float[n];
            road.Shoulders = new float[n];
            for (int i = 0; i < n; i++)
            {
                road.Flats[i] = road.Flat;
                road.Shoulders[i] = kind == RoadKind.Track ? 8f : 12f;
                if (parent != null)
                {
                    // While the two levelled strips overlap, lie level with the road beside; then ease into the land.
                    float beside = parent.HeightNear(road.Points[i], out float apart), overlap = parent.Flat + road.Flat;
                    float free = Smooth(overlap, overlap + 16f, apart);
                    target[i] = Mathf.Lerp(beside, target[i], free);
                    pinned[i] = free <= 0f;
                }
                else if (road.Distances[i] < 16f)
                    target[i] = Mathf.Lerp(startHeight, target[i], Mathf.SmoothStep(0f, 1f, road.Distances[i] / 16f)); // out of a level yard
            }
            // Both ends are fixed: the start where it leaves, the end on the levelled yard of the mast it leads to.
            var end = road.Points[n - 1];
            target[n - 1] = Settled(end.x, end.y);
            pinned[0] = pinned[n - 1] = true;
            road.Heights = LimitGrade(road, target, pinned, kind == RoadKind.Track ? 0.12f : 0.08f);
            return road;
        }

        /// <summary>The land under the road, averaged over about 50 m so the road does not follow every bump.</summary>
        static float[] Smoothed(Road road)
        {
            int n = road.Points.Length;
            var natural = new float[n];
            for (int i = 0; i < n; i++) natural[i] = Settled(road.Points[i].x, road.Points[i].y);
            var smoothed = new float[n];
            const int window = 12;
            for (int i = 0; i < n; i++)
            {
                float sum = 0f;
                int count = 0;
                for (int k = Mathf.Max(0, i - window); k <= Mathf.Min(n - 1, i + window); k++)
                {
                    sum += natural[k];
                    count++;
                }
                smoothed[i] = sum / count;
            }
            return smoothed;
        }

        /// <summary>Cuts and fills until no stretch is steeper than <paramref name="grade"/>; pinned points stay put.</summary>
        static float[] LimitGrade(Road road, float[] target, bool[] pinned, float grade)
        {
            int n = target.Length;
            var h = (float[])target.Clone();
            for (int pass = 0; pass < 8; pass++)
            {
                bool changed = false;
                for (int i = 1; i < n; i++) changed |= Clamp(i, i - 1);
                for (int i = n - 2; i >= 0; i--) changed |= Clamp(i, i + 1);
                if (!changed) break;
            }
            return h;

            bool Clamp(int i, int neighbour)
            {
                if (pinned[i]) return false;
                float limit = grade * Mathf.Abs(road.Distances[i] - road.Distances[neighbour]);
                float clamped = Mathf.Clamp(h[i], h[neighbour] - limit, h[neighbour] + limit);
                if (Mathf.Abs(clamped - h[i]) < 1e-4f) return false;
                h[i] = clamped;
                return true;
            }
        }

        // ---------------------------------------------------------------- centre lines

        /// <summary>A centripetal Catmull-Rom curve through the control points, resampled every two metres.</summary>
        static Vector2[] Spline(params Vector2[] controls)
        {
            var raw = new List<Vector2>();
            int n = controls.Length;
            for (int i = 0; i < n - 1; i++)
            {
                var p0 = i > 0 ? controls[i - 1] : 2f * controls[0] - controls[1];
                var p3 = i + 2 < n ? controls[i + 2] : 2f * controls[n - 1] - controls[n - 2];
                for (int k = 0; k < 40; k++) raw.Add(CatmullRom(p0, controls[i], controls[i + 1], p3, k / 40f));
            }
            raw.Add(controls[n - 1]);
            return Resample(raw, RoadStep);
        }

        static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float t1 = Mathf.Sqrt(Vector2.Distance(p0, p1));
            float t2 = t1 + Mathf.Sqrt(Vector2.Distance(p1, p2));
            float t3 = t2 + Mathf.Sqrt(Vector2.Distance(p2, p3));
            float u = Mathf.Lerp(t1, t2, t);
            var a1 = Vector2.LerpUnclamped(p0, p1, u / t1);
            var a2 = Vector2.LerpUnclamped(p1, p2, (u - t1) / (t2 - t1));
            var a3 = Vector2.LerpUnclamped(p2, p3, (u - t2) / (t3 - t2));
            var b1 = Vector2.LerpUnclamped(a1, a2, u / t2);
            var b2 = Vector2.LerpUnclamped(a2, a3, (u - t1) / (t3 - t1));
            return Vector2.LerpUnclamped(b1, b2, (u - t1) / (t2 - t1));
        }

        static Vector2[] Resample(List<Vector2> raw, float step)
        {
            var result = new List<Vector2> { raw[0] };
            float carry = 0f;
            for (int i = 1; i < raw.Count; i++)
            {
                var a = raw[i - 1];
                var b = raw[i];
                float length = Vector2.Distance(a, b);
                if (length < 1e-5f) continue;
                float at = step - carry;
                for (; at <= length; at += step) result.Add(Vector2.Lerp(a, b, at / length));
                carry = length - (at - step);
            }
            if ((result[^1] - raw[^1]).sqrMagnitude > 0.25f) result.Add(raw[^1]);
            else result[^1] = raw[^1];
            return result.ToArray();
        }

        // ---------------------------------------------------------------- lookups

        static List<(Road road, int segment)>[] roadIndex;
        static int IndexSize => Mathf.CeilToInt(TerrainSize / IndexCell);

        static int IndexOf(float coordinate) => Mathf.FloorToInt((coordinate + TerrainSize * 0.5f) / IndexCell);

        static List<(Road, int)>[] BuildIndex()
        {
            int size = IndexSize;
            var index = new List<(Road, int)>[size * size];
            foreach (var road in Roads)
                for (int s = 1; s < road.Points.Length; s++)
                {
                    var a = road.Points[s - 1];
                    var b = road.Points[s];
                    int i0 = Mathf.Max(0, IndexOf(Mathf.Min(a.x, b.x) - RoadReach)), i1 = Mathf.Min(size - 1, IndexOf(Mathf.Max(a.x, b.x) + RoadReach));
                    int j0 = Mathf.Max(0, IndexOf(Mathf.Min(a.y, b.y) - RoadReach)), j1 = Mathf.Min(size - 1, IndexOf(Mathf.Max(a.y, b.y) + RoadReach));
                    for (int j = j0; j <= j1; j++)
                    for (int i = i0; i <= i1; i++)
                        (index[j * size + i] ??= new List<(Road, int)>()).Add((road, s));
                }
            return index;
        }

        /// <summary>The nearest road centre line within about 24 m, if any.</summary>
        public static bool TryNearestRoad(float x, float z, out RoadHit hit)
        {
            hit = default;
            hit.Distance = float.MaxValue;
            int i = IndexOf(x), j = IndexOf(z), size = IndexSize;
            if (i < 0 || j < 0 || i >= size || j >= size) return false;
            var candidates = (roadIndex ??= BuildIndex())[j * size + i];
            if (candidates == null) return false;

            var p = new Vector2(x, z);
            float best = RoadReach * RoadReach;
            foreach (var (road, s) in candidates)
            {
                var a = road.Points[s - 1];
                var ab = road.Points[s] - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                var q = a + ab * t;
                float d = (p - q).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                hit.Road = road;
                hit.Index = t < 0.5f ? s - 1 : s;
                hit.Point = q;
                hit.Along = Mathf.Lerp(road.Distances[s - 1], road.Distances[s], t);
                hit.Height = Mathf.Lerp(road.Heights[s - 1], road.Heights[s], t);
            }
            if (hit.Road == null) return false;
            hit.Distance = Mathf.Sqrt(best);
            return true;
        }

        /// <summary>Distance to the nearest road centre line, or infinity if none lies within about 24 m.</summary>
        public static float RoadDistance(float x, float z) => TryNearestRoad(x, z, out var hit) ? hit.Distance : float.PositiveInfinity;

        // ---------------------------------------------------------------- power line

        static Vector2[] poles;

        /// <summary>
        /// The hut's supply: wooden poles along the north side of the main road, over Rödån beside the bridge
        /// and out of the valley. The first pole stands at the hut yard; a drop wire runs from it to the hut.
        /// </summary>
        public static IReadOnlyList<Vector2> PowerPoles => poles ??= BuildPoles();

        static Vector2[] BuildPoles()
        {
            var road = MainRoad;
            var list = new List<Vector2>();
            float s = 4f, last = float.NegativeInfinity, end = road.Length - 1f;
            while (s < end)
            {
                if (PoleSiteOk(PoleAt(s)))
                {
                    list.Add(PoleAt(s));
                    last = s;
                    s += PoleSpacing;
                    continue;
                }
                // No poles in the river or on its banks: one on the last good spot before, one on the first after.
                float back = s;
                while (back > last + 15f && !PoleSiteOk(PoleAt(back))) back -= 1f;
                if (back > last + 15f) list.Add(PoleAt(back));
                while (s < end && !PoleSiteOk(PoleAt(s))) s += 1f;
            }
            return list.ToArray();

            Vector2 PoleAt(float distance)
            {
                var (point, direction, _) = road.At(distance);
                return point + new Vector2(-direction.y, direction.x) * PowerLineOffset;
            }
        }

        static bool PoleSiteOk(Vector2 p) => Mathf.Abs(p.x - RiverX(p.y)) > 30f && Mathf.Abs(p.x) < TerrainSize * 0.5f - 12f;

        /// <summary>Distance to the power line: the wires between poles and the drop to the hut.</summary>
        public static float PowerLineDistance(float x, float z)
        {
            var p = new Vector2(x, z);
            var line = PowerPoles;
            float best = Road.SegmentDistance(p, Hut, line[0]);
            for (int i = 1; i < line.Count; i++) best = Mathf.Min(best, Road.SegmentDistance(p, line[i - 1], line[i]));
            return best;
        }
    }
}
