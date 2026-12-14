using System.Collections.Generic;
using Beacon.World;
using UnityEngine;

namespace Beacon.EditorTools
{
    public static partial class PrototypeSceneBuilder
    {
        const float SegmentHeight = 3f;
        const float TowerHalfWidth = 1.5f;
        const float LadderZ = 1.95f;

        /// <summary>
        /// Per's lines on each tower's service sheet: last winter's work, signed by him, none after he "ended
        /// assignment early" on 2019-02-11. T-01's last line is the first trace of him Oskar finds.
        /// </summary>
        static readonly Dictionary<string, string[]> PerServiceLines = new()
        {
            ["T-01"] = new[] { "2018-11-20  Inspection", "2019-01-14  Lamp replaced" },
            ["T-02"] = new[] { "2018-11-22  Inspection", "2018-12-18  Lamp replaced", "2019-01-30  Ice cleared" },
            ["T-03"] = new[] { "2018-11-28  Lamp replaced", "2019-01-17  Ice cleared" },
            ["T-04"] = new[] { "2018-12-04  Inspection", "2019-02-05  Lamp replaced" },
            ["T-05"] = new[] { "2018-12-06  Lamp replaced", "2019-01-23  Ice cleared" },
            ["T-06"] = new[] { "2018-12-12  Inspection", "2019-01-08  Lamp replaced", "2019-02-07  Lamp replaced" },
            ["T-07"] = new[] { "2018-12-18  Inspection", "2019-01-28  Lamp replaced" },
            ["T-08"] = new[] { "2018-11-28  Inspection", "2019-01-10  Lamp replaced" },
            ["T-09"] = new[] { "2018-12-04  Lamp replaced", "2019-02-01  Inspection" },
            ["T-10"] = new[] { "2018-12-12  Inspection", "2019-01-23  Lamp replaced" },
        };

        /// <summary>Per's lines on the sheet at the foot of T-??, the mast on no list: dated after he left.</summary>
        static readonly string[] UnlistedServiceLines = { "2019-03-12  Lamps replaced", "2019-04-09  Lamps replaced", "2019-04-25  Inspection" };

        static Material serviceSheetFace;

        /// <summary>A climbable lattice tower with ladder, deck, beacon and lamp control box.</summary>
        static Tower BuildServiceTower(Transform parent, string id, Vector3 position, int segments, TowerState state,
            int cacheLamps = 0, int cacheBatteries = 0)
        {
            float top = segments * SegmentHeight;
            float h = TowerHalfWidth;

            // Sit on the lowest ground under the footprint; footings reach down into the slope.
            float baseY = Valley.SurfaceHeight(position.x, position.z);
            foreach (var corner in Corners(h + 0.5f))
                baseY = Mathf.Min(baseY, Valley.SurfaceHeight(position.x + corner.x, position.z + corner.y));

            var root = new GameObject($"Tower_{id}");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(position.x, baseY, position.z);
            var tower = root.AddComponent<Tower>();
            SetFields(tower, ("towerId", id), ("listed", true), ("state", (int)state), ("deckHeight", top));
            features.Towers.Add((id, root.transform.position));
            var t = root.transform;

            foreach (var corner in Corners(h))
                Box("Footing", t, new Vector3(corner.x, -0.6f, corner.y), new Vector3(0.7f, 1.8f, 0.7f), art.Concrete);
            for (int i = 0; i < segments; i++)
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

            BuildPlatform(t, top);
            BuildLadder(t, top);
            BuildTopEquipment(t, tower, top);

            // Steady mid-height obstruction lights.
            foreach (var light in new[] { new Vector3(h + 0.2f, top * 0.5f, h + 0.2f), new Vector3(-h - 0.2f, top * 0.5f, -h - 0.2f) })
            {
                Box("MidLampHousing", t, light + Vector3.down * 0.18f, new Vector3(0.22f, 0.2f, 0.22f), art.DarkSteel, collider: false);
                AddBeacon("MidBeacon", t, light, "1", 1f, 0f, glowSize: 0.7f, glowIntensity: 4f, lampRange: 0f);
            }

            if (cacheLamps + cacheBatteries > 0)
            {
                var crate = Box("SupplyBox", t, new Vector3(2.4f, 0.3f, 3f), new Vector3(0.7f, 0.5f, 0.45f), art.Rust);
                crate.transform.position = OnGround(crate.transform.position) + Vector3.up * 0.25f;
                SetFields(crate.AddComponent<SupplyCache>(), ("label", "service box"), ("spareLamps", cacheLamps), ("batteries", cacheBatteries));
            }
            return tower;
        }

