using Beacon.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Beacon.EditorTools
{
    /// <summary>
    /// Builds the prototype scene from code: District 7, a foggy valley with serviceable towers,
    /// the keeper's hut, distant towers on the horizon, and the player with map and compass.
    /// The scene is generated, so edit these files (not the .unity) to change the world.
    /// Split by topic: Towers, Hut, Player (rig, systems, interface).
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Prototype.unity";
        const string VolumePath = "Assets/_Project/Settings/PrototypeVolume.asset";

        static readonly Color NightFog = new(0.05f, 0.06f, 0.075f);
        static readonly Color WarmLight = new(1f, 0.68f, 0.38f);
        static readonly Color BeaconRed = new(1f, 0.1f, 0.05f);

        static readonly Vector3 HutPosition = new(-8.5f, 0f, 12f);
        static readonly Vector3 PowerLineDirection = new Vector3(-1f, 0f, 0.35f).normalized;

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
            BuildServiceTower(towers, "T-01", Vector3.zero, 10, TowerState.Failed);
            BuildServiceTower(towers, "T-02", new Vector3(-175f, 0f, -110f), 8, TowerState.Failed, cacheLamps: 1);
            BuildServiceTower(towers, "T-03", new Vector3(150f, 0f, -215f), 12, TowerState.Failed, cacheLamps: 1, cacheBatteries: 1);
            BuildServiceTower(towers, "T-04", new Vector3(95f, 0f, 190f), 9, TowerState.Operational);
            BuildFence(environment);
            var hut = BuildHut(environment, systems);
            BuildPowerLine(environment, HutPosition + new Vector3(-2.5f, 0f, 2f));
            BuildRocks(environment);
            BuildForest(environment);
            BuildDistantTowers(towers);

            var map = MapBaker.BakeMap(features);
            art.AddPrintedMaterials(map, MapBaker.BakeCompassCard());
            hut.TableMap.sharedMaterial = art.TableMap;

            var player = BuildPlayer(hut, systems, map);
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

        static void BuildRocks(Transform parent)
        {
            for (int i = 0; i < 90; i++)
            {
                var position = RandomRing(12f, 380f);
                if (NearTower(position, 6f) || Vector3.Distance(Flat(position), Flat(HutPosition)) < 7f) continue;
                var rock = Primitive(PrimitiveType.Sphere, "Rock", parent, position, art.Rock);
                rock.transform.localScale = new Vector3(Range(0.6f, 2.4f), Range(0.4f, 1.3f), Range(0.6f, 2.2f));
                rock.transform.rotation = Quaternion.Euler(Range(-15f, 15f), Range(0f, 360f), Range(-15f, 15f));
                rock.transform.position += Vector3.down * rock.transform.localScale.y * 0.2f;
            }
        }

        static void BuildForest(Transform parent)
        {
            var root = Group("Forest", parent);
            int placed = 0;
            for (int attempt = 0; attempt < 4000 && placed < 520; attempt++)
            {
                var position = RandomRing(20f, 430f);
                if (Vector3.Distance(Flat(position), Flat(HutPosition)) < 11f) continue;
                if (Mathf.Abs(position.x) < 4f && position.z > 0f && position.z < 30f) continue; // keep the yard clear
                if (NearPowerLine(position) || NearTower(position, 14f)) continue;

                float scale = Range(0.8f, 1.7f);
                var tree = new GameObject("Pine");
                tree.transform.SetParent(root, false);
                tree.transform.SetPositionAndRotation(position + Vector3.down * 0.2f, Quaternion.Euler(0f, Range(0f, 360f), 0f));
                tree.transform.localScale = new Vector3(scale, scale * Range(0.9f, 1.3f), scale);

                var trunk = Primitive(PrimitiveType.Cylinder, "Trunk", tree.transform, new Vector3(0f, 1.2f, 0f), art.Bark);
                trunk.transform.localScale = new Vector3(0.28f, 1.2f, 0.28f);

                var crown = new GameObject("Crown");
                crown.transform.SetParent(tree.transform, false);
                crown.AddComponent<MeshFilter>().sharedMesh = art.PineCrown;
                crown.AddComponent<MeshRenderer>().sharedMaterial = art.Pine;
                MarkStatic(crown);
                features.Pines.Add(position);
                placed++;
            }
        }

        static bool NearPowerLine(Vector3 position)
        {
            var start = Flat(HutPosition + new Vector3(-2.5f, 0f, 2f));
            var offset = Flat(position) - start;
            float along = Vector3.Dot(offset, PowerLineDirection);
            return along > -5f && along < 340f && Vector3.Cross(PowerLineDirection, offset).magnitude < 6f;
        }

        static bool NearTower(Vector3 position, float radius)
        {
            foreach (var tower in Object.FindObjectsByType<Tower>(FindObjectsSortMode.None))
                if (Vector3.Distance(Flat(position), Flat(tower.transform.position)) < radius) return true;
            return false;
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

        static Vector3 RandomRing(float minRadius, float maxRadius)
        {
            float angle = Range(0f, Mathf.PI * 2f);
            float radius = Mathf.Sqrt(Range(minRadius * minRadius, maxRadius * maxRadius));
            return OnGround(new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
        }

        static Vector3 OnGround(Vector3 position) => new(position.x, ArtLibrary.Height(position.x, position.z), position.z);
        static float Range(float min, float max) => min + (float)random.NextDouble() * (max - min);
        static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);
        static Vector2[] Corners(float h) => new[] { new Vector2(h, h), new Vector2(-h, h), new Vector2(h, -h), new Vector2(-h, -h) };
        static void EnsureFolder(string path) => System.IO.Directory.CreateDirectory(path);
    }
}
