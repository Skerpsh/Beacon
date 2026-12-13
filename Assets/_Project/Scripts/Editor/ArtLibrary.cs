using System.Collections.Generic;
using System.IO;
using Beacon.World;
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
            WindowLit, LampLit, Pine, Spruce, Bark, Rock, Rust, Indicator, Glow, Blanket, MapSheet, TableMap, CompassCard, PencilTip,
            Water, FaluRed, WhiteTrim, WindowDark, Plastic, Monitor, Screen, StickyNote, TableWood, PhoneFrame, PhoneGlass, PhoneScreen;
        public Mesh SpruceTree, PineTree, BogPineTree, RockMesh;
        public Mesh Terrain;

        public static ArtLibrary Build()
        {
            foreach (var dir in new[] { TextureDir, MaterialDir, MeshDir }) Directory.CreateDirectory(dir);

            var grass = Texture("Grass", new Color(0.55f, 0.6f, 0.45f), 0.35f, 11, streaks: false);
            var concrete = Texture("Concrete", new Color(0.7f, 0.7f, 0.68f), 0.25f, 12, streaks: false);
            var metal = Texture("Metal", new Color(0.8f, 0.78f, 0.75f), 0.3f, 13, streaks: true);
            var planks = Texture("Planks", new Color(0.7f, 0.62f, 0.5f), 0.3f, 14, streaks: true, planks: true);
            var needles = Texture("Needles", new Color(0.6f, 0.7f, 0.55f), 0.45f, 15, streaks: false);
            var ripples = Texture("Ripples", Color.white, 1f, 16, streaks: true);

            var lib = new ArtLibrary
            {
                Ground = GroundMaterial(grass, concrete, RockFaceTexture()),
                Concrete = Lit("Concrete", concrete, new Color(0.55f, 0.55f, 0.53f)),
                TowerRed = Lit("TowerRed", metal, new Color(0.72f, 0.18f, 0.1f)),
                TowerWhite = Lit("TowerWhite", metal, new Color(0.82f, 0.8f, 0.76f)),
                Steel = Lit("Steel", metal, new Color(0.42f, 0.43f, 0.45f)),
                DarkSteel = Lit("DarkSteel", metal, new Color(0.16f, 0.17f, 0.19f)),
                Wood = Lit("Wood", planks, new Color(0.42f, 0.32f, 0.22f)),
                TableWood = Lit("TableWood", planks, new Color(0.42f, 0.32f, 0.22f), snap: false), // the map lies on it
                HutWall = Lit("HutWall", planks, new Color(0.32f, 0.36f, 0.3f)),
                Roof = Lit("Roof", metal, new Color(0.24f, 0.21f, 0.19f)),
                WindowLit = Lit("WindowLit", null, Color.black, emission: new Color(2.4f, 1.5f, 0.65f)),
                LampLit = Lit("LampLit", null, Color.black, emission: new Color(4f, 2.8f, 1.6f)),
                Pine = Lit("Pine", needles, new Color(0.16f, 0.24f, 0.17f), instanced: true),
                Spruce = Lit("Spruce", needles, new Color(0.1f, 0.17f, 0.13f), instanced: true),
                Bark = Lit("Bark", planks, new Color(0.24f, 0.17f, 0.12f), instanced: true),
                Rock = Lit("Rock", concrete, new Color(0.38f, 0.38f, 0.4f), instanced: true),
                Water = WaterMaterial(ripples),
                WindowDark = Lit("WindowDark", null, new Color(0.03f, 0.035f, 0.04f)),
                FaluRed = Lit("FaluRed", planks, new Color(0.45f, 0.12f, 0.08f)),
                WhiteTrim = Lit("WhiteTrim", planks, new Color(0.75f, 0.74f, 0.7f)),
                Rust = Lit("Rust", metal, new Color(0.45f, 0.2f, 0.12f)),
                Indicator = Lit("Indicator", null, new Color(0.05f, 0.05f, 0.05f)),
                Plastic = Lit("Plastic", null, new Color(0.74f, 0.7f, 0.6f)),
                // The screen, the note and the table map lie millimetres off a face: snapping would poke it through them.
                Monitor = Lit("Monitor", null, new Color(0.74f, 0.7f, 0.6f), snap: false),
                Screen = Unlit("ComputerScreen", null, Color.white),
                StickyNote = Lit("StickyNote", null, new Color(0.93f, 0.84f, 0.36f), snap: false),
                // Held a hand's width from the eye, where snapping would shake it and poke the glass through the screen.
                PhoneFrame = Lit("PhoneFrame", null, new Color(0.2f, 0.21f, 0.23f), snap: false),
                PhoneGlass = Lit("PhoneGlass", null, new Color(0.015f, 0.016f, 0.02f), snap: false),
                PhoneScreen = LoadOrCreateMaterial("PhoneScreen", "Beacon/PixelScreen"),
                Glow = GlowMaterial("BeaconGlowRed"),
                Blanket = Lit("Blanket", planks, new Color(0.45f, 0.16f, 0.12f)),
                PencilTip = Unlit("PencilTip", null, new Color(0.7f, 0.12f, 0.06f)),
                SpruceTree = SaveMesh("SpruceTree", BuildTree(
                    new[] { 0.6f, 2.6f, 4.6f, 6.6f, 8.4f }, new[] { 3.2f, 3f, 2.8f, 2.6f, 2.6f }, new[] { 2f, 1.7f, 1.35f, 1f, 0.6f },
                    sides: 6, trunkHeight: 3f, trunkRadius: 0.18f)),
                PineTree = SaveMesh("PineTree", BuildTree(
                    new[] { 6f, 7.4f }, new[] { 2.4f, 2f }, new[] { 2.2f, 1.5f }, sides: 7, trunkHeight: 8f, trunkRadius: 0.2f)),
                BogPineTree = SaveMesh("BogPineTree", BuildTree(
                    new[] { 0.9f, 2f }, new[] { 1.8f, 1.4f }, new[] { 1.1f, 0.7f }, sides: 5, trunkHeight: 2.6f, trunkRadius: 0.1f)),
                RockMesh = SaveMesh("Rock", BuildRock()),
                Terrain = SaveMesh("Terrain", BuildTerrain()),
            };
            AssetDatabase.SaveAssets();
            return lib;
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
            return Save(name, texture);
        }

        /// <summary>
        /// Bare rock for steep ground, seen across the face: mottled grey with paler lichen and darker water stains,
        /// broken by wandering fractures, a few long and more short. Tiles both ways; the material's face colour tints it.
        /// </summary>
        static Texture2D RockFaceTexture()
        {
            const int size = 64;
            var random = new System.Random(17);
            var value = new float[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size * Mathf.PI * 2f, v = y / (float)size * Mathf.PI * 2f;
                float mottle = Torus(u, v, 1.4f, 17f) * 0.6f + Torus(u, v, 3.5f, 29f) * 0.4f;
                float stain = Mathf.PerlinNoise(70f + Mathf.Cos(u) * 3f, 70f + Mathf.Sin(u) * 3f); // runs straight down the face
                float shade = 0.62f + 0.42f * mottle - 0.5f * Mathf.Max(0f, stain - 0.58f) + 0.06f * ((float)random.NextDouble() - 0.5f);
                if (Torus(u, v, 5f, 40f) > 0.68f) shade *= 1.18f;
                value[y * size + x] = shade;
            }
            for (int k = 0; k < 9; k++)
            {
                int x = random.Next(size), y = random.Next(size), length = 10 + random.Next(k < 3 ? 54 : 18);
                for (int step = 0; step < length; step++)
                {
                    value[y * size + x] *= 0.5f;
                    value[y * size + (x + 1) % size] *= 1.12f; // the lit lip of the crack
                    y = (y + 1) % size;
                    int turn = random.Next(5);
                    if (turn == 0) x = (x + 1) % size;
                    else if (turn == 1) x = (x + size - 1) % size;
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int i = 0; i < value.Length; i++) texture.SetPixel(i % size, i / size, new Color(value[i], value[i], value[i] * 1.02f));
            return Save("RockFace", texture);

            static float Torus(float u, float v, float scale, float seed) =>
                Mathf.PerlinNoise(seed + Mathf.Cos(u) * scale, seed + Mathf.Sin(u) * scale + Mathf.Cos(v) * scale + Mathf.Sin(v) * scale);
        }

        static readonly int[] Bayer4 = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        /// <summary>The game icon: a banded mast with its beacon lit against a dusk sky, drawn at 32 px and scaled up 8x.</summary>
        public static Texture2D Icon()
        {
            Directory.CreateDirectory(TextureDir);
            return Save("Icon", IconTexture());
        }

        static Texture2D IconTexture()
        {
            const int size = 32, scale = 8, top = 25;
            var red = new Color(0.66f, 0.17f, 0.1f);
            var white = new Color(0.8f, 0.78f, 0.74f);
            var steel = new Color(0.22f, 0.22f, 0.25f);
            var dark = new Color(0.1f, 0.1f, 0.12f);
            var pixels = new Color[size * size]; // row 0 is the bottom

            void Put(int x, int y, Color color)
            {
                if (x is >= 0 and < size && y is >= 0 and < size) pixels[y * size + x] = color;
            }

            void Blend(int x, int y, Color color, float amount)
            {
                if (x is >= 0 and < size && y is >= 0 and < size) pixels[y * size + x] = Color.Lerp(pixels[y * size + x], color, amount);
            }

            float Left(float y) => Mathf.Lerp(8.5f, 13.5f, y / top);
            float Right(float y) => Mathf.Lerp(22.5f, 17.5f, y / top);

            // Dusk sky, darker overhead, with the screen's own 4x4 ordered dither and 24 steps.
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var sky = Color.Lerp(new Color(0.24f, 0.19f, 0.22f), new Color(0.06f, 0.07f, 0.11f), y / (size - 1f));
                float threshold = Bayer4[(y & 3) * 4 + (x & 3)] / 16f;
                pixels[y * size + x] = new Color(Mathf.Floor(sky.r * 24f + threshold) / 24f,
                    Mathf.Floor(sky.g * 24f + threshold) / 24f, Mathf.Floor(sky.b * 24f + threshold) / 24f);
            }

            // One brace per segment, leaning the other way each time, behind the legs.
            for (int segment = 0; segment * 5 < top; segment++)
            {
                int y0 = segment * 5;
                for (int t = 0; t <= 5; t++)
                {
                    float from = segment % 2 == 0 ? Left(y0) : Right(y0);
                    float to = segment % 2 == 0 ? Right(y0 + 5) : Left(y0 + 5);
                    Put(Mathf.RoundToInt(Mathf.Lerp(from, to, t / 5f)), y0 + t, steel);
                }
            }

            // Red and white legs narrowing upwards, a girt every five pixels, the deck and the lamp post.
            for (int y = 0; y <= top; y++)
            {
                var band = y / 4 % 2 == 0 ? red : white;
                Put(Mathf.RoundToInt(Left(y)), y, band);
                Put(Mathf.RoundToInt(Right(y)), y, band);
                if (y % 5 == 0)
                    for (int x = Mathf.RoundToInt(Left(y)); x <= Mathf.RoundToInt(Right(y)); x++)
                        Put(x, y, Color.Lerp(band, Color.black, 0.2f));
            }
            for (int y = top + 1; y <= top + 2; y++)
            for (int x = Mathf.RoundToInt(Left(top)) - 1; x <= Mathf.RoundToInt(Right(top)) + 1; x++)
                Put(x, y, dark);
            Put(15, top + 3, dark);
            Put(16, top + 3, dark);

            // The beacon, glowing through the dusk, and the two steady lights halfway up.
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = (x - 15.5f) * (x - 15.5f) + (y - top - 4.5f) * (y - top - 4.5f);
                Blend(x, y, new Color(1f, 0.32f, 0.2f), Mathf.Exp(-distance / 9f) * 0.9f);
            }
            for (int x = 15; x <= 16; x++)
            for (int y = top + 4; y <= top + 5; y++)
                Put(x, y, new Color(1f, 0.6f, 0.48f));
            foreach (int x in new[] { Mathf.RoundToInt(Left(12)) - 1, Mathf.RoundToInt(Right(12)) + 1 })
            {
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    Blend(x + dx, 12 + dy, new Color(1f, 0.3f, 0.18f), 0.35f);
                Put(x, 12, new Color(0.95f, 0.3f, 0.18f));
            }

            // Spruce tops along the bottom.
            for (int x = 0; x < size; x++)
            {
                int height = 2 + Mathf.Max(0, 4 - Mathf.Abs((x + 1) % 7 - 3) * 2);
                for (int y = 0; y < height; y++) Put(x, y, new Color(0.03f, 0.05f, 0.045f));
            }

            var texture = new Texture2D(size * scale, size * scale, TextureFormat.RGBA32, false);
            var scaled = new Color[size * scale * size * scale];
            for (int y = 0; y < size * scale; y++)
            for (int x = 0; x < size * scale; x++)
                scaled[y * size * scale + x] = pixels[y / scale * size + x / scale];
            texture.SetPixels(scaled);
            texture.Apply();
            return texture;
        }

        static Texture2D Save(string name, Texture2D texture)
        {
            int size = texture.width;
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

        /// <summary>Dark water that ripples and shows the sky (see the shader's water surface), rippled by <paramref name="ripples"/>.</summary>
        static Material WaterMaterial(Texture2D ripples)
        {
            var material = Lit("Water", ripples, new Color(0.06f, 0.08f, 0.09f));
            material.SetFloat("_VertexSnap", 0f); // a flat sheet wobbling against the snapped shore reads as flicker
            material.SetFloat("_RippleTiling", 0.09f);
            material.SetFloat("_Reflection", 0.85f);
            material.SetFloat("_WaterOn", 1f);
            material.EnableKeyword("_WATER");
            return material;
        }

        /// <summary>
        /// Grass tinted per vertex, with gravel roads, yards, tracks, scree and stony shores painted in from the ground mask,
        /// and bare rock (<paramref name="rock"/>) wherever it is too steep for grass.
        /// </summary>
        static Material GroundMaterial(Texture2D grass, Texture2D gravel, Texture2D rock)
        {
            var material = Lit("Ground", grass, new Color(0.42f, 0.44f, 0.36f), tiling: 420f, vertexColor: true);
            float size = Valley.TerrainSize;
            material.SetTexture("_GroundMask", GroundMask());
            material.SetVector("_GroundMaskRect", new Vector4(-size * 0.5f, -size * 0.5f, 1f / size, 1f / size));
            material.SetTexture("_GravelMap", gravel);
            material.SetFloat("_GravelTiling", 0.25f);
            material.SetColor("_GravelColor", new Color(0.62f, 0.58f, 0.52f));
            material.SetColor("_TrackColor", new Color(0.42f, 0.36f, 0.28f, 0.8f));
            material.SetColor("_FaceColor", new Color(0.4f, 0.4f, 0.41f));
            material.SetTexture("_FaceMap", rock);
            material.SetFloat("_FaceTiling", 0.12f);
            material.SetFloat("_GroundMaskOn", 1f);
            material.EnableKeyword("_GROUND_MASK");
            return material;
        }

        /// <summary>
        /// What the ground is made of, a little over a metre per texel across the whole terrain:
        /// 0 grass, 0.5 a worn forest track, 1 gravel (roads, yards, the foot of every mast).
        /// </summary>
        static Texture2D GroundMask()
        {
            const int size = 2048;
            float texel = Valley.TerrainSize / size, origin = -Valley.TerrainSize * 0.5f;
            var values = new float[size * size];

            foreach (var road in Valley.Roads)
            {
                float value = road.Kind == RoadKind.Track ? 0.5f : 1f;
                for (int s = 1; s < road.Points.Length; s++)
                {
                    var a = road.Points[s - 1];
                    var b = road.Points[s];
                    Paint(Vector2.Min(a, b), Vector2.Max(a, b), road.HalfWidth, value, p => Road.SegmentDistance(p, a, b));
                }
            }
            foreach (var (center, radius) in Valley.GravelYards)
                Paint(center, center, radius, 1f, p => Vector2.Distance(p, center));

            // Stony ground: Gråberget's scree, the waterline of lake, islets and river, and rubble along the cutting's walls.
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px = origin + (x + 0.5f) * texel, pz = origin + (y + 0.5f) * texel;
                float stones = 0f;
                float foot = Valley.CliffFoot(px, pz);
                if (foot > -16f && foot < 4f) stones = Mathf.PerlinNoise(px * 0.15f, pz * 0.15f) > 0.3f ? 1f : 0.5f;
                if (pz < Valley.LakeNorth + 30f || Mathf.Abs(px - Valley.RiverX(pz)) < 30f)
                {
                    float depth = Valley.WaterDepth(px, pz);
                    if (depth > -0.6f && depth < 0.5f && Valley.CoverAt(px, pz) != Cover.Bog) stones = 1f;
                }
                if (Valley.TryNearestRoad(px, pz, out var cut) && cut.Road.FlatAt(cut.Index) > cut.Road.Flat + 1f
                    && cut.Distance > cut.Road.FlatAt(cut.Index) - 4f) stones = 1f;
                int i = y * size + x;
                if (stones > values[i]) values[i] = stones;
            }

            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                byte v = (byte)Mathf.RoundToInt(values[i] * 255f);
                pixels[i] = new Color32(v, v, v, 255);
            }
            string path = $"{TextureDir}/GroundMask.png";
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.SingleChannel;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.singleChannelComponent = TextureImporterSingleChannelComponent.Red;
            importer.SetTextureSettings(settings);
            importer.sRGBTexture = false;
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = size;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);

            // Coverage with a one-texel soft edge, kept where it is stronger than what is already painted.
            void Paint(Vector2 min, Vector2 max, float radius, float value, System.Func<Vector2, float> distance)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt((min.x - radius - 2f * texel - origin) / texel));
                int x1 = Mathf.Min(size - 1, Mathf.CeilToInt((max.x + radius + 2f * texel - origin) / texel));
                int y0 = Mathf.Max(0, Mathf.FloorToInt((min.y - radius - 2f * texel - origin) / texel));
                int y1 = Mathf.Min(size - 1, Mathf.CeilToInt((max.y + radius + 2f * texel - origin) / texel));
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var p = new Vector2(origin + (x + 0.5f) * texel, origin + (y + 0.5f) * texel);
                    float cover = Mathf.Clamp01((radius - distance(p)) / texel + 0.5f) * value;
                    int i = y * size + x;
                    if (cover > values[i]) values[i] = cover;
                }
            }
        }

        public static Material Lit(string name, Texture2D texture, Color color, float tiling = 1f, Color emission = default,
            bool instanced = false, bool vertexColor = false, bool snap = true)
        {
            var material = LoadOrCreateMaterial(name, "Beacon/RetroLit");
            material.SetFloat("_VertexSnap", snap ? 1f : 0f);
            material.enableInstancing = instanced;
            material.SetFloat("_UseVertexColor", vertexColor ? 1f : 0f);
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
            TableMap = Lit("TableMap", map, Color.white, snap: false);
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

        public static Mesh SaveMesh(string name, Mesh mesh)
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

        /// <summary>
        /// Stacked faceted cones on a prism trunk, flat shaded, origin at the trunk base.
        /// Submesh 0 is the needles, submesh 1 the bark.
        /// </summary>
        static Mesh BuildTree(float[] bases, float[] heights, float[] radii, int sides, float trunkHeight, float trunkRadius)
        {
            var crown = new FlatMeshBuilder();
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
                    crown.Triangle(apex, p0, p1, new Vector3(mid.x, 0.4f, mid.z));
                    crown.Triangle(center, p0, p1, Vector3.down);
                }
            }

            var trunk = new FlatMeshBuilder();
            const int trunkSides = 5;
            for (int s = 0; s < trunkSides; s++)
            {
                float a0 = s * Mathf.PI * 2f / trunkSides, a1 = (s + 1) * Mathf.PI * 2f / trunkSides;
                var b0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * trunkRadius;
                var b1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * trunkRadius;
                var top = Vector3.up * trunkHeight;
                var outward = (b0 + b1) * 0.5f;
                trunk.Triangle(b0 + Vector3.down * 0.5f, b1 + Vector3.down * 0.5f, b1 * 0.6f + top, outward);
                trunk.Triangle(b0 + Vector3.down * 0.5f, b1 * 0.6f + top, b0 * 0.6f + top, outward);
            }
            return FlatMeshBuilder.Combine("Tree", crown, trunk);
        }

        /// <summary>A lumpy flat-shaded boulder, radius about 0.5, centred so it sits half buried.</summary>
        static Mesh BuildRock()
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var points = new[]
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            var random = new System.Random(5);
            for (int i = 0; i < points.Length; i++)
                points[i] = points[i].normalized * (0.5f * (0.8f + 0.4f * (float)random.NextDouble())) + Vector3.up * -0.08f;
            int[] faces =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };
            var rock = new FlatMeshBuilder();
            for (int i = 0; i < faces.Length; i += 3)
            {
                var a = points[faces[i]];
                var b = points[faces[i + 1]];
                var c = points[faces[i + 2]];
                rock.Triangle(a, b, c, (a + b + c) / 3f);
            }
            return rock.ToMesh("Rock");
        }

        /// <summary>The valley's terrain grid, vertex for vertex the surface <see cref="Valley.SurfaceHeight"/> describes.</summary>
        static Mesh BuildTerrain()
        {
            const int cells = Valley.TerrainCells;
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            for (int z = 0; z <= cells; z++)
            for (int x = 0; x <= cells; x++)
            {
                float px = Valley.GridX(x), pz = Valley.GridZ(z);
                vertices.Add(new Vector3(px, Valley.GridHeight(x, z), pz));
                uvs.Add(new Vector2(x / (float)cells, z / (float)cells));
                colors.Add(GroundTint(px, pz));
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
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Multiplies the ground colour: grass by default, greyer where steep, sedge and rust-red moss on the bog with peat
        /// under its pools, slash on clear-cuts.
        /// </summary>
        static Color GroundTint(float x, float z)
        {
            if (Valley.Slope(x, z) > 0.8f) return new Color(0.78f, 0.78f, 0.86f);
            return Valley.CoverAt(x, z) switch
            {
                Cover.Bog when Valley.WaterDepth(x, z) > 0f => new Color(0.45f, 0.36f, 0.27f),
                Cover.Bog => Color.Lerp(new Color(0.95f, 0.78f, 0.45f), new Color(0.95f, 0.52f, 0.36f),
                    Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.7f, Mathf.PerlinNoise(x * 0.035f + 3f, z * 0.035f + 7f)))),
                Cover.Water => new Color(0.5f, 0.5f, 0.45f),
                Cover.Open => new Color(0.82f, 0.76f, 0.58f),
                _ => new Color(0.72f, 0.77f, 0.69f),
            };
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

            /// <summary>One mesh with a submesh per builder, in order.</summary>
            public static Mesh Combine(string name, params FlatMeshBuilder[] parts)
            {
                var all = new FlatMeshBuilder();
                var ranges = new List<(int start, int count)>();
                foreach (var part in parts)
                {
                    ranges.Add((all.vertices.Count, part.vertices.Count));
                    all.vertices.AddRange(part.vertices);
                    all.normals.AddRange(part.normals);
                    all.uvs.AddRange(part.uvs);
                }
                var mesh = new Mesh { name = name };
                mesh.SetVertices(all.vertices);
                mesh.SetNormals(all.normals);
                mesh.SetUVs(0, all.uvs);
                mesh.subMeshCount = ranges.Count;
                for (int i = 0; i < ranges.Count; i++)
                {
                    var indices = new int[ranges[i].count];
                    for (int k = 0; k < indices.Length; k++) indices[k] = ranges[i].start + k;
                    mesh.SetTriangles(indices, i);
                }
                mesh.RecalculateBounds();
                return mesh;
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
