using System;
using System.Collections.Generic;
using Beacon.World;
using UnityEditor;
using UnityEngine;

namespace Beacon.EditorTools
{
    /// <summary>
    /// Rödådalen's landscape around the towers: water and the walls along deep water, the playable-square
    /// perimeter, the bridge over Rödån, the power line and the forest. Shapes come from <see cref="Valley"/>;
    /// roads and yards are painted into the ground material from its ground mask, so they need no meshes here.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        static readonly Color32 SignBlue = new(28, 74, 140, 255);
        static readonly Color32 SignWhite = new(232, 232, 226, 255);
        static readonly Color32 SignInk = new(24, 24, 26, 255);

        // ---------------------------------------------------------------- water

        static void BuildWater(Transform parent)
        {
            var root = Group("Water", parent);

            const float extent = Valley.TerrainSize * 0.5f;
            var lake = GridMesh("Lake", -extent, extent, -extent, Valley.LakeNorth, 40f, (_, _) => Valley.LakeLevel);
            MeshObject("Mörkvattnet", root, ArtLibrary.SaveMesh("Lake", lake), art.Water, collider: false);

            // Rödån as a strip along its centre line, stepping down to the lake. Its edges run under the banks.
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            const float halfWidth = 17f, step = 4f;
            float start = Valley.Shore(Valley.RiverX(-790f)) - 10f;
            int rows = 0;
            for (float z = start; z <= extent; z += step, rows++)
            {
                float center = Valley.RiverX(z), y = Valley.RiverLevel(z) + 0.05f; // just above the lake where they meet
                for (int i = 0; i <= 4; i++) vertices.Add(new Vector3(center - halfWidth + i * halfWidth * 0.5f, y, z));
            }
            for (int r = 0; r < rows - 1; r++)
            for (int i = 0; i < 4; i++)
            {
                int a = r * 5 + i;
                triangles.AddRange(new[] { a, a + 5, a + 1, a + 1, a + 5, a + 6 });
            }
            MeshObject("Rödån", root, ArtLibrary.SaveMesh("River", ToMesh("River", vertices, triangles)), art.Water, collider: false);
        }

        /// <summary>
        /// Invisible walls where water gets deeper than wading depth (marching squares on a 2 m grid),
        /// so the lake and the river stop you the way cold, deep water would. The bridge passes above them.
        /// </summary>
        static void BuildShoreWalls(Transform parent)
        {
            const float cell = 2f, below = 1.5f, above = 0.9f;
            int n = Mathf.RoundToInt(Valley.Size / cell);
            var field = new float[(n + 1) * (n + 1)];
            for (int j = 0; j <= n; j++)
            for (int i = 0; i <= n; i++)
            {
                float x = -Valley.Half + i * cell, z = -Valley.Half + j * cell;
                bool maybeWater = z < Valley.LakeNorth + 20f || Mathf.Abs(x - Valley.RiverX(z)) < 40f;
                field[j * (n + 1) + i] = maybeWater ? Valley.WaterDepth(x, z) - Valley.WadeDepth : -1f;
            }

            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var crossings = new List<Vector2>(4);
            for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float f00 = field[j * (n + 1) + i], f10 = field[j * (n + 1) + i + 1];
                float f01 = field[(j + 1) * (n + 1) + i], f11 = field[(j + 1) * (n + 1) + i + 1];
                if ((f00 > 0f) == (f10 > 0f) && (f00 > 0f) == (f01 > 0f) && (f00 > 0f) == (f11 > 0f)) continue;

                float x0 = -Valley.Half + i * cell, z0 = -Valley.Half + j * cell;
                crossings.Clear();
                Crossing(crossings, f00, f10, new Vector2(x0, z0), new Vector2(x0 + cell, z0));
                Crossing(crossings, f10, f11, new Vector2(x0 + cell, z0), new Vector2(x0 + cell, z0 + cell));
                Crossing(crossings, f11, f01, new Vector2(x0 + cell, z0 + cell), new Vector2(x0, z0 + cell));
                Crossing(crossings, f01, f00, new Vector2(x0, z0 + cell), new Vector2(x0, z0));
                // Saddles (four crossings) pair up in order; either pairing is a closed wall.
                for (int k = 0; k + 1 < crossings.Count; k += 2)
                {
                    var a = crossings[k];
                    var b = crossings[k + 1];
                    float level = Mathf.Max(Valley.WaterLevel(a.x, a.y), Valley.WaterLevel(b.x, b.y));
                    if (float.IsInfinity(level)) continue;
                    int v = vertices.Count;
                    vertices.Add(new Vector3(a.x, level - below, a.y));
                    vertices.Add(new Vector3(b.x, level - below, b.y));
                    vertices.Add(new Vector3(a.x, level + above, a.y));
                    vertices.Add(new Vector3(b.x, level + above, b.y));
                    // Both windings, so the wall stops you from either side.
                    triangles.AddRange(new[] { v, v + 2, v + 1, v + 1, v + 2, v + 3, v, v + 1, v + 2, v + 1, v + 3, v + 2 });
                }
            }

