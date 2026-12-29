using System.Collections;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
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
}
