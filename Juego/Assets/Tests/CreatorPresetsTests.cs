using AdventurersGuild.Core;
using NUnit.Framework;

public class CreatorPresetsTests
{
    [Test]
    public void MaturityMovesEachPresetBarProportionallyAndBack()
    {
        var look = new CharacterLook();
        CreatorPresets.MoveMaturity(look, 100, true);
        Assert.AreEqual(100, look.Get("hips"));
        Assert.AreEqual(28, look.Get("brow_height"));
        Assert.AreEqual(50, look.Get("eye_tilt"), "bars the preset leaves at 50 stay put");
        CreatorPresets.MoveMaturity(look, 50, true);
        Assert.AreEqual(75, look.Get("hips"));
        CreatorPresets.MoveMaturity(look, 0, true);
        foreach (var (id, _) in CreatorPresets.Maturity(true)) Assert.AreEqual(50, look.Get(id), id);
    }

    [Test]
    public void MaturityKeepsHandEdits()
    {
        var look = new CharacterLook();
        look.Set("cheekbones", 80);
        CreatorPresets.MoveMaturity(look, 100, true); // preset pulls 36 - 50 = -14
        Assert.AreEqual(66, look.Get("cheekbones"));
    }

    [Test]
    public void EyeTypesStayInsideTheBars()
    {
        for (int i = 0; i < CreatorPresets.EyeTypeNames.Length; i++)
        {
            var look = new CharacterLook();
            CreatorPresets.ApplyEyeType(look, i);
            foreach (var id in new[] { "eyelid", "eye_length", "eye_height", "eye_tilt" })
                Assert.That(look.Get(id), Is.InRange(0, 100), id);
            Assert.AreEqual(0, CreatorPresets.ZoneScales(look, true).Count, $"eye type {i} is below every cap");
        }
    }

    [Test]
    public void ZoneCapsOnlyActOnExtremeCombinations()
    {
        Assert.AreEqual(0, CreatorPresets.ZoneScales(new CharacterLook(), true).Count);

        var look = new CharacterLook();
        look.Set("eyelid", 100); look.Set("eye_height", 0);
        var scales = CreatorPresets.ZoneScales(look, true);
        Assert.Less(scales[CreatorPresets.EyelidHeavy], 1f);
        Assert.AreEqual(scales[CreatorPresets.EyelidHeavy], scales[CreatorPresets.EyesFlat], 1e-6f);

        look = new CharacterLook();
        look.Set("eye_size", 100); look.Set("eye_length", 100); look.Set("eye_height", 100);
        Assert.Less(CreatorPresets.ZoneScales(look, true)[CreatorPresets.EyesBig], 1f);
    }

    [Test]
    public void ManHasHisOwnMaturityPresetAndNoHipCap()
    {
        var look = new CharacterLook();
        CreatorPresets.MoveMaturity(look, 100, false);
        Assert.AreEqual(72, look.Get("jaw_angle"));
        Assert.AreEqual(58, look.Get("weight"));
        Assert.AreEqual(50, look.Get("hips", 50), "the man's preset leaves the hips alone");
        CreatorPresets.MoveMaturity(look, 0, false);
        foreach (var (id, _) in CreatorPresets.Maturity(false)) Assert.AreEqual(50, look.Get(id), id);

        look.Set("hips", 100); look.Set("waist", 0);
        Assert.IsFalse(CreatorPresets.ZoneScales(look, false).ContainsKey(CreatorPresets.HipsWide));
    }
}
