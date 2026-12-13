using System.IO;
using Beacon.World;
using NUnit.Framework;

namespace Beacon.Tests
{
    public sealed class SaveGameTests
    {
        string root;

        [SetUp]
        public void MakeFolders() => root = Path.Combine(Path.GetTempPath(), "district7-adopt-" + Path.GetRandomFileName());

        [TearDown]
        public void RemoveFolders()
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }

        [Test]
        public void TheOldSaveIsCopiedOnceAndKept()
        {
            string from = Path.Combine(root, "Beacon", "save.json"), to = Path.Combine(root, "District 7", "save.json");
            Directory.CreateDirectory(Path.GetDirectoryName(from));
            File.WriteAllText(from, "old");

            Assert.IsTrue(SaveGame.Adopt(from, to));
            Assert.AreEqual("old", File.ReadAllText(to));
            Assert.AreEqual("old", File.ReadAllText(from), "the old save stays");

            File.WriteAllText(to, "new");
            Assert.IsFalse(SaveGame.Adopt(from, to), "never over a newer save");
            Assert.AreEqual("new", File.ReadAllText(to));
        }

        [Test]
        public void NothingToAdoptWithoutAnOldSave() =>
            Assert.IsFalse(SaveGame.Adopt(Path.Combine(root, "Beacon", "save.json"), Path.Combine(root, "District 7", "save.json")));
    }
}
