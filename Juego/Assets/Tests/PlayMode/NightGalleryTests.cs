using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// Captures screenshots of the town, shops, resale homes, sale signs, log panel, NPC chat,
// capacity-30 Reception, LOD silhouettes, and the medieval gate into Logs/screenshots/noche.
public class NightGalleryTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "noche"));
    readonly List<string> problems = new List<string>();

    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureNightGallery()
    {
        problems.Clear();
        Directory.CreateDirectory(Folder);
        var guild = Game.Guild;
        guild.DayTime = Guild.TimeAt(12);
        PutBossAt(AtCounter);

        // a. tienda.png: mark a free plot for business, give an NPC money and BuyShopPlot it, refresh.
        var shopPlot = Territory.Plots.First(p => !guild.PlotTaken(p.PlanId));
        Assert.IsTrue(guild.SetPlotUse(shopPlot.PlanId, true), "SetPlotUse failed for shop plot");
        var shopOwner = Npcs().First(n => guild.ShopOf(n.Data) == null);
        double shopFactor = TownTuning.PriceFactor(shopPlot.District, true);
        shopOwner.Data.Copper += guild.PriceFor(shopFactor) + 100;
        Assert.IsTrue(guild.BuyShopPlot(shopOwner.Data, shopPlot.PlanId, 1001, shopFactor), "BuyShopPlot failed");
        Game.RefreshTown();
        yield return null;
        yield return null;

        var shopHome = guild.ShopOf(shopOwner.Data);
        Assert.IsNotNull(shopHome, "Shop home missing after BuyShopPlot");
        var shopGo = Game.Houses[shopHome].house;
        Vector3 shopOutward = shopGo.transform.rotation * Vector3.back;
        Vector3 shopDoor = shopGo.transform.TransformPoint(new Vector3(-0.85f, 0f, -Furniture.ShopDepth * 0.5f));
        Capture("tienda", shopDoor + shopOutward * 8f + Vector3.up * 1.7f, shopDoor + Vector3.up * 1.4f);

        // b. casa_en_venta.png: buy plot, set Stage to Cottage, Bury NPC, refresh, frame EN VENTA sign.
        var resalePlot = Territory.Plots.First(p => !guild.PlotTaken(p.PlanId) && !guild.IsBusiness(p.PlanId));
        var buriedNpc = Npcs().First(n => guild.HomeOf(n.Data) == null && n != shopOwner);
        buriedNpc.Data.Copper += guild.PriceFor(resalePlot.PriceFactor) + 100;
        Assert.IsTrue(guild.BuyPlot(buriedNpc.Data, resalePlot.PlanId, 2002, resalePlot.PriceFactor), "BuyPlot failed");
        var resaleHome = guild.HomeOf(buriedNpc.Data);
        resaleHome.Stage = HomeStage.Cottage;
        resaleHome.Building = false;
        guild.Bury(buriedNpc.Data, $"{buriedNpc.Data.Name} murió en prueba");
        buriedNpc.gameObject.SetActive(false);
        Object.Destroy(buriedNpc.gameObject);
        Game.RefreshTown();
        yield return null;
        yield return null;

        var houseGo = Game.Houses[resaleHome].house;
        var layout = Furniture.Layout(resaleHome.Seed, resaleHome.Stage, resalePlot.District);
        Vector3 houseSignLocal = new Vector3(
            Mathf.Clamp(layout.X + layout.DoorX - 1.3f, -Furniture.PlotHalfWidth + 0.6f, Furniture.PlotHalfWidth - 0.6f),
            0.92f,
            -Furniture.PlotHalfDepth + 0.45f);
        Vector3 houseSignWorld = houseGo.transform.TransformPoint(houseSignLocal);
        Vector3 houseOutward = houseGo.transform.rotation * Vector3.back;
        Capture("casa_en_venta", houseSignWorld + houseOutward * 3.5f + Vector3.up * 0.45f, houseSignWorld + Vector3.up * 0.1f);

        // c. cartel_casa.png & cartel_negocio.png: move Boss near so sign text activates (within 40 m).
        var freeHousePlot = Territory.Plots.First(p => !guild.PlotTaken(p.PlanId) && !guild.IsBusiness(p.PlanId));
        var freeBizPlot = Territory.Plots.First(p => !guild.PlotTaken(p.PlanId) && !guild.IsBusiness(p.PlanId) && p.PlanId != freeHousePlot.PlanId);
        Assert.IsTrue(guild.SetPlotUse(freeBizPlot.PlanId, true), "SetPlotUse failed for free business sign");
        Territory.RefreshSign(freeBizPlot.PlanId);
        Game.RefreshTown();
        yield return null;
        yield return null;

        yield return CaptureSaleSign("cartel_casa", freeHousePlot.PlanId);
        yield return CaptureSaleSign("cartel_negocio", freeBizPlot.PlanId);
        PutBossAt(AtCounter);

        // e. charla.png: two idle guild NPCs with Social 0 placed 1.5 m apart in Reception.
        Time.timeScale = 1;
        guild.DayTime = Guild.TimeAt(12);
        var chatCandidates = Npcs().Where(n => n.Current == AdventurerNpc.State.Idle && !n.IsViewer).Take(2).ToList();
        Assert.AreEqual(2, chatCandidates.Count, "Need two idle guild NPCs for charla");
        var npcA = chatCandidates[0];
        var npcB = chatCandidates[1];
        var idleWalkField = typeof(AdventurerNpc).GetField("hasIdleWalk", BindingFlags.NonPublic | BindingFlags.Instance);
        var waitField = typeof(AdventurerNpc).GetField("wait", BindingFlags.NonPublic | BindingFlags.Instance);
        var nextChatField = typeof(AdventurerNpc).GetField("nextChatCheck", BindingFlags.NonPublic | BindingFlags.Instance);
        foreach (var npc in chatCandidates)
        {
            npc.Data.Social = 0;
            idleWalkField?.SetValue(npc, false);
            waitField?.SetValue(npc, 20f);
            nextChatField?.SetValue(npc, 0f);
        }
        Vector3 chatCenter = GuildHall.ClampReceptionSpot(new Vector3(GuildHall.QueueCenter.x, 1f, GuildHall.QueueCenter.z - 1.5f));
        npcA.transform.position = GuildHall.ClampReceptionSpot(chatCenter - Vector3.right * 0.75f);
        npcB.transform.position = GuildHall.ClampReceptionSpot(chatCenter + Vector3.right * 0.75f);

        var bubblesField = typeof(GuildBootstrap).GetField("bubbles", BindingFlags.NonPublic | BindingFlags.Instance);
        float chatDeadline = Time.unscaledTime + 15f;
        bool chatReady = false;
        while (Time.unscaledTime < chatDeadline)
        {
            yield return null;
            if (npcA.Current == AdventurerNpc.State.Chatting && npcB.Current == AdventurerNpc.State.Chatting)
            {
                var bubbles = bubblesField?.GetValue(Game) as IList;
                if (bubbles != null && bubbles.Count > 0)
                {
                    chatReady = true;
                    break;
                }
            }
        }
        // A gallery, not a rule test (SocialChatTests checks chats): another idle NPC may pair with one of them first.
        if (!chatReady) Debug.Log("[QA] charla: the chosen pair did not start chatting in 15 s; image taken anyway");
        yield return new WaitForSeconds(0.25f);

        Vector3 chatMid = (npcA.transform.position + npcB.transform.position) * 0.5f;
        Vector3 sep = npcB.transform.position - npcA.transform.position;
        sep.y = 0f;
        Vector3 perp = sep.sqrMagnitude > 0.001f ? Vector3.Cross(Vector3.up, sep.normalized) : Vector3.back;
        Vector3[] dirs =
        {
            perp,
            -perp,
            (perp + Vector3.right).normalized,
            (perp - Vector3.right).normalized,
            (-perp + Vector3.right).normalized,
            (-perp - Vector3.right).normalized,
        };
        Vector3 camDir = perp;
        foreach (var dir in dirs)
        {
            if (GuildHall.IsInReception(chatMid + dir * 4f, -0.4f))
            {
                camDir = dir;
                break;
            }
        }
        Capture("charla", new Vector3(chatMid.x + camDir.x * 4f, 1.6f, chatMid.z + camDir.z * 4f), chatMid + Vector3.up * 0.1f);
        Debug.Log("[QA] charla: IMGUI speech bubbles do not render into camera RenderTexture; kept image of the two NPCs facing each other");

        // d. registro.png: ensure at least three tabs have entries, press G, try ScreenCapture or write registro.txt.
        foreach (var eater in Npcs().Where(n => n.Current == AdventurerNpc.State.Idle && n != npcA && n != npcB).Take(2))
        {
            eater.Data.Hunger = 0;
            eater.Data.Thirst = 0;
            eater.Data.Copper += 200;
            Game.RequestMission(eater);
        }
        yield return null;
        yield return Press(Key.G);
        yield return null; // WaitForEndOfFrame never comes in batch mode

        Texture2D screenTex = null;
        bool screenOk = false;
        try { if (!Application.isBatchMode) screenTex = ScreenCapture.CaptureScreenshotAsTexture(); } // batch mode never reaches end of frame: text instead
        catch { screenTex = null; }
        if (screenTex != null)
        {
            var pixels = screenTex.GetPixels32();
            bool emptyOrBlack = pixels.Length == 0 || pixels.All(p => p.Equals(pixels[0])) || pixels.All(p => p.r <= 2 && p.g <= 2 && p.b <= 2);
            if (!emptyOrBlack)
            {
                string path = Path.Combine(Folder, "registro.png");
                File.WriteAllBytes(path, screenTex.EncodeToPNG());
                Debug.Log($"[QA] noche: {path}");
                screenOk = true;
            }
            Object.Destroy(screenTex);
        }
        if (!screenOk)
        {
            WriteLogFallback();
            Debug.Log("[QA] registro: IMGUI not capturable");
        }
        yield return Press(Key.G);

        // f. recepcion_30.png: Day set so Capacity reaches 30, wait for summons, camera in Reception corner.
        int hoursNeeded = (30 - Guild.StartPopulation) * Guild.HoursPerSummon;
        guild.Day = 1 + hoursNeeded / 24; // capacity is 30 from hoursNeeded to hoursNeeded + HoursPerSummon - 1 since day 1 dawned
        guild.DayTime = hoursNeeded % 24 * Guild.HourSeconds;
        Assert.AreEqual(30, guild.Capacity, "Expected Capacity 30");
        yield return null; // AdvanceDay triggers SummonUpToCapacity
        Assert.AreEqual(30, Npcs().Length, "Expected 30 NPCs summoned");

        Time.timeScale = 5;
        float summonDeadline = Time.unscaledTime + 6f;
        while (Time.unscaledTime < summonDeadline && Npcs().Count(n => GuildHall.IsInReception(n.transform.position)) < 25)
            yield return null;
        Time.timeScale = 0;
        yield return null;

        var receptionInner = GuildHall.InnerRect(GuildHall.CurrentPlan.Reception.Rect);
        Vector3 corner = new Vector3(receptionInner.xMin + 0.7f, 2.4f, receptionInner.yMin + 0.7f);
        Vector3 across = new Vector3(receptionInner.center.x, 1.0f, receptionInner.center.y);
        Capture("recepcion_30", corner, across);

        // g. siluetas.png: three idle NPCs in a line at 10, 30 and 50 m from the camera along the street, wait 1.5 s for LOD.
        Time.timeScale = 0;
        guild.DayTime = Guild.TimeAt(12);
        var lodNpcs = Npcs().Where(n => n.Visible && !n.IsViewer).OrderBy(n => n.Current == AdventurerNpc.State.Idle ? 0 : 1).Take(3).ToList(); // time is frozen: any shown one stays put
        Assert.AreEqual(3, lodNpcs.Count, "Need 3 shown NPCs for siluetas");
        PutBossAt(new Vector3(-1.5f, 1.1f, -35f));
        Boss.transform.rotation = Quaternion.LookRotation(new Vector3(1.5f, 0f, -30f));
        float[] zSpots = { -45f, -105f, -155f }; // 10, 70 and 120 m: full, full, stand-in (MidLodMetres 80)
        for (int i = 0; i < 3; i++)
        {
            idleWalkField?.SetValue(lodNpcs[i], false);
            lodNpcs[i].transform.position = new Vector3(0f, 1f, zSpots[i]);
            lodNpcs[i].GetComponent<AdventurerFigure>().FaceNow(0f);
        }
        yield return new WaitForSecondsRealtime(1.5f);
        Capture("siluetas", new Vector3(-1.5f, 1.8f, -35f), new Vector3(0f, 1.0f, -65f));

        // h. porton.png: camera inside the gate looking out through the gate.
        Vector3 gateCentre = Game.GateDoorwayCentre;
        Capture("porton", gateCentre + new Vector3(0f, 1.7f, 10f), gateCentre + new Vector3(0f, 2.5f, -15f));

        Time.timeScale = 1;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    IEnumerator CaptureSaleSign(string name, int planId)
    {
        var sign = Territory.SaleSignFor(planId);
        Assert.IsNotNull(sign, $"Missing sale sign for plot {planId}");
        Vector3 outward = sign.transform.rotation * Vector3.back;
        PutBossAt(sign.transform.position + outward * 8f + Vector3.up * 1.1f);
        yield return null;
        yield return null;
        Vector3 lookAt = sign.transform.position + Vector3.up * 0.98f;
        Capture(name, lookAt + outward * 2.5f + Vector3.up * 0.25f, lookAt);
    }

    void WriteLogFallback()
    {
        var logField = typeof(GuildBootstrap).GetField("activityLog", BindingFlags.NonPublic | BindingFlags.Instance);
        var activityLog = (ActivityLog)logField.GetValue(Game);
        var lines = new List<string> { "Tab counts:" };
        var allTabs = (LogTab[])Enum.GetValues(typeof(LogTab));
        foreach (var tab in allTabs)
            lines.Add($"  {tab}: {activityLog.Count(tab)}");

        var chosen = allTabs.OrderByDescending(t => activityLog.Count(t)).Take(3).ToList();
        foreach (var tab in chosen)
        {
            lines.Add("");
            lines.Add($"=== {tab} (count {activityLog.Count(tab)}) ===");
            foreach (var entry in activityLog.Entries(tab).Take(10))
                lines.Add($"[Day {entry.Day} {entry.Hour:0.00}] {(entry.Actor != null ? entry.Actor + ": " : "")}{entry.Text}");
        }
        File.WriteAllLines(Path.Combine(Folder, "registro.txt"), lines);
    }

    void Capture(string name, Vector3 from, Vector3 lookAt, float fov = 60f)
    {
        var image = Render(name, from, lookAt, fov, 1600, 900, 1000f, null);
        string path = Path.Combine(Folder, name + ".png");
        File.WriteAllBytes(path, image.EncodeToPNG());
        Object.Destroy(image);
        Debug.Log($"[QA] noche: {path}");
    }

    Texture2D Render(string name, Vector3 from, Vector3 lookAt, float fov, int width, int height, float far, Color? background)
    {
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = fov;
        cam.farClipPlane = far;
        if (background is Color color) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = color; }
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(lookAt - from));
        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);

        var request = new RenderPipeline.StandardRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
        else { cam.targetTexture = rt; cam.Render(); }

        var image = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        image.Apply();
        RenderTexture.active = null;

        var pixels = image.GetPixels32();
        if (pixels.All(p => p.Equals(pixels[0]))) problems.Add($"{name}: blank image");
        int magenta = pixels.Count(p => p.r > 230 && p.g < 30 && p.b > 230);
        if (magenta > pixels.Length / 200) problems.Add($"{name}: {magenta} magenta pixels (missing shader?)");

        rt.Release();
        Object.Destroy(rt);
        Object.Destroy(cam.gameObject);
        return image;
    }
}
