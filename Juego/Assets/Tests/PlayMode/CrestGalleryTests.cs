using System;
using System.Collections;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Pictures of the crest for review, in Logs/screenshots/escudo: the sheets of figures and crests, the editor's tabs at two
// sizes, and the hall wearing it, with the entrance open, half shut and shut. Run by name; windowed, for the menus.
[Explicit]
public class CrestGalleryTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "escudo"));

    static Crest GalleryCrest() => new Crest
    {
        Shape = CrestShape.Heater, Field = CrestField.PerPale, Figure = CrestFigure.Griffin, Size = 2, FieldColor = 2, SecondColor = 15,
        FigureColor = 0, BorderColor = 0, Banner = CrestBanner.Swallowtail,
    }.Normalize();

    static void Write(Texture2D t, string name)
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllBytes(Path.Combine(Folder, name + ".png"), t.EncodeToPNG());
    }

    // A grid of pictures over a flat ground.
    static Texture2D Sheet(int columns, int cell, int count, Color ground, Func<int, Texture2D> picture)
    {
        int rows = (count + columns - 1) / columns;
        var t = new Texture2D(columns * cell, rows * cell, TextureFormat.RGB24, false);
        var pixels = new Color[t.width * t.height];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = ground;
        for (int n = 0; n < count; n++)
        {
            var p = picture(n);
            var from = p.GetPixels();
            int x0 = n % columns * cell + (cell - p.width) / 2, y0 = (rows - 1 - n / columns) * cell + (cell - p.height) / 2;
            for (int y = 0; y < p.height; y++)
                for (int x = 0; x < p.width; x++)
                {
                    var c = from[y * p.width + x];
                    int at = (y0 + y) * t.width + x0 + x;
                    pixels[at] = Color.Lerp(pixels[at], new Color(c.r, c.g, c.b), c.a);
                }
        }
        t.SetPixels(pixels);
        t.Apply();
        return t;
    }

    static Texture2D Pair(Crest c)
    {
        const int H = 380;
        Texture2D shield = CrestArt.Shield(c, 300), banner = CrestArt.Banner(c, H);
        var t = new Texture2D(300 + banner.width + 12, H, TextureFormat.RGBA32, false);
        var clear = new Color[t.width * H];
        t.SetPixels(clear);
        t.SetPixels(0, (H - 300) / 2, 300, 300, shield.GetPixels());
        t.SetPixels(312, 0, banner.width, H, banner.GetPixels());
        return t;
    }

    [Test]
    public void Sheets()
    {
        var ground = new Color(0.16f, 0.17f, 0.2f);
        int figures = Enum.GetValues(typeof(CrestFigure)).Length;
        Write(Sheet(10, 220, figures, ground, i => CrestArt.Figure((CrestFigure)i, 200)), "figuras");
        Write(Sheet(4, 520, 12, ground, i => Pair(Crest.FromSeed(100 + i))), "doce_al_azar");
        int fields = Enum.GetValues(typeof(CrestField)).Length;
        Write(Sheet(5, 520, fields, ground, i => Pair(new Crest { Field = (CrestField)i, Shape = (CrestShape)(i % 8), Banner = (CrestBanner)(i % 7), Figure = CrestFigure.Lion, Count = 1 + i % 3, Size = i % 3, FieldColor = 3, SecondColor = 2, FigureColor = 0, BorderColor = 1 }.Normalize())), "campos");
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var m = CrestArt.MaterialOf(Crest.FromSeed(987));
        Debug.Log($"[QA] escudo: atlas drawn in {watch.ElapsedMilliseconds} ms, {((Texture2D)m.mainTexture).format} {m.mainTexture.width}x{m.mainTexture.height}");
    }

    IEnumerator Screen(string name)
    {
        yield return null;
        yield return null;
        yield return new WaitForEndOfFrame();
        var t = ScreenCapture.CaptureScreenshotAsTexture();
        Write(t, name);
        UnityEngine.Object.Destroy(t);
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator Editor()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        Game.OpenCreator(fromPause: false);
        Game.ConfirmCreatorOnlyForTest("Aria");
        foreach (var (w, h) in new[] { (1920, 1080), (1280, 720) })
        {
#if UNITY_EDITOR
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)w, (uint)h, "QA");
#endif
            for (int i = 0; i < 5; i++) yield return null;
            Game.SetCrestForTest(GalleryCrest());
            yield return Screen($"{h}_fundacion");
            Game.OpenCrestEditorForTest();
            var tabs = new[] { "forma", "campo", "figura", "colores", "estandarte", "imagen" };
            for (int tab = 0; tab < tabs.Length; tab++)
            {
                Game.SelectCrestTabForTest(tab);
                yield return Screen($"{h}_creador_{tab}_{tabs[tab]}");
            }
            Game.SelectCrestTabForTest(2);
            foreach (CrestGroup g in Enum.GetValues(typeof(CrestGroup)))
            {
                Game.SelectCrestGroupForTest(g);
                yield return Screen($"{h}_figura_{(int)g + 1}_{g}");
            }
            var last = GalleryCrest();
            last.Figure = CrestFigure.Mushroom;
            Game.SetCrestForTest(last);
            Game.SelectCrestGroupForTest(null);
            yield return Screen($"{h}_figura_0_todas_abajo");
            Game.CloseCrestEditorForTest(true);
        }
        Game.ConfirmKingdomForTest();
        yield return null;
        typeof(GuildBootstrap).GetMethod("OpenBossMenu", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance).Invoke(Game, null);
        yield return Screen("720_sillon_menu");