        static void BuildPlatform(Transform tower, float top)
        {
            const float half = 2.5f, notch = 0.6f, notchStart = 1.6f, thickness = 0.15f;
            float y = top - thickness * 0.5f;
            // Floor with a notch where the ladder arrives.
            Box("Deck", tower, new Vector3(0f, y, (-half + notchStart) * 0.5f), new Vector3(2f * half, thickness, half + notchStart), art.Steel);
            float sideWidth = half - notch;
            float sideZ = (notchStart + half) * 0.5f;
            Box("Deck", tower, new Vector3(-(notch + sideWidth * 0.5f), y, sideZ), new Vector3(sideWidth, thickness, half - notchStart), art.Steel);
            Box("Deck", tower, new Vector3(notch + sideWidth * 0.5f, y, sideZ), new Vector3(sideWidth, thickness, half - notchStart), art.Steel);

            // Railings, open over the ladder.
            foreach (float railY in new[] { top + 0.55f, top + 1.05f })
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
                Box("Post", tower, new Vector3(post.x, top + 0.55f, post.y), new Vector3(0.07f, 1.1f, 0.07f), art.TowerWhite);
        }

        static void BuildLadder(Transform tower, float top)
        {
            var root = new GameObject("Ladder");
            root.transform.SetParent(tower, false);
            root.transform.localPosition = new Vector3(0f, 0f, LadderZ);
            var t = root.transform;

            float railHeight = top + 1.1f;
            Box("Rail", t, new Vector3(-0.25f, railHeight * 0.5f - 0.3f, 0f), new Vector3(0.05f, railHeight + 0.6f, 0.05f), art.Steel, collider: false);
            Box("Rail", t, new Vector3(0.25f, railHeight * 0.5f - 0.3f, 0f), new Vector3(0.05f, railHeight + 0.6f, 0.05f), art.Steel, collider: false);
            for (float y = 0.3f; y < top; y += 0.3f)
                Box("Rung", t, new Vector3(0f, y, 0f), new Vector3(0.5f, 0.035f, 0.035f), art.Steel, collider: false);

            // Safety cage hoops from head height up.
            for (float y = 2.4f; y < top + 1f; y += 1.2f)
            {
                Box("Hoop", t, new Vector3(0f, y, 0.8f), new Vector3(0.94f, 0.04f, 0.04f), art.Steel, collider: false);
                Box("Hoop", t, new Vector3(-0.45f, y, 0.4f), new Vector3(0.04f, 0.04f, 0.8f), art.Steel, collider: false);
                Box("Hoop", t, new Vector3(0.45f, y, 0.4f), new Vector3(0.04f, 0.04f, 0.8f), art.Steel, collider: false);
            }
            float cageHeight = top + 1f - 2.4f;
            foreach (var x in new[] { -0.45f, 0f, 0.45f })
                Box("CageBar", t, new Vector3(x, 2.4f + cageHeight * 0.5f, x == 0f ? 0.8f : 0.75f), new Vector3(0.03f, cageHeight, 0.03f), art.Steel, collider: false);

            // The volume starts below the base so it still reaches the ground on sloped sites.
            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, (top + 1.2f - 1f) * 0.5f, 0.3f);
            trigger.size = new Vector3(0.8f, top + 1.2f + 1f, 0.6f);
            SetFields(root.AddComponent<Ladder>(), ("topHeight", top), ("standOff", 0.35f));
        }

