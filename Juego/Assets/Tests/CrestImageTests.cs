using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;

// The crest's pictures without touching the network or the player's folder: the downloads are answered here.
public class CrestImageTests
{
    string folder;
    Func<string, CancellationToken, Task<byte[]>> real;

    [SetUp]
    public void Isolate()
    {
        folder = Path.Combine(Path.GetTempPath(), "gremio_escudo_" + Guid.NewGuid().ToString("N"));
        CrestImages.FolderForTest = folder;
        real = CrestImages.Fetch;
    }

    [TearDown]
    public void Restore()
    {
        CrestImages.FolderForTest = null;
        CrestImages.Fetch = real;
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
    }

    static byte[] Png(int w, int h)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var pixels = new Color32[w * h];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32((byte)(i % w * 255 / w), 80, 160, 255);
        t.SetPixels32(pixels);
        byte[] png = t.EncodeToPNG();
        UnityEngine.Object.DestroyImmediate(t);
        return png;
    }

    static CrestImages.Result Wait(CrestImages.Pending pending)
    {
        var until = DateTime.UtcNow.AddSeconds(5);
        while (!pending.Done && DateTime.UtcNow < until) Thread.Sleep(5);
        Assert.IsTrue(pending.Done, "the answer came");
        return pending.Finish();
    }

    static void Answer(params (string start, byte[] body)[] pages) => CrestImages.Fetch = (url, _) =>
    {
        foreach (var (start, body) in pages)
            if (url.StartsWith(start, StringComparison.Ordinal)) return Task.FromResult(body);
        throw new InvalidOperationException("unexpected address " + url);
    };

    static byte[] Utf8(string s) => Encoding.UTF8.GetBytes(s);

    [Test]
    public void TwitchPhotoIsKeptSquareAndSmall()
    {
        Answer(("https://decapi.me/twitch/avatar/canal_uno", Utf8("https://static-cdn.jtvnw.net/jtv_user_pictures/x-300x300.png\n")),
            ("https://static-cdn.jtvnw.net/", Png(900, 700)));
        var result = Wait(CrestImages.FromChannel(false, "Canal_Uno"));
        Assert.IsNull(result.Error);
        Assert.IsTrue(CrestRules.IsImageName(result.File), result.File);
        Assert.IsTrue(CrestImages.TryPixels(result.File, out var pixels, out int w, out int h));
        Assert.AreEqual((CrestImages.Side, CrestImages.Side, w * h), (w, h, pixels.Length));
        Assert.AreEqual(1, Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Length, "one picture and nothing left over");
        Assert.AreEqual(result.File, Wait(CrestImages.FromChannel(false, "canal_uno")).File, "the same picture keeps its name");
    }

    [Test]
    public void KickPhotoComesFromItsChannelAnswer()
    {
        Answer(("https://kick.com/api/v2/channels/canal-uno", Utf8("{\"user\":{\"profile_pic\":\"https:\\/\\/files.kick.com\\/a.png\"}}")),
            ("https://files.kick.com/", Png(64, 64)));
        Assert.IsNull(Wait(CrestImages.FromChannel(true, "canal_uno")).Error);
    }

    [TestCase(true, "12345")]
    [TestCase(true, "")]
    [TestCase(false, "no vale")]
    public void BadChannelsNeverReachTheNetwork(bool kick, string channel)
    {
        bool asked = false;
        CrestImages.Fetch = (_, __) => { asked = true; return Task.FromResult(new byte[0]); };
        Assert.IsNotEmpty(Wait(CrestImages.FromChannel(kick, channel)).Error);
        Assert.IsFalse(asked);
    }

    [TestCase("http://static-cdn.jtvnw.net/a.png")]
    [TestCase("https://static-cdn.jtvnw.net.evil.example/a.png")]
    [TestCase("https://evil.example/static-cdn.jtvnw.net")]
    [TestCase("https://static-cdn.jtvnw.net:8443/a.png")]
    [TestCase("file:///c:/a.png")]
    [TestCase("User not found: nadie")]
    public void OnlyTheExpectedHostsAreAsked(string answered)
    {
        Answer(("https://decapi.me/", Utf8(answered)));
        Assert.IsNotEmpty(Wait(CrestImages.FromChannel(false, "nadie")).Error);
    }

    [Test]
    public void NoNetworkAndRubbishEndInAMessage()
    {
        CrestImages.Fetch = (_, __) => throw new System.Net.Http.HttpRequestException("offline");
        Assert.IsNotEmpty(Wait(CrestImages.FromChannel(false, "canal")).Error);
        Answer(("https://decapi.me/", Utf8("https://static-cdn.jtvnw.net/a.png")), ("https://static-cdn.jtvnw.net/", Utf8("<html>not a picture at all, sorry</html>")));
        Assert.IsNotEmpty(Wait(CrestImages.FromChannel(false, "canal")).Error);
        Assert.IsNotEmpty(CrestImages.FromPath("\"c:\\no\\existe.png\"").Error);
        Assert.IsNotEmpty(CrestImages.FromPath("<>|?*").Error);
        Assert.IsNotEmpty(CrestImages.FromPath(null).Error);
        Assert.IsFalse(Directory.Exists(folder));
    }

    [Test]
    public void AHugePictureIsRefusedByItsHeader()
    {
        var png = Png(8, 8);
        (png[16], png[17], png[18], png[19]) = (0, 1, 0x86, 0xA0); // 100000 wide
        Assert.IsTrue(CrestImages.TryReadSize(png, out int w, out _));
        Assert.AreEqual(100000, w);
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "grande.png");
        File.WriteAllBytes(path, png);
        StringAssert.Contains("4096", CrestImages.FromPath(path).Error);
    }

    [Test]
    public void AFileDroppedInTheFolderIsListedAndUsed()
    {
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(Path.Combine(folder, "mio.png"), Png(40, 90));
        File.WriteAllText(Path.Combine(folder, "nota.txt"), "no");
        var listed = CrestImages.Dropped();
        Assert.AreEqual(1, listed.Count);
        var result = CrestImages.FromPath("\"" + listed[0] + "\"");
        Assert.IsTrue(CrestImages.TryPixels(result.File, out _, out int w, out int h));
        Assert.AreEqual((40, 40), (w, h), "cut to its middle square, never blown up");
        Assert.AreEqual(1, CrestImages.Dropped().Count, "what the game keeps is not listed");
    }

    [Test]
    public void EveryFigureIsDrawnWholeAndNamed()
    {
        const int Size = 64;
        var names = new HashSet<string>();
        foreach (CrestFigure f in Enum.GetValues(typeof(CrestFigure)))
        {
            var pixels = CrestArt.Figure(f, Size).GetPixels32();
            int ink = 0, x0 = Size, x1 = 0, y0 = Size, y1 = 0;
            for (int i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].a < 128) continue;
                int x = i % Size, y = i / Size;
                ink++;
                x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y);
            }
            Assert.That(ink / (float)pixels.Length, Is.InRange(0.08f, 0.65f), $"{f}: empty or a blot");
            Assert.IsTrue(x0 >= 2 && y0 >= 2 && x1 < Size - 2 && y1 < Size - 2, $"{f}: cut by its cell");
            Assert.Greater(Mathf.Max(x1 - x0, y1 - y0) + 1, Size * 3 / 4, $"{f}: too small");
            Assert.That(x0 + x1, Is.InRange(Size - 4, Size + 2), $"{f}: off centre");
            Assert.That(y0 + y1, Is.InRange(Size - 4, Size + 2), $"{f}: off centre");
            Assert.IsTrue(!string.IsNullOrWhiteSpace(DisplayText.Of(f)) && names.Add(DisplayText.Of(f)), $"{f}: its own name");
            Assert.IsFalse(string.IsNullOrWhiteSpace(DisplayText.Of(CrestRules.GroupOf(f))), $"{f}: its group's name");
        }
    }

    [Test]
    public void AMissingPictureFallsBackToTheDrawnFigure()
    {
        var drawn = Crest.FromSeed(3);
        var pictured = drawn.Clone();
        pictured.Image = CrestImage.Round;
        pictured.ImageFile = "img_gone.png";
        Assert.IsTrue(pictured.Normalize().HasImage);
        Assert.IsFalse(CrestImages.Exists(pictured.ImageFile));
        CollectionAssert.AreEqual(CrestArt.Shield(drawn, 64).GetPixels32(), CrestArt.Shield(pictured, 64).GetPixels32());
    }

    [Test]
    public void ACrestIsOneMaterialAndOnlyTheGuildsFurnitureWearsIt()
    {
        var a = Crest.FromSeed(1);
        Assert.AreSame(CrestArt.MaterialOf(a), CrestArt.MaterialOf(a.Clone()));
        Assert.AreNotSame(CrestArt.MaterialOf(a), CrestArt.MaterialOf(Crest.FromSeed(2)));
        var plain = FurnitureStyle.FromSeed(9);
        var ours = FurnitureStyle.FromSeed(9, a);
        Assert.AreNotSame(plain, ours);
        Assert.IsNull(FurnitureStyle.FromSeed(9).Crest, "nobody else's furniture takes the crest");
        Assert.AreEqual(CrestArt.ColorOf(a.FieldColor), ours.ClothColor);
        Assert.AreSame(plain.Wood.Material, ours.Wood.Material);
        foreach (bool mounted in new[] { false, true })
        {
            var banner = Furniture.Create(FurnitureType.Banner, 5, ours, mounted);
            var old = Furniture.Create(FurnitureType.Banner, 5, plain, mounted);
            try
            {
                var renderers = banner.GetComponentsInChildren<Renderer>();
                Assert.LessOrEqual(renderers.Length, old.GetComponentsInChildren<Renderer>().Length, "a banner with the crest takes no more draw calls");
                Assert.AreEqual(1, Array.FindAll(renderers, r => r.sharedMaterial == CrestArt.MaterialOf(a)).Length);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(banner);
                UnityEngine.Object.DestroyImmediate(old);
            }
        }
    }
}
