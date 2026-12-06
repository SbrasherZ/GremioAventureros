using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class ReviewFixTests
    {
        // A player build only compiles the keyword sets some included material uses; these are the ones set at run time.
        [TestCase("Universal Render Pipeline/Lit", "_EMISSION")]
        [TestCase("Universal Render Pipeline/Lit", "_SURFACE_TYPE_TRANSPARENT")]
        [TestCase("Universal Render Pipeline/Lit", "_EMISSION _SURFACE_TYPE_TRANSPARENT")]
        [TestCase("Universal Render Pipeline/Lit", "_NORMALMAP")]
        [TestCase("Universal Render Pipeline/Lit", "_NORMALMAP _PARALLAXMAP")]
        [TestCase("Universal Render Pipeline/Lit", "_DETAIL_MULX2 _NORMALMAP")] // the goblin model (HumanBody.Creature)
        [TestCase("Universal Render Pipeline/Lit", "_EMISSION _NORMALMAP _PARALLAXMAP")]
        [TestCase("Universal Render Pipeline/Particles/Unlit", "_SURFACE_TYPE_TRANSPARENT")]
        public void ARunTimeShaderVariantHasAMaterialThatKeepsItInTheBuild(string shader, string keywords)
        {
            var kept = UnityEngine.Resources.LoadAll<UnityEngine.Material>("VariantesShader")
                .Select(m => m.shader.name + "|" + string.Join(" ", m.shaderKeywords.OrderBy(k => k, System.StringComparer.Ordinal)));
            CollectionAssert.Contains(kept, shader + "|" + keywords);
        }
    }
}
