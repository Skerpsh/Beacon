using UnityEngine;

namespace Beacon.Navigation
{
    /// <summary>Compass math. World +Z is north and +X is east; headings are degrees clockwise from north.</summary>
    public static class Bearing
    {
        public static float Heading(Vector3 direction) =>
            Mathf.Repeat(Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg, 360f);

        public static float Between(Vector3 from, Vector3 to) => Heading(to - from);

        /// <summary>Unit vector on the map plane (x east, y north) for a heading.</summary>
        public static Vector2 MapDirection(float heading) =>
            new(Mathf.Sin(heading * Mathf.Deg2Rad), Mathf.Cos(heading * Mathf.Deg2Rad));

        /// <summary>Three-digit compass reading, e.g. 007.</summary>
        public static string Format(float heading) => ((Mathf.RoundToInt(heading) % 360 + 360) % 360).ToString("000");
    }
}
