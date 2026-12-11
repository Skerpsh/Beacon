using Beacon.World;
using NUnit.Framework;

namespace Beacon.Tests
{
    public sealed class BeaconLightPatternTests
    {
        [TestCase(0.0f, true)]
        [TestCase(0.79f, true)]
        [TestCase(0.81f, false)]
        [TestCase(1.61f, true)]
        public void EvenBlinkAlternates(float time, bool expected) =>
            Assert.AreEqual(expected, BeaconLight.IsOn("10", 0.8f, time));

        [Test]
        public void SteadyPatternIsAlwaysOn()
        {
            for (float t = 0f; t < 10f; t += 0.37f) Assert.IsTrue(BeaconLight.IsOn("1", 1f, t));
        }

        [Test]
        public void EmptyPatternOrZeroStepMeansSteady()
        {
            Assert.IsTrue(BeaconLight.IsOn("", 1f, 3f));
            Assert.IsTrue(BeaconLight.IsOn("0", 0f, 3f));
        }

        [Test]
        public void CustomPatternWrapsAround()
        {
            const string pattern = "1101";
            bool[] expected = { true, true, false, true, true, true, false, true };
            for (int step = 0; step < expected.Length; step++)
                Assert.AreEqual(expected[step], BeaconLight.IsOn(pattern, 0.5f, step * 0.5f + 0.25f), $"step {step}");
        }

        [Test]
        public void NegativeTimeStillMapsIntoPattern()
        {
            // Phase offsets can push time below zero; step -1 is the last pattern entry.
            Assert.IsFalse(BeaconLight.IsOn("10", 1f, -0.5f));
        }
    }
}
