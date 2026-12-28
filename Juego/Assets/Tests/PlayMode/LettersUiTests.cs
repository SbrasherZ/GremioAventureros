using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

// Boss custom errands, NPC letters UI, hall mailbox furniture, prompt, flag state, and template display names.
public class LettersUiTests : GuildSceneFixture
{
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

    static Letter AddSampleRequest(Guild guild, string resourceId = Guild.WoodId, int count = 10, int offer = 360)
    {
        var letter = new Letter
        {
            Id = guild.NextLetterId++,
            Kind = LetterKind.Request,
            State = LetterState.Unread,
            FromName = "Maese Corwin",
            FromTitle = "el herrero",
            ToName = "Jefe del Gremio",
            Subject = "Pedido de madera",
            Body = "Necesitamos madera para apuntalar la fragua.",
            ResourceId = resourceId,
            Count = count,
            Offer = offer,
            ArrivalDay = Math.Max(1, guild.Day),
            DueDay = Math.Max(1, guild.Day) + LetterTuning.DueDays,
        };
        guild.Letters.Add(letter);
        return letter;
    }

    void FaceMailbox()
    {
        Vector3 standPos = new Vector3(GuildHall.MailboxSpot.x, 1.1f, GuildHall.MailboxSpot.z + 1.4f);
        PutBossAt(standPos);
        Vector3 lookTarget = GuildHall.MailboxSpot + Vector3.up * 0.9f;
        Vector3 flatLook = new Vector3(lookTarget.x - standPos.x, 0f, lookTarget.z - standPos.z);
        if (flatLook.sqrMagnitude > 0.0001f)
            Boss.transform.rotation = Quaternion.LookRotation(flatLook, Vector3.up);
        var cam = Boss.GetComponentInChildren<Camera>();
        if (cam) cam.transform.LookAt(lookTarget);
    }

    (bool shown, string title, List<(string key, string label)> rows) ReadActionPrompt()
    {
        var rows = new List<(string key, string label)>();
        var method = typeof(GuildBootstrap).GetMethod("ActionTarget", Any);
        Assert.IsNotNull(method, "ActionTarget method missing");
        object[] args = { null, rows };
        bool shown = (bool)method.Invoke(Game, args);
        return (shown, args[0] as string, rows);
    }

