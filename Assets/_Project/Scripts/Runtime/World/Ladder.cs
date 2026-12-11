using UnityEngine;

namespace Beacon.World
{
    /// <summary>
    /// Climbable ladder volume. The transform sits at the ladder foot on the ladder plane,
    /// with forward pointing away from the structure (where the climber hangs).
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Ladder : MonoBehaviour
    {
        [Tooltip("Height of the landing floor above the ladder foot.")]
        [SerializeField] float topHeight = 30f;
        [Tooltip("Distance from the ladder plane to the climber's center.")]
        [SerializeField] float standOff = 0.35f;

        public float TopY => transform.position.y + topHeight;
        public Vector3 Outward => transform.forward;

        /// <summary>Where the climber's feet should be horizontally, keeping their current height.</summary>
        public Vector3 ClimbPoint(Vector3 feet)
        {
            var point = transform.position + Outward * standOff;
            point.y = feet.y;
            return point;
        }

        void Reset() => GetComponent<BoxCollider>().isTrigger = true;
    }
}
