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

// The head camera in the guild and the town: looking down shows the body, walking and turning past the head's limit work, and V
// (the camera behind the body) and back leave no error. Sheet in docs/galeria/camara.
public class FirstPersonBodyGuildTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "camara"));
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    const int W = 640, H = 400;

    [UnityTest, Timeout(300000)]
    public IEnumerator TheBossSeesTheirBodyInTheGuild()
    {
        var look = new CharacterLook { Name = "Prueba", Female = true, Values = new Dictionary<string, int> { { "chest", 100 }, { "height", 50 } } };
        Game.Guild.PlayerLook = look;
        typeof(GuildBootstrap).GetMethod("SpawnPlayerBody", Any).Invoke(Game, null);
        yield return null;
        var body = Boss.GetComponentInChildren<FirstPersonBody>();
        Assert.IsNotNull(body, "the head camera is on the Boss's body");
        Assert.IsTrue(body.Active);
        var camera = Boss.GetComponentInChildren<Camera>();
        var tiles = new List<Texture2D>();
        float startYaw = Boss.transform.eulerAngles.y;

        tiles.Add(Tile(camera, "recto"));
        yield return Look(new Vector2(0, -450));
        tiles.Add(Tile(camera, "abajo 45"));
        yield return Look(new Vector2(0, -350));
        tiles.Add(Tile(camera, "abajo 80"));
        yield return Look(new Vector2(0, 800));
        yield return Look(new Vector2(-400, 0));          // 40 degrees left: the head only
        float bodyAfterSmall = body.BodyYawDegrees;
        Assert.AreEqual(startYaw, bodyAfterSmall, 0.5f, "the body stays while the head turns within its limit");
        tiles.Add(Tile(camera, "izquierda 40"));
        yield return Look(new Vector2(-1500, 0));         // well past the limit: the body follows
        float turned = Mathf.Abs(Mathf.DeltaAngle(startYaw, Boss.transform.eulerAngles.y));
        Assert.Greater(turned, HeadLookTuning.HeadYawMax + 10f, "the test turned the view well past the limit");
        Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(startYaw, body.BodyYawDegrees)), 5f, "the body followed the head");
        Assert.AreEqual(HeadLookTuning.HeadYawMax, Mathf.Abs(Mathf.DeltaAngle(body.BodyYawDegrees, Boss.transform.eulerAngles.y)), 0.5f, "the head sits at its limit");
        tiles.Add(Tile(camera, "izquierda 100"));

        KeyDown(Key.W);                                   // walking: the body turns to the look
        for (int i = 0; i < 60; i++) yield return null;
        KeysUp();
        Assert.AreEqual(0f, Mathf.DeltaAngle(body.BodyYawDegrees, Boss.transform.eulerAngles.y), 2f, "walking squares the body to the look");
        tiles.Add(Tile(camera, "andando"));

        yield return Press(Key.V);
        Assert.IsFalse(body.Active, "V: the camera behind the body, the head back");
        yield return Press(Key.V);
        Assert.IsTrue(body.Active);

        int rows = 2;
        var sheet = new Texture2D(W * 4, H * rows, TextureFormat.RGBA32, false);
        for (int i = 0; i < tiles.Count; i++)
        {
            sheet.SetPixels(i % 4 * W, (rows - 1 - i / 4) * H, W, H, tiles[i].GetPixels());
            Object.Destroy(tiles[i]);
        }
        sheet.Apply();
        Directory.CreateDirectory(Folder);
        File.WriteAllBytes(Path.Combine(Folder, "gremio_mujer_busto_grande.jpg"), sheet.EncodeToJPG(88));
        Object.Destroy(sheet);
    }

    static Texture2D Tile(Camera view, string what)
    {
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = view.fieldOfView;
        cam.nearClipPlane = view.nearClipPlane;
        cam.farClipPlane = 300;
        cam.transform.SetPositionAndRotation(view.transform.position, view.transform.rotation);
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        var request = new RenderPipeline.StandardRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
        else { cam.targetTexture = rt; cam.Render(); }
        var image = new Texture2D(W, H, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        image.Apply();
        RenderTexture.active = null;
        var pixels = image.GetPixels32();
        Assert.IsFalse(pixels.All(p => p.Equals(pixels[0])), $"{what}: blank image");
        Assert.Less(pixels.Count(p => p.r > 230 && p.g < 30 && p.b > 230), pixels.Length / 200, $"{what}: magenta pixels");
        rt.Release();
        Object.Destroy(rt);
        Object.Destroy(cam.gameObject);
        return image;
    }
}
