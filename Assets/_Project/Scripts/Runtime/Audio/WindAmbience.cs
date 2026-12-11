using UnityEngine;

namespace Beacon.Audio
{
    /// <summary>
    /// Procedural wind: filtered noise with slow gusts, louder the higher the listener climbs.
    /// shortcut: synthesized placeholder, replace with recorded ambience loops once there is sound design.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class WindAmbience : MonoBehaviour
    {
        [SerializeField] Transform listener;
        [SerializeField] float groundVolume = 0.12f;
        [SerializeField] float topVolume = 0.45f;
        [SerializeField] float heightForFullWind = 30f;

        readonly System.Random random = new();
        volatile float targetGain;
        float gain;
        float brown;
        float lowpass;
        double gustPhase;
        int sampleRate;

        void Awake() => sampleRate = AudioSettings.outputSampleRate;

        void Start()
        {
            var source = GetComponent<AudioSource>();
            source.spatialBlend = 0f;
            source.loop = true;
            source.Play();
        }

        void Update()
        {
            float height01 = listener != null ? Mathf.Clamp01(listener.position.y / heightForFullWind) : 0f;
            targetGain = Mathf.Lerp(groundVolume, topVolume, height01);
        }

        // Runs on the audio thread: no Unity API calls here.
        void OnAudioFilterRead(float[] data, int channels)
        {
            double gustStep = 2.0 * System.Math.PI * 0.07 / sampleRate;
            for (int i = 0; i < data.Length; i += channels)
            {
                gain += (targetGain - gain) * 0.0001f;
                gustPhase += gustStep;
                float gust = 0.55f + 0.45f * (float)System.Math.Sin(gustPhase) * (float)System.Math.Sin(gustPhase * 2.7 + 1.3);

                float white = (float)random.NextDouble() * 2f - 1f;
                brown = Mathf.Clamp(brown + white * 0.02f, -1f, 1f) * 0.998f;
                lowpass += (brown - lowpass) * (0.05f + 0.25f * gust);

                float sample = lowpass * 3f * gain * gust;
                for (int c = 0; c < channels; c++) data[i + c] = sample;
            }
        }
    }
}
