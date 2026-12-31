using System.Collections;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// A save that cannot be written (a full disk, a locked file) is told to the player, once, and never passes for a good one.
public class SaveFailureTests : GuildSceneFixture
{
    class FullDisk : ISaveRepository
    {
        public string Read() => null;
        public void Write(string json) => throw new IOException("no space left");
        public void SetAside() { }
    }

    [UnityTest]
    public IEnumerator AFailedSaveIsToldOnceAndTheNextGoodOneClearsIt()
    {
        yield return null;
        int Told() => Log.Count(l => l.Contains("No se pudo guardar"));
        Game.Save();
        Assert.IsFalse(Game.SaveFailing);
        GuildBootstrap.Repository = new FullDisk();
        Game.Save();
        Game.Save();
        Assert.IsTrue(Game.SaveFailing);
        Assert.AreEqual(1, Told(), "once, not at every automatic save");
        GuildBootstrap.Repository = Saves;
        Game.Save();
        Assert.IsFalse(Game.SaveFailing);
        GuildBootstrap.Repository = new FullDisk();
        Game.Save();
        Assert.AreEqual(2, Told(), "a new failure is told again");
        GuildBootstrap.Repository = Saves;
    }

    class Counting : ISaveRepository
    {
        public int Writes;
        public string Read() => null;
        public void Write(string json) => Writes++;
        public void SetAside() { }
    }

    // What the town does on its own waits a little and is written together; a save of the player's takes it along.
    [UnityTest]
    public IEnumerator TheTownsOwnSavesAreWrittenTogetherAndSoon()
    {
        yield return null;
        var disk = new Counting();
        Time.timeScale = 0; // nothing else happens in the guild meanwhile; the wait is in real time
        Game.Save();
        GuildBootstrap.Repository = disk;
        try
        {
            for (int i = 0; i < 20; i++) Game.SaveSoon();
            Assert.AreEqual(0, disk.Writes, "not in the middle of the frame");
            yield return new WaitForSecondsRealtime((float)SaveTimer.Delay + 1f);
            Assert.AreEqual(1, disk.Writes, "twenty requests, one save");
            Game.SaveSoon();
            Game.Save();
            yield return new WaitForSecondsRealtime((float)SaveTimer.Delay + 1f);
            Assert.AreEqual(2, disk.Writes, "the player's save already held it");
        }
        finally { GuildBootstrap.Repository = Saves; }
    }
}
