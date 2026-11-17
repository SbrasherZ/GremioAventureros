using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

// Renders fixed viewpoints to PNG in Logs/screenshots (git-ignored). Camera -> RenderTexture, not ScreenCapture,
// so it also works in batch mode. Fails if a shot comes out blank or with missing-shader magenta.
public class ScreenshotTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots"));
    readonly List<string> problems = new List<string>();

    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureGuildAndTerritory()
    {
        Time.timeScale = 20;
        yield return new WaitForSeconds(120); // let the NPCs spread out and maybe fill the storage
        Time.timeScale = 0; // freeze for the shots
        yield return null;
        Directory.CreateDirectory(Folder);

        var square = new Vector3(0, 1.7f, -25); // the open square in front of the south door
        Capture("01_inside_counter", new Vector3(0, 1.7f, -4), new Vector3(0, 1.2f, 7));
        Capture("02_inside_south_door", new Vector3(0, 1.7f, 5), new Vector3(0, 1.4f, -10));
        Capture("03_outside_door_south", new Vector3(0, 1.7f, -11.5f), new Vector3(0, 1.2f, -60));
        Capture("04_horizon_east_plots", square, square + new Vector3(100, -3, 0));
        Capture("05_horizon_west_plots", square, square + new Vector3(-100, -3, 0));
        Capture("06_horizon_north_over_guild", square, new Vector3(0, 6, 100));
        Capture("07_overview", new Vector3(0, 80, -110), Vector3.zero);
        Capture("08_high_overview", new Vector3(30, 260, -260), Vector3.zero);

        CaptureSword();
        Time.timeScale = 1;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    void CaptureSword()
    {
        var guild = Game.Guild;
        var shown = guild.Storage.Select(s => GameObject.Find(DisplayText.SwordName(s))).FirstOrDefault(go => go);
        bool generated = shown == null;
        if (generated)
        {
            shown = SwordModel.Create(SwordGenerator.Generate(7, forcedRarity: Rarity.Epic));
            shown.transform.position = new Vector3(-6, 1.6f, 6); // GuildBootstrap.Display + 1.6 m
        }
        Debug.Log($"[QA] sword shot: {(generated ? "generated (storage empty)" : "from storage")} {shown.name}, storage {guild.Storage.Count}");
        // The blade is flat along its local z: look at it face-on.
        var root = shown.transform;
        Vector3 middle = root.position + Vector3.up * 0.3f; // frames the pedestal top (1 m) up to a 1.4 m blade
        Capture("09_sword_on_display", middle - root.forward * 2.8f, middle, 50);
    }

    void Capture(string name, Vector3 from, Vector3 lookAt, float fov = 60)
    {
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = fov;
        cam.farClipPlane = 1000;
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(lookAt - from));        var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);

        var request = new RenderPipeline.StandardRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
        else { cam.targetTexture = rt; cam.Render(); }

        var image = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        image.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(Folder, name + ".png"), image.EncodeToPNG());

        var pixels = image.GetPixels32();
        if (pixels.All(p => p.Equals(pixels[0]))) problems.Add($"{name}: blank image");
        int magenta = pixels.Count(p => p.r > 230 && p.g < 30 && p.b > 230);
        if (magenta > pixels.Length / 200) problems.Add($"{name}: {magenta} magenta pixels (missing shader?)");

        Object.Destroy(image);
        rt.Release();
        Object.Destroy(rt);
        Object.Destroy(cam.gameObject);
    }
}
