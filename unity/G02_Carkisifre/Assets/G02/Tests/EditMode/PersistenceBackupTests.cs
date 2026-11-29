using System;
using System.IO;
using NUnit.Framework;

namespace G02.Tests
{
    public sealed class PersistenceBackupTests
    {
        private string directory;
        private string path;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "G02-backup-qa-" + Guid.NewGuid());
            Directory.CreateDirectory(directory);
            path = Path.Combine(directory, "save.json");
        }

        [TearDown]
        public void TearDown()
        {
            File.Delete(path);
            File.Delete(path + ".bak");
            File.Delete(path + ".tmp");
            Directory.Delete(directory);
        }

        [Test]
        public void RepairingMatchPrimaryKeepsVerifiedBackup()
        {
            var game = new SavedGame { match = new MatchController(PuzzlePack.CreateMatch(7)).Capture(), mainDraft = "İstanbul" };
            var store = new MatchStore(path);
            store.Write(game);
            game.mainDraft = "Ankara";
            store.Write(game);
            File.WriteAllText(path, "broken");

            var recovery = new MatchStore(path);
            var restored = recovery.Read();
            Assert.That(restored.mainDraft, Is.EqualTo("İstanbul"));
            restored.mainDraft = "İzmir";
            recovery.Write(restored);
            Assert.That(new MatchStore(path).Read().mainDraft, Is.EqualTo("İzmir"));

            File.WriteAllText(path, "broken again");
            Assert.That(new MatchStore(path).Read().mainDraft, Is.EqualTo("İstanbul"));
        }

        [Test]
        public void RepairingCareerPrimaryKeepsVerifiedBackupAndLaterWritesRotateIt()
        {
            var progress = new CareerProgress();
            var store = new CareerStore(path);
            Assert.That(progress.Edit("Deniz", 0), Is.True);
            store.Write(progress);
            Assert.That(progress.Edit("Ada", 1), Is.True);
            store.Write(progress);
            string verifiedBackup = File.ReadAllText(path + ".bak");
            File.WriteAllText(path, "broken");

            var recovery = new CareerStore(path);
            var restored = recovery.Read();
            Assert.That(restored.Data.name, Is.EqualTo("DENİZ"));
            Assert.That(restored.Edit("Efe", 2), Is.True);
            recovery.Write(restored);
            Assert.That(new CareerStore(path).Read().Data.name, Is.EqualTo("EFE"));
            Assert.That(File.ReadAllText(path + ".bak"), Is.EqualTo(verifiedBackup));

            Assert.That(restored.Edit("Bahar", 3), Is.True);
            recovery.Write(restored);
            File.WriteAllText(path, "broken again");
            Assert.That(new CareerStore(path).Read().Data.name, Is.EqualTo("EFE"));
        }
    }
}
