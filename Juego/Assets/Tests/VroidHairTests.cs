using NUnit.Framework;
using UnityEngine;

namespace AdventurersGuild.Core.Tests
{
    // HairStyle index -> VRoid hairstyle (AdventurerFigure.VroidHairFor) and the models it names.
    public class VroidHairTests
    {
        static readonly int[] LongStyles = { 1, 2, 7 };
        static readonly string[] LongHairs = { "lacio_largo", "melena", "coletas", "media_melena", "lacio_cintura", "melena_larga", "media_melena_larga", "flequillo_largo", "despeinado_largo", "trenzas", "colitas", "corona" };

        [Test]
        public void EveryStyleButBaldGetsAHairOfItsLength()
        {
            for (int style = 0; style < 9; style++)
            {
                if (style == 5)
                {
                    Assert.IsNull(AdventurerFigure.VroidHairFor(style), "bald");
                    continue;
                }
                Assert.Greater(AdventurerFigure.VroidHairVariants(style), 0, $"style {style}");
                bool isLong = System.Array.IndexOf(LongStyles, style) >= 0;
                for (int v = 0; v < AdventurerFigure.VroidHairVariants(style); v++)
                {
                    string hair = AdventurerFigure.VroidHairFor(style, v);
                    Assert.IsNotNull(hair, $"style {style} variant {v}");
                    Assert.AreEqual(isLong, System.Array.IndexOf(LongHairs, hair) >= 0, $"style {style} -> {hair}");
                }
            }
            Assert.IsNull(AdventurerFigure.VroidHairFor(-1));
            Assert.IsNull(AdventurerFigure.VroidHairFor(9));
        }

        [Test]
        public void EveryMappedHairHasBothModels()
        {
            for (int style = 0; style < 9; style++)
            {
                for (int v = 0; v < AdventurerFigure.VroidHairVariants(style); v++)
                {
                    string hair = AdventurerFigure.VroidHairFor(style, v);
                    foreach (var sex in new[] { "m", "f" })
                        Assert.IsNotNull(Resources.Load<GameObject>($"Personajes/pelo_{hair}_{sex}"), $"pelo_{hair}_{sex}");
                    Assert.IsNotEmpty(Resources.LoadAll<Texture2D>($"Personajes/pelos/{hair}"), hair);
                }
            }
        }

        [Test]
        public void EveryCreatorOptionMapsToHairWithBothModels()
        {
            for (int option = 0; option <= 17; option++)
            {
                string hair = HumanBody.CreatorHairFor(option);
                Assert.IsNotNull(hair, $"option {option}");
                foreach (var sex in new[] { "m", "f" })
                    Assert.IsNotNull(Resources.Load<GameObject>($"Personajes/pelo_{hair}_{sex}"), $"option {option}: pelo_{hair}_{sex}");
            }
            Assert.IsNull(HumanBody.CreatorHairFor(18));
            Assert.IsNull(HumanBody.CreatorHairFor(-1));
        }
    }
}