#if UNITY_EDITOR
        UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "QA");
#endif
    }

    IEnumerator Shot(string name, Vector3 from, Vector3 at, float fov = 55f)
    {
        yield return null;
        var source = Camera.main ? Camera.main : UnityEngine.Object.FindAnyObjectByType<Camera>();
        var go = new GameObject("Camara galeria", typeof(Camera));
        var cam = go.GetComponent<Camera>();
        cam.CopyFrom(source);
        go.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
        cam.fieldOfView = fov;
        cam.enabled = false;
        var rt = new RenderTexture(1600, 900, 24) { antiAliasing = 4 };
        cam.targetTexture = rt;
        cam.Render();
        var t = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        RenderTexture.active = rt;
        t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        RenderTexture.active = null;
        Write(t, name);
        UnityEngine.Object.Destroy(t);
        UnityEngine.Object.Destroy(rt);
        UnityEngine.Object.Destroy(go);
    }

    // A picture as the figure: one of the gallery's own shots stands in for the player's file.
    [UnityTest, Timeout(600000)]
    public IEnumerator Picture()
    {
        string source = Path.Combine(Folder, "fachada.png");
        if (!File.Exists(source)) Assert.Ignore("run World first");
        CrestImages.FolderForTest = Path.Combine(Path.GetTempPath(), "gremio_galeria");
        var made = CrestImages.FromPath(source);
        Assert.IsNull(made.Error);
        var crest = GalleryCrest();
        crest.ImageFile = made.File;
        var at = GuildHall.EntranceCenter + new Vector3(0, 0, -30f);
        at.y = 0;
        int n = 0;
        foreach (var use in new[] { CrestImage.Round, CrestImage.WholeField })
        {
            var c = crest.Clone();
            c.Image = use;
            var style = FurnitureStyle.FromSeed(3, c.Normalize());
            Furniture.CrestPiece(style, 0.95f).transform.position = at + new Vector3(-1.6f + n * 2.4f, 1.6f, 0);
            Furniture.Create(FurnitureType.Banner, 4, style).transform.position = at + new Vector3(-0.5f + n * 2.4f, 0, 0);
            n++;
        }
        yield return Shot("imagen_redonda_y_campo", at + new Vector3(0.1f, 1.6f, -3.9f), at + new Vector3(0.1f, 1.4f, 0), 60f);
        if (!Application.isBatchMode)
        {
            Game.OpenCreator(fromPause: false);
            Game.ConfirmCreatorOnlyForTest("Aria");
            crest.Image = CrestImage.Round;
            Game.SetCrestForTest(crest);
            Game.OpenCrestEditorForTest();
            Game.SelectCrestTabForTest(5);
            yield return Screen("1080_creador_imagen_elegida");
        }
        CrestImages.FolderForTest = null;
    }

    static Vector3 Front(Transform piece, float y, float metres, float side = 0f) => piece.position + piece.rotation * new Vector3(side, y, -metres);

    // Twelve of the new figures where they are seen: the guild's crest on the front and on a wall's banner, repainted.
    [UnityTest, Timeout(600000)]
    public IEnumerator NewFigures()
    {
        Game.OpenCreator(fromPause: false);
        Game.ConfirmCreatorOnlyForTest("Aria");
        Game.SetCrestForTest(GalleryCrest());
        Game.ConfirmKingdomForTest();
        foreach (var n in Npcs()) n.gameObject.SetActive(false);
        yield return new WaitForSeconds(1f);
        var e = GuildHall.EntranceCenter;
        e.y = 0f;
        var worn = CrestArt.MaterialOf(Game.Guild.Crest);
        var pieces = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include).Where(r => r.sharedMaterial && r.sharedMaterial.HasProperty("_BaseMap") && r.sharedMaterial.GetTexture("_BaseMap") == worn.GetTexture("_BaseMap")).ToList(); // the picture: the hall wears its own copy
        var banner = UnityEngine.Object.FindObjectsByType<Transform>().Where(t => t.name == "Estandarte").OrderByDescending(t => t.position.z).First();
        var lamp = new GameObject("Luz", typeof(Light)).GetComponent<Light>(); // the hall is dim at the founding's hour
        lamp.transform.position = Front(banner, 2.6f, 1.6f);
        lamp.range = 6f;
        lamp.intensity = 3f;
        var looks = new (CrestFigure figure, int field, int second, int ink)[]
        {
            (CrestFigure.Kraken, 3, 15, 1), (CrestFigure.NineTails, 9, 4, 0), (CrestFigure.Oni, 4, 2, 14), (CrestFigure.Phoenix, 2, 9, 0),
            (CrestFigure.SummonCircle, 6, 15, 1), (CrestFigure.Slime, 11, 5, 1), (CrestFigure.GuildTag, 10, 4, 0), (CrestFigure.RuneStar, 15, 6, 8),
            (CrestFigure.EndlessKnot, 5, 4, 0), (CrestFigure.Medusa, 11, 15, 14), (CrestFigure.Lotus, 12, 9, 1), (CrestFigure.EasternDragon, 0, 14, 2),
        };
        for (int i = 0; i < looks.Length; i++)
        {
            var c = GalleryCrest();
            (c.Figure, c.FieldColor, c.SecondColor, c.FigureColor) = looks[i];
            var m = CrestArt.MaterialOf(c.Normalize());
            foreach (var r in pieces) r.sharedMaterial = m;
            lamp.enabled = false;
            yield return Shot($"nueva_{i:00}_fachada", e + new Vector3(0.8f, 4.6f, -2.8f), e + new Vector3(0, 5.1f, 0), 35f);
            lamp.enabled = true;
            yield return Shot($"nueva_{i:00}_estandarte", Front(banner, 2.2f, 2.2f, 0.6f), banner.position + Vector3.up * 2.8f, 50f);
        }
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator World()
    {
        Game.OpenCreator(fromPause: false);
        Game.ConfirmCreatorOnlyForTest("Aria");
        Game.SetCrestForTest(GalleryCrest());
        Game.ConfirmKingdomForTest();
        foreach (var n in Npcs()) n.gameObject.SetActive(false);
        yield return new WaitForSeconds(1f);
        var e = GuildHall.EntranceCenter;
        e.y = 0f;
        yield return Shot("fachada", e + new Vector3(0.6f, 2.6f, -8f), e + new Vector3(0, 3.4f, 0));
        yield return Shot("fachada_escudo", e + new Vector3(0.8f, 4.6f, -2.8f), e + new Vector3(0, 5.1f, 0), 35f);

        var wall = UnityEngine.Object.FindObjectsByType<Transform>().Where(t => t.name == "Estandarte").ToList();
        var pair = wall.OrderByDescending(t => t.position.z).Take(1).First();
        yield return Shot("sala", e + new Vector3(0, 1.9f, 3f), GuildHall.Counter + new Vector3(0, 2.3f, 0), 60f);
        yield return Shot("estandarte_pared", Front(pair, 2.2f, 2.2f, 0.6f), pair.position + Vector3.up * 2.8f, 50f);
        int k = 0;
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>().Where(t => t.name is "Sillón del Jefe" or "Tablón de misiones del gremio" or "Chimenea" or "Mostrador").ToList())
        {
            float tall = t.name.StartsWith("Tabl") ? 2.2f : t.name == "Chimenea" ? 2.1f : 0.9f;
            yield return Shot($"pieza_{k++}_{t.name.Split(' ')[0]}", Front(t, tall + 0.2f, t.name.StartsWith("Tabl") ? 2.6f : 2.2f, 0.4f), t.position + Vector3.up * tall, 45f);
        }
        // The office's door from Reception.
        var office = GuildHall.CurrentPlan.Rooms.First(r => r.Kind == RoomKind.BossOffice);
        var reception = GuildHall.CurrentPlan.Reception;
        var door = GuildHall.CurrentPlan.Doors.First(d => d.Connects(office.Id) && d.Connects(reception.Id));
        var dc = GuildHall.DoorCenter(door, 0f);
        var middle = new Vector3((reception.Rect.XMin + reception.Rect.XMax) * 0.5f, 0, dc.z);
        yield return Shot("oficina_puerta", Vector3.MoveTowards(new Vector3(dc.x, 0, dc.z), middle, 3.2f) + Vector3.up * 2.4f, new Vector3(dc.x, 2.9f, dc.z), 55f);

        // Every cut of cloth, standing, and the shapes of the shield.
        var row = new GameObject("Fila").transform;
        var at = e + new Vector3(0, 0, -30f);
        for (int i = 0; i < Enum.GetValues(typeof(CrestBanner)).Length; i++)
        {
            var c = Crest.FromSeed(300 + i);
            c.Banner = (CrestBanner)i;
            var b = Furniture.Create(FurnitureType.Banner, 40 + i, FurnitureStyle.FromSeed(3, c.Normalize()));
            b.transform.SetParent(row);
            b.transform.position = at + new Vector3((i - 3) * 1.25f, 0, 0);
        }
        yield return Shot("estandartes_de_pie", at + new Vector3(0, 1.7f, -5.6f), at + new Vector3(0, 1.3f, 0), 70f);
        yield return Shot("estandartes_cerca", at + new Vector3(-2.2f, 1.6f, -2.2f), at + new Vector3(-2.5f, 1.4f, 0), 60f);
        yield return Shot("estandartes_detras", at + new Vector3(-1.5f, 1.7f, 3.2f), at + new Vector3(-1f, 1.3f, 0), 60f);
        UnityEngine.Object.Destroy(row.gameObject);
        row = new GameObject("Fila").transform;
        for (int i = 0; i < Enum.GetValues(typeof(CrestShape)).Length; i++)
        {
            var c = Crest.FromSeed(500 + i);
            c.Shape = (CrestShape)i;
            var b = Furniture.CrestPiece(FurnitureStyle.FromSeed(3 + i % 2, c.Normalize()), 0.95f);
            b.transform.SetParent(row);
            b.transform.position = at + new Vector3((i % 4 - 1.5f) * 1.25f, 2.9f - i / 4 * 1.4f, 0);
        }
        yield return Shot("escudos_formas", at + new Vector3(0.7f, 2.4f, -4.2f), at + new Vector3(0, 2.2f, 0), 50f);
        UnityEngine.Object.Destroy(row.gameObject);

        // The entrance.
        PutBossAt(e + new Vector3(4f, 1.1f, 8f));
        Vector3 outside = e + new Vector3(2.4f, 2.2f, -6.5f), inside = e + new Vector3(-1.2f, 2f, 5f);
        yield return Shot("puerta_abierta_afuera", outside, e + Vector3.up * 1.5f);
        yield return Shot("puerta_abierta_adentro", inside, e + Vector3.up * 1.5f);
        Game.ToggleHallDoorForTest();
        float limit = Time.time + 6f;
        while (Game.HallDoorAngle > 115f && Time.time < limit) yield return null;
        yield return Shot("puerta_entornada_afuera", outside, e + Vector3.up * 1.5f);
        while (Game.HallDoorAngle > 50f && Time.time < limit) yield return null;
        yield return Shot("puerta_entornada_adentro", inside, e + Vector3.up * 1.5f);
        while (Game.HallDoorAngle > 0f && Time.time < limit) yield return null;
        yield return Shot("puerta_cerrada_afuera", outside, e + Vector3.up * 1.5f);
        yield return Shot("puerta_cerrada_adentro", inside, e + Vector3.up * 1.5f);
        yield return Shot("puerta_cerrada_cerca", e + new Vector3(1.9f, 1.6f, -1.9f), e + new Vector3(1.3f, 1.6f, 0));
        yield return Shot("puerta_cerrada_techo", e + new Vector3(0.6f, 1.5f, 1.6f), e + new Vector3(0, 2.8f, 0));
    }
}
