using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// The square photographed at Bajo and at Alto with the player's graphics path, for docs/galeria/estilo/graficos_*.jpg.
public partial class DemoShotGalleryTests
{
    static readonly string StyleFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "estilo"));

    static readonly string[] PresetIntKeys =
    {
        GameSettings.GraphicsLevelKey, GameSettings.SunShadowKey, GameSettings.SoftShadowsKey, GameSettings.PointLightShadowsKey,
        GameSettings.SsaoKey, GameSettings.BloomKey, GameSettings.VignetteColorKey, GameSettings.MsaaKey, GameSettings.ArmourClothKey,
        GameSettings.HairShineKey, GameSettings.SkinKey, GameSettings.AnisotropicKey, GameSettings.TextureQualityKey, GameSettings.ScreenAaKey, GameSettings.VegetationKey,
    };
    static readonly string[] PresetFloatKeys =
    {
        GameSettings.ShadowDistanceKey, GameSettings.FigureDistanceKey, GameSettings.HairDistanceKey,
    };

    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureLowVersusHigh()
    {
        // the editor's own graphics choice is put back afterwards
        var ints = new int?[PresetIntKeys.Length];
        var floats = new float?[PresetFloatKeys.Length];
        for (int i = 0; i < ints.Length; i++) ints[i] = PlayerPrefs.HasKey(PresetIntKeys[i]) ? PlayerPrefs.GetInt(PresetIntKeys[i]) : (int?)null;
        for (int i = 0; i < floats.Length; i++) floats[i] = PlayerPrefs.HasKey(PresetFloatKeys[i]) ? PlayerPrefs.GetFloat(PresetFloatKeys[i]) : (float?)null;
        try
        {
            yield return BootTown();
            PlaceCamera(SquareFrom, SquareAt, SquareFov);
            StageTheSquare();
            yield return SettleCloth();
            yield return new WaitForSeconds(CrowdSeconds);
            Directory.CreateDirectory(StyleFolder);
            foreach (var (level, name) in new[] { (GraphicsLevel.Low, "graficos_bajo"), (GraphicsLevel.High, "graficos_alto") })
            {
                // batch mode always counts as a test, so the plain testRunner switch is not enough here
                GameSettings.PlayerGraphicsForTest = true;
                try { GameSettings.ApplyPreset(level); GraphicsApplier.SetGuildCamera(shotCam); }
                finally { GameSettings.PlayerGraphicsForTest = false; }
                // the shot renders into a texture, whose own MSAA would override the level's
                target.Release();
                target.antiAliasing = GameSettings.MsaaSamples;
                target.Create();
                for (int f = 0; f < 10; f++) yield return null; // TAA history, SSAO and shadows settle
                Save(name, StyleFolder);
            }
        }
        finally
        {
            for (int i = 0; i < ints.Length; i++)
                if (ints[i].HasValue) PlayerPrefs.SetInt(PresetIntKeys[i], ints[i].Value); else PlayerPrefs.DeleteKey(PresetIntKeys[i]);
            for (int i = 0; i < floats.Length; i++)
                if (floats[i].HasValue) PlayerPrefs.SetFloat(PresetFloatKeys[i], floats[i].Value); else PlayerPrefs.DeleteKey(PresetFloatKeys[i]);
            PlayerPrefs.Save();
        }
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }
}
