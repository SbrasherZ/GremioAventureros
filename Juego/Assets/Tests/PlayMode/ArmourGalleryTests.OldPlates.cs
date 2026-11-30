using NUnit.Framework;

// These galleries are of the plates women wore before the knight's (KnightPlatesTests has the new ones).
public partial class ArmourGalleryTests
{
    [OneTimeSetUp]
    public void WearOldWomanPlates() => HeavyArmour.OldWomanPlates = true;

    [OneTimeTearDown]
    public void WearKnightPlates() => HeavyArmour.OldWomanPlates = false;
}
