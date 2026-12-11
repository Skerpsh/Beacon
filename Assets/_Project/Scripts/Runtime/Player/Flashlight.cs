using UnityEngine;

namespace Beacon.Player
{
    /// <summary>Hand torch that trails the view slightly, so the beam sways instead of being glued to the screen.</summary>
    public sealed class Flashlight : MonoBehaviour
    {
        [SerializeField] PlayerInputReader input;
        [SerializeField] Transform view;
        [SerializeField] Light beam;
        [SerializeField] float followSharpness = 14f;
        [SerializeField] bool startOn = true;

        void Start() => beam.enabled = startOn;

        void LateUpdate()
        {
            if (input.FlashlightPressed) beam.enabled = !beam.enabled;
            float t = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            transform.SetPositionAndRotation(view.position, Quaternion.Slerp(transform.rotation, view.rotation, t));
        }
    }
}