        static void BuildTopEquipment(Transform tower, Tower towerComponent, float top)
        {
            const float mastHeight = 6f;
            Primitive(PrimitiveType.Cylinder, "Mast", tower, new Vector3(0f, top + mastHeight * 0.5f, 0f), art.TowerRed)
                .transform.localScale = new Vector3(0.25f, mastHeight * 0.5f, 0.25f);
            Box("PanelAntenna", tower, new Vector3(0.25f, top + 3.6f, 0f), new Vector3(0.12f, 1.6f, 0.45f), art.TowerWhite, collider: false);
            Box("PanelAntenna", tower, new Vector3(-0.25f, top + 3.6f, 0f), new Vector3(0.12f, 1.6f, 0.45f), art.TowerWhite, collider: false);

            var dish = Primitive(PrimitiveType.Cylinder, "Dish", tower, new Vector3(1.9f, top + 1.4f, -1.9f), art.TowerWhite, collider: false);
            dish.transform.localScale = new Vector3(1.1f, 0.06f, 1.1f);
            dish.transform.localRotation = Quaternion.LookRotation(new Vector3(1f, 0f, -1f)) * Quaternion.Euler(90f, 0f, 0f);

            Primitive(PrimitiveType.Cylinder, "BeaconHousing", tower, new Vector3(0f, top + mastHeight + 0.1f, 0f), art.DarkSteel, collider: false)
                .transform.localScale = new Vector3(0.35f, 0.12f, 0.35f);
            AddBeacon("TopBeacon", tower, new Vector3(0f, top + mastHeight + 0.35f, 0f), "10", Range(0.7f, 0.9f), Range(0f, 3f),
                glowSize: 1.1f, glowIntensity: 7f, lampRange: 28f);

            // Lamp control box, facing the deck.
            var panelCenter = new Vector3(-1.4f, top + 1f, -2.25f);
            Box("PanelPost", tower, new Vector3(panelCenter.x, top + 0.28f, panelCenter.z), new Vector3(0.1f, 0.55f, 0.1f), art.DarkSteel);
            var panel = Box("LampControlBox", tower, panelCenter, new Vector3(0.7f, 0.9f, 0.3f), art.Steel);
            var indicator = Primitive(PrimitiveType.Sphere, "FaultIndicator", tower, panelCenter + new Vector3(0.22f, 0.3f, 0.16f), art.Indicator, collider: false);
            indicator.transform.localScale = Vector3.one * 0.08f;
            Unstatic(indicator);
            SetFields(panel.AddComponent<TowerControlPanel>(), ("tower", towerComponent), ("indicator", indicator.GetComponent<Renderer>()));

            // The service sheet in its sleeve on the box door, low and to the left so the box stays easy to aim at.
            ServiceSheet(tower, panelCenter + new Vector3(-0.17f, -0.2f, 0.16f), serviceSheetFace,
                $"HALCREST SERVICE SHEET  {towerComponent.Id}", PerServiceLines[towerComponent.Id]);
        }

        /// <summary>
        /// A sheet of Per's signed lines that reads under the crosshair, facing +Z. It stands 2 cm proud of the door:
        /// thinner fights the door for depth at a distance.
        /// </summary>
        static void ServiceSheet(Transform parent, Vector3 localPosition, Material face, string header, string[] perLines)
        {
            var sheet = Box("ServiceSheet", parent, localPosition, new Vector3(0.21f, 0.3f, 0.02f), face);
            var lines = string.Join("\n", System.Array.ConvertAll(perLines, line => $"{line}  P. Ersson"));
            SetFields(sheet.AddComponent<Note>(), ("text", $"{header}\n{lines}"));
        }

