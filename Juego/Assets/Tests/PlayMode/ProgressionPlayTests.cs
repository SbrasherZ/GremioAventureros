using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// Choosing skills and passives in the inventory, the notice of a level that gives a choice, and summoning for subscribers only.
// Screens at 1080p and 720p go to docs/galeria/progresion (windowed editor only: IMGUI is not drawn in batch mode).
public class ProgressionPlayTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "progresion"));
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

    [UnityTest, Timeout(300000)]
    public IEnumerator ALevelThatGivesAChoiceIsToldAndTheChoiceIsSaved()
    {
        Boot(2, AdventurerClass.Sorcerer);
        yield return BootScene();
        var guild = Game.Guild;
        Call("CollectBossExperience", BossXp.ToNextLevel(2), true);
        Assert.AreEqual((3, 1), (guild.PlayerStats.Level, guild.PendingSkillChoices));
        Assert.IsTrue(Log.Any(l => l.Contains("Tienes una habilidad nueva para elegir")), string.Join("\n", Log));
        Assert.IsTrue(Log.Any(l => l.Contains("1 de pasiva")));
        Assert.IsTrue((bool)typeof(GuildBootstrap).GetMethod("ChoosePlayerSkill", Any).Invoke(Game, new object[] { "arcane_orb" }));
        var saved = SaveFormat.Restore(SaveFormat.Read(Saves.Json));
        CollectionAssert.AreEqual(new[] { "arcane_orb" }, saved.PlayerSkillPicks);

        // Reassigning is offered inside the building only.
        var inside = typeof(GuildBootstrap).GetProperty("CanReassign", Any);
        PutBossAt(AtCounter);
        Assert.IsTrue((bool)inside.GetValue(Game));
        PutBossAt(GuildHall.EntranceCenter + new Vector3(0, 0.2f, -40f));
        Assert.IsFalse((bool)inside.GetValue(Game));
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator SubscribersOnlyTurnsAwayOtherViewersButNotModerators()
    {
        Time.timeScale = 20;
        var chat = new SimulatedChat();
        chat.Moderators.Add("mod1");
        chat.Subscribers.Add("sub1");
        GuildBootstrap.ChatSource = chat;
        GameSettings.SummonSubscribersOnly = true;
        try
        {
            chat.Send("Ana", "!invocar guerrero");
            chat.Send("Ana", "!invocar guerrero"); // the command's own wait: one answer
            chat.Send("Sub1", "!invocar guerrero");
            chat.Send("Mod1", "!invocar guerrero");
            float end = Time.time + 60;
            while (Npcs().Count(n => n.Data.ViewerId is "sub1" or "mod1") < 2 && Time.time < end) yield return null;
            Assert.IsTrue(Npcs().Any(n => n.Data.ViewerId == "sub1"));
            Assert.IsTrue(Npcs().Any(n => n.Data.ViewerId == "mod1"));
            Assert.IsFalse(Npcs().Any(n => n.Data.ViewerId == "ana"));
            Assert.AreEqual(1, chat.Replies.Count(r => r.StartsWith("@Ana ") && r.Contains("solo los suscriptores")));
        }
        finally
        {
            GameSettings.SummonSubscribersOnly = false;
            Time.timeScale = 1;
        }
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureTheProgressionPages()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        Boot(6, AdventurerClass.Warlock);
        yield return BootScene();
        var guild = Game.Guild;
        yield return Screens("aviso_hud");
        PutBossAt(AtCounter);
        Call("OpenInventoryMenu");
        SetEnum("inventoryPage", "Skills");
        yield return Screens("elegir_habilidad");
        guild.ChooseSkill("penumbra_pool");
        guild.PlayerPassives.Raise(PassiveId.Thirst);
        guild.PlayerPassives.Raise(PassiveId.Thirst);
        guild.PlayerPassives.Raise(PassiveId.ColdAsh);
        yield return Screens("pasivas_con_puntos");
        PutBossAt(GuildHall.EntranceCenter + new Vector3(0, 0.2f, -40f));
        yield return Screens("afuera_del_gremio");
        Call("CloseInventoryMenu");

        Boot(2, AdventurerClass.Knight);
        yield return BootScene();
        Call("CollectBossExperience", BossXp.ToNextLevel(2), true);
        yield return Screens("aviso_de_nivel");

        Call("OpenPauseMenu");
        SetEnum("pausePage", "Options");
        Set("optionsScroll", new Vector2(0, 100000));
        yield return Screens("opcion_suscriptores");
        Call("ClosePauseMenu");
    }

    void Boot(int level, AdventurerClass c)
    {
        Saves.Json = SaveFormat.Write(new SaveData
        {
            Version = SaveFormat.Version, TutorialStep = TutorialStep.Done, Copper = 1500, BossCopper = 250, Day = 2, BossClass = c, PlayerLevel = level,
            DayTime = Guild.TimeAt(10), Adventurers = new List<AdventurerData> { new AdventurerData { Name = "Mira", Class = AdventurerClass.Healer, Level = 1, Water = 1, Hunger = NeedsTuning.Full, Thirst = NeedsTuning.Full } },
        });
    }

    IEnumerator Screens(string name)
    {
        Directory.CreateDirectory(Folder);
        foreach (var (w, h) in new[] { (1280, 720), (1920, 1080) })
        {
#if UNITY_EDITOR
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)w, (uint)h, "QA");
#endif
            for (int i = 0; i < 5; i++) yield return null;
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(Folder, $"{name}_{h}.png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }
    }

    void Set(string field, object value) => typeof(GuildBootstrap).GetField(field, Any).SetValue(Game, value);

    void SetEnum(string field, string value)
    {
        var f = typeof(GuildBootstrap).GetField(field, Any);
        f.SetValue(Game, System.Enum.Parse(f.FieldType, value));
    }

    void Call(string method, params object[] args) =>
        typeof(GuildBootstrap).GetMethods(Any).First(x => x.Name == method && x.GetParameters().Length == args.Length).Invoke(Game, args);
}
