using UnityEngine;

namespace Beacon.World
{
    /// <summary>
    /// One obstruction light: glow billboards plus an optional real light, driven by an on/off pattern.
    /// Pattern "1" is steady, "10" is an even blink, anything else is a custom sequence.
    /// </summary>
    public sealed class BeaconLight : MonoBehaviour
    {
        static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        static readonly int SizeId = Shader.PropertyToID("_Size");

        [SerializeField] string pattern = "10";
        [SerializeField] float stepDuration = 0.8f;
        [SerializeField] float phase;
        [Tooltip("Glow brightness when fully lit.")]
        [SerializeField] float glowIntensity = 6f;
        [Tooltip("Glow diameter in meters at close range.")]
        [SerializeField] float glowSize = 0.8f;
        [Tooltip("How fast the lamp fades in and out (incandescent warm-up).")]
        [SerializeField] float fadeSpeed = 10f;
        [SerializeField] Light lamp;
        [SerializeField] Renderer[] glows;

        MaterialPropertyBlock block;
        float lampIntensity;
        float level;

        public bool Powered { get; set; } = true;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            if (lamp != null) lampIntensity = lamp.intensity;
            Apply();
        }

        void Update()
        {
            float target = Powered && IsOn(pattern, stepDuration, Time.time + phase) ? 1f : 0f;
            level = Mathf.MoveTowards(level, target, fadeSpeed * Time.deltaTime);
            Apply();
        }

        void Apply()
        {
            block.SetFloat(IntensityId, level * glowIntensity);
            block.SetFloat(SizeId, glowSize);
            foreach (var glow in glows) glow.SetPropertyBlock(block);
            if (lamp == null) return;
            lamp.intensity = level * lampIntensity;
            lamp.enabled = level > 0.001f;
        }

        public static bool IsOn(string pattern, float stepDuration, float time)
        {
            if (string.IsNullOrEmpty(pattern) || stepDuration <= 0f) return true;
            int step = (int)Mathf.Repeat(Mathf.Floor(time / stepDuration), pattern.Length);
            return pattern[step] == '1';
        }
    }
}
