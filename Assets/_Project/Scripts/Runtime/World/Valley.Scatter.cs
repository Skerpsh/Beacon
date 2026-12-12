using System.Collections.Generic;
using UnityEngine;

namespace Beacon.World
{
    public static partial class Valley
    {
        /// <summary>Trunks keep at least this far from walls, poles and the edge of a road's verge.</summary>
        const float TrunkClearance = 3f;
        /// <summary>Half width of the cleared strip under the power line.</summary>
        const float PowerLineClearing = 9f;

        /// <summary>
        /// Every tree, young spruce and boulder in the valley, in a fixed order for a given seed, standing on the
        /// terrain as built. shortcut: grown at load (about a second), bake to an asset if start-up time starts to matter.
        /// </summary>
        public static List<Scatter> Scatter(int seed = 1979)
        {
            var random = new System.Random(seed);
            var result = new List<Scatter>(160000);
            float Next() => (float)random.NextDouble();
            const float extent = Half + 150f;
            const float spacing = 5f;

            for (float z = -extent; z < extent; z += spacing)
            for (float x = -extent; x < extent; x += spacing)
            {
                float px = x + (Next() - 0.5f) * spacing * 0.9f;
                float pz = z + (Next() - 0.5f) * spacing * 0.9f;
                float roll = Next(), size = Next(), yaw = Next() * 360f;
                // Rock fallen from the cutting's walls lies along their foot.
                if (TryNearestRoad(px, pz, out var cut) && cut.Road.FlatAt(cut.Index) > cut.Road.Flat + 1f)
                {
                    float fromWall = cut.Road.FlatAt(cut.Index) - cut.Distance;
                    if (fromWall > 0.5f && fromWall < 3.5f && roll < 0.2f && PowerLineDistance(px, pz) > PowerLineClearing)
                        Add(result, Boulder, px, pz, Mathf.Lerp(0.6f, 2.2f, size * size), yaw);
                }
                if (Cleared(px, pz)) continue;
                float foot = CliffFoot(px, pz);

                // Gråberget's scree is bare blocks; boulder fields thin out down the foothills below it.
                if (foot > -14f && foot < 0f)
                {
                    if (roll < 0.3f && WaterDepth(px, pz) < 0f) Add(result, Boulder, px, pz, Mathf.Lerp(0.8f, 3.4f, size * size), yaw);
                    continue;
                }
                if (foot >= 0f && foot < 50f && roll < 0.2f * (1f - foot / 50f) + 0.02f)
                {
                    if (WaterDepth(px, pz) < 0f) Add(result, Boulder, px, pz, Mathf.Lerp(0.8f, 3.2f, size * size), yaw);
                    continue;
                }

                float depth = WaterDepth(px, pz);
                // Stones along the waterline of the lake, its islets and the river.
                if (depth > -0.4f && depth < 0.35f && !InBog(px, pz))
                {
                    if (roll < 0.12f) Add(result, Boulder, px, pz, Mathf.Lerp(0.5f, 1.8f, size * size), yaw);
                    continue;
                }
                if (roll > 0.85f) continue; // every kind below uses a smaller roll, so this thins the forest for free
                if (InAny(Plantations, px, pz)) continue;
                if (InBog(px, pz))
                {
                    if (roll < 0.08f && depth < -0.05f) Add(result, BogPine, px, pz, Mathf.Lerp(0.6f, 1.1f, size), yaw);
                    continue;
                }
                if (depth > -0.25f) continue;
                if (InAny(ClearCuts, px, pz))
                {
                    if (roll < 0.04f) Add(result, YoungSpruce, px, pz, Mathf.Lerp(0.4f, 0.7f, size), yaw);
                    continue;
                }
                if (Slope(px, pz) > 1f) continue; // bare rock and sand faces

                bool dry = Mathf.PerlinNoise(px * 0.01f + 200f, pz * 0.01f) > 0.62f || SurfaceHeight(px, pz) > 45f;
                if (dry) Add(result, Pine, px, pz, Mathf.Lerp(1f, 1.5f, size), yaw);
                else Add(result, Spruce, px, pz, Mathf.Lerp(0.9f, 1.6f, size), yaw);
            }

            // Plantations: young spruce in planted rows, too dense to push through.
            foreach (var (center, areaSize, angle) in Plantations)
            {
                const float row = 2.4f;
                for (float v = -areaSize.y * 0.5f; v < areaSize.y * 0.5f; v += row)
                for (float u = -areaSize.x * 0.5f; u < areaSize.x * 0.5f; u += row)
                {
                    var p = center + Rotate(new Vector2(u + (Next() - 0.5f) * 0.6f, v + (Next() - 0.5f) * 0.6f), angle);
                    float size = Next(), yaw = Next() * 360f;
                    if (WaterDepth(p.x, p.y) > -0.25f || Cleared(p.x, p.y)) continue;
                    Add(result, YoungSpruce, p.x, p.y, Mathf.Lerp(0.6f, 0.85f, size), yaw);
                }
            }
            return result;
        }

        /// <summary>Kept clear of trees: roads and their verges, yards and mast pads, buildings, the power line.</summary>
        static bool Cleared(float x, float z)
        {
            var p = new Vector2(x, z);
            // The hut clearing and Lillsela's fields; mast pads only as far as NearSite, so the forest closes in on them.
            if (p.sqrMagnitude < 39f * 39f || (p - Village).sqrMagnitude < 46f * 46f) return true;
            if (NearSite(x, z, 11f)) return true;
            if (TryNearestRoad(x, z, out var road) && road.Distance < road.Road.FlatAt(road.Index) + 1.5f) return true;
            if (PowerLineDistance(x, z) < PowerLineClearing) return true;
            foreach (var building in Buildings)
                if (building.Contains(p, TrunkClearance + 1f)) return true;
            return false;
        }

        static void Add(List<Scatter> list, byte kind, float x, float z, float scale, float yaw) =>
            list.Add(new Scatter { Kind = kind, Position = new Vector3(x, SurfaceHeight(x, z), z), Scale = scale, Yaw = yaw });

        static bool NearSite(float x, float z, float radius)
        {
            var p = new Vector2(x, z);
            foreach (var (_, position) in TowerSites)
                if ((p - position).sqrMagnitude < radius * radius) return true;
            return (p - UnlistedSite).sqrMagnitude < radius * radius;
        }
    }
}
