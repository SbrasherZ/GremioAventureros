using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AdventurersGuild.Core.Tests
{
    // Scanned surface sets standing in for the code-drawn textures, and the fallback when a set is missing.
    public class PbrSetsTests
    {
        [Test]
        public void TextureWithoutASetKeepsTheCallersTile()
        {
            var unknown = new Texture2D(2, 2) { name = "Sin juego" };
            try
            {
                Assert.IsFalse(PbrSets.Has(unknown));
                Assert.IsFalse(PbrSets.Has(null));
                Assert.AreEqual(0.7f, PbrSets.Tile(unknown, 0.7f));
                var finish = Furniture.Tinted(new Color(0.31f, 0.52f, 0.73f), unknown, 0.7f, 0.2f);
                Assert.AreEqual(0.7f, finish.Tile);
                Assert.AreSame(unknown, finish.Material.mainTexture);
            }
            finally
            {
                Object.DestroyImmediate(unknown);
            }
        }

        [Test]
        public void BoardsUseTheScannedSetWhenImportedAndTheDrawnTextureOtherwise()
        {
            var tint = new Color(0.33f, 0.51f, 0.72f);
            var finish = Furniture.Tinted(tint, Furniture.Boards, 0.9f, 0.2f);
            // The material stores the colour in linear space: it comes back a rounding step off.
            Assert.IsTrue(tint == finish.Material.color, "the tint API is unchanged");
            if (PbrSets.Has(Furniture.Boards))
            {
                Assert.AreEqual(PbrSets.UvMetres, finish.Tile);
                Assert.AreNotSame(Furniture.Boards, finish.Material.mainTexture);
                Assert.IsTrue(finish.Material.IsKeywordEnabled("_NORMALMAP"));
                Assert.IsTrue(finish.Material.IsKeywordEnabled("_METALLICSPECGLOSSMAP"));
            }
            else
            {
                Assert.AreEqual(0.9f, finish.Tile);
                Assert.AreSame(Furniture.Boards, finish.Material.mainTexture);
            }
        }
    }
}
