using Beacon.World;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Beacon.EditorTools
{
    public static partial class PrototypeSceneBuilder
    {
        sealed class HutParts
        {
            public Transform Root;
            public Transform Spawn;
            public Renderer TableMap;
        }

        /// <summary>
        /// The keeper's hut: a one-room base with a bed, the PDA cradle, a table with the district map and
        /// the computer, a stove and a supply crate. Local +Z faces tower T-01.
        /// </summary>
        static HutParts BuildHut(Transform parent, Systems systems)
        {
            features.Hut = HutPosition;
            var root = Group("KeepersHut", parent);
            root.position = OnGround(HutPosition);
            root.rotation = Quaternion.LookRotation(Flat(-HutPosition));

            const float wallHeight = 2.6f, floorY = 0.2f, wall = 0.15f;
            float wallY = floorY + wallHeight * 0.5f;
            Box("Slab", root, new Vector3(0f, 0.1f, 0f), new Vector3(4.4f, 0.2f, 5.4f), art.Concrete);
            Box("BackWall", root, new Vector3(0f, wallY, -2.5f + wall * 0.5f), new Vector3(4f, wallHeight, wall), art.HutWall);
            Box("LeftWall", root, new Vector3(-2f + wall * 0.5f, wallY, 0f), new Vector3(wall, wallHeight, 5f), art.HutWall);
            Box("RightWall", root, new Vector3(2f - wall * 0.5f, wallY, 0f), new Vector3(wall, wallHeight, 5f), art.HutWall);

            // Front wall, built around a window (x -1.4..-0.4) and the doorway (x 0.45..1.35).
            float frontZ = 2.5f - wall * 0.5f;
            Box("FrontWall", root, new Vector3(-1.7f, wallY, frontZ), new Vector3(0.6f, wallHeight, wall), art.HutWall);
            Box("FrontWall", root, new Vector3(0.025f, wallY, frontZ), new Vector3(0.85f, wallHeight, wall), art.HutWall);
            Box("FrontWall", root, new Vector3(1.675f, wallY, frontZ), new Vector3(0.65f, wallHeight, wall), art.HutWall);
            Box("BelowWindow", root, new Vector3(-0.9f, 0.7f, frontZ), new Vector3(1f, 1f, wall), art.HutWall);
            Box("AboveWindow", root, new Vector3(-0.9f, 2.35f, frontZ), new Vector3(1f, 0.9f, wall), art.HutWall);
            Box("AboveDoor", root, new Vector3(0.9f, 2.525f, frontZ), new Vector3(0.9f, 0.55f, wall), art.HutWall);
            Box("WindowSill", root, new Vector3(-0.9f, 1.22f, frontZ + 0.08f), new Vector3(1.1f, 0.05f, 0.2f), art.Wood, collider: false);
            Box("Door", root, new Vector3(1.72f, 1.25f, 2.0f), new Vector3(0.05f, 2.0f, 0.9f), art.Wood, Quaternion.Euler(0f, -20f, 0f));
            Box("Roof", root, new Vector3(0f, 2.95f, 0f), new Vector3(4.6f, 0.18f, 5.8f), art.Roof, Quaternion.Euler(0f, 0f, 6f));

            PointLight("CeilingLamp", root, new Vector3(0f, 2.45f, 0f), WarmLight, 1.8f, 7f, LightShadows.Soft, flicker: 0.05f, dropouts: 0.05f);
            Box("CeilingBulb", root, new Vector3(0f, 2.55f, 0f), new Vector3(0.12f, 0.12f, 0.12f), art.LampLit, collider: false);
            Box("PorchLamp", root, new Vector3(0.9f, 2.42f, 2.62f), new Vector3(0.2f, 0.12f, 0.2f), art.LampLit, collider: false);
            PointLight("PorchLight", root, new Vector3(0.9f, 2.25f, 3f), WarmLight, 3f, 11f, LightShadows.Soft, flicker: 0.12f, dropouts: 0.2f);

            // Bed in the back-left corner.
            var bed = Box("Bed", root, new Vector3(-1.35f, 0.4f, -1.45f), new Vector3(0.9f, 0.4f, 2f), art.Wood);
            Box("Blanket", root, new Vector3(-1.35f, 0.66f, -1.3f), new Vector3(0.86f, 0.12f, 1.6f), art.Blanket, collider: false);
            Box("Pillow", root, new Vector3(-1.35f, 0.68f, -2.2f), new Vector3(0.6f, 0.1f, 0.3f), art.TowerWhite, collider: false);
            // Wind-up alarm clock on a stool at the head of the bed.
            Box("Stool", root, new Vector3(-0.68f, 0.22f, -2.15f), new Vector3(0.32f, 0.44f, 0.32f), art.Wood);
            var clock = Box("AlarmClock", root, new Vector3(-0.68f, 0.5f, -2.15f), new Vector3(0.12f, 0.12f, 0.06f), art.DarkSteel);
            clock.AddComponent<AudioSource>().playOnAwake = false;
            var alarm = clock.AddComponent<AlarmClock>();
            SetFields(alarm, ("cycle", systems.Cycle));
            SetFields(bed.AddComponent<Bed>(), ("alarm", alarm));

            // Table with the big district map, right side.
            Box("TableTop", root, new Vector3(1.3f, 0.8f, -1.1f), new Vector3(1f, 0.06f, 1.6f), art.TableWood);
            foreach (var leg in new[] { new Vector2(0.9f, -1.8f), new Vector2(1.7f, -1.8f), new Vector2(0.9f, -0.4f), new Vector2(1.7f, -0.4f) })
                Box("TableLeg", root, new Vector3(leg.x, 0.48f, leg.y), new Vector3(0.06f, 0.58f, 0.06f), art.Wood, collider: false);
            // Laid north-up in world space, like you would to read it against the landscape.
            var tableMap = Prop(PrimitiveType.Quad, "TableMap", root, new Vector3(1.3f, 0.834f, -0.98f), new Vector3(0.7f, 0.7f, 1f), art.Ground);
            tableMap.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            var dock = Group("WorkPdaDock", root);
            dock.localPosition = new Vector3(0.98f, 0.831f, -0.42f);
            Box("Charging cradle", dock, new Vector3(0, 0.02f, 0), new Vector3(0.18f, 0.04f, 0.16f), art.Plastic);
            var receiver = Group("Receiver", dock);
            receiver.localPosition = new Vector3(0, 0.129f, 0);
            receiver.localRotation = Quaternion.Euler(0, 65, 0);
            void Part(string name, float x, float y, float z, float w, float h, float depth, Material material) =>
                Prop(PrimitiveType.Cube, name, receiver, new Vector3(x,y,z), new Vector3(w,h,depth), material);
            Part("Impact shell", 0,0,0, .108f,.178f,.026f, art.DarkSteel);
            foreach (int side in new[] {-1,1})
            {
                Part("Rubber side rail", side*.054f,0,0, .009f,.17f,.033f, art.Roof);
                for (int i=0; i<5; i++) Part("Grip rib", side*.057f,-.056f+i*.013f,0, .005f,.005f,.032f, art.Plastic);
                foreach (int end in new[] {-1,1}) Part("Captive screw", side*.046f,end*.079f,-.014f, .003f,.003f,.002f, art.Steel);
            }
            Part("Antenna boot", -.038f,.10f,0, .014f,.034f,.014f, art.Roof);
            var keycap = ArtLibrary.Lit("PdaKeycap", null, new Color(.17f,.18f,.15f), snap:false);
            var amber = ArtLibrary.Lit("PdaKeyLegend", null, new Color(.48f,.35f,.14f), emission:new Color(.28f,.16f,.035f), snap:false);
            Part("Return key", -.026f,-.062f,-.016f, .026f,.014f,.006f, keycap);
            Part("Return legend", -.026f,-.062f,-.020f, .013f,.002f,.001f, amber);
            Part("Return hook", -.032f,-.060f,-.020f, .002f,.005f,.001f, amber);
            Part("Enter key", .025f,-.062f,-.016f, .026f,.014f,.006f, keycap);
            Part("Enter legend", .025f,-.062f,-.020f, .011f,.002f,.001f, amber);
            Part("Enter hook", .030f,-.059f,-.020f, .002f,.007f,.001f, amber);
            Part("Scan paddle", .059f,.029f,0, .007f,.030f,.013f, keycap);
            Part("Scan stripe", .059f,.029f,-.007f, .004f,.019f,.001f, amber);
            for (int i=0; i<5; i++) Part("Speaker vent", -.015f+i*.007f,.075f,-.014f, .004f,.006f,.002f, art.Roof);
            // An open frame: a solid plate immediately behind the LCD can show through after vertex snapping.
            foreach (int side in new[] {-1,1})
            {
                Part("LCD side rim",side*.046f,.008f,-.017f, .004f,.114f,.008f,keycap);
                Part("LCD end rim",0,.008f+side*.055f,-.017f, .088f,.004f,.008f,keycap);
            }
            var pdaScreen = Prop(PrimitiveType.Quad,"Field LCD",receiver,new Vector3(0,.008f,-.020f),new Vector3(.088f,.106f,1),art.PhoneScreen);
            var hit = dock.gameObject.AddComponent<BoxCollider>();
            hit.center = new Vector3(0, 0.08f, 0);
            hit.size = new Vector3(0.18f, 0.18f, 0.16f);
            dock.gameObject.AddComponent<AudioSource>().playOnAwake = false;
            SetFields(dock.gameObject.AddComponent<WorkPda>(), ("dispatcher", systems.Dispatcher), ("cycle", systems.Cycle),
                ("receiver", receiver.gameObject), ("lcd", pdaScreen.GetComponent<Renderer>()), ("startupVoice", UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Art/Audio/PdaStart.wav")), ("voice", UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Art/Audio/PdaUpdate.wav")),
                ("unknownVoice", UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Art/Audio/PdaUnknown.wav")));

            // The computer at the back of the table, facing the room, on the phone's copper line.
            var monitor = Box("Monitor", root, new Vector3(1.52f, 1.12f, -1.62f), new Vector3(0.38f, 0.34f, 0.38f), art.Monitor);
            var computerCase = Box("ComputerCase", root, new Vector3(1.5f, 0.89f, -1.62f), new Vector3(0.44f, 0.12f, 0.42f), art.Plastic);
            Box("Keyboard", root, new Vector3(1.04f, 0.845f, -1.62f), new Vector3(0.17f, 0.03f, 0.46f), art.Plastic, Quaternion.Euler(0f, 0f, 4f), collider: false);
            Box("Modem", root, new Vector3(1.73f, 0.855f, -1.15f), new Vector3(0.12f, 0.05f, 0.18f), art.DarkSteel, collider: false);
            Box("Printer", root, new Vector3(1.45f, 0.89f, -0.46f), new Vector3(0.3f, 0.12f, 0.3f), art.Plastic);
            Box("Chair", root, new Vector3(0.5f, 0.23f, -1.62f), new Vector3(0.38f, 0.46f, 0.38f), art.Wood);
            var screen = Prop(PrimitiveType.Quad, "Screen", root, new Vector3(1.329f, 1.13f, -1.62f), new Vector3(0.27f, 0.2f, 1f), art.Screen);
            screen.transform.localRotation = Quaternion.Euler(0f, 90f, 0f); // faces the room
            var note = Box("StickyNote", root, new Vector3(1.327f, 1.26f, -1.47f), new Vector3(0.004f, 0.065f, 0.065f), art.StickyNote);
            SetFields(note.AddComponent<Note>(), ("text",
                "FIELD - no password\n(PERSSON is mine)\nSones: check PDA at 7:30.\nPrint grid refs here.\nFYR> HELP\n- P."));
            var glow = new GameObject("ScreenGlow").AddComponent<Light>();
            glow.transform.SetParent(root, false);
            glow.transform.localPosition = new Vector3(0.75f, 1.2f, -1.62f); // back where the face would be: the bezel stays dark
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.62f, 0.22f);
            glow.intensity = 0.3f;
            glow.range = 3f;
            glow.enabled = false;
            var speaker = monitor.AddComponent<AudioSource>();
            var fan = computerCase.AddComponent<AudioSource>();
            speaker.playOnAwake = fan.playOnAwake = false;
            SetFields(monitor.AddComponent<HutComputer>(), ("screen", screen.GetComponent<Renderer>()), ("glow", glow),
                ("speaker", speaker), ("fan", fan), ("cycle", systems.Cycle), ("dispatcher", systems.Dispatcher));

            // Stove and supply crate.
            Box("Stove", root, new Vector3(-1.45f, 0.5f, 1.4f), new Vector3(0.6f, 0.6f, 0.6f), art.DarkSteel);
            Primitive(PrimitiveType.Cylinder, "StovePipe", root, new Vector3(-1.45f, 1.9f, 1.4f), art.DarkSteel, collider: false)
                .transform.localScale = new Vector3(0.14f, 1.1f, 0.14f);
            var crate = Box("SupplyCrate", root, new Vector3(1.35f, 0.525f, 0.5f), new Vector3(0.8f, 0.65f, 0.55f), art.Wood);
            SetFields(crate.AddComponent<SupplyCache>(), ("label", "supply crate"), ("spareLamps", 2), ("batteries", 2));

            // Outside: generator and fuel.
            Box("Generator", root, new Vector3(2.8f, 0.45f, 1f), new Vector3(1.2f, 0.9f, 0.8f), art.DarkSteel);
            foreach (var barrel in new[] { new Vector3(2.8f, 0.45f, -0.6f), new Vector3(3f, 0.45f, -1.35f) })
                Primitive(PrimitiveType.Cylinder, "FuelBarrel", root, barrel, art.Rust).transform.localScale = new Vector3(0.6f, 0.45f, 0.6f);

            var spawn = Group("PlayerSpawn", root);
            spawn.localPosition = new Vector3(0.1f, floorY, 0.4f);
            spawn.localRotation = Quaternion.LookRotation(new Vector3(0.7f, 0f, -2.8f) - spawn.localPosition);
            return new HutParts { Root = root, Spawn = spawn, TableMap = tableMap.GetComponent<Renderer>() };
        }

        static void AddWire(Transform parent, Vector3 from, Vector3 to, float sag = 0.9f)
        {
            // Two segments with a sag point read as a hanging cable at retro resolution.
            var low = (from + to) * 0.5f + Vector3.down * sag;
            foreach (var (a, b) in new[] { (from, low), (low, to) })
                Box("Wire", parent, (a + b) * 0.5f, new Vector3(0.03f, 0.03f, Vector3.Distance(a, b)), art.DarkSteel,
                    Quaternion.LookRotation(b - a), collider: false);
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
            // Six shadow maps a point light: at the default tier two of them overflow URP's 2048 atlas and get cut down anyway.
            SetFields(light.GetUniversalAdditionalLightData(), ("m_AdditionalLightsShadowResolutionTier", UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium));
            SetFields(light.gameObject.AddComponent<LightFlicker>(), ("noiseAmount", flicker), ("dropoutChancePerSecond", dropouts));
        }
    }
}
