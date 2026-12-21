using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AdventurersGuild.Core.Tests
{
    public class GraphicsSettingsTests
    {
        [Test]
        public void SuggestGraphicsLevel_ChoosesLevelFromGraphicsMemory()
        {
            Assert.AreEqual(GraphicsLevel.Low, GameSettings.SuggestGraphicsLevel(0));
            Assert.AreEqual(GraphicsLevel.Low, GameSettings.SuggestGraphicsLevel(1024));
            Assert.AreEqual(GraphicsLevel.Low, GameSettings.SuggestGraphicsLevel(2048));
            Assert.AreEqual(GraphicsLevel.Low, GameSettings.SuggestGraphicsLevel(GameSettings.MediumVramMinMb - 1));

            Assert.AreEqual(GraphicsLevel.Medium, GameSettings.SuggestGraphicsLevel(GameSettings.MediumVramMinMb));
            Assert.AreEqual(GraphicsLevel.Medium, GameSettings.SuggestGraphicsLevel(4096));
            Assert.AreEqual(GraphicsLevel.Medium, GameSettings.SuggestGraphicsLevel(GameSettings.HighVramMinMb - 1));

            Assert.AreEqual(GraphicsLevel.High, GameSettings.SuggestGraphicsLevel(GameSettings.HighVramMinMb));
            Assert.AreEqual(GraphicsLevel.High, GameSettings.SuggestGraphicsLevel(8192));
            Assert.AreEqual(GraphicsLevel.High, GameSettings.SuggestGraphicsLevel(16384));
        }

        [Test]
        public void Presets_MatchApprovedValuesAndDifferAcrossLevels()
        {
            var low = GameSettings.GetPreset(GraphicsLevel.Low);
            var medium = GameSettings.GetPreset(GraphicsLevel.Medium);
            var high = GameSettings.GetPreset(GraphicsLevel.High);

            Assert.AreNotEqual(low, medium);
            Assert.AreNotEqual(medium, high);
            Assert.AreNotEqual(low, high);

            // Low preset
            Assert.AreEqual(SunShadowQuality.Low, low.SunShadow);
            Assert.AreEqual(1024, GameSettings.SunShadowResolutionFor(low.SunShadow));
            Assert.AreEqual(25f, low.ShadowDistance);
            Assert.AreEqual(PointLightShadowMode.Off, low.PointLightShadows);
            Assert.AreEqual(SsaoQuality.Off, low.Ssao);
            Assert.IsFalse(low.Bloom);
            Assert.IsFalse(low.VignetteAndColorGrading);
            Assert.AreEqual(GameSettings.MsaaOff, low.MsaaSamples);
            Assert.AreEqual(8f, low.HairPhysicsDistance);
            Assert.IsFalse(low.ArmourCloth);
            Assert.IsFalse(low.HairShine);
            Assert.AreEqual(SkinQuality.Simple, low.Skin);
            Assert.AreEqual(40f, low.FigureDistance);
            Assert.AreEqual(GameSettings.Aniso4x, low.Anisotropic);
            Assert.AreEqual(TextureQuality.Medium, low.Textures);
            Assert.AreEqual(ScreenAntialiasing.Fxaa, low.ScreenAa);
            Assert.AreEqual(VegetationQuality.Low, low.Vegetation);

            // Medium preset
            Assert.AreEqual(SunShadowQuality.Medium, medium.SunShadow);
            Assert.AreEqual(2048, GameSettings.SunShadowResolutionFor(medium.SunShadow));
            Assert.AreEqual(40f, medium.ShadowDistance);
            Assert.AreEqual(PointLightShadowMode.Nearest4, medium.PointLightShadows);
            Assert.AreEqual(SsaoQuality.Low, medium.Ssao);
            Assert.IsTrue(medium.Bloom);
            Assert.IsFalse(medium.VignetteAndColorGrading);
            Assert.AreEqual(GameSettings.Msaa2x, medium.MsaaSamples);
            Assert.IsTrue(medium.ArmourCloth);
            Assert.IsTrue(medium.HairShine);
            Assert.AreEqual(SkinQuality.Smooth, medium.Skin);
            Assert.AreEqual(80f, medium.FigureDistance);
            Assert.AreEqual(GameSettings.Aniso8x, medium.Anisotropic);
            Assert.AreEqual(TextureQuality.High, medium.Textures);
            Assert.AreEqual(ScreenAntialiasing.None, medium.ScreenAa);
            Assert.AreEqual(VegetationQuality.Medium, medium.Vegetation);

            // High preset
            Assert.AreEqual(SunShadowQuality.High, high.SunShadow);
            Assert.AreEqual(4096, GameSettings.SunShadowResolutionFor(high.SunShadow));
            Assert.AreEqual(80f, high.ShadowDistance);
            Assert.AreEqual(PointLightShadowMode.AllNear, high.PointLightShadows);
            Assert.AreEqual(4096, GameSettings.AdditionalShadowAtlasFor(high.PointLightShadows));
            Assert.AreEqual(SsaoQuality.High, high.Ssao);
            Assert.IsTrue(high.Bloom);
            Assert.IsTrue(high.VignetteAndColorGrading);
            Assert.AreEqual(GameSettings.Msaa4x, high.MsaaSamples);
            Assert.IsTrue(high.ArmourCloth);
            Assert.IsTrue(high.HairShine);
            Assert.AreEqual(SkinQuality.Detailed, high.Skin);
            Assert.AreEqual(120f, high.FigureDistance);
            Assert.AreEqual(GameSettings.Aniso16x, high.Anisotropic);
            Assert.AreEqual(TextureQuality.High, high.Textures);
            Assert.AreEqual(ScreenAntialiasing.None, high.ScreenAa);
            Assert.AreEqual(VegetationQuality.High, high.Vegetation);
        }

        [Test]
        public void MatchPreset_ReturnsCustomWhenAnyOptionDiffersFromPresets()
        {
            Assert.AreEqual(GraphicsLevel.Low, GameSettings.MatchPreset(GameSettings.LowPreset));
            Assert.AreEqual(GraphicsLevel.Medium, GameSettings.MatchPreset(GameSettings.MediumPreset));
            Assert.AreEqual(GraphicsLevel.High, GameSettings.MatchPreset(GameSettings.HighPreset));

            var tweaked = new GraphicsPreset(
                GameSettings.HighPreset.SunShadow,
                GameSettings.HighPreset.ShadowDistance,
                GameSettings.HighPreset.SoftShadows,
                GameSettings.HighPreset.PointLightShadows,
                GameSettings.HighPreset.Ssao,
                bloom: false,
                GameSettings.HighPreset.VignetteAndColorGrading,
                GameSettings.HighPreset.MsaaSamples,
                GameSettings.HighPreset.FigureDistance,
                GameSettings.HighPreset.HairPhysicsDistance,
                GameSettings.HighPreset.ArmourCloth,
                GameSettings.HighPreset.HairShine,
                GameSettings.HighPreset.Skin,
                GameSettings.HighPreset.Anisotropic,
                GameSettings.HighPreset.Textures,
                GameSettings.HighPreset.ScreenAa,
                GameSettings.HighPreset.Vegetation);

            Assert.AreEqual(GraphicsLevel.Custom, GameSettings.MatchPreset(tweaked));
        }

        [Test]
        public void UniqueResolutions_DeduplicatesAndSortsHighestFirst()
        {
            var raw = new[]
            {
                new Resolution { width = 1280, height = 720 },
                new Resolution { width = 1920, height = 1080 },
                new Resolution { width = 1920, height = 1080 },
                new Resolution { width = 2560, height = 1440 },
                new Resolution { width = 1280, height = 720 },
            };

            var unique = GameSettings.UniqueResolutions(raw);

            Assert.AreEqual(3, unique.Count);
            Assert.AreEqual(new ScreenResolutionOption(2560, 1440), unique[0]);
            Assert.AreEqual(new ScreenResolutionOption(1920, 1080), unique[1]);
            Assert.AreEqual(new ScreenResolutionOption(1280, 720), unique[2]);
        }

        [Test]
        public void QualityLevels_WhenPresent_HaveExpectedNamesAndAdditionalLightShadows()
        {
            string[] names = QualitySettings.names;
            int lowIndex = GraphicsApplier.FindQualityLevelIndex(names, GameSettings.QualityLevelNameLow);
            int mediumIndex = GraphicsApplier.FindQualityLevelIndex(names, GameSettings.QualityLevelNameMedium);
            int highIndex = GraphicsApplier.FindQualityLevelIndex(names, GameSettings.QualityLevelNameHigh);

            if (lowIndex < 0 && mediumIndex < 0 && highIndex < 0)
            {
                Assert.Ignore("Quality levels Bajo/Medio/Alto have not been created yet (run Gremio/Crear niveles de gráficos).");
                return;
            }

            CollectionAssert.AreEqual(
                new[]
                {
                    GameSettings.QualityLevelNameLow,
                    GameSettings.QualityLevelNameMedium,
                    GameSettings.QualityLevelNameHigh,
                },
                names);

            RenderPipelineAsset lowPipeline = QualitySettings.GetRenderPipelineAssetAt(lowIndex);
            RenderPipelineAsset highPipeline = QualitySettings.GetRenderPipelineAssetAt(highIndex);
            Assert.IsNotNull(lowPipeline, "Bajo quality level must reference a render pipeline asset.");
            Assert.IsNotNull(highPipeline, "Alto quality level must reference a render pipeline asset.");

            var lowSo = new SerializedObject(lowPipeline);
            SerializedProperty lowAdditionalShadows = lowSo.FindProperty("m_AdditionalLightShadowsSupported");
            Assert.IsNotNull(lowAdditionalShadows, "Bajo RP asset must expose m_AdditionalLightShadowsSupported.");
            Assert.IsFalse(lowAdditionalShadows.boolValue, "Bajo must have additional-light shadows disabled.");

            var highSo = new SerializedObject(highPipeline);
            SerializedProperty highAdditionalShadows = highSo.FindProperty("m_AdditionalLightShadowsSupported");
            Assert.IsNotNull(highAdditionalShadows, "Alto RP asset must expose m_AdditionalLightShadowsSupported.");
            Assert.IsTrue(highAdditionalShadows.boolValue, "Alto must have additional-light shadows enabled.");
        }

        [Test]
        public void BodyPhysics_MissingKeyDefaultsToAnime_AndRoundTripsAllLevels()
        {
            bool hadKey = PlayerPrefs.HasKey(GameSettings.BodyPhysicsKey);
            int previousValue = hadKey ? PlayerPrefs.GetInt(GameSettings.BodyPhysicsKey) : 0;
            BodyJiggle.Level previousSetting = BodyJiggle.Setting;
            try
            {
                PlayerPrefs.DeleteKey(GameSettings.BodyPhysicsKey);
                Assert.AreEqual(BodyJiggle.Level.Anime, GameSettings.BodyPhysics);
                GraphicsApplier.ApplyBodyPhysics();
                Assert.AreEqual(BodyJiggle.Level.Anime, BodyJiggle.Setting);

                foreach (var level in new[] { BodyJiggle.Level.Off, BodyJiggle.Level.Subtle, BodyJiggle.Level.Anime })
                {
                    GameSettings.BodyPhysics = level;
                    Assert.AreEqual(level, GameSettings.BodyPhysics);
                    Assert.AreEqual((int)level, PlayerPrefs.GetInt(GameSettings.BodyPhysicsKey));
                    GraphicsApplier.ApplyBodyPhysics();
                    Assert.AreEqual(level, BodyJiggle.Setting);
                }
            }
            finally
            {
                if (hadKey) PlayerPrefs.SetInt(GameSettings.BodyPhysicsKey, previousValue);
                else PlayerPrefs.DeleteKey(GameSettings.BodyPhysicsKey);
                PlayerPrefs.Save();
                BodyJiggle.Setting = previousSetting;
            }
        }

        [Test]
        public void WindowsBuild_UsesExplicitGraphicsApisStartingWithDirect3D11()
        {
            Assert.IsFalse(PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64));
            GraphicsDeviceType[] apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64);
            Assert.IsNotEmpty(apis);
            Assert.AreEqual(GraphicsDeviceType.Direct3D11, apis[0]);
        }

        [Test]
        public void NeedsScreenResolutionChange_OnlyWhenSizeOrDisplayModeDiffers()
        {
            Assert.IsFalse(GameSettings.NeedsScreenResolutionChange(
                1920, 1080, FullScreenMode.FullScreenWindow,
                1920, 1080, FullScreenMode.FullScreenWindow));
            Assert.IsFalse(GameSettings.NeedsScreenResolutionChange(
                0, 1080, FullScreenMode.Windowed,
                1920, 1080, FullScreenMode.FullScreenWindow));
            Assert.IsTrue(GameSettings.NeedsScreenResolutionChange(
                1280, 720, FullScreenMode.FullScreenWindow,
                1920, 1080, FullScreenMode.FullScreenWindow));
            Assert.IsTrue(GameSettings.NeedsScreenResolutionChange(
                1920, 1080, FullScreenMode.Windowed,
                1920, 1080, FullScreenMode.FullScreenWindow));
        }

        [Test]
        public void ResolveTargetFrameRate_CapsMenusAndAvoidsUncappedSpin()
        {
            // Menus stay capped even when VSync is off and FpsLimit is uncapped (0) or above MenuFpsCap.
            Assert.AreEqual(GameSettings.MenuFpsCap, GameSettings.ResolveTargetFrameRate(vsync: false, fpsLimit: 0, inMenu: true, monitorHz: 60f));
            Assert.AreEqual(GameSettings.MenuFpsCap, GameSettings.ResolveTargetFrameRate(vsync: false, fpsLimit: 144, inMenu: true, monitorHz: 144f));
            Assert.AreEqual(30, GameSettings.ResolveTargetFrameRate(vsync: false, fpsLimit: 30, inMenu: true, monitorHz: 60f));

            // Gameplay honors explicit caps and bounds "uncapped" (0) instead of returning -1.
            Assert.AreEqual(60, GameSettings.ResolveTargetFrameRate(vsync: false, fpsLimit: 60, inMenu: false, monitorHz: 60f));
            Assert.AreEqual(144, GameSettings.ResolveTargetFrameRate(vsync: false, fpsLimit: 144, inMenu: false, monitorHz: 144f));
            int uncapped = GameSettings.ResolveTargetFrameRate(vsync: false, fpsLimit: 0, inMenu: false, monitorHz: 60f);
            Assert.GreaterOrEqual(uncapped, GameSettings.UncappedFpsCeiling);
            Assert.AreNotEqual(-1, uncapped);
            Assert.AreEqual(260, GameSettings.ResolveTargetFrameRate(vsync: false, fpsLimit: 0, inMenu: false, monitorHz: 260f));
        }

        [Test]
        public void ChooseUpscaler_AndStpFailureWatchdog_PreventBlackScreenAtSubOneRenderScale()
        {
            Assert.AreEqual(ResolvedUpscaler.Auto, GraphicsApplier.ChooseUpscaler(1.0f, stpReady: true, fsrSupported: true));
            Assert.AreEqual(ResolvedUpscaler.Stp, GraphicsApplier.ChooseUpscaler(0.9f, stpReady: true, fsrSupported: true));
            Assert.AreEqual(ResolvedUpscaler.Fsr, GraphicsApplier.ChooseUpscaler(0.9f, stpReady: false, fsrSupported: true));
            Assert.AreEqual(ResolvedUpscaler.Linear, GraphicsApplier.ChooseUpscaler(0.9f, stpReady: false, fsrSupported: false));

            Assert.IsTrue(GraphicsApplier.HasBundledStpComputeShaders(),
                "Unity 6 editor/build must expose STP.RuntimeResources compute shaders (setupCS, preTaaCS, taaCS).");

            var stpInclude = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/StpInclude_RPAsset.asset");
            if (stpInclude != null)
            {
                string[] labels = AssetDatabase.GetLabels(stpInclude);
                CollectionAssert.Contains(labels, "GremioStpInclude");
            }

            bool hadKey = PlayerPrefs.HasKey(GameSettings.RenderScaleKey);
            float prevScale = hadKey ? PlayerPrefs.GetFloat(GameSettings.RenderScaleKey) : GameSettings.DefaultRenderScale;
            try
            {
                GraphicsApplier.ResetStpFailureStateForTest();
                PlayerPrefs.SetFloat(GameSettings.RenderScaleKey, 0.9f);

                // First STP.Execute exception disables STP for the session while keeping 0.9 scale on spatial fallback.
                bool handledFirst = GraphicsApplier.HandleRenderScaleFailureLog(
                    "Render Graph Execution error",
                    "NullReferenceException\n  at UnityEngine.Rendering.STP.Execute (UnityEngine.Rendering.RenderGraphModule.RenderGraph renderGraph, UnityEngine.Rendering.STP+Config& config)",
                    LogType.Exception);
                Assert.IsTrue(handledFirst);
                Assert.IsFalse(GraphicsApplier.IsStpRuntimeReady());
                Assert.AreEqual(0.9f, GameSettings.RenderScale, 0.001f);

                // A second RenderGraph execution failure restores RenderScale to 1.0 in PlayerPrefs so restarts never black-screen.
                bool handledSecond = GraphicsApplier.HandleRenderScaleFailureLog(
                    "Render Graph Execution error",
                    "InvalidOperationException in RenderGraph",
                    LogType.Error);
                Assert.IsTrue(handledSecond);
                Assert.AreEqual(GameSettings.DefaultRenderScale, GameSettings.RenderScale, 0.001f);
            }
            finally
            {
                GraphicsApplier.ResetStpFailureStateForTest();
                if (hadKey) PlayerPrefs.SetFloat(GameSettings.RenderScaleKey, prevScale);
                else PlayerPrefs.DeleteKey(GameSettings.RenderScaleKey);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void CoinIcons_ReplacesGoldSilverCopperSuffixesWithoutFalsePositives()
        {
            Assert.IsNotNull(CoinIcons.Gold);
            Assert.IsNotNull(CoinIcons.Silver);
            Assert.IsNotNull(CoinIcons.Copper);

            Assert.IsTrue(CoinIcons.TryParse($"Caja: {Currency.Format(10203)}", out var parsed));
            Assert.AreEqual(3, parsed.Spans.Length);
            Assert.AreEqual(CoinIcons.CoinKind.Gold, parsed.Spans[0].Kind);
            Assert.AreEqual(CoinIcons.CoinKind.Silver, parsed.Spans[1].Kind);
            Assert.AreEqual(CoinIcons.CoinKind.Copper, parsed.Spans[2].Kind);
            StringAssert.DoesNotContain("1o", parsed.PlainText);
            StringAssert.DoesNotContain("2p", parsed.PlainText);
            StringAssert.DoesNotContain("3c", parsed.PlainText);

            Assert.IsTrue(CoinIcons.TryParse("<color=#ffd27a>5p</color>", out var richParsed));
            Assert.AreEqual(1, richParsed.Spans.Length);
            Assert.AreEqual(CoinIcons.CoinKind.Silver, richParsed.Spans[0].Kind);

            // Resolutions and prose words must never trigger coin icons.
            Assert.IsFalse(CoinIcons.TryParse("1920x1080p 720p poco paso 10 s 25 m", out _));
        }
    }
}
