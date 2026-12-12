using System.Collections.Generic;
using Beacon.World;
using UnityEngine;

namespace Beacon.EditorTools
{
    public static partial class PrototypeSceneBuilder
    {
        const float RoofPitch = 35f;

        /// <summary>
        /// Lillsela: Per's empty village around its yard at the end of the village road. Falu-red board walls,
        /// white corner boards, barge boards and window frames, dark windows, and a place-name sign at the entry.
        /// </summary>
        static void BuildVillage(Transform parent)
        {
            var root = Group("Lillsela", parent);
            foreach (var building in Valley.Buildings)
            {
                var spec = building.Name switch
                {
                    "Per's house" => (eaves: 4.2f, door: 0f, windows: 3, chimney: true),
                    "Barn" => (eaves: 4.4f, door: 0f, windows: 0, chimney: false),
                    "Woodshed" => (eaves: 2.3f, door: 0f, windows: 0, chimney: false),
                    _ => (eaves: 3f, door: 0.9f, windows: 2, chimney: true),
                };
                BuildHouse(root, building, spec.eaves, spec.door, spec.windows, spec.chimney);
            }

            // Place-name sign on the right of the road as you arrive, facing you.
            var road = Valley.VillageRoad;
            var (point, direction, _) = road.At(road.Length - 75f);
            var right = new Vector2(direction.y, -direction.x);
            var foot = point + right * (road.HalfWidth + 2.2f);
            var signRoot = Group("PlaceSign", root);
            signRoot.position = OnGround(new Vector3(foot.x, 0f, foot.y));
            Sign(signRoot, Vector3.zero, new Vector3(-direction.x, 0f, -direction.y),
                SignMaterial("Sign_Lillsela", new[] { "LILLSELA" }, SignBlue, SignWhite, 128, 24), new Vector2(1.6f, 0.3f), 1.8f);
        }

        /// <summary>
        /// One building: a plinth, gabled board walls (a single mesh, so nothing pokes through the roof), two roof
        /// slabs, trim, windows and a door on the front (local +Z), which faces the yard.
        /// </summary>
        static void BuildHouse(Transform parent, Footprint footprint, float eaves, float doorOffset, int windows, bool chimney)
        {
            float width = footprint.Size.x, depth = footprint.Size.y;
            var house = Group(footprint.Name, parent);
            float ground = float.MaxValue;
            foreach (var corner in new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f), Vector2.zero })
            {
                var p = footprint.ToWorld(new Vector2(corner.x * width, corner.y * depth) * 0.5f);
                ground = Mathf.Min(ground, Valley.SurfaceHeight(p.x, p.y));
            }
            house.position = new Vector3(footprint.Center.x, ground, footprint.Center.y);
            house.rotation = Quaternion.Euler(0f, footprint.Yaw, 0f);
            features.Houses.Add(footprint);
            const float floor = 0.35f; // the walls stand on a low stone plinth

            Box("Plinth", house, new Vector3(0f, floor * 0.5f - 0.3f, 0f), new Vector3(width + 0.15f, floor + 0.6f, depth + 0.15f), art.Concrete);
            float rise = depth * 0.5f * Mathf.Tan(RoofPitch * Mathf.Deg2Rad);
            var walls = MeshObject("Walls", house, ArtLibrary.SaveMesh($"House_{width:0.#}x{depth:0.#}x{eaves:0.#}", GableWalls(width, depth, eaves, rise)),
                art.FaluRed, collider: true);
            walls.transform.localPosition = new Vector3(0f, floor, 0f);

            // Roof: two slabs meeting at the ridge, overhanging eaves and gables.
            const float overhang = 0.45f, thickness = 0.16f;
            float pitch = RoofPitch * Mathf.Deg2Rad;
            float slope = (depth * 0.5f + overhang) / Mathf.Cos(pitch) + 0.1f;
            var ridge = new Vector3(0f, floor + eaves + rise, 0f);
            foreach (float side in new[] { 1f, -1f })
            {
                var down = new Vector3(0f, -Mathf.Sin(pitch), side * Mathf.Cos(pitch));
                var outward = new Vector3(0f, Mathf.Cos(pitch), side * Mathf.Sin(pitch));
                var center = ridge + down * (slope * 0.5f - 0.1f) + outward * (thickness * 0.5f);
                Box("Roof", house, center, new Vector3(width + 2f * overhang, thickness, slope), art.Roof, Quaternion.Euler(side * RoofPitch, 0f, 0f));
                // White barge boards along both gable ends.
                foreach (float end in new[] { -1f, 1f })
                    Box("BargeBoard", house, center + new Vector3(end * (width * 0.5f + overhang + 0.02f), -0.05f, 0f), new Vector3(0.05f, 0.22f, slope),
                        art.WhiteTrim, Quaternion.Euler(side * RoofPitch, 0f, 0f), collider: false);
            }

            foreach (var corner in Corners(1f))
                Box("CornerBoard", house, new Vector3(corner.x * (width * 0.5f + 0.03f), floor + eaves * 0.5f, corner.y * (depth * 0.5f + 0.03f)),
                    new Vector3(0.16f, eaves, 0.16f), art.WhiteTrim, collider: false);