        /// <summary>The ten listed towers on their knolls, and the unlisted mast below Gråberget.</summary>
        static void BuildTowers(Transform parent)
        {
            serviceSheetFace = SignMaterial("ServiceSheet", new[] { "HALCREST", "SERVICE", "--------", "--------", "--------" }, SignWhite, SignInk, 48, 64);
            foreach (var (id, site) in Valley.TowerSites)
            {
                var position = new Vector3(site.x, 0f, site.y);
                int segments = 8 + int.Parse(id.Substring(2)) % 5;
                var tower = id switch
                {
                    "T-01" => BuildServiceTower(parent, id, position, 10, TowerState.Failed),
                    "T-02" => BuildServiceTower(parent, id, position, 8, TowerState.Failed, cacheLamps: 1),
                    "T-03" => BuildServiceTower(parent, id, position, 12, TowerState.Failed, cacheLamps: 1, cacheBatteries: 1),
                    _ => BuildServiceTower(parent, id, position, segments, TowerState.Operational),
                };
                TowerPlate(tower.transform, id);
            }
            // The tower that is on no chart. Dispatch names it once, on day 4, then explains it away.
            var unlisted = BuildDistantTower(parent, "T-??", new Vector3(Valley.UnlistedSite.x, 0f, Valley.UnlistedSite.y), 72f, listed: false,
                pattern: "10111000101100", step: 0.32f);
            // An old cabinet at its foot, its sheet with no owner's name: Per kept these lamps after he "left".
            Box("Cabinet", unlisted, new Vector3(0f, 0.5f, 1.2f), new Vector3(0.6f, 1.4f, 0.35f), art.DarkSteel);
            ServiceSheet(unlisted, new Vector3(0f, 0.75f, 1.385f),
                SignMaterial("UnlistedSheet", new[] { "SERVICE", "--------", "--------", "--------" }, SignWhite, SignInk, 48, 64),
                "SERVICE SHEET", UnlistedServiceLines);
        }

        static void BuildFence(Transform parent)
        {
            const float half = 7f, gate = 1.6f;
            var root = Group("Fence", parent);
            root.position = OnGround(Vector3.zero);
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

        static Transform BuildDistantTower(Transform parent, string id, Vector3 position, float height, bool listed, string pattern, float step)
        {
            var root = new GameObject($"Tower_{id}");
            root.transform.SetParent(parent, false);
            root.transform.position = OnGround(position);
            SetFields(root.AddComponent<Tower>(), ("towerId", id), ("listed", listed), ("state", (int)TowerState.Operational));
            if (listed) features.Towers.Add((id, root.transform.position));

            Box("Mast", root.transform, new Vector3(0f, height * 0.5f - 1f, 0f), new Vector3(0.9f, height + 2f, 0.9f), art.DarkSteel);
            AddBeacon("TopBeacon", root.transform, new Vector3(0f, height + 0.5f, 0f), pattern, step, Range(0f, 5f), glowSize: 1.4f, glowIntensity: 8f, lampRange: 0f);
            AddBeacon("MidBeacon", root.transform, new Vector3(0.6f, height * 0.5f, 0f), "1", 1f, 0f, glowSize: 1f, glowIntensity: 3.5f, lampRange: 0f);
            return root.transform;
        }

        static void AddBeacon(string name, Transform parent, Vector3 localPosition, string pattern, float step, float phase,
            float glowSize, float glowIntensity, float lampRange)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPosition;

            // Not static: static batching would bake the transform and break the billboard.
            var glow = Prop(PrimitiveType.Quad, "Glow", root.transform, Vector3.zero, Vector3.one, art.Glow);
            var renderer = glow.GetComponent<MeshRenderer>();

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

            SetFields(root.AddComponent<BeaconLight>(), ("pattern", pattern), ("stepDuration", step), ("phase", phase),
                ("glowIntensity", glowIntensity), ("glowSize", glowSize), ("lamp", lamp), ("glows", new Object[] { renderer }));
        }
    }
}
