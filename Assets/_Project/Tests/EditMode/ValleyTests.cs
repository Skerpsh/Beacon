using System.Collections.Generic;
using Beacon.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Beacon.Tests
{
    /// <summary>
    /// The valley as a place you can walk: the built terrain matches the math, roads are smooth and level and
    /// meet properly, things stand on the ground and clear of each other, and nature alone closes the valley.
    /// </summary>
    public sealed class ValleyTests
    {
        const string TerrainAsset = "Assets/_Project/Art/Meshes/Terrain.asset";
        /// <summary>The player's CharacterController slope limit.</summary>
        static readonly float Climbable = Mathf.Tan(50f * Mathf.Deg2Rad);

        [Test]
        public void SurfaceHeightIsTheTerrainMesh()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(TerrainAsset);
            Assert.IsNotNull(mesh, "Rebuild the scene: no terrain mesh asset");
            var vertices = mesh.vertices;
            var triangles = mesh.triangles;
            Assert.AreEqual((Valley.TerrainCells + 1) * (Valley.TerrainCells + 1), vertices.Length, "terrain grid size changed: rebuild the scene");

            var random = new System.Random(3);
            for (int k = 0; k < 4000; k++)
            {
                float x = ((float)random.NextDouble() - 0.5f) * (Valley.TerrainSize - 1f);
                float z = ((float)random.NextDouble() - 0.5f) * (Valley.TerrainSize - 1f);
                int i = Mathf.FloorToInt((x / Valley.TerrainSize + 0.5f) * Valley.TerrainCells);
                int j = Mathf.FloorToInt((z / Valley.TerrainSize + 0.5f) * Valley.TerrainCells);
                int first = (j * Valley.TerrainCells + i) * 6;
                float? meshHeight = null;
                for (int t = first; t < first + 6 && meshHeight == null; t += 3)
                    meshHeight = OnTriangle(vertices[triangles[t]], vertices[triangles[t + 1]], vertices[triangles[t + 2]], x, z);
                Assert.IsNotNull(meshHeight, $"({x}, {z}) is in neither triangle of its cell");
                Assert.AreEqual(meshHeight.Value, Valley.SurfaceHeight(x, z), 0.01f, $"terrain mesh and SurfaceHeight disagree at ({x}, {z}): rebuild the scene");
            }
        }

        [Test]
        public void RoadsAreSmoothGentleAndDry()
        {
            float bridge = AlongMain(Valley.Bridge);
            foreach (var road in Valley.Roads)
            {
                bool track = road.Kind == RoadKind.Track;
                // Forest tracks are only levelled a little either side, so on a hillside they lean a few degrees.
                float minRadius = track ? 18f : 35f, maxGrade = track ? 0.121f : 0.081f, maxLean = track ? 0.15f : 0.1f;
                for (int i = 1; i < road.Points.Length; i++)
                {
                    float step = road.Distances[i] - road.Distances[i - 1];
                    Assert.LessOrEqual(step, 2.55f, $"{road.Name}: gap in the centre line at {road.Points[i]}"); // the last step ends exactly on the end point
                    Assert.LessOrEqual(Mathf.Abs(road.Heights[i] - road.Heights[i - 1]) / step, maxGrade, $"{road.Name}: too steep at {road.Points[i]}");
                    if (i + 1 < road.Points.Length)
                    {
                        float turn = Vector2.Angle(road.Points[i] - road.Points[i - 1], road.Points[i + 1] - road.Points[i]) * Mathf.Deg2Rad;
                        Assert.GreaterOrEqual(step / Mathf.Max(turn, 1e-5f), minRadius, $"{road.Name}: sharp bend at {road.Points[i]}");
                    }
                }

                for (int i = 0; i < road.Points.Length; i++)
                {
                    if (road == Valley.MainRoad && Mathf.Abs(road.Distances[i] - bridge) < Valley.BridgeHalfLength + 2f) continue; // on the deck
                    var p = road.Points[i];
                    if (Mathf.Abs(p.x) > Valley.Half || Mathf.Abs(p.y) > Valley.Half) continue;
                    var across = Across(road, i) * road.HalfWidth;
                    foreach (var q in new[] { p, p + across, p - across })
                        Assert.Less(Valley.WaterDepth(q.x, q.y), -0.3f, $"{road.Name} is wet at {q}");
                    // Level across, and on the surface its profile describes.
                    float left = Valley.SurfaceHeight(p.x + across.x, p.y + across.y), right = Valley.SurfaceHeight(p.x - across.x, p.y - across.y);
                    Assert.Less(Mathf.Abs(left - right) / (2f * road.HalfWidth), maxLean, $"{road.Name} leans sideways at {p}");
                    Assert.AreEqual(road.Heights[i], Valley.SurfaceHeight(p.x, p.y), 0.6f, $"{road.Name} is off its profile at {p}");
                }
            }
        }

        [Test]
        public void BranchesMeetTheirRoads()
        {
            foreach (var road in Valley.Roads)
            {
                if (road == Valley.MainRoad) continue;
                var start = road.Points[0];
                if (start.sqrMagnitude < 40f * 40f) continue; // tracks out of the hut yard
                Road parent = null;
                foreach (var other in Valley.Roads)
                    if (other != road && other.DistanceTo(start) < 0.01f)
                        parent = other;
                Assert.IsNotNull(parent, $"{road.Name} starts off any road, at {start}");
                Assert.AreEqual(Height(parent, start), road.Heights[0], 0.05f, $"{road.Name} meets {parent.Name} with a step");
            }
        }

        [Test]
        public void BridgeSpansTheRiverAndMeetsBothBanks()
        {
            var bridge = Valley.Bridge;
            Assert.AreEqual(Valley.RiverX(bridge.y), bridge.x, 0.5f);
            Assert.Greater(Valley.WaterDepth(bridge.x, bridge.y), Valley.WadeDepth, "the river under the bridge should be too deep to wade");
            Assert.GreaterOrEqual(Valley.BridgeDeck - Valley.RiverLevel(bridge.y), 2f, "the deck sits too low over the water");
            foreach (float end in new[] { -1f, 1f })
            {
                // Under the last metres of the deck the bank comes up to just below it; beyond, the road carries on level.
                for (float s = Valley.BridgeHalfLength - 2f; s <= Valley.BridgeHalfLength + 3f; s += 0.5f)
                {
                    var p = bridge + Valley.BridgeAxis * (end * s);
                    float ground = Valley.SurfaceHeight(p.x, p.y);
                    Assert.LessOrEqual(ground, Valley.BridgeDeck + 0.01f, $"the bank buries the deck end at {p}");
                    if (s >= Valley.BridgeHalfLength) Assert.Greater(ground, Valley.BridgeDeck - 0.3f, $"a step down off the deck at {p}");
                }
            }
        }

        [Test]
        public void BuildingsStandLevelAndClearOfRoadsAndEachOther()
        {
            var buildings = Valley.Buildings;
            for (int a = 0; a < buildings.Length; a++)
            {
                var corners = Corners(buildings[a], 0f);
                float low = float.MaxValue, high = float.MinValue;
                foreach (var c in corners)
                {
                    float h = Valley.SurfaceHeight(c.x, c.y);
                    low = Mathf.Min(low, h);
                    high = Mathf.Max(high, h);
                    foreach (var road in Valley.Roads)
                        Assert.Greater(road.DistanceTo(c), road.HalfWidth + 2f, $"{buildings[a].Name} stands on {road.Name}");
                    Assert.Less(Valley.WaterDepth(c.x, c.y), -0.5f, $"{buildings[a].Name} stands in water");
                }
                Assert.Less(high - low, 0.3f, $"{buildings[a].Name} stands on a slope");
                for (int b = 0; b < buildings.Length; b++)
                    if (b != a)
                        foreach (var c in Corners(buildings[b], 1f))
                            Assert.IsFalse(buildings[a].Contains(c, 1f), $"{buildings[a].Name} and {buildings[b].Name} overlap");
            }
        }

        [Test]
        public void MastSitesAreDryLevelAndApproachable()
        {
            var sites = new List<(string id, Vector2 position)>(Valley.TowerSites) { ("T-??", Valley.UnlistedSite) };
            foreach (var (id, site) in sites)
            {
                Assert.Less(Mathf.Max(Mathf.Abs(site.x), Mathf.Abs(site.y)), Valley.Half - 150f, $"{id} is in the cliffs");
                Assert.Less(Valley.WaterDepth(site.x, site.y), -1f, $"{id} is wet");
                float low = float.MaxValue, high = float.MinValue;
                for (float dz = -3f; dz <= 3f; dz += 1.5f)
                for (float dx = -3f; dx <= 3f; dx += 1.5f)
                {
                    float h = Valley.SurfaceHeight(site.x + dx, site.y + dz);
                    low = Mathf.Min(low, h);
                    high = Mathf.Max(high, h);
                }
                Assert.Less(high - low, 0.5f, $"{id} stands on a slope");
                // Tracks end in the mast's yard, short of its legs.
                foreach (var road in Valley.Roads)
                    Assert.Greater(road.DistanceTo(site), 3.5f, $"{road.Name} runs under {id}");
            }
        }

        [Test]
        public void BogStandsClearOfTheWater()
        {
            // The lake's surface runs under all of Stormyren: ground left level with it flickers through it.
            // Only the rims of the pools, where the ground passes from hummock to pool within a terrain cell, may come close.
            int bog = 0, level = 0;
            for (float z = -760f; z < -480f; z += 3f)
            for (float x = -640f; x < 40f; x += 3f)
            {
                if (Valley.CoverAt(x, z) != Cover.Bog) continue;
                bog++;
                if (Mathf.Abs(Valley.SurfaceHeight(x, z) - Valley.LakeLevel) < 0.1f) level++;
            }
            Assert.Greater(bog, 5000, "Stormyren is missing");
            Assert.Less(level / (float)bog, 0.04f, "too much of Stormyren lies level with the water");
        }

        [Test]
        public void PowerLineStandsOnDryLandBesideTheRoad()
        {
            var poles = Valley.PowerPoles;
            Assert.Greater(poles.Count, 20);
            for (int i = 0; i < poles.Count; i++)
            {
                var p = poles[i];
                Assert.Less(Valley.WaterDepth(p.x, p.y), -0.5f, $"pole {i} stands in water at {p}");
                foreach (var road in Valley.Roads)
                    Assert.Greater(road.DistanceTo(p), road.HalfWidth + 1f, $"pole {i} stands on {road.Name} at {p}");
                if (i > 0) Assert.Less(Vector2.Distance(poles[i - 1], p), 75f, $"span {i} is too long");
            }
            Assert.Less(Vector2.Distance(poles[0], Valley.Hut), 30f, "the line does not reach the hut");
        }

        [Test]
        public void ForestKeepsClearAndStandsOnTheGround()
        {
            var first = Valley.Scatter();
            var second = Valley.Scatter();
            Assert.Greater(first.Count, 50000);
            Assert.AreEqual(first.Count, second.Count);
            Assert.AreEqual(first[first.Count / 2].Position, second[second.Count / 2].Position);

            foreach (var item in first)
            {
                var p = new Vector2(item.Position.x, item.Position.z);
                Assert.AreEqual(Valley.SurfaceHeight(p.x, p.y), item.Position.y, 0.001f, $"floating or buried at {p}");
                if (Mathf.Abs(p.x) > Valley.Half + 100f || Mathf.Abs(p.y) > Valley.Half + 100f) continue;
                if (item.Kind != Valley.BogPine && item.Kind != Valley.Boulder)
                    Assert.Less(Valley.WaterDepth(p.x, p.y), -0.2f, $"tree in water at {p}");
                if (Valley.TryNearestRoad(p.x, p.y, out var road))
                    Assert.Greater(road.Distance, road.Road.Flat, $"{(item.Kind == Valley.Boulder ? "boulder" : "tree")} on {road.Road.Name} at {p}");
                Assert.Greater(Valley.PowerLineDistance(p.x, p.y), 8f, $"tree under the power line at {p}");
                foreach (var building in Valley.Buildings)
                    Assert.IsFalse(building.Contains(p, 2f), $"tree in {building.Name} at {p}");
                foreach (var (id, site) in Valley.TowerSites)
                    Assert.Greater(Vector2.Distance(p, site), 9f, $"tree at the foot of {id}");
            }
        }

        /// <summary>
        /// Walks the terrain as built, triangle by triangle, the way the player's controller can: no faces
        /// steeper than 50 degrees, no water deeper than wading depth, across Rödån only on the bridge.
        /// Everything that matters must be reachable from the hut, and the only way up onto the far bank
        /// or to the edge of the map must be the road out.
        /// </summary>
        [Test]
        public void NatureClosesTheValley()
        {
            int n = Valley.TerrainCells;
            var walkable = new bool[n * n * 2];
            for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            for (int upper = 0; upper < 2; upper++)
            {
                var (centroid, slope) = Triangle(i, j, upper == 1);
                bool inside = Mathf.Abs(centroid.x) < Valley.Half && Mathf.Abs(centroid.y) < Valley.Half;
                walkable[(j * n + i) * 2 + upper] = inside && slope <= Climbable && Valley.WaterDepth(centroid.x, centroid.y) <= Valley.WadeDepth;
            }

            var reached = new bool[walkable.Length];
            var queue = new Queue<int>();
            Visit(TriangleAt(new Vector2(0f, 16f)));
            bool deckCrossed = false;
            int west = TriangleAt(Valley.Bridge - Valley.BridgeAxis * (Valley.BridgeHalfLength + 1f));
            int east = TriangleAt(Valley.Bridge + Valley.BridgeAxis * (Valley.BridgeHalfLength + 1f));
            while (queue.Count > 0)
            {
                int t = queue.Dequeue();
                int cell = t / 2, i = cell % n, j = cell / n;
                if (t % 2 == 0)
                {
                    Visit(Index(i, j, true));
                    if (j > 0) Visit(Index(i, j - 1, true));
                    if (i > 0) Visit(Index(i - 1, j, true));
                }
                else
                {
                    Visit(Index(i, j, false));
                    if (j + 1 < n) Visit(Index(i, j + 1, false));
                    if (i + 1 < n) Visit(Index(i + 1, j, false));
                }
                // The bridge deck joins the triangles at its two ends.
                if (!deckCrossed && (reached[west] || reached[east]))
                {
                    deckCrossed = true;
                    Visit(west);
                    Visit(east);
                }
            }

            var places = new List<(string, Vector2)>(Valley.TowerSites)
            {
                ("T-??", Valley.UnlistedSite), ("Lillsela", Valley.Village), ("the far bank", Valley.Bridge + Valley.BridgeAxis * 60f),
            };
            foreach (var (name, place) in places)
                Assert.IsTrue(reached[TriangleAt(place)], $"cannot walk from the hut to {name}");

            var road = Valley.MainRoad;
            for (int t = 0; t < reached.Length; t++)
            {
                if (!reached[t]) continue;
                var (centroid, _) = Triangle(t / 2 % n, t / 2 / n, t % 2 == 1);
                bool farBank = centroid.x > Valley.RiverX(centroid.y) + 40f; // up on the terrace above the bluff
                bool edge = Mathf.Max(Mathf.Abs(centroid.x), Mathf.Abs(centroid.y)) > Valley.Half - 2f * Valley.TerrainCell;
                if (farBank || edge)
                    Assert.Less(road.DistanceTo(centroid), road.Flat + Valley.TerrainCell,
                        $"you can wander off the road to {centroid} ({(farBank ? "on the far bank" : "at the edge of the map")})");
            }

            void Visit(int t)
            {
                if (t < 0 || reached[t] || !walkable[t]) return;
                reached[t] = true;
                queue.Enqueue(t);
            }

            int Index(int i, int j, bool upper) => (j * n + i) * 2 + (upper ? 1 : 0);

            int TriangleAt(Vector2 p)
            {
                float u = (p.x / Valley.TerrainSize + 0.5f) * n, v = (p.y / Valley.TerrainSize + 0.5f) * n;
                int i = Mathf.FloorToInt(u), j = Mathf.FloorToInt(v);
                return Index(i, j, u - i + (v - j) > 1f);
            }
        }

        // ---------------------------------------------------------------- helpers

        static (Vector2 centroid, float slope) Triangle(int i, int j, bool upper)
        {
            float h00 = Valley.GridHeight(i, j), h10 = Valley.GridHeight(i + 1, j), h01 = Valley.GridHeight(i, j + 1), h11 = Valley.GridHeight(i + 1, j + 1);
            float x = Valley.GridX(i), z = Valley.GridZ(j), cell = Valley.TerrainCell;
            if (!upper)
                return (new Vector2(x + cell / 3f, z + cell / 3f), new Vector2(h10 - h00, h01 - h00).magnitude / cell);
            return (new Vector2(x + cell * 2f / 3f, z + cell * 2f / 3f), new Vector2(h11 - h01, h11 - h10).magnitude / cell);
        }

        static float? OnTriangle(Vector3 a, Vector3 b, Vector3 c, float x, float z)
        {
            float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
            float wa = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d;
            float wb = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d;
            float wc = 1f - wa - wb;
            if (wa < -1e-4f || wb < -1e-4f || wc < -1e-4f) return null;
            return wa * a.y + wb * b.y + wc * c.y;
        }

        static Vector2 Across(Road road, int i)
        {
            var along = road.Points[Mathf.Min(i + 1, road.Points.Length - 1)] - road.Points[Mathf.Max(i - 1, 0)];
            return new Vector2(-along.y, along.x).normalized;
        }

        static float Height(Road road, Vector2 p)
        {
            int best = 0;
            for (int i = 1; i < road.Points.Length; i++)
                if ((road.Points[i] - p).sqrMagnitude < (road.Points[best] - p).sqrMagnitude) best = i;
            return road.Heights[best];
        }

        static float AlongMain(Vector2 p)
        {
            var road = Valley.MainRoad;
            int best = 0;
            for (int i = 1; i < road.Points.Length; i++)
                if ((road.Points[i] - p).sqrMagnitude < (road.Points[best] - p).sqrMagnitude) best = i;
            return road.Distances[best];
        }

        static Vector2[] Corners(Footprint footprint, float margin)
        {
            var result = new Vector2[4];
            int k = 0;
            foreach (float sz in new[] { -1f, 1f })
            foreach (float sx in new[] { -1f, 1f })
            {
                var local = new Vector2(sx * (footprint.Size.x * 0.5f + margin), sz * (footprint.Size.y * 0.5f + margin));
                result[k++] = footprint.Center + Rotate(local, -footprint.Yaw);
            }
            return result;
        }

        static Vector2 Rotate(Vector2 v, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }
    }
}
