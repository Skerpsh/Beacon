using Beacon.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Beacon.EditorTools
{
    /// <summary>
    /// Builds the prototype scene from code: Rödådalen (District 7), a foggy forest valley with ten
    /// serviceable towers, the keeper's hut, Lillsela, and the player with map and compass.
    /// The scene is generated, so edit these files (not the .unity) to change the world.
    /// Split by topic: Valley (landscape), Towers, Hut, Player (rig, systems, interface).
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Prototype.unity";
        const string VolumePath = "Assets/_Project/Settings/PrototypeVolume.asset";

        static readonly Color NightFog = new(0.05f, 0.06f, 0.075f);
        static readonly Color WarmLight = new(1f, 0.68f, 0.38f);
        static readonly Color BeaconRed = new(1f, 0.1f, 0.05f);

        static Vector3 HutPosition => new(Valley.Hut.x, 0f, Valley.Hut.y);

        static ArtLibrary art;
        static System.Random random;
        static MapFeatures features;

        public static void Build(ArtLibrary library)
        {
            art = library;
            random = new System.Random(20261211);
            features = new MapFeatures();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sky = ConfigureAtmosphere();
            var systems = BuildSystems(sky);
            var environment = Group("Environment");
            var towers = Group("Towers");

            BuildTerrain(environment);
            BuildWater(environment);
            BuildShoreWalls(environment);
            BuildPerimeter(environment);
            BuildBridge(environment);
            BuildVillage(environment);
            BuildTowers(towers);
            BuildFence(environment);
            var hut = BuildHut(environment, systems);
            BuildPowerLine(environment, hut.Root);

            var map = MapBaker.BakeMap(features);
            art.AddPrintedMaterials(map, MapBaker.BakeCompassCard());
            hut.TableMap.sharedMaterial = art.TableMap;

            var player = BuildPlayer(hut, systems, map);
            BuildForest(environment, player);
            BuildInterface(player, systems);
            BuildAmbience(player);

            EnsureFolder("Assets/_Project/Scenes");
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
        }

        // ---------------------------------------------------------------- atmosphere

        static Light ConfigureAtmosphere()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.021f;
            RenderSettings.fogColor = NightFog;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.14f, 0.15f, 0.2f);
            RenderSettings.ambientEquatorColor = new Color(0.08f, 0.085f, 0.1f);
            RenderSettings.ambientGroundColor = new Color(0.02f, 0.02f, 0.025f);

            var lighting = Group("Lighting");
            var sky = new GameObject("SkyLight").AddComponent<Light>();
            sky.transform.SetParent(lighting, false);
            sky.type = LightType.Directional;
            sky.color = new Color(0.58f, 0.66f, 0.9f);
            sky.intensity = 0.3f;
            sky.shadows = LightShadows.Soft;
            sky.shadowStrength = 0.85f;
            sky.transform.rotation = Quaternion.Euler(32f, 150f, 0f);
            RenderSettings.sun = sky;

            var volume = new GameObject("PostProcess").AddComponent<Volume>();
            volume.transform.SetParent(lighting, false);
            volume.isGlobal = true;
            volume.sharedProfile = VolumeProfileAsset();
            return sky;
        }

        static VolumeProfile VolumeProfileAsset()
        {
            EnsureFolder("Assets/_Project/Settings");
            AssetDatabase.DeleteAsset(VolumePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumePath);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.value = 0.85f;
            bloom.intensity.value = 1.6f;
            bloom.scatter.value = 0.75f;

            var tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.value = TonemappingMode.Neutral;

            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.value = 0.5f;
            color.contrast.value = 12f;
            color.saturation.value = -18f;
            color.colorFilter.value = new Color(0.92f, 0.97f, 1f);

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.value = 0.28f;
            vignette.smoothness.value = 0.5f;

            var grain = profile.Add<FilmGrain>(true);
            grain.type.value = FilmGrainLookup.Medium3;
            grain.intensity.value = 0.35f;

            foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        // ---------------------------------------------------------------- landscape

        static void BuildTerrain(Transform parent)
        {
            var ground = new GameObject("Terrain");
            ground.transform.SetParent(parent, false);
            ground.AddComponent<MeshFilter>().sharedMesh = art.Terrain;
            ground.AddComponent<MeshRenderer>().sharedMaterial = art.Ground;
            ground.AddComponent<MeshCollider>().sharedMesh = art.Terrain;
            MarkStatic(ground);
        }

        // ---------------------------------------------------------------- helpers

        static GameObject Box(string name, Transform parent, Vector3 localPosition, Vector3 size, Material material,
            Quaternion? rotation = null, bool collider = true)
        {
            var box = Primitive(PrimitiveType.Cube, name, parent, localPosition, material, collider);
            box.transform.localScale = size;
            box.transform.localRotation = rotation ?? Quaternion.identity;
            return box;
        }

        static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Material material, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            MarkStatic(go);
            return go;
        }

        /// <summary>A loose, non-static primitive for things that move with the player.</summary>
        static GameObject Prop(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go;
        }

        static Transform Group(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            return go.transform;
        }

        static void MarkStatic(GameObject go) => GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        static void Unstatic(GameObject go) => GameObjectUtility.SetStaticEditorFlags(go, 0);

        /// <summary>Assigns private [SerializeField]s the same way the inspector would.</summary>
        static void SetFields(Object target, params (string name, object value)[] fields)
        {
            var serialized = new SerializedObject(target);
            foreach (var (name, value) in fields)
            {
                var property = serialized.FindProperty(name)
                    ?? throw new System.ArgumentException($"{target.GetType().Name} has no serialized field '{name}'.");
                switch (value)
                {
                    case null: property.objectReferenceValue = null; break;
                    case Object reference: property.objectReferenceValue = reference; break;
                    case string text: property.stringValue = text; break;
                    case bool flag: property.boolValue = flag; break;
                    case int number when property.propertyType == SerializedPropertyType.Enum: property.enumValueIndex = number; break;
                    case int number: property.intValue = number; break;
                    case float number: property.floatValue = number; break;
                    case Gradient gradient: property.gradientValue = gradient; break;
                    case AnimationCurve curve: property.animationCurveValue = curve; break;
                    case Object[] references:
                        property.arraySize = references.Length;
                        for (int i = 0; i < references.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = references[i];
                        break;
                    default: throw new System.ArgumentException($"Unsupported value type for '{name}'.");
                }
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>On the terrain as built, which is what you see and walk on.</summary>
        static Vector3 OnGround(Vector3 position) => new(position.x, Valley.SurfaceHeight(position.x, position.z), position.z);
        static float Range(float min, float max) => min + (float)random.NextDouble() * (max - min);
        static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);
        static Vector2[] Corners(float h) => new[] { new Vector2(h, h), new Vector2(-h, h), new Vector2(h, -h), new Vector2(-h, -h) };
        static void EnsureFolder(string path) => System.IO.Directory.CreateDirectory(path);
    }
}