    static float FlagMaxY(GameObject mailbox)
    {
        var flag = mailbox.transform.Find("Bandera");
        Assert.IsNotNull(flag, "Mailbox should have a 'Bandera' child");
        float maxY = float.MinValue;
        foreach (var r in flag.GetComponentsInChildren<Renderer>())
            maxY = Mathf.Max(maxY, r.bounds.max.y);
        return maxY;
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator MailboxFlagPromptCartasFlowAndTemplateNamesWork()
    {
        var guild = Game.Guild;
        var mailbox = GuildHall.HallMailbox;
        Assert.IsNotNull(mailbox, "Guild hall must spawn a Mailbox piece");
        Assert.IsTrue(GuildHall.Inside(Furniture.Footprint(mailbox)), "Mailbox footprint must lie inside guild hall walls");
        Assert.IsFalse(Furniture.IsMailboxFlagUp(mailbox), "Flag starts down when there are no unread letters");

        float downY = FlagMaxY(mailbox);
        var letter1 = AddSampleRequest(guild, Guild.WoodId, 6, 300);
        yield return null;

        Assert.IsTrue(Furniture.IsMailboxFlagUp(mailbox), "Flag should be UP when an unread letter is present");
        float upY = FlagMaxY(mailbox);
        Assert.Greater(upY, downY + 0.05f, "Raised flag bounds should be higher than lowered flag bounds");

        Assert.IsTrue(guild.ReadLetter(letter1.Id));
        yield return null;
        Assert.IsFalse(Furniture.IsMailboxFlagUp(mailbox), "Flag should go DOWN after reading the only unread letter");

        // Add 2 unread letters and check the 2.2 m prompt contains the unread count.
        var letter2 = AddSampleRequest(guild, Guild.WoodId, 8, 360);
        var letter3 = AddSampleRequest(guild, Guild.StoneId, 5, 280);
        FaceMailbox();
        yield return null;

        var prompt = ReadActionPrompt();
        Assert.IsTrue(prompt.shown, "ActionTarget should be active when Boss looks at mailbox within 2.2 m");
        Assert.AreEqual("E", prompt.rows[0].key);
        StringAssert.Contains("Revisar el buzón", prompt.rows[0].label);
        StringAssert.Contains("2", prompt.rows[0].label, "Prompt text must include the unread letter count");

        // Pressing E opens the Boss menu directly on the Correo tab.
        yield return Press(Key.E);
        Assert.IsTrue(Game.BossMenuShown, "Pressing E at mailbox should open Boss menu");
        var bossTabField = typeof(GuildBootstrap).GetField("bossTab", Any);
        Assert.IsNotNull(bossTabField);
        Assert.AreEqual("Mail", bossTabField.GetValue(Game).ToString(), "Mailbox should open Boss menu directly on Correo tab, where the letters are");

        // Accept -> post delivery errand -> stock resource -> fulfill via Guild API without exceptions.
        int copperBefore = guild.Copper;
        Assert.IsTrue(guild.AcceptLetter(letter2.Id));
        Assert.AreEqual(LetterState.Accepted, letter2.State);

        var deliveryIds = CustomErrandCatalog.DeliveryTemplatesFor(letter2.ResourceId);
        Assert.IsNotEmpty(deliveryIds);
        int reward = Math.Clamp(CustomErrandTuning.MinRewardF, CustomErrandTuning.MinRewardF, LetterTuning.MaxPayForOffer(letter2.Offer));
        var mission = guild.PostLetterErrand(letter2.Id, deliveryIds[0], Rank.F, reward, ErrandBoardTuning.MinPartySize);
        Assert.IsNotNull(mission);
        Assert.AreEqual(LetterState.Posted, letter2.State);
        Assert.AreEqual(1, guild.OpenCustomCount);

        guild.Stock[letter2.ResourceId] = letter2.Count;
        Assert.IsTrue(guild.FulfillLetter(letter2.Id));
        Assert.AreEqual(LetterState.Filled, letter2.State);
        Assert.Greater(guild.Copper, copperBefore - reward);
        yield return null;

        // Close Boss menu and verify AdventurerMode shows nothing at the mailbox.
        yield return Press(Key.Escape);
        Assert.IsFalse(Game.BossMenuShown);
        Game.StartAdventurerGameForTest("Probador");
        yield return null;
        AddSampleRequest(Game.Guild, Guild.WoodId, 5, 250);
        FaceMailbox();
        yield return null;
        var advPrompt = ReadActionPrompt();
        if (advPrompt.shown && advPrompt.rows.Count > 0)
            Assert.IsFalse(advPrompt.rows[0].label.Contains("buzón"), "AdventurerMode must not show mailbox prompt");
        yield return Press(Key.E);
        Assert.IsFalse(Game.BossMenuShown, "AdventurerMode must not open Boss menu at mailbox");
    }

    [Test]
    public void DisplayTextTemplateNameCoversEveryTemplateInLibrary()
    {
        var lib = ArenaBootstrap.GetErrandLibrary();
        Assert.IsNotNull(lib);
        Assert.IsNotEmpty(lib.Templates);
        foreach (var tpl in lib.Templates)
        {
            string name = DisplayText.TemplateName(tpl.Id);
            Assert.IsFalse(string.IsNullOrWhiteSpace(name), $"Template '{tpl.Id}' returned blank name");
            Assert.IsFalse(name.Contains("{"), $"Template '{tpl.Id}' still has opening brace in '{name}'");
            Assert.IsFalse(name.Contains("}"), $"Template '{tpl.Id}' still has closing brace in '{name}'");
        }
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator Gallery_Mailbox()
    {
        var guild = Game.Guild;
        AddSampleRequest(guild, Guild.WoodId, 10, 400);
        yield return null;

        var mailbox = GuildHall.HallMailbox;
        Assert.IsNotNull(mailbox);
        Assert.IsTrue(Furniture.IsMailboxFlagUp(mailbox), "Mailbox flag must be UP for Gallery_Mailbox shot");

        Vector3 target = GuildHall.MailboxSpot + Vector3.up * 0.72f;
        Vector3 offsetDir = (Quaternion.Euler(0f, GuildHall.MailboxYaw, 0f) * new Vector3(0.45f, 0f, -1f)).normalized;
        Vector3 camPos = GuildHall.MailboxSpot + offsetDir * 3.0f + Vector3.up * 1.45f;

        var cam = new GameObject("GalleryMailboxCamera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = 45f;
        cam.farClipPlane = 100f;
        cam.transform.SetPositionAndRotation(camPos, Quaternion.LookRotation(target - camPos));

        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var request = new RenderPipeline.StandardRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
        else { cam.targetTexture = rt; cam.Render(); }

        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;

        string logsDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs"));
        Directory.CreateDirectory(logsDir);
        string outPath = Path.Combine(logsDir, "buzon.png");
        File.WriteAllBytes(outPath, tex.EncodeToPNG());
        Assert.IsTrue(File.Exists(outPath), $"Expected screenshot at {outPath}");

        rt.Release();
        UnityEngine.Object.Destroy(tex);
        UnityEngine.Object.Destroy(rt);
        UnityEngine.Object.Destroy(cam.gameObject);
    }
}
