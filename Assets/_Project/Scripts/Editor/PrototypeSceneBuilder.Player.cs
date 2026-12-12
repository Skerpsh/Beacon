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
            WriteAssignments(dispatcher, new[]
            {
                (ObjectiveKind.RepairTowers, new[] { "T-01" },
                    "Evening. This is dispatch, District 7. You're the new technician, welcome. First job is right outside: " +
                    "T-01 has been dark since Tuesday. Spare lamps are in the crate by your door. Climb up, swap the lamp at " +
                    "the control box, then call me back."),
                (ObjectiveKind.RepairTowers, new[] { "T-02", "T-03" },
                    "Good work. Two more went dark in the storm: T-02 out west and T-03 down south. Both are on your map, " +
                    "use the grid and the beacons to find your way. Each has a service box at its foot. Take batteries, " +
                    "the fog gets thick out there."),
                (ObjectiveKind.Triangulate, new[] { "T-??" },
                    "A pilot called in an extra red light north-west of your hut, under Gråberget. We have no tower there on any chart. " +
                    "Climb two different towers, take a compass bearing on that light from each deck and draw it on your map. " +
                    "Where the lines cross, that's our stray. Call me when you have it."),
                (ObjectiveKind.None, System.Array.Empty<string>(),
                    "...You're sure about that spot? That's an old survey plot. Nothing should be standing there. " +
                    "Get some rest. We'll talk tomorrow."),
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

        static void WriteAssignments(Dispatcher dispatcher, (ObjectiveKind kind, string[] towers, string briefing)[] assignments)
        {
            var serialized = new SerializedObject(dispatcher);
            var list = serialized.FindProperty("assignments");
            list.arraySize = assignments.Length;
            for (int i = 0; i < assignments.Length; i++)
            {
                var element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("briefing").stringValue = assignments[i].briefing;
                element.FindPropertyRelative("kind").enumValueIndex = (int)assignments[i].kind;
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

            var map = hands.gameObject.AddComponent<HeldMap>();
            var compass = hands.gameObject.AddComponent<HeldCompass>();
            SetFields(map, ("input", input), ("paper", paper), ("sheet", sheet.transform), ("pencilTip", pencil.transform),
                ("retroCamera", retro), ("flashlight", flashlight), ("cycle", systems.Cycle), ("compass", compass));
            SetFields(compass, ("input", input), ("view", view), ("body", compassBody), ("card", card),
                ("cardFace", face.GetComponent<Renderer>()), ("paper", paper), ("map", map), ("flashlight", flashlight), ("cycle", systems.Cycle));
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
