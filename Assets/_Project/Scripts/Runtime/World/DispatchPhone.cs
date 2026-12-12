using Beacon.Interaction;
using UnityEngine;

namespace Beacon.World
{
    /// <summary>Wall phone in the hut. Rings and blinks while dispatch has a new call.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class DispatchPhone : MonoBehaviour, IInteractable
    {
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] Dispatcher dispatcher;
        [SerializeField] Renderer callLamp;
        [SerializeField, ColorUsage(false, true)] Color lampColor = new(3f, 0.6f, 0.15f);

        AudioSource ringer;
        MaterialPropertyBlock block;

        public string Prompt => dispatcher.Ringing ? "Answer the phone" : dispatcher.HasVoicemail ? "Play the voicemail" : "Call dispatch";
        public bool CanInteract => true;
        public float HoldDuration => 0f;

        public void Interact(GameObject user) => dispatcher.Call();

        void Awake()
        {
            ringer = GetComponent<AudioSource>();
            ringer.clip = BuildRingClip();
            ringer.loop = true;
            ringer.spatialBlend = 1f;
            ringer.maxDistance = 40f;
            block = new MaterialPropertyBlock();
        }

        void Update()
        {
            bool ringing = dispatcher.Ringing;
            if (ringing && !ringer.isPlaying) ringer.Play();
            else if (!ringing && ringer.isPlaying) ringer.Stop();

            if (callLamp == null) return;
            bool lit = ringing ? Mathf.Repeat(Time.time, 1f) < 0.5f : dispatcher.HasVoicemail && Mathf.Repeat(Time.time, 2f) < 0.2f;
            block.SetColor(EmissionId, lit ? lampColor : Color.black);
            callLamp.SetPropertyBlock(block);
        }

        /// <summary>Old electromechanical ring: two short bursts of a warbling bell, then silence.</summary>
        static AudioClip BuildRingClip()
        {
            const int rate = 22050;
            const float length = 4f;
            var samples = new float[(int)(rate * length)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                bool burst = t < 0.4f || (t > 0.6f && t < 1.0f);
                if (!burst) continue;
                float warble = Mathf.Sign(Mathf.Sin(t * Mathf.PI * 2f * 20f));
                samples[i] = 0.25f * Mathf.Sin(t * Mathf.PI * 2f * (warble > 0f ? 1180f : 900f));
            }
            var clip = AudioClip.Create("PhoneRing", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