            float front = depth * 0.5f;
            if (footprint.Name == "Barn")
            {
                // Big double doors and a hay hatch in the gable.
                Box("BarnDoor", house, new Vector3(0f, floor + 1.5f, front + 0.05f), new Vector3(3.2f, 3f, 0.1f), art.Wood);
                Box("DoorFrame", house, new Vector3(0f, floor + 1.55f, front + 0.02f), new Vector3(3.5f, 3.2f, 0.06f), art.WhiteTrim, collider: false);
                Box("HayHatch", house, new Vector3(width * 0.5f + 0.04f, floor + eaves + rise * 0.35f, 0f), new Vector3(0.08f, 1f, 1.2f), art.Wood, collider: false);
                return;
            }

            float doorX = doorOffset * width * 0.3f;
            Box("Door", house, new Vector3(doorX, floor + 1f, front + 0.05f), new Vector3(0.95f, 2f, 0.1f), art.Wood);
            Box("DoorFrame", house, new Vector3(doorX, floor + 1.05f, front + 0.02f), new Vector3(1.15f, 2.15f, 0.06f), art.WhiteTrim, collider: false);
            Box("Step", house, new Vector3(doorX, floor * 0.5f, front + 0.4f), new Vector3(1.3f, floor, 0.6f), art.Concrete);

            // Windows spread along the front and back, skipping the door.
            var spots = new List<float>();
            for (int i = 0; i < windows + 1; i++)
            {
                float x = -width * 0.5f + width * (i + 0.5f) / (windows + 1);
                if (Mathf.Abs(x - doorX) > 1.1f) spots.Add(x);
            }
            float sill = floor + Mathf.Min(1f, eaves - 2f);
            foreach (float face in new[] { front, -front })
            foreach (float x in spots)
                Window(house, new Vector3(x, sill + 0.55f, face), face > 0f ? 1f : -1f);
            if (eaves > 3.5f) // a storey and a half: a window up in each gable
                foreach (float end in new[] { -1f, 1f })
                    Window(house, new Vector3(end * width * 0.5f, floor + eaves + 0.3f, 0f), end, sideways: true);

            if (chimney)
                Box("Chimney", house, new Vector3(width * 0.2f, floor + eaves + rise * 0.8f, -0.5f), new Vector3(0.55f, rise * 0.9f + 1f, 0.55f), art.Concrete);
        }

        static void Window(Transform house, Vector3 center, float outward, bool sideways = false)
        {
            var normal = sideways ? new Vector3(outward, 0f, 0f) : new Vector3(0f, 0f, outward);
            var size = sideways ? new Vector3(0.06f, 0.9f, 0.8f) : new Vector3(0.8f, 0.9f, 0.06f);
            var frame = sideways ? new Vector3(0.04f, 1.1f, 1f) : new Vector3(1f, 1.1f, 0.04f);
            Box("WindowFrame", house, center + normal * 0.02f, frame, art.WhiteTrim, collider: false);
            Box("Window", house, center + normal * 0.04f, size, art.WindowDark, collider: false);
        }

        /// <summary>
        /// Four board walls with gables at the short ends (local ±X), open at the top and bottom: the roof slabs
        /// and plinth close them. Flat shaded; UVs in metres so the planks keep their width.
        /// </summary>
        static Mesh GableWalls(float width, float depth, float eaves, float rise)
        {
            float x = width * 0.5f, z = depth * 0.5f;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            // Front and back: rectangles.
            Quad(new Vector3(-x, 0f, z), new Vector3(x, 0f, z), new Vector3(x, eaves, z), new Vector3(-x, eaves, z), Vector3.forward);
            Quad(new Vector3(x, 0f, -z), new Vector3(-x, 0f, -z), new Vector3(-x, eaves, -z), new Vector3(x, eaves, -z), Vector3.back);
            // Gable ends: a rectangle with a triangle on top.
            foreach (float side in new[] { -1f, 1f })
            {
                var normal = new Vector3(side, 0f, 0f);
                float sx = side * x;
                Quad(new Vector3(sx, 0f, side * z), new Vector3(sx, 0f, -side * z), new Vector3(sx, eaves, -side * z), new Vector3(sx, eaves, side * z), normal);
                int v = vertices.Count;
                foreach (var p in new[] { new Vector3(sx, eaves, side * z), new Vector3(sx, eaves, -side * z), new Vector3(sx, eaves + rise, 0f) })
                {
                    vertices.Add(p);
                    normals.Add(normal);
                    uvs.Add(new Vector2(p.z, p.y) * 0.5f);
                }
                triangles.AddRange(new[] { v, v + 1, v + 2 });
            }

            var mesh = new Mesh { name = "GableWalls" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;

            // Corners bottom-right, bottom-left, top-left, top-right as seen from outside: clockwise, Unity's front face.
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
            {
                int v = vertices.Count;
                foreach (var p in new[] { a, b, c, d })
                {
                    vertices.Add(p);
                    normals.Add(normal);
                    float u = Mathf.Abs(normal.x) > 0.5f ? p.z : p.x;
                    uvs.Add(new Vector2(u, p.y) * 0.5f);
                }
                triangles.AddRange(new[] { v, v + 1, v + 2, v, v + 2, v + 3 });
            }
        }
    }
}
