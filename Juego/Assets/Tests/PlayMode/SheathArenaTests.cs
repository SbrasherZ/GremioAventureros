using System.Collections;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

// The weapon put away in play: outside, the first click draws it and does not attack; the draw takes Sheath.DrawSeconds, with no
// blow or skill until it ends while the player still runs and dashes; U puts it away again; in a town nobody without karma attacks.
public class SheathArenaTests : ArenaFixture
{
    [UnityTest]
    public IEnumerator AClickDrawsAndOnlyThenAttacks()
    {
        Player.Sheath.PutAway();
        yield return null;
        Assert.IsFalse(Player.Rig.HandInUse(0), "put away: the weapon hand hangs");

        float start = Time.time;
        yield return Click();
        Assert.AreEqual(Sheath.State.Drawing, Player.Sheath.Current, "the click draws");
        Assert.AreEqual(ArenaPlayer.Action.Idle, Player.Current, "and does not attack");

        // During the draw: clicks and skills do nothing, the dash still works.
        yield return Click();
        Assert.AreEqual(ArenaPlayer.Action.Idle, Player.Current, "no blow while drawing");
        Player.UseSkill(0);
        Assert.IsNull(Player.Cast, "no skill while drawing");
        yield return Press(Key.Space);
        Assert.AreEqual(ArenaPlayer.Action.Dodge, Player.Current, "the dash is free while drawing");

        yield return WaitUntil(() => Player.Sheath.Ready, 2f, "the weapon drawn");
        Assert.AreEqual(Sheath.DrawSeconds, Time.time - start, 0.15f, "the draw takes its second");
        Assert.IsTrue(Player.Rig.HandInUse(0), "in the hand");

        yield return WaitUntil(() => Player.Current == ArenaPlayer.Action.Idle, 2f, "the dash over");
        yield return Click();
        Assert.AreEqual(ArenaPlayer.Action.Swing, Player.Current, "drawn, the click attacks");
    }

    [UnityTest]
    public IEnumerator UPutsItAwayAndTheTownForbidsBlows()
    {
        yield return WaitUntil(() => Player.Current == ArenaPlayer.Action.Idle, 2f, "idle");
        Player.InTown = true;
        yield return Click();
        Assert.AreEqual(ArenaPlayer.Action.Idle, Player.Current, "drawn in town, karma 0: no attack");
        Player.InTown = false;

        yield return Press(Key.U);
        Assert.AreEqual(Sheath.State.Sheathing, Player.Sheath.Current, "U puts it away");
        yield return WaitUntil(() => Player.Sheath.Current == Sheath.State.Sheathed, 2f, "put away");
        yield return Press(Key.U);
        Assert.AreEqual(Sheath.State.Drawing, Player.Sheath.Current, "and U draws it again");
    }
}
