using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Pictures of the modelled building as a new guild finds it, for docs/galeria/gremio_nuevo/unity_*.jpg, and what a frame costs.
public class NewHallGalleryTests : GuildSceneFixture
{
    protected override bool FurnishedStart => false;

    static readonly (string name, Vector3 from, Vector3 to, float fov)[] Shots =
    {
        ("recepcion", new Vector3(-0.5f, 1.7f, -3f), new Vector3(-0.3f, 2.3f, 9f), 68f),
        ("recepcion_desde_atras", new Vector3(-7.6f, 1.7f, 12.6f), new Vector3(3f, 2f, 0f), 68f),
        ("techo", new Vector3(-7.8f, 1.7f, -2.4f), new Vector3(2.5f, 6.2f, 8f), 80f),
        ("techo_frente", new Vector3(-6.5f, 1.7f, 5f), new Vector3(9f, 6f, 5f), 76f),
        ("techo_lucarnas", new Vector3(3.5f, 1.7f, 11.5f), new Vector3(-2f, 8f, 0f), 80f),
        ("sala_jefe", new Vector3(9.8f, 1.7f, 0.5f), new Vector3(20f, 1.6f, 0.5f), 72f),
        ("sala_clase", new Vector3(9.8f, 1.7f, 9.5f), new Vector3(20f, 2.4f, 9.5f), 72f),
        ("sala_clase_atras", new Vector3(20.2f, 2.1f, 11f), new Vector3(10f, 1.6f, 9f), 72f),
        ("almacen", new Vector3(-0.5f, 1.7f, 14.6f), new Vector3(-0.5f, 1.5f, 19f), 80f),
        ("fuera_entrada", new Vector3(-9f, 2f, -22f), new Vector3(2f, 5f, 0f), 58f),
        ("fuera_este", new Vector3(36f, 13f, 27f), new Vector3(10f, 5f, 5f), 55f),
        ("fuera_oeste", new Vector3(-27f, 9f, 20f), new Vector3(0f, 5f, 6f), 55f),
        ("fuera_arriba", new Vector3(-10f, 24f, -20f), new Vector3(5f, 5f, 6f), 55f),
    };

    // The one counter at its three levels, and the preview with a queue that a pillar covers: unity_mostrador_*.jpg.
    [UnityTest, Explicit, Timeout(300000)]
    public IEnumerator CaptureTheCounter()
    {
        string folder = Path.Combine(Application.dataPath, "../../docs/galeria/gremio_nuevo");
        var target = new RenderTexture(1600, 900, 24) { antiAliasing = 4 };
        var camera = new GameObject("Cámara de la galería").AddComponent<Camera>();
        camera.allowHDR = true;
        camera.nearClipPlane = 0.05f;
        camera.targetTexture = target;
        camera.enabled = false;
        var picture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        int before = QualitySettings.GetQualityLevel();
        QualitySettings.SetQualityLevel(2, true);
        void Shoot(string name, Vector3 from, Vector3 to)
        {
            camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
            camera.fieldOfView = 62f;
            camera.Render();
            camera.Render();
            RenderTexture.active = target;
            picture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            picture.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(folder, $"unity_mostrador_{name}.jpg"), picture.EncodeToJPG(88));
        }
        PutBossAt(new Vector3(7f, 1.1f, -2f));
        var guild = Game.Guild;
        guild.Rank = AdventurersGuild.Core.Rank.C;
        guild.Copper = 30000;
        guild.Stock.Clear();
        guild.Stock[AdventurersGuild.Core.Guild.WoodId] = 120;
        guild.Stock[AdventurersGuild.Core.Guild.StoneId] = 20;
        Assert.IsTrue(Game.TryPlaceDecorationLikeBoss(FurnitureType.Counter, new Vector3(-0.5f, 0f, 11.7f), 0f, out _));
        for (int level = 1; level <= 3; level++)
        {
            if (level > 1) Assert.IsTrue(Game.UpgradeCounter(), $"level {level}");
            for (int i = 0; i < 5; i++) yield return null;
            Shoot($"nivel{level}", new Vector3(0.5f, 1.7f, 5.2f), new Vector3(-0.5f, 1.35f, 11.7f));
            if (level != 2) continue;
            Shoot("detras", new Vector3(3.2f, 1.7f, 13.4f), new Vector3(-1f, 0.9f, 11.2f));
        }
        Game.ShopCounterPiece.parent.gameObject.SetActive(false); // only its preview in the picture
        var ghost = Game.PreviewForPictures(FurnitureType.Counter, new Vector3(-2.2f, 0f, 11.7f), 0f);
        for (int i = 0; i < 3; i++) yield return null;
        Shoot("fila_tapada", new Vector3(1.5f, 5.2f, 4.6f), new Vector3(-2f, 0f, 10f));
        Object.Destroy(ghost);
        QualitySettings.SetQualityLevel(before, true);
        Object.Destroy(target);
    }

    [UnityTest, Explicit, Timeout(300000)]
    public IEnumerator CaptureTheNewHall()
    {
        string folder = Path.Combine(Application.dataPath, "../../docs/galeria/gremio_nuevo");
        var target = new RenderTexture(1600, 900, 24) { antiAliasing = 4 };
        var camera = new GameObject("Cámara de la galería").AddComponent<Camera>();
        camera.allowHDR = true;
        camera.nearClipPlane = 0.05f;
        camera.targetTexture = target;
        camera.enabled = false;
        var picture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        var lamp = Furniture.Create(FurnitureType.Chandelier, 1, FurnitureStyle.FromSeed(1)); // its chain must reach the roof
        lamp.transform.position = new Vector3(5f, 0f, 7f);
        int level = QualitySettings.GetQualityLevel();
        for (int quality = 2; quality >= 0; quality--)
        {
            QualitySettings.SetQualityLevel(quality, true);
            for (int i = 0; i < 10; i++) yield return null;
            foreach (var (name, from, to, fov) in Shots)
            {
                if (quality < 2 && name is not ("recepcion" or "sala_clase")) continue;
                camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
                camera.fieldOfView = fov;
                camera.Render();
                camera.Render();
                RenderTexture.active = target;
                picture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                picture.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(folder, $"unity_{name}_{QualitySettings.names[quality].ToLowerInvariant()}.jpg"), picture.EncodeToJPG(88));
            }
            var watch = System.Diagnostics.Stopwatch.StartNew();
            const int Frames = 30;
            for (int i = 0; i < Frames; i++)
            {
                camera.Render();
                RenderTexture.active = target;
                picture.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); // waits for the graphics card
                RenderTexture.active = null;
            }
            Debug.Log($"[QA] new hall {QualitySettings.names[quality]}: {watch.Elapsed.TotalMilliseconds / Frames:F2} ms a frame, {target.width}x{target.height}");
        }
        QualitySettings.SetQualityLevel(level, true);
        Object.Destroy(lamp);
        Object.Destroy(target);
    }
}
