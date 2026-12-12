using UnityEngine;
using UnityEngine.UI;

namespace Beacon.Rendering
{
    /// <summary>
    /// Renders the world camera into a low-resolution target and shows it full screen through
    /// the RetroScreen material (dither + color quantization). Also feeds vertex snapping in RetroLit.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class RetroCamera : MonoBehaviour
    {
        static readonly int RetroParamsId = Shader.PropertyToID("_RetroParams");

        [SerializeField] RawImage output;
        [SerializeField, Range(120, 720)] int verticalResolution = 270;
        [Tooltip("Resolution while reading something held close (the map), so small print stays legible.")]
        [SerializeField, Range(120, 1080)] int focusResolution = 720;
        [Tooltip("Strength of PS1-style vertex snapping in RetroLit materials.")]
        [SerializeField, Range(0f, 1f)] float vertexSnap = 1f;

        Camera worldCamera;
        RenderTexture target;
        Vector2Int screenSize;
        bool focus;

        /// <summary>Switches to the sharper focus resolution while true.</summary>
        public bool Focus
        {
            get => focus;
            set
            {
                if (focus == value) return;
                focus = value;
                if (isActiveAndEnabled) Rebuild();
            }
        }

        void OnEnable()
        {
            worldCamera = GetComponent<Camera>();
            Rebuild();
        }

        void Update()
        {
            if (screenSize.x != Screen.width || screenSize.y != Screen.height) Rebuild();
        }

        void OnValidate()
        {
            if (Application.isPlaying && isActiveAndEnabled && worldCamera != null) Rebuild();
        }

        void Rebuild()
        {
            screenSize = new Vector2Int(Screen.width, Screen.height);
            int height = focus ? focusResolution : verticalResolution;
            int width = Mathf.Max(1, Mathf.RoundToInt(height * (float)screenSize.x / Mathf.Max(1, screenSize.y)));

            Release();
            target = new RenderTexture(width, height, 24, RenderTextureFormat.DefaultHDR)
            {
                name = "RetroTarget",
                filterMode = FilterMode.Point,
            };
            target.Create();
            worldCamera.targetTexture = target;
            output.texture = target;
            Shader.SetGlobalVector(RetroParamsId, new Vector4(width, height, vertexSnap, 0f));
        }

        void OnDisable()
        {
            if (worldCamera != null) worldCamera.targetTexture = null;
            Release();
            Shader.SetGlobalVector(RetroParamsId, Vector4.zero);
        }

        void Release()
        {
            if (target == null) return;
            if (output != null) output.texture = null;
            target.Release();
            Destroy(target);
            target = null;
        }
    }
}
