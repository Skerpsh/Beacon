using Beacon.Audio;
using Beacon.Interaction;
using Beacon.Player;
using Beacon.Rendering;
using Beacon.UI;
using Beacon.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Beacon.EditorTools
{
    /// <summary>
    /// Builds the v0.1 prototype scene from code: a failed lattice tower in a foggy valley,
    /// a keeper's hut, distant towers blinking through the haze, and the player.
    /// The scene is generated, so edit this file (not the .unity) to change the layout.
    /// </summary>
    public static class PrototypeSceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Prototype.unity";
        const string VolumePath = "Assets/_Project/Settings/PrototypeVolume.asset";

        static readonly Color FogColor = new(0.05f, 0.06f, 0.075f);
        static readonly Color WarmLight = new(1f, 0.68f, 0.38f);
        static readonly Color BeaconRed = new(1f, 0.1f, 0.05f);

        const float SegmentHeight = 3f;
        const int Segments = 10;
        const float TowerHalfWidth = 1.5f;
        const float TopY = Segments * SegmentHeight;
        const float LadderZ = 1.95f;

        static ArtLibrary art;
        static System.Random random;

        public static void Build(ArtLibrary library)
        {
            art = library;
            random = new System.Random(20261211);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            ConfigureAtmosphere();
            var environment = Group("Environment");
            var towers = Group("Towers");

            BuildTerrain(environment);
            var mainTower = BuildMainTower(towers);
            BuildFence(environment);
            var hutPosition = new Vector3(-8.5f, 0f, 12f);
            BuildHut(environment, hutPosition);
            BuildPowerLine(environment, hutPosition + new Vector3(-2.5f, 0f, 2f), new Vector3(-1f, 0f, 0.35f).normalized);
            BuildForest(environment, hutPosition);
            BuildDistantTowers(towers);

            var spawn = new Vector3(-2f, 0f, 17f);
            var player = BuildPlayer(spawn, Quaternion.LookRotation(Flat(mainTower.position - spawn)));
            BuildInterface(player);
            BuildAmbience(player);

            EnsureFolder("Assets/_Project/Scenes");
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
        }

        // ---------------------------------------------------------------- atmosphere

        static void ConfigureAtmosphere()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.021f;
            RenderSettings.fogColor = FogColor;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.14f, 0.15f, 0.2f);
            RenderSettings.ambientEquatorColor = new Color(0.08f, 0.085f, 0.1f);
            RenderSettings.ambientGroundColor = new Color(0.02f, 0.02f, 0.025f);

            var lighting = Group("Lighting");
            var moon = new GameObject("Moonlight").AddComponent<Light>();
            moon.transform.SetParent(lighting, false);
            moon.type = LightType.Directional;
            moon.color = new Color(0.58f, 0.66f, 0.9f);
            moon.intensity = 0.3f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.85f;
            moon.transform.rotation = Quaternion.Euler(32f, 150f, 0f);
            RenderSettings.sun = moon;

            var volume = new GameObject("PostProcess").AddComponent<Volume>();
            volume.transform.SetParent(lighting, false);
            volume.isGlobal = true;
            volume.sharedProfile = VolumeProfileAsset();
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

        // ---------------------------------------------------------------- world

        static void BuildTerrain(Transform parent)
        {
            var ground = new GameObject("Terrain");
            ground.transform.SetParent(parent, false);
            ground.AddComponent<MeshFilter>().sharedMesh = art.Terrain;
            ground.AddComponent<MeshRenderer>().sharedMaterial = art.Ground;
            ground.AddComponent<MeshCollider>().sharedMesh = art.Terrain;
            MarkStatic(ground);

            for (int i = 0; i < 70; i++)
            {
                var position = RandomRing(12f, 320f);
                var rock = Primitive(PrimitiveType.Sphere, "Rock", parent, position, art.Rock);
                rock.transform.localScale = new Vector3(Range(0.6f, 2.4f), Range(0.4f, 1.3f), Range(0.6f, 2.2f));
                rock.transform.rotation = Quaternion.Euler(Range(-15f, 15f), Range(0f, 360f), Range(-15f, 15f));
                rock.transform.position += Vector3.down * rock.transform.localScale.y * 0.2f;
            }
        }

        static Transform BuildMainTower(Transform parent)
        {
            var root = new GameObject("Tower_T-01");
            root.transform.SetParent(parent, false);
            var tower = root.AddComponent<Tower>();
            SetFields(tower, ("towerId", "T-01"), ("listed", true), ("state", (int)TowerState.Failed));
            var t = root.transform;
            float h = TowerHalfWidth;

            // Footings and banded lattice legs.
            foreach (var corner in Corners(h))
                Box("Footing", t, new Vector3(corner.x, 0.15f, corner.y), new Vector3(0.7f, 0.3f, 0.7f), art.Concrete);
            for (int i = 0; i < Segments; i++)
            {
                var band = i / 2 % 2 == 0 ? art.TowerRed : art.TowerWhite;
                float yMid = i * SegmentHeight + SegmentHeight * 0.5f;
                foreach (var corner in Corners(h))
                    Box("Leg", t, new Vector3(corner.x, yMid, corner.y), new Vector3(0.2f, SegmentHeight, 0.2f), band);

                float y = (i + 1) * SegmentHeight;
                Box("Girt", t, new Vector3(0f, y, h), new Vector3(2f * h, 0.1f, 0.1f), band);
                Box("Girt", t, new Vector3(0f, y, -h), new Vector3(2f * h, 0.1f, 0.1f), band);
                Box("Girt", t, new Vector3(h, y, 0f), new Vector3(0.1f, 0.1f, 2f * h), band);
                Box("Girt", t, new Vector3(-h, y, 0f), new Vector3(0.1f, 0.1f, 2f * h), band);

                float length = Mathf.Sqrt(4f * h * h + SegmentHeight * SegmentHeight);
                float angle = Mathf.Atan2(2f * h, SegmentHeight) * Mathf.Rad2Deg * (i % 2 == 0 ? 1f : -1f);
                var brace = new Vector3(0.07f, length, 0.07f);
                Box("Brace", t, new Vector3(0f, yMid, h), brace, art.Steel, Quaternion.Euler(0f, 0f, angle));
                Box("Brace", t, new Vector3(0f, yMid, -h), brace, art.Steel, Quaternion.Euler(0f, 0f, -angle));
                Box("Brace", t, new Vector3(h, yMid, 0f), brace, art.Steel, Quaternion.Euler(angle, 0f, 0f));
                Box("Brace", t, new Vector3(-h, yMid, 0f), brace, art.Steel, Quaternion.Euler(-angle, 0f, 0f));
            }

            BuildPlatform(t);
            BuildLadder(t);
            BuildTopEquipment(t, tower);

            // Steady mid-height obstruction lights.
            foreach (var position in new[] { new Vector3(h + 0.2f, TopY * 0.5f, h + 0.2f), new Vector3(-h - 0.2f, TopY * 0.5f, -h - 0.2f) })
            {
                Box("MidLampHousing", t, position + Vector3.down * 0.18f, new Vector3(0.22f, 0.2f, 0.22f), art.DarkSteel, collider: false);
                AddBeacon("MidBeacon", t, position, "1", 1f, 0f, glowSize: 0.7f, glowIntensity: 4f, lampRange: 0f);
            }
            return t;
        }

        static void BuildPlatform(Transform tower)
        {
            const float half = 2.5f, notch = 0.6f, notchStart = 1.6f, thickness = 0.15f;
            float y = TopY - thickness * 0.5f;
            // Floor with a notch where the ladder arrives.
            Box("Deck", tower, new Vector3(0f, y, (-half + notchStart) * 0.5f), new Vector3(2f * half, thickness, half + notchStart), art.Steel);
            float sideWidth = half - notch;
            float sideZ = (notchStart + half) * 0.5f;
            Box("Deck", tower, new Vector3(-(notch + sideWidth * 0.5f), y, sideZ), new Vector3(sideWidth, thickness, half - notchStart), art.Steel);
            Box("Deck", tower, new Vector3(notch + sideWidth * 0.5f, y, sideZ), new Vector3(sideWidth, thickness, half - notchStart), art.Steel);

            // Railings, open over the ladder.
            foreach (float railY in new[] { TopY + 0.55f, TopY + 1.05f })
            {
                Box("Rail", tower, new Vector3(0f, railY, -half), new Vector3(2f * half, 0.06f, 0.06f), art.TowerWhite);
                Box("Rail", tower, new Vector3(half, railY, 0f), new Vector3(0.06f, 0.06f, 2f * half), art.TowerWhite);
                Box("Rail", tower, new Vector3(-half, railY, 0f), new Vector3(0.06f, 0.06f, 2f * half), art.TowerWhite);
                Box("Rail", tower, new Vector3(-(notch + sideWidth * 0.5f), railY, half), new Vector3(sideWidth, 0.06f, 0.06f), art.TowerWhite);
                Box("Rail", tower, new Vector3(notch + sideWidth * 0.5f, railY, half), new Vector3(sideWidth, 0.06f, 0.06f), art.TowerWhite);
            }
            var posts = new[]
            {
                new Vector2(-half, -half), new Vector2(half, -half), new Vector2(-half, half), new Vector2(half, half),
                new Vector2(0f, -half), new Vector2(-half, 0f), new Vector2(half, 0f), new Vector2(-notch, half), new Vector2(notch, half),
            };
            foreach (var post in posts)
                Box("Post", tower, new Vector3(post.x, TopY + 0.55f, post.y), new Vector3(0.07f, 1.1f, 0.07f), art.TowerWhite);
        }

        static void BuildLadder(Transform tower)
        {
            var root = new GameObject("Ladder");
            root.transform.SetParent(tower, false);
            root.transform.localPosition = new Vector3(0f, 0f, LadderZ);
            var t = root.transform;

            float railHeight = TopY + 1.1f;
            Box("Rail", t, new Vector3(-0.25f, railHeight * 0.5f, 0f), new Vector3(0.05f, railHeight, 0.05f), art.Steel, collider: false);
            Box("Rail", t, new Vector3(0.25f, railHeight * 0.5f, 0f), new Vector3(0.05f, railHeight, 0.05f), art.Steel, collider: false);
            for (float y = 0.3f; y < TopY; y += 0.3f)
                Box("Rung", t, new Vector3(0f, y, 0f), new Vector3(0.5f, 0.035f, 0.035f), art.Steel, collider: false);

            // Safety cage hoops from head height up.
            for (float y = 2.4f; y < TopY + 1f; y += 1.2f)
            {
                Box("Hoop", t, new Vector3(0f, y, 0.8f), new Vector3(0.94f, 0.04f, 0.04f), art.Steel, collider: false);
                Box("Hoop", t, new Vector3(-0.45f, y, 0.4f), new Vector3(0.04f, 0.04f, 0.8f), art.Steel, collider: false);
                Box("Hoop", t, new Vector3(0.45f, y, 0.4f), new Vector3(0.04f, 0.04f, 0.8f), art.Steel, collider: false);
            }
            float cageHeight = TopY + 1f - 2.4f;
            foreach (var x in new[] { -0.45f, 0f, 0.45f })
                Box("CageBar", t, new Vector3(x, 2.4f + cageHeight * 0.5f, x == 0f ? 0.8f : 0.75f), new Vector3(0.03f, cageHeight, 0.03f), art.Steel, collider: false);

            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, (TopY + 1.2f) * 0.5f, 0.3f);
            trigger.size = new Vector3(0.8f, TopY + 1.2f, 0.6f);
            var ladder = root.AddComponent<Ladder>();
            SetFields(ladder, ("topHeight", TopY), ("standOff", 0.35f));
        }

        static void BuildTopEquipment(Transform tower, Tower towerComponent)
        {
            const float mastHeight = 6f;
            Primitive(PrimitiveType.Cylinder, "Mast", tower, new Vector3(0f, TopY + mastHeight * 0.5f, 0f), art.TowerRed)
                .transform.localScale = new Vector3(0.25f, mastHeight * 0.5f, 0.25f);
            Box("PanelAntenna", tower, new Vector3(0.25f, TopY + 3.6f, 0f), new Vector3(0.12f, 1.6f, 0.45f), art.TowerWhite, collider: false);
            Box("PanelAntenna", tower, new Vector3(-0.25f, TopY + 3.6f, 0f), new Vector3(0.12f, 1.6f, 0.45f), art.TowerWhite, collider: false);

            var dish = Primitive(PrimitiveType.Cylinder, "Dish", tower, new Vector3(1.9f, TopY + 1.4f, -1.9f), art.TowerWhite, collider: false);
            dish.transform.localScale = new Vector3(1.1f, 0.06f, 1.1f);
            dish.transform.localRotation = Quaternion.LookRotation(new Vector3(1f, 0f, -1f)) * Quaternion.Euler(90f, 0f, 0f);

            Primitive(PrimitiveType.Cylinder, "BeaconHousing", tower, new Vector3(0f, TopY + mastHeight + 0.1f, 0f), art.DarkSteel, collider: false)
                .transform.localScale = new Vector3(0.35f, 0.12f, 0.35f);
            AddBeacon("TopBeacon", tower, new Vector3(0f, TopY + mastHeight + 0.35f, 0f), "10", 0.8f, 0f,
                glowSize: 1.1f, glowIntensity: 7f, lampRange: 28f);

            // Lamp control box, facing the deck.
            var panelCenter = new Vector3(-1.4f, TopY + 1f, -2.25f);
            Box("PanelPost", tower, new Vector3(panelCenter.x, TopY + 0.28f, panelCenter.z), new Vector3(0.1f, 0.55f, 0.1f), art.DarkSteel);
            var panel = Box("LampControlBox", tower, panelCenter, new Vector3(0.7f, 0.9f, 0.3f), art.Steel);
            var indicator = Primitive(PrimitiveType.Sphere, "FaultIndicator", tower, panelCenter + new Vector3(0.22f, 0.3f, 0.16f), art.Indicator, collider: false);
            indicator.transform.localScale = Vector3.one * 0.08f;
            Unstatic(indicator);
            var control = panel.AddComponent<TowerControlPanel>();
            SetFields(control, ("tower", towerComponent), ("indicator", indicator.GetComponent<Renderer>()));
        }

        static void BuildFence(Transform parent)
        {
            const float half = 7f, gate = 1.6f;
            var root = Group("Fence", parent);
            for (int side = 0; side < 4; side++)
            {
                for (float s = -half; s < half; s += 2f)
                {
                    var p = FencePoint(side, s, half);
                    if (side == 0 && Mathf.Abs(p.x) < gate) continue;
                    Box("FencePost", root, new Vector3(p.x, 0.9f, p.y), new Vector3(0.08f, 1.8f, 0.08f), art.Rust);
                }
                foreach (float y in new[] { 0.6f, 1.2f, 1.75f })
                {
                    if (side == 0)
                    {
                        float width = half - gate;
                        Box("Wire", root, new Vector3(-(gate + width * 0.5f), y, half), new Vector3(width, 0.02f, 0.02f), art.Rust, collider: false);
                        Box("Wire", root, new Vector3(gate + width * 0.5f, y, half), new Vector3(width, 0.02f, 0.02f), art.Rust, collider: false);
                        continue;
                    }
                    var center = FencePoint(side, 0f, half);
                    var size = side == 2 ? new Vector3(2f * half, 0.02f, 0.02f) : new Vector3(0.02f, 0.02f, 2f * half);
                    Box("Wire", root, new Vector3(center.x, y, center.y), size, art.Rust, collider: false);
                }
            }
        }

        // side 0 = +Z (gate side), 1 = +X, 2 = -Z, 3 = -X; s runs along the side.
        static Vector2 FencePoint(int side, float s, float half) => side switch
        {
            0 => new Vector2(s, half),
            1 => new Vector2(half, -s),
            2 => new Vector2(-s, -half),
            _ => new Vector2(-half, s),
        };

        static void BuildHut(Transform parent, Vector3 position)
        {
            var root = Group("KeepersHut", parent);
            root.position = position;
            root.rotation = Quaternion.LookRotation(Flat(-position));

            Box("Slab", root, new Vector3(0f, 0.1f, 0f), new Vector3(4.4f, 0.2f, 5.4f), art.Concrete);
            Box("Walls", root, new Vector3(0f, 1.5f, 0f), new Vector3(4f, 2.6f, 5f), art.HutWall);
            Box("Roof", root, new Vector3(0f, 2.95f, 0f), new Vector3(4.6f, 0.18f, 5.8f), art.Roof, Quaternion.Euler(0f, 0f, 6f));
            Box("Door", root, new Vector3(0.9f, 1.15f, 2.52f), new Vector3(0.9f, 2.05f, 0.06f), art.Wood);
            Box("Window", root, new Vector3(-0.9f, 1.55f, 2.51f), new Vector3(1f, 0.7f, 0.04f), art.WindowLit, collider: false);
            Box("WindowFrame", root, new Vector3(-0.9f, 1.18f, 2.55f), new Vector3(1.15f, 0.06f, 0.12f), art.Wood, collider: false);
            Box("PorchLamp", root, new Vector3(0.9f, 2.42f, 2.62f), new Vector3(0.2f, 0.12f, 0.2f), art.LampLit, collider: false);

            PointLight("WindowGlow", root, new Vector3(-0.9f, 1.5f, 3.3f), WarmLight, 1.6f, 7f, LightShadows.None, flicker: 0.08f, dropouts: 0f);
            PointLight("PorchLight", root, new Vector3(0.9f, 2.25f, 3f), WarmLight, 3f, 11f, LightShadows.Soft, flicker: 0.12f, dropouts: 0.2f);

            Box("Generator", root, new Vector3(2.8f, 0.45f, 1f), new Vector3(1.2f, 0.9f, 0.8f), art.DarkSteel);
            foreach (var barrel in new[] { new Vector3(2.8f, 0.45f, -0.6f), new Vector3(3f, 0.45f, -1.35f) })
                Primitive(PrimitiveType.Cylinder, "FuelBarrel", root, barrel, art.Rust).transform.localScale = new Vector3(0.6f, 0.45f, 0.6f);
        }

        static void BuildPowerLine(Transform parent, Vector3 start, Vector3 direction)
        {
            var root = Group("PowerLine", parent);
            const int poles = 12;
            const float spacing = 30f, poleHeight = 9f;
            var right = Vector3.Cross(Vector3.up, direction);
            Vector3[] previous = null;
            for (int i = 0; i < poles; i++)
            {
                var foot = start + direction * (spacing * i);
                foot.y = ArtLibrary.Height(foot.x, foot.z) - 0.3f;
                var pole = Primitive(PrimitiveType.Cylinder, "Pole", root, foot + Vector3.up * poleHeight * 0.5f, art.Bark);
                pole.transform.localScale = new Vector3(0.26f, poleHeight * 0.5f, 0.26f);
                var armCenter = foot + Vector3.up * (poleHeight - 0.4f);
                Box("CrossArm", root, armCenter, new Vector3(2.2f, 0.12f, 0.12f), art.Wood, Quaternion.LookRotation(direction), collider: false);

                var ends = new[] { armCenter - right * 0.95f + Vector3.up * 0.1f, armCenter + right * 0.95f + Vector3.up * 0.1f };
                if (previous != null)
                    for (int w = 0; w < ends.Length; w++) AddWire(root, previous[w], ends[w]);
                previous = ends;
            }
        }

        static void AddWire(Transform parent, Vector3 from, Vector3 to)
        {
            // Two segments with a sag point read as a hanging cable at retro resolution.
            var sag = (from + to) * 0.5f + Vector3.down * 0.9f;
            foreach (var (a, b) in new[] { (from, sag), (sag, to) })
                Box("Wire", parent, (a + b) * 0.5f, new Vector3(0.03f, 0.03f, Vector3.Distance(a, b)), art.DarkSteel,
                    Quaternion.LookRotation(b - a), collider: false);
        }

        static void BuildForest(Transform parent, Vector3 hut)
        {
            var root = Group("Forest", parent);
            int placed = 0;
            for (int attempt = 0; attempt < 2000 && placed < 320; attempt++)
            {
                var position = RandomRing(20f, 330f);
                if (Vector3.Distance(Flat(position), Flat(hut)) < 10f) continue;
                if (Mathf.Abs(position.x) < 4f && position.z > 0f && position.z < 30f) continue; // keep the approach clear
                if (NearPowerLine(position, hut)) continue;

                float scale = Range(0.8f, 1.7f);
                var tree = new GameObject("Pine");
                tree.transform.SetParent(root, false);
                tree.transform.SetPositionAndRotation(position + Vector3.down * 0.2f, Quaternion.Euler(0f, Range(0f, 360f), 0f));
                tree.transform.localScale = new Vector3(scale, scale * Range(0.9f, 1.3f), scale);

                var trunk = Primitive(PrimitiveType.Cylinder, "Trunk", tree.transform, Vector3.zero, art.Bark);
                trunk.transform.localPosition = new Vector3(0f, 1.2f, 0f);
                trunk.transform.localScale = new Vector3(0.28f, 1.2f, 0.28f);
                trunk.transform.localRotation = Quaternion.identity;

                var crown = new GameObject("Crown");
                crown.transform.SetParent(tree.transform, false);
                crown.AddComponent<MeshFilter>().sharedMesh = art.PineCrown;
                crown.AddComponent<MeshRenderer>().sharedMaterial = art.Pine;
                MarkStatic(crown);
                placed++;
            }
        }

        static bool NearPowerLine(Vector3 position, Vector3 hut)
        {
            var start = Flat(hut + new Vector3(-2.5f, 0f, 2f));
            var direction = new Vector3(-1f, 0f, 0.35f).normalized;
            var offset = Flat(position) - start;
            float along = Vector3.Dot(offset, direction);
            return along > -5f && along < 340f && Vector3.Cross(direction, offset).magnitude < 6f;
        }

        static void BuildDistantTowers(Transform parent)
        {
            // One tower that is not on the list sits right behind T-01 as seen from the spawn point.
            var behind = new Vector3(2f, 0f, -17f).normalized * 330f;
            BuildDistantTower(parent, "T-??", behind, 72f, listed: false, pattern: "10111000101100", step: 0.32f);

            float blockedAngle = Mathf.Atan2(behind.z, behind.x);
            var ids = new[] { "T-02", "T-03", "T-04", "T-05", "T-06", "T-07", "T-08", "T-09" };
            for (int i = 0; i < ids.Length; i++)
            {
                float angle = (i + Range(0.2f, 0.8f)) / ids.Length * Mathf.PI * 2f;
                if (Mathf.Abs(Mathf.DeltaAngle(angle * Mathf.Rad2Deg, blockedAngle * Mathf.Rad2Deg)) < 18f) angle += 0.5f;
                float distance = Range(150f, 420f);
                var position = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
                BuildDistantTower(parent, ids[i], position, Range(45f, 100f), listed: true, pattern: "10", step: Range(0.7f, 1f));
            }
        }

        static void BuildDistantTower(Transform parent, string id, Vector3 position, float height, bool listed, string pattern, float step)
        {
            position.y = ArtLibrary.Height(position.x, position.z);
            var root = new GameObject($"Tower_{id}");
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            SetFields(root.AddComponent<Tower>(), ("towerId", id), ("listed", listed), ("state", (int)TowerState.Operational));

            Box("Mast", root.transform, new Vector3(0f, height * 0.5f, 0f), new Vector3(0.9f, height, 0.9f), art.DarkSteel);
            float phase = Range(0f, 5f);
            AddBeacon("TopBeacon", root.transform, new Vector3(0f, height + 0.5f, 0f), pattern, step, phase, glowSize: 1.4f, glowIntensity: 8f, lampRange: 0f);
            AddBeacon("MidBeacon", root.transform, new Vector3(0.6f, height * 0.5f, 0f), "1", 1f, 0f, glowSize: 1f, glowIntensity: 3.5f, lampRange: 0f);
        }

        // ---------------------------------------------------------------- player and UI

        static GameObject BuildPlayer(Vector3 position, Quaternion rotation)
        {
            var player = new GameObject("Player");
            player.transform.SetPositionAndRotation(position, rotation);
            var body = player.AddComponent<CharacterController>();
            body.height = 1.8f;
            body.radius = 0.3f;
            body.center = new Vector3(0f, 0.9f, 0f);
            body.stepOffset = 0.35f;
            body.slopeLimit = 50f;
            player.AddComponent<PlayerInputReader>();

            var pivot = new GameObject("CameraPivot");
            pivot.transform.SetParent(player.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            var camera = pivot.AddComponent<Camera>();
            camera.fieldOfView = 72f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 1200f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = FogColor;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            pivot.AddComponent<AudioListener>();
            pivot.AddComponent<RetroCamera>();

            var controller = player.AddComponent<FirstPersonController>();
            SetFields(controller, ("cameraPivot", pivot.transform));
            SetFields(player.AddComponent<PlayerInteractor>(), ("view", pivot.transform));

            var torch = new GameObject("Flashlight");
            torch.transform.SetParent(player.transform, false);
            torch.transform.localPosition = pivot.transform.localPosition;
            var beam = torch.AddComponent<Light>();
            beam.type = LightType.Spot;
            beam.color = new Color(1f, 0.93f, 0.8f);
            beam.intensity = 4f;
            beam.range = 24f;
            beam.spotAngle = 52f;
            beam.innerSpotAngle = 18f;
            beam.shadows = LightShadows.Soft;
            SetFields(torch.AddComponent<Flashlight>(),
                ("input", player.GetComponent<PlayerInputReader>()), ("view", pivot.transform), ("beam", beam));
            return player;
        }

        static void BuildInterface(GameObject player)
        {
            var root = Group("Interface");

            // Presenter camera: draws nothing itself, but gives URP a screen target for overlay UI.
            var presenter = new GameObject("PresenterCamera").AddComponent<Camera>();
            presenter.transform.SetParent(root, false);
            presenter.cullingMask = 0;
            presenter.clearFlags = CameraClearFlags.SolidColor;
            presenter.backgroundColor = Color.black;
            presenter.depth = 10f;

            var screen = MakeCanvas("RetroScreen", root, 0);
            var image = MakeRect("Image", screen.transform).gameObject.AddComponent<RawImage>();
            Stretch(image.rectTransform);
            image.raycastTarget = false;
            image.material = ScreenMaterial();
            SetFields(player.GetComponentInChildren<RetroCamera>(), ("output", image));

            var hud = MakeCanvas("Hud", root, 10);
            var scaler = hud.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(960f, 540f);
            scaler.matchWidthOrHeight = 1f;

            var crosshair = MakeRect("Crosshair", hud.transform).gameObject.AddComponent<Image>();
            crosshair.rectTransform.sizeDelta = new Vector2(3f, 3f);
            crosshair.color = new Color(1f, 1f, 1f, 0.55f);
            crosshair.raycastTarget = false;

            var prompt = MakeLabel("Prompt", hud.transform, new Vector2(0f, -70f), 18, TextAnchor.UpperCenter);
            var message = MakeLabel("Message", hud.transform, new Vector2(0f, 200f), 22, TextAnchor.MiddleCenter);
            var hudComponent = hud.gameObject.AddComponent<Hud>();
            SetFields(hudComponent, ("interactor", player.GetComponent<PlayerInteractor>()), ("prompt", prompt), ("message", message));
        }

        static Material ScreenMaterial()
        {
            const string path = "Assets/_Project/Art/Materials/RetroScreen.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Beacon/RetroScreen"));
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        static void BuildAmbience(GameObject player)
        {
            var wind = new GameObject("WindAmbience");
            wind.transform.SetParent(Group("Audio"), false);
            var source = wind.AddComponent<AudioSource>();
            source.playOnAwake = false;
            SetFields(wind.AddComponent<WindAmbience>(), ("listener", player.transform));
        }

        static Canvas MakeCanvas(string name, Transform parent, int order)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            return canvas;
        }

        static RectTransform MakeRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        static Text MakeLabel(string name, Transform parent, Vector2 position, int size, TextAnchor alignment)
        {
            var text = MakeRect(name, parent).gameObject.AddComponent<Text>();
            text.rectTransform.anchoredPosition = position;
            text.rectTransform.sizeDelta = new Vector2(700f, 80f);
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = alignment;
            text.color = new Color(1f, 0.82f, 0.55f);
            text.raycastTarget = false;
            text.text = string.Empty;
            text.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1f, -1f);
            return text;
        }

        // ---------------------------------------------------------------- helpers

        static void AddBeacon(string name, Transform parent, Vector3 localPosition, string pattern, float step, float phase,
            float glowSize, float glowIntensity, float lampRange)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPosition;

            var glow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            glow.name = "Glow";
            Object.DestroyImmediate(glow.GetComponent<Collider>());
            glow.transform.SetParent(root.transform, false);
            var renderer = glow.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = art.Glow;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            Light lamp = null;
            if (lampRange > 0f)
            {
                lamp = new GameObject("Lamp").AddComponent<Light>();
                lamp.transform.SetParent(root.transform, false);
                lamp.type = LightType.Point;
                lamp.color = BeaconRed;
                lamp.intensity = 4f;
                lamp.range = lampRange;
                lamp.shadows = LightShadows.None;
            }

            var beacon = root.AddComponent<BeaconLight>();
            SetFields(beacon, ("pattern", pattern), ("stepDuration", step), ("phase", phase), ("glowIntensity", glowIntensity), ("glowSize", glowSize),
                ("lamp", lamp), ("glows", new Object[] { renderer }));
        }

        static void PointLight(string name, Transform parent, Vector3 localPosition, Color color, float intensity, float range,
            LightShadows shadows, float flicker, float dropouts)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = localPosition;
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = shadows;
            SetFields(light.gameObject.AddComponent<LightFlicker>(), ("noiseAmount", flicker), ("dropoutChancePerSecond", dropouts));
        }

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
            float x = Mathf.Cos(angle) * radius, z = Mathf.Sin(angle) * radius;
            return new Vector3(x, ArtLibrary.Height(x, z), z);
        }

        static float Range(float min, float max) => min + (float)random.NextDouble() * (max - min);
        static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);
        static Vector2[] Corners(float h) => new[] { new Vector2(h, h), new Vector2(-h, h), new Vector2(h, -h), new Vector2(-h, -h) };
        static void EnsureFolder(string path) => System.IO.Directory.CreateDirectory(path);
    }
}
