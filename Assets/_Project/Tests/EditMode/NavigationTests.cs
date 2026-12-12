using Beacon.Navigation;
using NUnit.Framework;
using UnityEngine;

namespace Beacon.Tests
{
    public sealed class NavigationTests
    {
        [TestCase(0f, 0f, 1f, 0f)]
        [TestCase(90f, 1f, 0f, 0f)]
        [TestCase(180f, 0f, -1f, 0f)]
        [TestCase(270f, -1f, 0f, 0f)]
        [TestCase(45f, 1f, 1f, 0f)]
        public void HeadingIsClockwiseFromNorth(float expected, float x, float z, float y) =>
            Assert.AreEqual(expected, Bearing.Heading(new Vector3(x, y, z)), 0.01f);

        [Test]
        public void MapDirectionRoundTripsHeading()
        {
            for (float heading = 0f; heading < 360f; heading += 17f)
            {
                var direction = Bearing.MapDirection(heading);
                Assert.AreEqual(heading, Bearing.Heading(new Vector3(direction.x, 0f, direction.y)), 0.01f);
            }
        }

        [TestCase(7f, "007")]
        [TestCase(359.6f, "000")]
        [TestCase(-10f, "350")]
        [TestCase(173.2f, "173")]
        public void FormatIsThreeDigitsAndWraps(float heading, string expected) =>
            Assert.AreEqual(expected, Bearing.Format(heading));

        [Test]
        public void FontCoversEverythingTheMapPrints()
        {
            const string printed = "ABCDEFGHIJKLMNOPQRSTUVWXYZÅÄÖåäö0123456789 -?.";
            foreach (char c in printed) Assert.IsTrue(MapFont.Supports(c), $"missing glyph '{c}'");
        }

        [Test]
        public void FontDrawsInsideBoundsAndClipsOutside()
        {
            var pixels = new Color32[32 * 16];
            MapFont.Draw(pixels, 32, 16, 1, 1, "T-1", 1, new Color32(255, 0, 0, 255));
            MapFont.Draw(pixels, 32, 16, 30, 14, "WWW", 3, new Color32(255, 0, 0, 255)); // must not throw
            int inked = 0;
            foreach (var p in pixels) if (p.r == 255) inked++;
            Assert.Greater(inked, 10);
        }
    }
}
