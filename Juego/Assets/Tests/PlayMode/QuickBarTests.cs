using System.Collections;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

// The action bar's item slots in a fight: key 6 drinks the potion of the first slot from the Boss's own pack.
public class QuickBarTests : ArenaFixture
{
    [UnityTest]
    public IEnumerator APotionOnTheBarIsDrunkWithItsKeyHealsAndIsSpent()
    {
        var gear = BossGear.Starter();
        gear.AddResource(Guild.PotionId, 2);
        Assert.IsTrue(gear.QuickBar.Assign(0, Guild.PotionId));
        ArenaBootstrap.BossGear = gear;
        try
        {
            Player.HurtForTest(Player.MaxHealth * 0.6f);
            yield return null;
            Assert.IsTrue(Player.Alive);

            // An attack cuts the gulp short: the potion stays in the pack and no cooldown starts.
            yield return Press(Key.Digit6);
            Assert.IsTrue(Player.UsingConsumable, "key 6 starts drinking the item of the first slot");
            yield return Click();
            yield return null;
            Assert.IsFalse(Player.UsingConsumable, "attacking cancels the use");
            Assert.AreEqual(2, gear.CountResource(Guild.PotionId), "an interrupted use does not spend the item");
            Assert.AreEqual(0f, Player.Consumable.PotionCooldownLeft);
            yield return WaitUntil(() => Player.Current == ArenaPlayer.Action.Idle, 4f, "the swing to end");

            float before = Player.Health;
            yield return Press(Key.Digit6);
            Assert.IsTrue(Player.UsingConsumable);
            Assert.AreEqual(2, gear.CountResource(Guild.PotionId), "not spent until the use time is over");
            yield return WaitUntil(() => !Player.UsingConsumable, ConsumableTuning.PotionUseSeconds + 1f, "the potion to be drunk");
            Assert.AreEqual(1, gear.CountResource(Guild.PotionId), "one potion left the pack");
            Assert.Greater(Player.Consumable.PotionCooldownLeft, 0f, "the shared potion cooldown runs");
            Assert.Contains(Guild.PotionId, ArenaBootstrap.PendingConsumed, "the guild is told what was used up");

            yield return Wait(ConsumableTuning.MinorHealthSeconds + 0.5f);
            Assert.Greater(Player.Health, before + Player.MaxHealth * (ConsumableTuning.MinorHealthShare - 0.05f), "the potion healed its share over its seconds");

            // In cooldown the key does nothing.
            yield return Press(Key.Digit6);
            Assert.IsFalse(Player.UsingConsumable);
            Assert.AreEqual(1, gear.CountResource(Guild.PotionId));
        }
        finally
        {
            ArenaBootstrap.BossGear = null;
            ArenaBootstrap.ClearConsumableHandover();
        }
    }
}