            var walls = new GameObject("ShoreWalls");
            walls.transform.SetParent(parent, false);
            walls.AddComponent<MeshCollider>().sharedMesh = ArtLibrary.SaveMesh("ShoreWalls", ToMesh("ShoreWalls", vertices, triangles));
        }

        static void Crossing(List<Vector2> crossings, float fa, float fb, Vector2 a, Vector2 b)
        {
            if ((fa > 0f) == (fb > 0f)) return;
            crossings.Add(Vector2.Lerp(a, b, fa / (fa - fb)));
        }

        /// <summary>Walls on the edges of the playable square: behind the cliffs, across the water and the road out.</summary>
        static void BuildPerimeter(Transform parent)
        {
            var root = Group("Perimeter", parent);
            const float thickness = 4f, height = 600f;
            float edge = Valley.Half + thickness * 0.5f, length = Valley.Size + 2f * thickness;
            foreach (var (center, size) in new[]
                     {
                         (new Vector3(0f, 0f, edge), new Vector3(length, height, thickness)),
                         (new Vector3(0f, 0f, -edge), new Vector3(length, height, thickness)),
                         (new Vector3(edge, 0f, 0f), new Vector3(thickness, height, length)),
                         (new Vector3(-edge, 0f, 0f), new Vector3(thickness, height, length)),
                     })
            {
                var wall = new GameObject("Edge").AddComponent<BoxCollider>();
                wall.transform.SetParent(root, false);
                wall.transform.position = center;
                wall.size = size;
            }
        }

        // ---------------------------------------------------------------- roads, bridge, power line

        /// <summary>
        /// Concrete bridge carrying the main road square across Rödån, with name signs at both ends. The road is
        /// levelled a few centimetres under the deck on both banks, so you step up onto it, never down into it.
        /// </summary>
        static void BuildBridge(Transform parent)
        {
            var crossing = Valley.Bridge;
            float deckTop = Valley.BridgeDeck;
            var root = Group("Bridge", parent);
            root.position = new Vector3(crossing.x, deckTop, crossing.y);
            root.rotation = Quaternion.LookRotation(new Vector3(Valley.BridgeAxis.x, 0f, Valley.BridgeAxis.y));

            const float width = 5.6f;
            float length = Valley.BridgeHalfLength * 2f;
            Box("Deck", root, new Vector3(0f, -0.25f, 0f), new Vector3(width, 0.5f, length), art.Concrete);
            // Abutments under both ends, down into the banks.
            foreach (float z in new[] { -length * 0.5f + 1.5f, length * 0.5f - 1.5f })
                Box("Abutment", root, new Vector3(0f, -2f, z), new Vector3(width + 0.4f, 3f, 3f), art.Concrete);
            float bed = Valley.RiverLevel(crossing.y) - 2.5f;
            float pier = deckTop - bed; // from under the deck to half a metre into the river bed
            foreach (float z in new[] { -8f, 8f })
                Box("Pier", root, new Vector3(0f, -0.5f - pier * 0.5f, z), new Vector3(width - 0.8f, pier, 1.2f), art.Concrete);
            foreach (float x in new[] { -width * 0.5f + 0.1f, width * 0.5f - 0.1f })
            {
                Box("Kerb", root, new Vector3(x, 0.15f, 0f), new Vector3(0.25f, 0.3f, length), art.Concrete);
                Box("Rail", root, new Vector3(x, 1.0f, 0f), new Vector3(0.08f, 0.08f, length), art.Steel);
                for (float z = -length * 0.5f; z <= length * 0.5f; z += 2.5f)
                    Box("RailPost", root, new Vector3(x, 0.6f, z), new Vector3(0.08f, 0.9f, 0.08f), art.Steel, collider: false);
            }

            // Watercourse name signs, on the right for traffic arriving from either side.
            var sign = SignMaterial("Sign_Rodan", new[] { "RÖDÅN" }, SignBlue, SignWhite, 96, 30);
            var size = new Vector2(1.2f, 0.375f);
            Sign(root, new Vector3(width * 0.5f + 0.9f, 0f, -length * 0.5f - 2.5f), Vector3.back, sign, size, 1.7f);
            Sign(root, new Vector3(-width * 0.5f - 0.9f, 0f, length * 0.5f + 2.5f), Vector3.forward, sign, size, 1.7f);
            foreach (var post in root.GetComponentsInChildren<Transform>())
                if (post.name == "Sign")
                    post.position = OnGround(post.position);
        }

        /// <summary>
        /// The hut's supply line: wooden poles from the hut yard along the north side of the main road, over Rödån
        /// beside the bridge and out of the valley, with a drop wire to the hut.
        /// </summary>
        static void BuildPowerLine(Transform parent, Transform hut)
        {
            var root = Group("PowerLine", parent);
            const float poleHeight = 9f;
            var poles = Valley.PowerPoles;
            Vector3[] previous = null;
            for (int i = 0; i < poles.Count; i++)
            {
                var along = poles[Mathf.Min(i + 1, poles.Count - 1)] - poles[Mathf.Max(i - 1, 0)];
                var forward = new Vector3(along.x, 0f, along.y).normalized;
                var right = new Vector3(forward.z, 0f, -forward.x);
                var foot = OnGround(new Vector3(poles[i].x, 0f, poles[i].y)) + Vector3.down * 0.3f;
                var pole = Primitive(PrimitiveType.Cylinder, "Pole", root, foot + Vector3.up * poleHeight * 0.5f, art.Bark);
                pole.transform.localScale = new Vector3(0.26f, poleHeight * 0.5f, 0.26f);
                var armCenter = foot + Vector3.up * (poleHeight - 0.4f);
                Box("CrossArm", root, armCenter, new Vector3(2.2f, 0.12f, 0.12f), art.Wood, Quaternion.LookRotation(forward), collider: false);

                var ends = new[] { armCenter - right * 0.95f + Vector3.up * 0.1f, armCenter + right * 0.95f + Vector3.up * 0.1f };
                if (previous != null)
                    for (int w = 0; w < ends.Length; w++) AddWire(root, previous[w], ends[w]);
                else
                {
                    // Service drop from the first pole to an insulator under the hut's eaves.
                    var insulator = hut.TransformPoint(new Vector3(-2.05f, 2.55f, -1.9f));
                    Box("Insulator", root, insulator, new Vector3(0.12f, 0.12f, 0.12f), art.TowerWhite, collider: false);
                    AddWire(root, ends[0], insulator, sag: 0.5f);
                }
                previous = ends;
            }
        }

        // ---------------------------------------------------------------- signs

        /// <summary>A board on a post. <paramref name="facing"/> points toward the reader, in the parent's space.</summary>
        static void Sign(Transform parent, Vector3 localFoot, Vector3 facing, Material face, Vector2 size, float height)
        {
            var root = Group("Sign", parent);
            root.localPosition = localFoot;
            root.localRotation = Quaternion.LookRotation(facing);
            Box("Post", root, new Vector3(0f, height * 0.5f, -0.06f), new Vector3(0.08f, height, 0.08f), art.Steel);
            Box("Board", root, new Vector3(0f, height, 0f), new Vector3(size.x, size.y, 0.04f), art.Steel, collider: false);
            // Quads face -Z, so turn them to look back at the reader.
            var quad = Primitive(PrimitiveType.Quad, "Face", root, new Vector3(0f, height, 0.025f), face, collider: false).transform;
            quad.localRotation = Quaternion.Euler(0f, 180f, 0f);
            quad.localScale = new Vector3(size.x, size.y, 1f);
        }

        /// <summary>Prints a sign face with the map font, point filtered to match the retro screen.</summary>
        static Material SignMaterial(string name, string[] lines, Color32 background, Color32 ink, int width, int height)
        {
            var pixels = new Color32[width * height];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = background;
            for (int x = 1; x < width - 1; x++)
            {
                pixels[1 * width + x] = ink;
                pixels[(height - 2) * width + x] = ink;
            }
            for (int y = 1; y < height - 1; y++)
            {
                pixels[y * width + 1] = ink;
                pixels[y * width + width - 2] = ink;
            }
            int lineHeight = height / (lines.Length + 1);
            for (int i = 0; i < lines.Length; i++)
            {
                int scale = Beacon.Navigation.MapFont.Width(lines[i], 2) < width - 8 && lines.Length == 1 ? 2 : 1;
                Beacon.Navigation.MapFont.DrawCentered(pixels, width, height, width / 2, height - lineHeight * (i + 1), lines[i], scale, ink);
            }
            var texture = MapBaker.SaveTexture($"Signs/{name}", width, height, pixels, FilterMode.Point);
            return ArtLibrary.Lit(name, texture, Color.white);
        }

        /// <summary>Halcrest site plate at the foot of a tower ladder.</summary>
        static void TowerPlate(Transform tower, string id)
        {
            var plate = SignMaterial($"Plate_{id.Replace("?", "X")}", new[] { $"HALCREST  {id}", "OBEHÖRIGA ÄGA EJ TILLTRÄDE" }, SignWhite, SignInk, 160, 32);
            Sign(tower, new Vector3(1.2f, 0f, 3.2f), Vector3.forward, plate, new Vector2(0.9f, 0.18f), 1.3f);
        }

        // ---------------------------------------------------------------- forest

        static void BuildForest(Transform parent, GameObject player)
        {
            var go = new GameObject("Forest");
            go.transform.SetParent(parent, false);
            var forest = go.AddComponent<Forest>();
            var serialized = new SerializedObject(forest);
            serialized.FindProperty("view").objectReferenceValue = player.GetComponentInChildren<Camera>();
            serialized.FindProperty("player").objectReferenceValue = player.transform;

            var kinds = new (Mesh mesh, Material[] materials, float radius, float height)[Valley.KindCount];
            kinds[Valley.Spruce] = (art.SpruceTree, new[] { art.Spruce, art.Bark }, 0.35f, 6f);
            kinds[Valley.Pine] = (art.PineTree, new[] { art.Pine, art.Bark }, 0.3f, 8f);
            kinds[Valley.YoungSpruce] = (art.SpruceTree, new[] { art.Spruce, art.Bark }, 1.6f, 4f); // branches to the ground
            kinds[Valley.Boulder] = (art.RockMesh, new[] { art.Rock }, 0.45f, 0f);
            kinds[Valley.BogPine] = (art.BogPineTree, new[] { art.Pine, art.Bark }, 0.12f, 3f);

            var list = serialized.FindProperty("kinds");
            list.arraySize = kinds.Length;
            for (int i = 0; i < kinds.Length; i++)
            {
                var element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("mesh").objectReferenceValue = kinds[i].mesh;
                var materials = element.FindPropertyRelative("materials");
                materials.arraySize = kinds[i].materials.Length;
                for (int m = 0; m < kinds[i].materials.Length; m++) materials.GetArrayElementAtIndex(m).objectReferenceValue = kinds[i].materials[m];
                element.FindPropertyRelative("colliderRadius").floatValue = kinds[i].radius;
                element.FindPropertyRelative("colliderHeight").floatValue = kinds[i].height;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- mesh helpers

        static GameObject MeshObject(string name, Transform parent, Mesh mesh, Material material, bool collider)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            MarkStatic(go);
            return go;
        }

        /// <summary>A flat-ish grid; fine enough that per-vertex fog stays smooth across it.</summary>
        static Mesh GridMesh(string name, float xMin, float xMax, float zMin, float zMax, float cell, Func<float, float, float> height)
        {
            int nx = Mathf.CeilToInt((xMax - xMin) / cell), nz = Mathf.CeilToInt((zMax - zMin) / cell);
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int j = 0; j <= nz; j++)
            for (int i = 0; i <= nx; i++)
            {
                float x = Mathf.Lerp(xMin, xMax, i / (float)nx), z = Mathf.Lerp(zMin, zMax, j / (float)nz);
                vertices.Add(new Vector3(x, height(x, z), z));
            }
            for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                int a = j * (nx + 1) + i;
                triangles.AddRange(new[] { a, a + nx + 1, a + 1, a + 1, a + nx + 1, a + nx + 2 });
            }
            return ToMesh(name, vertices, triangles);
        }

        static Mesh ToMesh(string name, List<Vector3> vertices, List<int> triangles)
        {
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            var uvs = new List<Vector2>(vertices.Count);
            foreach (var v in vertices) uvs.Add(new Vector2(v.x, v.z) * 0.25f);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
