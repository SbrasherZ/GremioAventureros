using NUnit.Framework;
using UnityEngine;

namespace AdventurersGuild.Core.Tests
{
    public sealed class GraphicsUpgradeTests
    {
        [Test]
        public void PlanarReflectionsAndVolumetricShaftsRespectPresetsAndCustomSwitch()
        {
            var prevLevel = GameSettings.GraphicsLevel;
            bool prevPlanarHad = PlayerPrefs.HasKey(GameSettings.PlanarReflectionsKey);
            int prevPlanarVal = PlayerPrefs.GetInt(GameSettings.PlanarReflectionsKey, 0);
            bool prevVolHad = PlayerPrefs.HasKey(GameSettings.VolumetricLightShaftsKey);
            int prevVolVal = PlayerPrefs.GetInt(GameSettings.VolumetricLightShaftsKey, 0);

            try
            {
                PlayerPrefs.DeleteKey(GameSettings.PlanarReflectionsKey);
                PlayerPrefs.DeleteKey(GameSettings.VolumetricLightShaftsKey);

                GameSettings.ApplyPreset(GraphicsLevel.Low);
                Assert.IsFalse(GameSettings.PlanarReflections);
                Assert.IsFalse(GameSettings.VolumetricLightShafts);

                GameSettings.ApplyPreset(GraphicsLevel.Medium);
                Assert.IsFalse(GameSettings.PlanarReflections);
                Assert.IsTrue(GameSettings.VolumetricLightShafts);

                GameSettings.ApplyPreset(GraphicsLevel.High);
                Assert.IsTrue(GameSettings.PlanarReflections);
                Assert.IsTrue(GameSettings.VolumetricLightShafts);

                // Manual toggle switches to Custom.
                GameSettings.PlanarReflections = false;
                Assert.AreEqual(GraphicsLevel.Custom, GameSettings.GraphicsLevel);
                Assert.IsFalse(GameSettings.PlanarReflections);

                // Choosing a preset puts both back where that preset has them, and a later detail does not move them.
                GameSettings.VolumetricLightShafts = true;
                GameSettings.ApplyPreset(GraphicsLevel.Low);
                Assert.IsFalse(GameSettings.VolumetricLightShafts, "on by hand, then the low preset");
                GameSettings.Bloom = !GameSettings.Bloom;
                Assert.IsFalse(GameSettings.VolumetricLightShafts, "another detail changed");
            }
            finally
            {
                GameSettings.ApplyPreset(prevLevel == GraphicsLevel.Custom ? GraphicsLevel.Medium : prevLevel);
                if (prevPlanarHad) PlayerPrefs.SetInt(GameSettings.PlanarReflectionsKey, prevPlanarVal);
                else PlayerPrefs.DeleteKey(GameSettings.PlanarReflectionsKey);
                if (prevVolHad) PlayerPrefs.SetInt(GameSettings.VolumetricLightShaftsKey, prevVolVal);
                else PlayerPrefs.DeleteKey(GameSettings.VolumetricLightShaftsKey);
            }
        }
    }
}