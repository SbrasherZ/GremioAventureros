using System.Collections;
using System.Linq;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

// The one counter in the hall: its two ends, its upgrade and the queue that something covers.
public class OneCounterTests : GuildSceneFixture
{
    GameObject CounterPiece => Game.ShopCounterPiece.parent.gameObject;

    void Pay()
    {
        Game.Guild.Rank = Rank.C;
        Game.Guild.Copper = 20000;
        Game.Guild.Stock.Clear();
        Game.Guild.Stock[Guild.WoodId] = 120;
        Game.Guild.Stock[Guild.StoneId] = 20;
        PutBossAt(new Vector3(6f, 1.1f, 3f));
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator EachEndOfTheCounterOpensItsOwnThing()
    {
        var shop = Game.ShopCounterPiece;
        PutBossAt(shop.TransformPoint(new Vector3(0f, 1.1f, -1.1f)));
        yield return null;
        yield return Press(Key.E);
        Assert.IsTrue(Game.ShowcaseMenuShown, "E at the shop end opens the shop");
        Assert.IsFalse(Game.InCounterMode);
        yield return Press(Key.E);
        Assert.IsFalse(Game.ShowcaseMenuShown);

        PutBossAt(GuildHall.CounterPoint(GuildHall.CounterLane(1, 0), -1.1f, 1.1f));
        yield return null;
        yield return Press(Key.E);
        Assert.IsTrue(Game.InCounterMode, "E at the missions end serves the counter");
        Assert.IsFalse(Game.ShowcaseMenuShown);
        Game.CloseCounterModeImmediate();
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator TheUpgradeGrowsTheSamePieceAndAnotherHallPieceInTheWayCostsNothing()
    {
        yield return null;
        Assert.IsFalse(Game.UpgradeCounter(), "rank F");
        Pay();
        yield return null;
        Assert.IsTrue(Game.UpgradeCounter());
        yield return null;
        Assert.AreEqual((2, 2), (Game.Guild.CounterLevel, GuildHall.WindowCapacity));
        for (int i = 0; i < 2; i++) Assert.IsTrue(Game.IsWindowSpotClear(GuildHall.WindowSpot(i)), $"window {i}");
        Assert.AreEqual(1, Object.FindObjectsByType<Transform>().Count(t => t.name == GuildBuilding.ShopEnd));
        Assert.AreEqual(GuildHall.CounterLength(2), CounterPiece.GetComponent<BoxCollider>().size.x, 0.01f);

        int copper = Game.Guild.Copper;
        var at = CounterPiece.transform.position;
        foreach (float side in new[] { -3.9f, 3.9f })
            Game.TryPlaceDecorationLikeBoss(FurnitureType.Crate, at + Vector3.right * side, 0f, out _);
        copper = Game.Guild.Copper;
        Assert.IsFalse(Game.UpgradeCounter(), "crates at both ends");
        Assert.AreEqual((2, copper, 80), (Game.Guild.CounterLevel, Game.Guild.Copper, Game.Guild.Stock[Guild.WoodId]));
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator CustomersSkipTheQueuePlaceThatAPillarCovers()
    {
        PutBossAt(new Vector3(6f, 1.1f, 3f));
        yield return null;
        // Its only missions queue runs into the pillar at (3, 9); there is still one counter.
        Game.TryPlaceDecorationLikeBoss(FurnitureType.Counter, new Vector3(3f - GuildHall.CounterLane(1, 0), 0f, 11.6f), 0f, out _);
        yield return null;
        var preview = Game.PreviewForPictures(FurnitureType.Counter, new Vector3(3f - GuildHall.CounterLane(1, 0), 0f, 11.6f), 0f);
        Color Lane(int i) => preview.transform.Find($"VistaPreviaFila/Carril_{i}").GetComponent<Renderer>().sharedMaterial.GetColor("_BaseColor");
        Assert.Greater(Lane(0).r, 0.9f, "the covered queue is red");
        Assert.Less(Lane(0).g, 0.3f);
        Assert.Greater(Lane(1).g, 0.7f, "the shop's queue is free");
        Object.Destroy(preview);
        Assert.AreEqual(3f, GuildHall.CounterPoint(GuildHall.CounterLane(1, 0), 0f).x, 0.1f, "the counter moved");
        for (int i = 0; i < 4; i++)
        {
            var spot = Game.NextCounterQueueSpot(null);
            bool inside = Mathf.Abs(spot.x - 3f) < 0.33f && Mathf.Abs(spot.z - 9f) < 0.33f;
            Assert.IsFalse(inside, $"customer {i} was sent into the pillar at {spot}");
            Npcs()[i].SetCounterSpot(spot);
        }
    }

    // Taking the counter away sends home whoever waits there: their papers go back to the board and nothing is lost.
    [UnityTest, Timeout(60000)]
    public IEnumerator TakingTheCounterAwayFreesWhoeverWaitedThere()
    {
        PutBossAt(new Vector3(6f, 1.1f, 3f));
        yield return null;
        foreach (var npc in Npcs()) Game.RequestMission(npc);
        Assert.Greater(Game.WaitingCount, 0);
        int reputation = Game.Guild.Reputation;
        const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Instance;
        int counter = (int)typeof(GuildBootstrap).GetProperty("PlacedCounter", Any).GetValue(Game);
        typeof(GuildBootstrap).GetMethod("RemovePlacedPiece", Any).Invoke(Game, new object[] { counter });
        Assert.IsFalse(GuildHall.HasCounterPlaced);
        Assert.AreEqual(0, Game.WaitingCount);
        Assert.IsEmpty(Game.Guild.Reserved, "their papers are back on the board");
        Assert.AreEqual(reputation, Game.Guild.Reputation);
        yield return null;
        Assert.AreEqual(0, Game.WaitingCount);
    }

    // The Boss's desk is measured with its chair, as it will stand: else it was dropped on the next load.
    [UnityTest, Timeout(60000)]
    public IEnumerator TheDesksPreviewCountsItsChair()
    {
        PutBossAt(new Vector3(6f, 1.1f, 3f));
        yield return null;
        const float Behind = 1.5f; // the crate touches the chair, not the desk
        for (float x = -6f; x <= 6f; x += 1f)
            for (float z = 0f; z <= 8f; z += 1f)
            {
                var spot = new Vector3(x, 0f, z);
                if (!Game.CanFitDecorationLikeBoss(FurnitureType.BossDesk, spot, 0f, snap: false)
                    || !Game.TryPlaceDecorationLikeBoss(FurnitureType.Crate, spot + Vector3.forward * Behind, 0f, out _, snap: false)) continue;
                Assert.IsFalse(Game.CanFitDecorationLikeBoss(FurnitureType.BossDesk, spot, 0f, snap: false));
                yield break;
            }
        Assert.Fail("no free spot for a desk");
    }
}
