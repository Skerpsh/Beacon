using UnityEngine;

namespace Beacon.World
{
    /// <summary>Tired-bulb flicker: gentle noise with rare dropouts.</summary>
    [RequireComponent(typeof(Light))]
    public sealed class LightFlicker : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] float noiseAmount = 0.15f;
        [SerializeField] float noiseSpeed = 3f;
        [SerializeField, Range(0f, 1f)] float dropoutChancePerSecond = 0.15f;

        Light lamp;
        float baseIntensity;
        float seed;
        float dropoutTimer;

        void Awake()
        {
            lamp = GetComponent<Light>();
            baseIntensity = lamp.intensity;
            seed = Random.value * 100f;
        }

        void Update()
        {
            if (dropoutTimer <= 0f && Random.value < dropoutChancePerSecond * Time.deltaTime)
                dropoutTimer = Random.Range(0.05f, 0.25f);
            dropoutTimer -= Time.deltaTime;

            float noise = Mathf.PerlinNoise(seed, Time.time * noiseSpeed);
            float dropout = dropoutTimer > 0f ? 0.2f : 1f;
            lamp.intensity = baseIntensity * (1f - noiseAmount + noise * noiseAmount) * dropout;
        }
    }
}
