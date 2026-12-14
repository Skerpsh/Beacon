using System.Collections.Generic;
using Beacon.Audio;
using Beacon.Dev;
using Beacon.Interaction;
using Beacon.Navigation;
using Beacon.Player;
using Beacon.Rendering;
using Beacon.UI;
using Beacon.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Beacon.EditorTools
{
    public static partial class PrototypeSceneBuilder
    {
        sealed class Systems
        {
            public DayNightCycle Cycle;
            public Dispatcher Dispatcher;
        }

        // ---------------------------------------------------------------- systems

        static Systems BuildSystems(Light sky)
        {
            var root = Group("Systems");
            var cycle = root.gameObject.AddComponent<DayNightCycle>();
            SetFields(cycle,
                ("hour", 19.5f),
                ("minutesPerDay", 60f),
                ("sky", sky),
                ("fogColor", DayGradient(NightFog, new Color(0.36f, 0.31f, 0.3f), new Color(0.52f, 0.55f, 0.58f), new Color(0.3f, 0.23f, 0.22f))),
                ("skyLightColor", DayGradient(new Color(0.58f, 0.66f, 0.9f), new Color(1f, 0.7f, 0.5f), new Color(1f, 0.95f, 0.88f), new Color(1f, 0.6f, 0.4f))),
                ("ambientSky", DayGradient(new Color(0.14f, 0.15f, 0.2f), new Color(0.45f, 0.38f, 0.36f), new Color(0.55f, 0.58f, 0.62f), new Color(0.38f, 0.29f, 0.28f))),
                ("ambientGround", DayGradient(new Color(0.02f, 0.02f, 0.025f), new Color(0.1f, 0.08f, 0.07f), new Color(0.18f, 0.17f, 0.14f), new Color(0.08f, 0.06f, 0.05f))),
                ("skyLightIntensity", DayCurve(0.3f, 0.5f, 1.1f, 0.5f)),
                ("fogDensity", DayCurve(0.021f, 0.016f, 0.011f, 0.017f)));

            var dispatcher = root.gameObject.AddComponent<Dispatcher>();
            SetFields(dispatcher, ("cycle", cycle));
            WriteAssignments(dispatcher, new[]
            {
                (0, new[] { "T-01" },
                    "Evening. This is dispatch, District 7. You're the new technician, welcome. First job is right outside: " +
                    "T-01 has been dark since Tuesday. Spare lamps are in the crate by your door. Climb up and swap the lamp at " +
                    "the control box."),
                (1, new[] { "T-02", "T-03" },
                    "Morning. Two more went dark in the storm: T-02 out west and T-03 down south. Both are on your map, " +
                    "use the grid and the beacons to find your way. Each has a service box at its foot. Take batteries, " +
                    "the fog gets thick out there."),
                // The first sighting of T-??: named once, never put on the order sheet, then explained away.
                (4, new[] { "T-04" },
                    "Morning, dispatch. Odd one first: the alarm board raised a lamp fault at a site called T, question mark, " +
                    "question mark. That's not on my list. Probably the gateway again, ignore it. The rest is real."),
                (5, new string[0],
                    "Morning. Forget yesterday's odd one. No such site, the system cleared it overnight. Must be the next " +
                    "district. Quiet night otherwise."),
            });
            root.gameObject.AddComponent<SaveGame>();
            return new Systems { Cycle = cycle, Dispatcher = dispatcher };
        }

        /// <summary>
        /// Night, dawn, day, dusk keys spread over an even 0..1 day (0 = midnight). The clock stretches it to each
        /// date's sunrise and sunset, which land on the dawn and dusk keys.
        /// </summary>
        static Gradient DayGradient(Color night, Color dawn, Color day, Color dusk)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(night, 0f), new GradientColorKey(night, DayNightCycle.NightEnds), new GradientColorKey(dawn, DayNightCycle.Sunrise),
                    new GradientColorKey(day, 0.38f), new GradientColorKey(day, 0.7f), new GradientColorKey(dusk, DayNightCycle.Sunset),
                    new GradientColorKey(night, DayNightCycle.NightFalls), new GradientColorKey(night, 1f),
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return gradient;
        }

        static AnimationCurve DayCurve(float night, float dawn, float day, float dusk) => new(
            new Keyframe(0f, night), new Keyframe(DayNightCycle.NightEnds, night), new Keyframe(DayNightCycle.Sunrise, dawn),
            new Keyframe(0.38f, day), new Keyframe(0.7f, day), new Keyframe(DayNightCycle.Sunset, dusk),
            new Keyframe(DayNightCycle.NightFalls, night), new Keyframe(1f, night));

        static void WriteAssignments(Dispatcher dispatcher, (int day, string[] towers, string briefing)[] assignments)
        {
            var serialized = new SerializedObject(dispatcher);
            var list = serialized.FindProperty("assignments");
            list.arraySize = assignments.Length;
            for (int i = 0; i < assignments.Length; i++)
            {
                var element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("briefing").stringValue = assignments[i].briefing;
                element.FindPropertyRelative("day").intValue = assignments[i].day;
                var ids = element.FindPropertyRelative("towerIds");
                ids.arraySize = assignments[i].towers.Length;
                for (int k = 0; k < assignments[i].towers.Length; k++) ids.GetArrayElementAtIndex(k).stringValue = assignments[i].towers[k];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- player

        static GameObject BuildPlayer(HutParts hut, Systems systems, Texture2D printedMap)
        {
            var player = new GameObject("Player");
            player.transform.SetPositionAndRotation(hut.Spawn.position, Quaternion.Euler(0f, hut.Spawn.eulerAngles.y, 0f));
            var body = player.AddComponent<CharacterController>();
            body.height = 1.8f;
            body.radius = 0.3f;
            body.center = new Vector3(0f, 0.9f, 0f);
            body.stepOffset = 0.35f;
            body.slopeLimit = 50f;
            var input = player.AddComponent<PlayerInputReader>();
            var inventory = player.AddComponent<PlayerInventory>();
            SetFields(inventory, ("spareLamps", 0), ("batteries", 1));

            var pivot = new GameObject("CameraPivot");
            pivot.transform.SetParent(player.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            var camera = pivot.AddComponent<Camera>();
            camera.fieldOfView = 72f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 2600f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = NightFog;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            pivot.AddComponent<AudioListener>();
            var retro = pivot.AddComponent<RetroCamera>();
            SetFields(systems.Cycle, ("worldCamera", camera));

            var controller = player.AddComponent<FirstPersonController>();
            SetFields(controller, ("cameraPivot", pivot.transform));
            SetFields(player.AddComponent<Fatigue>(), ("cycle", systems.Cycle));
            var phoneSpeaker = new GameObject("PhoneSpeaker").AddComponent<AudioSource>();
            phoneSpeaker.transform.SetParent(player.transform, false);
            phoneSpeaker.playOnAwake = false;
            SetFields(player.AddComponent<Phone>(), ("cycle", systems.Cycle), ("speaker", phoneSpeaker));
            SetFields(player.AddComponent<DevTools>(), ("controller", controller), ("cycle", systems.Cycle));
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
            beam.cullingMask = ~(1 << HeldLayer); // a hand's width away, the beam would burn the phone white
            SetFields(beam.GetUniversalAdditionalLightData(), ("m_AdditionalLightsShadowResolutionTier", UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium));
            var flashlight = torch.AddComponent<Flashlight>();
            SetFields(flashlight, ("input", input), ("inventory", inventory), ("view", pivot.transform), ("beam", beam));

            BuildHands(pivot.transform, input, retro, flashlight, systems, printedMap);
            return player;
        }

        /// <summary>Map and compass held in front of the camera.</summary>
        static void BuildHands(Transform view, PlayerInputReader input, RetroCamera retro, Flashlight flashlight, Systems systems,
            Texture2D printedMap)
        {
            var hands = Group("Hands", view);

            var sheet = Prop(PrimitiveType.Quad, "MapSheet", hands, new Vector3(0f, -0.5f, 0.25f), new Vector3(0.42f, 0.42f, 1f), art.MapSheet);
            var pencil = Prop(PrimitiveType.Cube, "PencilTip", sheet.transform, Vector3.zero, new Vector3(0.02f, 0.02f, 0.01f), art.PencilTip);
            var paper = hands.gameObject.AddComponent<PaperMap>();
            SetFields(paper, ("printedMap", printedMap), ("worldSize", MapBaker.WorldSize),
                ("sheets", new Object[] { sheet.GetComponent<Renderer>() }));

            var compassBody = Group("Compass", hands);
            compassBody.localPosition = new Vector3(0.15f, -0.5f, 0.25f);
            compassBody.localRotation = Quaternion.Euler(-55f, 0f, 0f);
            Prop(PrimitiveType.Cylinder, "Housing", compassBody, Vector3.zero, new Vector3(0.1f, 0.006f, 0.1f), art.DarkSteel);
            var card = Group("Card", compassBody);
            card.localPosition = new Vector3(0f, 0.0065f, 0f);
            var face = Prop(PrimitiveType.Quad, "CardFace", card, Vector3.zero, new Vector3(0.09f, 0.09f, 1f), art.CompassCard);
            face.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Prop(PrimitiveType.Cube, "Index", compassBody, new Vector3(0f, 0.009f, 0.047f), new Vector3(0.004f, 0.003f, 0.014f), art.PencilTip);

            // Oskar's phone, a Kestrel K6: a graphite slab with bevelled edges, black glass, the screen a hair proud of it,
            // keys on both sides and, on the back, the camera that the camera app looks through.
            const float phoneW = 0.072f, phoneH = 0.146f, phoneD = 0.0085f;
            var phoneBody = Group("Phone", hands);
            phoneBody.localPosition = new Vector3(0.06f, -0.45f, 0.2f);
            var shell = new GameObject("Shell");
            shell.transform.SetParent(phoneBody, false);
            shell.AddComponent<MeshFilter>().sharedMesh = PhoneShell(phoneW, phoneH, phoneD, 0.009f, 0.0015f);
            var shellRenderer = shell.AddComponent<MeshRenderer>();
            shellRenderer.sharedMaterials = new[] { art.PhoneFrame, art.PhoneGlass };
            shellRenderer.shadowCastingMode = ShadowCastingMode.Off;
            var phoneScreen = Prop(PrimitiveType.Quad, "PhoneScreen", phoneBody, new Vector3(0f, 0.002f, -phoneD / 2 - 0.0002f), new Vector3(0.064f, 0.1138f, 1f), art.PhoneScreen);
            Prop(PrimitiveType.Cube, "Earpiece", phoneBody, new Vector3(0f, 0.0655f, -phoneD / 2), new Vector3(0.012f, 0.0013f, 0.0006f), art.PhoneFrame);
            Prop(PrimitiveType.Cube, "FrontCamera", phoneBody, new Vector3(0.015f, 0.0655f, -phoneD / 2), new Vector3(0.0024f, 0.0024f, 0.0006f), art.Steel);
            Prop(PrimitiveType.Cube, "VolumeKeys", phoneBody, new Vector3(-phoneW / 2 - 0.0004f, 0.03f, 0f), new Vector3(0.0014f, 0.022f, 0.0034f), art.PhoneFrame);
            Prop(PrimitiveType.Cube, "PowerKey", phoneBody, new Vector3(phoneW / 2 + 0.0004f, 0.036f, 0f), new Vector3(0.0014f, 0.011f, 0.0034f), art.PhoneFrame);
            Prop(PrimitiveType.Cube, "CameraBump", phoneBody, new Vector3(-0.02f, 0.056f, phoneD / 2 + 0.0005f), new Vector3(0.011f, 0.018f, 0.0012f), art.PhoneGlass);
            Prop(PrimitiveType.Cube, "Flash", phoneBody, new Vector3(-0.009f, 0.06f, phoneD / 2 + 0.0002f), new Vector3(0.003f, 0.002f, 0.0006f), art.Plastic);
            var lens = new GameObject("PhoneLens").AddComponent<Camera>();
            lens.transform.SetParent(phoneBody, false);
            lens.transform.localPosition = new Vector3(-0.02f, 0.06f, phoneD / 2 + 0.002f);
            lens.nearClipPlane = 0.05f;
            lens.farClipPlane = 2600f;
            lens.fieldOfView = 62f;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = NightFog;
            lens.depth = -2f;
            lens.enabled = false;
            lens.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            // A faint light of its own, so the frame and its edges still read in the dark. It touches nothing else.
            var fill = new GameObject("PhoneFill").AddComponent<Light>();
            fill.transform.SetParent(phoneBody, false);
            fill.transform.localPosition = new Vector3(0.05f, 0.08f, -0.1f);
            fill.type = LightType.Point;
            fill.range = 0.4f;
            fill.intensity = 0.06f;
            fill.color = new Color(0.85f, 0.9f, 1f);
            fill.shadows = LightShadows.None;
            fill.cullingMask = 1 << HeldLayer;
            foreach (var part in phoneBody.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = HeldLayer;

            var map = hands.gameObject.AddComponent<HeldMap>();
            var compass = hands.gameObject.AddComponent<HeldCompass>();
            var phone = hands.gameObject.AddComponent<HeldPhone>();
            SetFields(map, ("input", input), ("paper", paper), ("sheet", sheet.transform), ("pencilTip", pencil.transform),
                ("retroCamera", retro), ("flashlight", flashlight), ("cycle", systems.Cycle), ("compass", compass), ("phone", phone));
            SetFields(compass, ("input", input), ("view", view), ("body", compassBody), ("card", card),
                ("cardFace", face.GetComponent<Renderer>()), ("paper", paper), ("map", map), ("phone", phone), ("flashlight", flashlight), ("cycle", systems.Cycle));
            SetFields(phone, ("input", input), ("phone", input.GetComponent<Phone>()), ("cycle", systems.Cycle), ("body", phoneBody),
                ("screen", phoneScreen.GetComponent<Renderer>()), ("lens", lens), ("eye", view.GetComponent<Camera>()), ("map", map), ("compass", compass));
        }

        /// <summary>The "Held" layer in TagManager: things in the hand that the torch must not light.</summary>
        const int HeldLayer = 8;

        /// <summary>A rounded slab with bevelled edges, centred, its glass facing -z. Submesh 0 is the frame and back, 1 the glass.</summary>
        static Mesh PhoneShell(float width, float height, float depth, float radius, float bevel)
        {
            const int segments = 5;
            var rings = new[] { (inset: bevel, z: -depth / 2), (inset: 0f, z: -depth / 2 + bevel), (inset: 0f, z: depth / 2 - bevel), (inset: bevel, z: depth / 2) };
            var outlines = new List<Vector3>[rings.Length];
            for (int r = 0; r < rings.Length; r++)
            {
                outlines[r] = new List<Vector3>();
                for (int corner = 0; corner < 4; corner++)
                {
                    var centre = new Vector2((corner is 0 or 3 ? 1 : -1) * (width / 2 - radius), (corner < 2 ? 1 : -1) * (height / 2 - radius));
                    for (int s = 0; s <= segments; s++)
                    {
                        float a = (corner + s / (float)segments) * Mathf.PI / 2;
                        var p = centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (radius - rings[r].inset);
                        outlines[r].Add(new Vector3(p.x, p.y, rings[r].z));
                    }
                }
            }

            var frame = new List<Vector3>();
            var glass = new List<Vector3>();
            void Triangle(List<Vector3> list, Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f) (b, c) = (c, b);
                list.Add(a);
                list.Add(b);
                list.Add(c);
            }
            int n = outlines[0].Count;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                for (int r = 0; r < rings.Length - 1; r++)
                {
                    Vector3 a = outlines[r][i], b = outlines[r][j], c = outlines[r + 1][j], d = outlines[r + 1][i];
                    var mid = (a + b + c + d) / 4f;
                    var outward = new Vector3(mid.x, mid.y, 0f).normalized + new Vector3(0f, 0f, r == 0 ? -1f : r == 2 ? 1f : 0f);
                    Triangle(frame, a, b, c, outward);
                    Triangle(frame, a, c, d, outward);
                }
                Triangle(glass, new Vector3(0f, 0f, -depth / 2), outlines[0][i], outlines[0][j], Vector3.back);
                Triangle(frame, new Vector3(0f, 0f, depth / 2), outlines[3][i], outlines[3][j], Vector3.forward);
            }

            var mesh = new Mesh { name = "PhoneShell" };
            var vertices = new List<Vector3>(frame);
            vertices.AddRange(glass);
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, new List<Vector2>(new Vector2[vertices.Count]));
            mesh.subMeshCount = 2;
            var frameIndices = new int[frame.Count];
            for (int i = 0; i < frameIndices.Length; i++) frameIndices[i] = i;
            var glassIndices = new int[glass.Count];
            for (int i = 0; i < glassIndices.Length; i++) glassIndices[i] = frame.Count + i;
            mesh.SetTriangles(frameIndices, 0);
            mesh.SetTriangles(glassIndices, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return ArtLibrary.SaveMesh("PhoneShell", mesh);
        }

        // ---------------------------------------------------------------- interface

        static void BuildInterface(GameObject player, Systems systems)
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

            // Under the text, so the clock and notices still show while asleep.
            var fade = MakeRect("Fade", hud.transform).gameObject.AddComponent<Image>();
            Stretch(fade.rectTransform);
            fade.color = new Color(0f, 0f, 0f, 0f);
            fade.raycastTarget = false;

            var prompt = MakeLabel("Prompt", hud.transform, new Vector2(0f, -70f), new Vector2(700f, 80f), 18, TextAnchor.UpperCenter);
            var notice = MakeLabel("Notice", hud.transform, new Vector2(0f, 200f), new Vector2(800f, 60f), 20, TextAnchor.MiddleCenter);
            var subtitle = MakeLabel("Subtitle", hud.transform, new Vector2(0f, -205f), new Vector2(820f, 110f), 17, TextAnchor.UpperCenter);
            subtitle.color = new Color(0.92f, 0.92f, 0.88f);
            var satchel = MakeLabel("Satchel", hud.transform, new Vector2(-290f, -150f), new Vector2(360f, 120f), 17, TextAnchor.LowerLeft);
            var bearing = MakeLabel("Bearing", hud.transform, new Vector2(80f, -40f), new Vector2(200f, 40f), 20, TextAnchor.MiddleLeft);

            SetFields(hud.gameObject.AddComponent<Hud>(),
                ("interactor", player.GetComponent<PlayerInteractor>()),
                ("input", player.GetComponent<PlayerInputReader>()),
                ("inventory", player.GetComponent<PlayerInventory>()),
                ("flashlight", player.GetComponentInChildren<Flashlight>()),
                ("cycle", systems.Cycle),
                ("dispatcher", systems.Dispatcher),
                ("compass", player.GetComponentInChildren<HeldCompass>()),
                ("fatigue", player.GetComponent<Fatigue>()),
                ("phone", player.GetComponent<Phone>()),
                ("crosshair", crosshair),
                ("prompt", prompt), ("notice", notice), ("subtitle", subtitle), ("satchel", satchel), ("bearing", bearing), ("fade", fade));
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
            wind.AddComponent<AudioSource>().playOnAwake = false;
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

        static Text MakeLabel(string name, Transform parent, Vector2 position, Vector2 size, int fontSize, TextAnchor alignment)
        {
            var text = MakeRect(name, parent).gameObject.AddComponent<Text>();
            text.rectTransform.anchoredPosition = position;
            text.rectTransform.sizeDelta = size;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = new Color(1f, 0.82f, 0.55f);
            text.raycastTarget = false;
            text.text = string.Empty;
            text.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1f, -1f);
            return text;
        }
    }
}
