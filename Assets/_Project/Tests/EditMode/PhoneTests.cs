using System.Linq;
using Beacon.Navigation;
using Beacon.Player;
using Beacon.World;
using NUnit.Framework;

namespace Beacon.Tests
{
    public sealed class PhoneTests
    {
        [Test]
        public void EveryTextHasItsOwnKeyAndComesInOrder()
        {
            var keys = Phone.Messages.Select(m => m.Key).ToList();
            CollectionAssert.AllItemsAreUnique(keys);
            for (int i = 1; i < Phone.Messages.Count; i++)
                Assert.LessOrEqual(Phone.Messages[i - 1].Time, Phone.Messages[i].Time);
        }

        [Test]
        public void MammaHasAnAnswerEitherWayToTheHeart()
        {
            var conditional = Phone.Messages.Where(m => m.Heart != 0).ToList();
            Assert.IsNotEmpty(conditional);
            foreach (var group in conditional.GroupBy(m => m.Time))
                CollectionAssert.AreEquivalent(new[] { -1, 1 }, group.Select(m => m.Heart));
        }

        [Test]
        public void SmhiWarnsTheEveningBeforeEveryWindyDay()
        {
            foreach (var warning in Phone.Messages.Where(m => m.Thread == Phone.Smhi))
            {
                Assert.AreEqual(18f, warning.Hour);
                Assert.GreaterOrEqual(Forecast.For(warning.Day + 1).wind, Forecast.StrongWind);
            }
        }

        [Test]
        public void TheGalleryIsFullOfHomeBeforeTheTrip()
        {
            var home = PhonePhotos.Home;
            Assert.GreaterOrEqual(home.Count, 10);
            CollectionAssert.AllItemsAreUnique(home.Select(p => p.Id));
            foreach (var photo in home)
            {
                Assert.Less(photo.Time, 0f, photo.Id);
                Assert.AreEqual(Phone.Photo.Width * Phone.Photo.Height, photo.Pixels.Length);
                Assert.IsTrue(photo.Place.All(MapFont.Supports), photo.Place);
            }
        }

        [Test]
        public void TheMapKeptTheRailwayButNotTheValley()
        {
            foreach (var stop in PhoneMap.Stops)
                Assert.IsTrue(PhoneMap.Downloaded(PhoneMap.ToPixel(stop.lat, stop.lon)), stop.name);
            var (lat, lon) = PhoneMap.LatLon(UnityEngine.Vector3.zero);
            Assert.IsFalse(PhoneMap.Downloaded(PhoneMap.ToPixel(lat, lon)));
        }

        [Test]
        public void TheScreenFontHasEveryLetterOfEveryText()
        {
            foreach (var message in Phone.Messages)
            foreach (char c in message.Text)
                Assert.IsTrue(MapFont.Supports(c), $"no glyph for '{c}' in \"{message.Text}\"");
        }
    }
}
