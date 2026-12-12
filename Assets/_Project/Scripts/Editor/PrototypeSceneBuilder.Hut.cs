using Beacon.World;
using UnityEngine;

namespace Beacon.EditorTools
{
    public static partial class PrototypeSceneBuilder
    {
        sealed class HutParts
        {
            public Transform Spawn;
            public Renderer TableMap;
        }

        /// <summary>
        /// The keeper's hut: a one-room base with a bed, the dispatch phone, a table with the district map,
        /// a stove and a supply crate. Local +Z faces tower T-01.
        /// </summary>
        static HutParts BuildHut(Transform parent, Systems systems)
        {
            features.Hut = HutPosition;
            var root = Group("KeepersHut", parent);
            root.position = HutPosition;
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
            SetFields(bed.AddComponent<Bed>(), ("cycle", systems.Cycle));

            // Table with the big district map, right side.
            Box("TableTop", root, new Vector3(1.3f, 0.8f, -1.1f), new Vector3(1f, 0.06f, 1.6f), art.Wood);
            foreach (var leg in new[] { new Vector2(0.9f, -1.8f), new Vector2(1.7f, -1.8f), new Vector2(0.9f, -0.4f), new Vector2(1.7f, -0.4f) })
                Box("TableLeg", root, new Vector3(leg.x, 0.48f, leg.y), new Vector3(0.06f, 0.58f, 0.06f), art.Wood, collider: false);
            // Laid north-up in world space, like you would to read it against the landscape.
            var tableMap = Prop(PrimitiveType.Quad, "TableMap", root, new Vector3(1.3f, 0.834f, -1.1f), new Vector3(0.7f, 0.7f, 1f), art.Ground);
            tableMap.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            // Dispatch phone on the back wall.
            var phone = Box("Phone", root, new Vector3(0.8f, 1.5f, -2.36f), new Vector3(0.22f, 0.3f, 0.1f), art.DarkSteel);
            Box("Handset", root, new Vector3(0.8f, 1.52f, -2.29f), new Vector3(0.06f, 0.24f, 0.05f), art.Roof, collider: false);
            var callLamp = Primitive(PrimitiveType.Sphere, "CallLamp", root, new Vector3(0.8f, 1.7f, -2.32f), art.Indicator, collider: false);
            callLamp.transform.localScale = Vector3.one * 0.05f;
            Unstatic(callLamp);
            phone.AddComponent<AudioSource>().playOnAwake = false;
            SetFields(phone.AddComponent<DispatchPhone>(), ("dispatcher", systems.Dispatcher), ("callLamp", callLamp.GetComponent<Renderer>()));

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
            return new HutParts { Spawn = spawn, TableMap = tableMap.GetComponent<Renderer>() };
        }

        static void BuildPowerLine(Transform parent, Vector3 start)
        {
            var root = Group("PowerLine", parent);
            const int poles = 12;
            const float spacing = 30f, poleHeight = 9f;
            var right = Vector3.Cross(Vector3.up, PowerLineDirection);
            Vector3[] previous = null;
            for (int i = 0; i < poles; i++)
            {
                var foot = OnGround(start + PowerLineDirection * (spacing * i)) + Vector3.down * 0.3f;
                features.PowerPoles.Add(foot);
                var pole = Primitive(PrimitiveType.Cylinder, "Pole", root, foot + Vector3.up * poleHeight * 0.5f, art.Bark);
                pole.transform.localScale = new Vector3(0.26f, poleHeight * 0.5f, 0.26f);
                var armCenter = foot + Vector3.up * (poleHeight - 0.4f);
                Box("CrossArm", root, armCenter, new Vector3(2.2f, 0.12f, 0.12f), art.Wood, Quaternion.LookRotation(PowerLineDirection), collider: false);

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
    }
}
