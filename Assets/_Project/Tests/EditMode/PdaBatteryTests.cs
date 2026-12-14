using Beacon.World;
using NUnit.Framework;

namespace Beacon.Tests
{
    public sealed class PdaBatteryTests
    {
        [TestCase(1f, 5f, true, true, 0.60f)]
        [TestCase(1f, 5f, true, false, 0.90f)]
        [TestCase(0f, 2f, false, false, 0.50f)]
        [TestCase(0.9f, 8f, false, false, 1f)]
        [TestCase(0.1f, 8f, true, true, 0f)]
        [TestCase(0.3f, 0f, true, true, 0.3f)]
        public void ChargeTracksGameHours(float charge, float hours, bool carried, bool raised, float expected)
        {
            Assert.That(WorkPda.BatteryAfter(charge, hours, carried, raised), Is.EqualTo(expected).Within(0.00001f));
        }
    }
}
