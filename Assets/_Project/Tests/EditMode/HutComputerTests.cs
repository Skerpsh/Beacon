using Beacon.Navigation;
using Beacon.World;
using NUnit.Framework;

namespace Beacon.Tests
{
    public sealed class HutComputerTests
    {
        [Test]
        public void GridSquaresFollowThePrintedMap()
        {
            Assert.AreEqual("A1", Valley.GridRef(-Valley.Half + 1f, Valley.Half - 1f));
            Assert.AreEqual("J10", Valley.GridRef(Valley.Half - 1f, -Valley.Half + 1f));
            Assert.AreEqual("F5", Valley.GridRef(10f, 10f));
            Assert.AreEqual("off map", Valley.GridRef(Valley.Half + 1f, 0f));
        }

        [Test]
        public void TheScreenFontHasEveryCharacterTheTerminalPrints()
        {
            foreach (char c in "ABCDEFGHIJKLMNOPQRSTUVWXYZÅÄÖ0123456789 .,:;!?'\"/\\|_=+*#%()[]<>-")
                Assert.IsTrue(MapFont.Supports(c), $"no glyph for '{c}'");
        }
    }
}
