using System.Collections;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// A new game's real start: nothing but the building until the Boss places the free pieces.
public class BareHallTests : GuildSceneFixture
{
    protected override bool FurnishedStart => false;

    [UnityTest, Timeout(120000)]
    public IEnumerator ANewHallStaysBareAfterALoadUntilTheBossPlacesTheCounter()
    {
        Assert.IsFalse(GuildHall.HasCounterPlaced);
        Assert.IsFalse(GuildHall.HallBoard);
        Game.Save();
        yield return BootScene();
        Assert.IsFalse(GuildHall.HasCounterPlaced, "loading furnished the hall by itself");
        Assert.IsFalse(GuildHall.HallBoard);

        Assert.IsTrue(Game.TryPlaceDecorationLikeBoss(FurnitureType.Counter, new Vector3(GuildHall.Counter.x, 0f, GuildHall.Counter.z), 0f, out _), "the free counter fits");
        Assert.IsTrue(GuildHall.HasCounterPlaced);
        Game.Save();
        yield return BootScene();
        Assert.IsTrue(GuildHall.HasCounterPlaced, "the counter was not saved");
    }
}
