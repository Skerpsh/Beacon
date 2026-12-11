using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Beacon.EditorTools
{
    /// <summary>
    /// Generates the placeholder art used by the prototype: tiny point-filtered textures,
    /// RetroLit materials and low-poly meshes. Re-running updates assets in place (GUIDs stay stable).
    /// shortcut: everything is procedural greybox art, swap for authored assets as they arrive.
    /// </summary>
    public sealed class ArtLibrary
    {
        const string Root = "Assets/_Project/Art";
        const string TextureDir = Root + "/Textures";
        const string MaterialDir = Root + "/Materials";
        const string MeshDir = Root + "/Meshes";

        public Material Ground, Concrete, TowerRed, TowerWhite, Steel, DarkSteel, Wood, HutWall, Roof,
            WindowLit, LampLit, Pine, Bark, Rock, Rust, Indicator, Glow, Blanket, MapSheet, TableMap, CompassCard, PencilTip;
        public Mesh PineCrown;
        public Mesh Terrain;

        public static ArtLibrary Build()
        {
            foreach (var dir in new[] { TextureDir, MaterialDir, MeshDir }) Directory.CreateDirectory(dir);

            var grass = Texture("Grass", new Color(0.55f, 0.6f, 0.45f), 0.35f, 11, streaks: false);
            var concrete = Texture("Concrete", new Color(0.7f, 0.7f, 0.68f), 0.25f, 12, streaks: false);
            var metal = Texture("Metal", new Color(0.8f, 0.78f, 0.75f), 0.3f, 13, streaks: true);
            var planks = Texture("Planks", new Color(0.7f, 0.62f, 0.5f), 0.3f, 14, streaks: true, planks: true);
            var needles = Texture("Needles", new Color(0.6f, 0.7f, 0.55f), 0.45f, 15, streaks: false);

            var lib = new ArtLibrary
            {
                Ground = Lit("Ground", grass, new Color(0.3f, 0.34f, 0.25f), tiling: 160f),
                Concrete = Lit("Concrete", concrete, new Color(0.55f, 0.55f, 0.53f)),
                TowerRed = Lit("TowerRed", metal, new Color(0.72f, 0.18f, 0.1f)),
                TowerWhite = Lit("TowerWhite", metal, new Color(0.82f, 0.8f, 0.76f)),
                Steel = Lit("Steel", metal, new Color(0.42f, 0.43f, 0.45f)),
                DarkSteel = Lit("DarkSteel", metal, new Color(0.16f, 0.17f, 0.19f)),
                Wood = Lit("Wood", planks, new Color(0.42f, 0.32f, 0.22f)),
                HutWall = Lit("HutWall", planks, new Color(0.32f, 0.36f, 0.3f)),
                Roof = Lit("Roof", metal, new Color(0.24f, 0.21f, 0.19f)),
                WindowLit = Lit("WindowLit", null, Color.black, emission: new Color(2.4f, 1.5f, 0.65f)),
                LampLit = Lit("LampLit", null, Color.black, emission: new Color(4f, 2.8f, 1.6f)),
                Pine = Lit("Pine", needles, new Color(0.16f, 0.24f, 0.17f)),
                Bark = Lit("Bark", planks, new Color(0.24f, 0.17f, 0.12f)),
                Rock = Lit("Rock", concrete, new Color(0.38f, 0.38f, 0.4f)),
                Rust = Lit("Rust", metal, new Color(0.45f, 0.2f, 0.12f)),
                Indicator = Lit("Indicator", null, new Color(0.05f, 0.05f, 0.05f)),
                Glow = GlowMaterial("BeaconGlowRed"),
                Blanket = Lit("Blanket", planks, new Color(0.45f, 0.16f, 0.12f)),
                PencilTip = Unlit("PencilTip", null, new Color(0.7f, 0.12f, 0.06f)),
                PineCrown = SaveMesh("PineCrown", BuildPineCrown()),
                Terrain = SaveMesh("Terrain", BuildTerrain()),
            };
            AssetDatabase.SaveAssets();
            return lib;
        }

        /// <summary>Terrain height: flat around the tower site, rolling hills further out.</summary>
        public static float Height(float x, float z)
        {
            float distance = Mathf.Sqrt(x * x + z * z);
            float mask = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(45f, 180f, distance));
            float hills = (Mathf.PerlinNoise(x * 0.007f + 31f, z * 0.007f + 17f) - 0.35f) * 30f;
            float bumps = (Mathf.PerlinNoise(x * 0.04f + 5f, z * 0.04f + 9f) - 0.5f) * 1.2f;
            return hills * mask + bumps * Mathf.Max(mask, 0.25f);
        }

        static Texture2D Texture(string name, Color tint, float variation, int seed, bool streaks, bool planks = false)
        {
            const int size = 64;
            var random = new System.Random(seed);
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // Tileable large-scale noise from a torus mapping, plus per-pixel grain.
                float u = x / (float)size * Mathf.PI * 2f, v = y / (float)size * Mathf.PI * 2f;
                float sx = streaks ? 6f : 2f, sy = streaks ? 0.6f : 2f;
                float n = Mathf.PerlinNoise(seed + Mathf.Cos(u) * sx, seed + Mathf.Sin(u) * sx + Mathf.Cos(v) * sy + Mathf.Sin(v) * sy);
                float grain = (float)random.NextDouble();
                float value = 1f - variation + (n * 0.7f + grain * 0.3f) * variation;
                if (planks && x % 16 == 0) value *= 0.55f;
                texture.SetPixel(x, y, tint * value);
            }

            string path = $"{TextureDir}/{name}.png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = size;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material Lit(string name, Texture2D texture, Color color, float tiling = 1f, Color emission = default)
        {
            var material = LoadOrCreateMaterial(name, "Beacon/RetroLit");
            material.SetTexture("_BaseMap", texture);
            material.SetTextureScale("_BaseMap", Vector2.one * tiling);
            material.SetColor("_BaseColor", color);
            material.SetColor("_EmissionColor", emission);
            material.globalIlluminationFlags = emission.maxColorComponent > 0f
                ? MaterialGlobalIlluminationFlags.BakedEmissive
                : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Hand-held paper items use unlit materials; their scripts dim them to match the light around.</summary>
        public static Material Unlit(string name, Texture2D texture, Color color)
        {
            var material = LoadOrCreateMaterial(name, "Universal Render Pipeline/Unlit");
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        public void AddPrintedMaterials(Texture2D map, Texture2D compassCard)
        {
            MapSheet = Unlit("MapSheet", map, Color.white);
            TableMap = Lit("TableMap", map, Color.white);
            CompassCard = Unlit("CompassCard", compassCard, Color.white);
            AssetDatabase.SaveAssets();
        }

        static Material GlowMaterial(string name)
        {
            var material = LoadOrCreateMaterial(name, "Beacon/BeaconGlow");
            material.SetColor("_Color", new Color(1f, 0.07f, 0.03f));
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material LoadOrCreateMaterial(string name, string shaderName)
        {
            string path = $"{MaterialDir}/{name}.mat";
            var shader = Shader.Find(shaderName);
            if (shader == null) throw new System.InvalidOperationException($"Shader '{shaderName}' not found or failed to compile.");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                material.shader = shader;
                return material;
            }
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static Mesh SaveMesh(string name, Mesh mesh)
        {
            string path = $"{MeshDir}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
            return existing;
        }

        /// <summary>Three stacked faceted cones, flat shaded. Origin at the trunk base.</summary>
        static Mesh BuildPineCrown()
        {
            var builder = new FlatMeshBuilder();
            const int sides = 7;
            float[] bases = { 1.2f, 2.8f, 4.2f };
            float[] heights = { 2.8f, 2.4f, 2.0f };
            float[] radii = { 1.7f, 1.25f, 0.8f };
            for (int tier = 0; tier < bases.Length; tier++)
            {
                var apex = new Vector3(0f, bases[tier] + heights[tier], 0f);
                var center = new Vector3(0f, bases[tier], 0f);
                float twist = tier * 0.45f;
                for (int s = 0; s < sides; s++)
                {
                    float a0 = twist + s * Mathf.PI * 2f / sides, a1 = twist + (s + 1) * Mathf.PI * 2f / sides;
                    var p0 = center + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * radii[tier];
                    var p1 = center + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * radii[tier];
                    var mid = (p0 + p1) * 0.5f;
                    builder.Triangle(apex, p0, p1, new Vector3(mid.x, 0.4f, mid.z));
                    builder.Triangle(center, p0, p1, Vector3.down);
                }
            }
            var mesh = builder.ToMesh("PineCrown");
            return mesh;
        }

        static Mesh BuildTerrain()
        {
            const float size = 900f;
            const int cells = 90;
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int z = 0; z <= cells; z++)
            for (int x = 0; x <= cells; x++)
            {
                float px = (x / (float)cells - 0.5f) * size, pz = (z / (float)cells - 0.5f) * size;
                vertices.Add(new Vector3(px, Height(px, pz), pz));
                uvs.Add(new Vector2(x / (float)cells, z / (float)cells));
            }
            for (int z = 0; z < cells; z++)
            for (int x = 0; x < cells; x++)
            {
                int i = z * (cells + 1) + x;
                triangles.AddRange(new[] { i, i + cells + 1, i + 1, i + 1, i + cells + 1, i + cells + 2 });
            }

            var mesh = new Mesh { name = "Terrain", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        sealed class FlatMeshBuilder
        {
            readonly List<Vector3> vertices = new();
            readonly List<Vector3> normals = new();
            readonly List<Vector2> uvs = new();

            /// <summary>Adds a triangle whose front face points along <paramref name="outward"/>.</summary>
            public void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
            {
                var normal = Vector3.Cross(b - a, c - a).normalized;
                if (Vector3.Dot(normal, outward) < 0f)
                {
                    (b, c) = (c, b);
                    normal = -normal;
                }
                vertices.AddRange(new[] { a, b, c });
                normals.AddRange(new[] { normal, normal, normal });
                uvs.AddRange(new[] { new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(1f, 0f) });
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uvs);
                var indices = new int[vertices.Count];
                for (int i = 0; i < indices.Length; i++) indices[i] = i;
                mesh.SetTriangles(indices, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
