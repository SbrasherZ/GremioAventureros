using System.Collections;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class PushFromBehindTests : ArenaFixture
{
    // Embestida, Embate, Pisotón, Palma and Senda del Puño go through Shoved: armour covers the front only, as for any other blow.
    [UnityTest]
    public IEnumerator APushFromBehindIsNotDeflectedByTheFrontArmour()
    {
        var goblin = SpawnInFront(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club, Trait = EnemyTrait.Armoured, Seed = 41 }, 4f);
        yield return Ready(goblin);
        var blow = new Blow(1f, DamageKind.Slash, Element.None, 0f, 2f, false, 0);
        var at = goblin.transform.position;
        Assert.IsTrue(goblin.Shoved(blow, default, at + goblin.Facing * 2f, withWeapon: false));
        float front = goblin.LastDamageTaken;
        Assert.IsTrue(goblin.Shoved(blow, default, at - goblin.Facing * 2f, withWeapon: false));
        float behind = goblin.LastDamageTaken;
        Assert.AreEqual(CombatRules.DamageTo(goblin.Spec, blow, true, false, false).Damage / CombatRules.DamageTo(goblin.Spec, blow, false, false, false).Damage,
            behind / front, 0.02f, $"front {front:0.###}, behind {behind:0.###}");
    }
}
