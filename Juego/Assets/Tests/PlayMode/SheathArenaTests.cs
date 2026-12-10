using System.Collections;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

// The weapon put away in play: outside, the first click draws it and the swing follows once it is out (pasada 3, n.º 1); the draw
// takes Sheath.DrawSeconds, with no blow or skill until it ends while the player still runs and dashes; U puts it away again; in a
// town nobody without karma attacks.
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
    public IEnumerator AClickPutAwaySwingsOnceDrawn()
    {
        Player.Sheath.PutAway();
        yield return null;
        yield return Click();
        Assert.AreEqual(Sheath.State.Drawing, Player.Sheath.Current, "the click draws");
        yield return WaitUntil(() => Player.Current == ArenaPlayer.Action.Swing, Sheath.DrawSeconds + 0.5f, "the swing the click asked for");
        Assert.IsTrue(Player.Sheath.Ready, "and only once the weapon is out");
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

    // The bow model has its string on +x and its back (what faces the target) on -x: drawn in first person, and held by a
    // fighter seen from outside, the string is on the archer's side and the bow stands upright.
    [UnityTest]
    public IEnumerator ABowTurnsItsStringToTheArcher()
    {
        Weapon Bow(System.Func<Weapon, bool> ok) => Enumerable.Range(1, 5000).Select(seed => WeaponGenerator.Generate(WeaponFamily.Bow, seed * 7919, null, Rarity.Common)).First(ok);
        var bow = Bow(w => w.HeadShape == 0);
        var gear = new BossGear();
        gear.AddResource("flecha_madera", 5);
        Player.Equip(new Loadout(bow), gear);
        Player.Sheath.DrawNow();
        yield return null;
        RightButton(true);
        yield return WaitUntil(() => Player.Drawn, 4f, "drawn");
        var cam = Object.FindObjectsByType<Camera>().First(c => c.enabled && c.targetTexture == null).transform;
        var mine = Object.FindObjectsByType<Transform>().FirstOrDefault(t => t.name == DisplayText.WeaponName(bow) && t.GetComponentInChildren<Renderer>());
        Assert.IsNotNull(mine, "the bow in the first-person hands");
        Debug.Log($"[QA] bow first person: back to target {Vector3.Dot(mine.TransformDirection(Vector3.left), cam.forward):0.00}, upright {Vector3.Dot(mine.up, Vector3.up):0.00}, side of the view {cam.InverseTransformPoint(mine.position).x:0.00}");
        Assert.Greater(Vector3.Dot(mine.TransformDirection(Vector3.left), cam.forward), 0.7f, "first person: the bow's back faces the target, the string the player");
        Assert.Greater(Mathf.Abs(Vector3.Dot(mine.up, Vector3.up)), 0.7f, "first person: drawn upright");
        RightButton(false);

        // A plain bow and a recurve, once the arm has taken its clip: the string (the line between the limbs' tips) stays
        // behind the grip.
        foreach (var held in new[] { bow, Bow(w => w.HeadShape == 2) })
        {
            var root = new GameObject("Arquero");
            root.transform.position = new Vector3(0, 300, 0);
            var figure = AdventurerFigure.CreateFighter(root.transform, Attire.Marksman, 7, held, null);
            figure.FaceNow(0);
            yield return Wait(0.5f);
            figure.FaceNow(0);
            yield return null;
            var theirs = System.Array.Find(root.GetComponentsInChildren<Transform>(), t => t.name == DisplayText.WeaponName(held) && t.GetComponentInChildren<Renderer>());
            Assert.IsNotNull(theirs, "the bow in the fighter's hand");
            var points = SheathFit.SampleMeshes(theirs);
            float top = points.Max(p => p.y), bottom = points.Min(p => p.y);
            float stringX = points.Where(p => p.y > top - 0.03f || p.y < bottom + 0.03f).Average(p => p.x);
            Assert.Greater(stringX, 0.02f, $"{DisplayText.WeaponName(held)}: the model's string is on +x of the grip");
            float back = Vector3.Dot(theirs.TransformDirection(Vector3.left), Vector3.forward);
            Debug.Log($"[QA] bow third person {DisplayText.WeaponName(held)}: back to front {back:0.00}, string {stringX * 100f:0} cm behind the grip");
            Assert.Greater(back, 0.5f, $"{DisplayText.WeaponName(held)}, third person: the bow's back faces forward, the string the archer");
            Assert.Greater(Mathf.Abs(Vector3.Dot(theirs.up, Vector3.up)), 0.7f, "third person: held upright");
            Object.Destroy(root);
        }
    }
}
