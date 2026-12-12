using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Beacon.World
{
    /// <summary>
    /// Grows the valley's trees and boulders from <see cref="Valley.Scatter"/> and draws them with GPU
    /// instancing, chunk by chunk, only as far as the fog lets you see. Colliders exist only for the
    /// few dozen objects around the player, moved from a small pool as they walk.
    /// </summary>
    public sealed class Forest : MonoBehaviour
    {
        [Serializable]
        public sealed class Kind
        {
            public Mesh mesh;
            [Tooltip("One material per submesh.")]
            public Material[] materials;
            [Tooltip("Collider radius and height at scale 1. Zero radius means no collider.")]
            public float colliderRadius;
            public float colliderHeight;
        }

        const float ChunkSize = 64f;
        const int MaxPerDraw = 1023;

        [Tooltip("Indexed by Valley.Spruce, Pine, YoungSpruce, Boulder.")]
        [SerializeField] Kind[] kinds = Array.Empty<Kind>();
        [SerializeField] Camera view;
        [SerializeField] Transform player;
        [Tooltip("How far to draw, as a multiple of 1 / fog density (exponential squared fog is ~0.5% at 2.3).")]
        [SerializeField] float fogReach = 2.4f;
        [SerializeField] float colliderRadius = 12f;
        [SerializeField] int colliderPool = 160;

        sealed class Chunk
        {
            public Bounds Bounds;
            public readonly List<Matrix4x4>[] Lists = new List<Matrix4x4>[Valley.KindCount];
            public Matrix4x4[][] Matrices;
            public readonly List<int> Items = new();
        }

        readonly Dictionary<Vector2Int, Chunk> chunks = new();
        readonly Plane[] frustum = new Plane[6];
        readonly List<(float distance, int item)> nearby = new();
        List<Scatter> items;
        RenderParams[][] renderParams;
        CapsuleCollider[] pool;
        float nextColliderUpdate;

        void Awake()
        {
            items = Valley.Scatter();
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                var key = KeyOf(item.Position);
                if (!chunks.TryGetValue(key, out var chunk))
                {
                    chunk = new Chunk { Bounds = new Bounds(item.Position, Vector3.zero) };
                    for (int k = 0; k < chunk.Lists.Length; k++) chunk.Lists[k] = new List<Matrix4x4>();
                    chunks.Add(key, chunk);
                }
                var matrix = Matrix4x4.TRS(item.Position, Quaternion.Euler(0f, item.Yaw, 0f), Vector3.one * item.Scale);
                chunk.Lists[item.Kind].Add(matrix);
                chunk.Items.Add(i);
                chunk.Bounds.Encapsulate(item.Position + Vector3.up * 12f * item.Scale);
            }
            foreach (var chunk in chunks.Values)
            {
                chunk.Bounds.Expand(new Vector3(4f, 0f, 4f));
                chunk.Matrices = new Matrix4x4[Valley.KindCount][];
                for (int k = 0; k < Valley.KindCount; k++) chunk.Matrices[k] = chunk.Lists[k].ToArray();
            }

            renderParams = new RenderParams[kinds.Length][];
            for (int k = 0; k < kinds.Length; k++)
            {
                renderParams[k] = new RenderParams[kinds[k].materials.Length];
                for (int m = 0; m < renderParams[k].Length; m++)
                    renderParams[k][m] = new RenderParams(kinds[k].materials[m])
                    {
                        camera = view,
                        shadowCastingMode = ShadowCastingMode.On,
                        receiveShadows = true,
                    };
            }

            var colliders = new GameObject("TreeColliders").transform;
            colliders.SetParent(transform, false);
            pool = new CapsuleCollider[colliderPool];
            for (int i = 0; i < pool.Length; i++)
            {
                var go = new GameObject("Collider");
                go.transform.SetParent(colliders, false);
                pool[i] = go.AddComponent<CapsuleCollider>();
                pool[i].enabled = false;
            }
        }

        void Update()
        {
            if (view == null) return;
            Draw();
            if (Time.time >= nextColliderUpdate)
            {
                nextColliderUpdate = Time.time + 0.15f;
                PlaceColliders();
            }
        }

        void Draw()
        {
            float reach = RenderSettings.fog ? Mathf.Clamp(fogReach / Mathf.Max(RenderSettings.fogDensity, 0.001f), 80f, 450f) : 450f;
            float shadowReach = QualitySettings.shadowDistance;
            var eye = view.transform.position;
            GeometryUtility.CalculateFrustumPlanes(view, frustum);

            foreach (var chunk in chunks.Values)
            {
                float distance = Mathf.Sqrt(chunk.Bounds.SqrDistance(eye));
                if (distance > reach) continue;
                // Chunks behind the camera still cast shadows into view while inside shadow range.
                if (distance > shadowReach && !GeometryUtility.TestPlanesAABB(frustum, chunk.Bounds)) continue;

                for (int k = 0; k < kinds.Length && k < Valley.KindCount; k++)
                {
                    var matrices = chunk.Matrices[k];
                    if (matrices.Length == 0 || kinds[k].mesh == null) continue;
                    for (int m = 0; m < renderParams[k].Length; m++)
                    {
                        var rp = renderParams[k][m];
                        rp.worldBounds = chunk.Bounds;
                        for (int start = 0; start < matrices.Length; start += MaxPerDraw)
                            Graphics.RenderMeshInstanced(rp, kinds[k].mesh, m, matrices, Mathf.Min(MaxPerDraw, matrices.Length - start), start);
                    }
                }
            }
        }

        void PlaceColliders()
        {
            if (player == null) return;
            var center = player.position;
            nearby.Clear();
            var min = KeyOf(center - Vector3.one * colliderRadius);
            var max = KeyOf(center + Vector3.one * colliderRadius);
            for (int cz = min.y; cz <= max.y; cz++)
            for (int cx = min.x; cx <= max.x; cx++)
            {
                if (!chunks.TryGetValue(new Vector2Int(cx, cz), out var chunk)) continue;
                foreach (int index in chunk.Items)
                {
                    var item = items[index];
                    if (kinds[item.Kind].colliderRadius <= 0f) continue;
                    float d = (item.Position - center).sqrMagnitude;
                    if (d < colliderRadius * colliderRadius) nearby.Add((d, index));
                }
            }
            nearby.Sort((a, b) => a.distance.CompareTo(b.distance));

            for (int i = 0; i < pool.Length; i++)
            {
                var capsule = pool[i];
                if (i >= nearby.Count)
                {
                    capsule.enabled = false;
                    continue;
                }
                var item = items[nearby[i].item];
                var kind = kinds[item.Kind];
                capsule.transform.position = item.Position;
                capsule.radius = kind.colliderRadius * item.Scale;
                capsule.height = Mathf.Max(kind.colliderHeight * item.Scale, capsule.radius * 2f);
                capsule.center = new Vector3(0f, capsule.height * 0.5f - capsule.radius, 0f); // boulders: a sphere at the half-buried centre
                capsule.enabled = true;
            }
        }

        static Vector2Int KeyOf(Vector3 position) =>
            new(Mathf.FloorToInt(position.x / ChunkSize), Mathf.FloorToInt(position.z / ChunkSize));
    }
}
