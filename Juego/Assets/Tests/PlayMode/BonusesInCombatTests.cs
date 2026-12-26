using System.Collections;
using System.Linq;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// The numbers of BonusTests, read where the fight uses them: a bonus nobody asks for is a bonus that does not exist.
public class BonusesInCombatTests : ArenaFixture
{
    Guild before;

    [UnitySetUp] public IEnumerator OwnGuild() { before = ArenaBootstrap.BossGuild; ArenaBootstrap.BossGuild = new Guild(); yield return null; }
    [UnityTearDown] public IEnumerator Restore() { ArenaBootstrap.BossGuild = before; yield return null; }

    void Modify(params DungeonModifier[] mods)
    {
        var plan = new DungeonPlan();
        plan.Modifiers.AddRange(mods);
        typeof(ArenaBootstrap).GetProperty(nameof(ArenaBootstrap.OutingPlan)).SetValue(Arena, mods.Length > 0 ? plan : null);
    }

    static T Call<T>(object on, string method, params object[] args) =>
        (T)on.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(on, args);

    static EnemySpec Elite(params EliteAffix[] affixes)
    {
        var spec = Goblin(GoblinWeapon.Club);
        spec.Affixes = affixes;
        return spec;
    }

    [UnityTest]
    public IEnumerator DungeonModifiersReachTheFight()
    {
        var plain = Arena.Spawn(Goblin(GoblinWeapon.Club), new Vector3(0, 0, 9f));
        Assert.AreEqual(100, Call<int>(Arena, "FindCopper", 100));
        var spell = SkillCatalog.Sorcerer.First(r => r.Resource == SkillResource.Mana);
        var strike = SkillCatalog.Warrior.First(r => r.Resource == SkillResource.Vigor);
        float spellCost = Player.SkillCostFactorFor(spell), strikeCost = Player.SkillCostFactorFor(strike);

        Modify(DungeonModifier.CursedMist, DungeonModifier.ArcaneEcho);
        var tough = Arena.Spawn(Goblin(GoblinWeapon.Club), new Vector3(3f, 0, 9f));
        Assert.AreEqual(plain.MaxHealth * 1.15f, tough.MaxHealth, 0.01f);
        Assert.AreEqual(125, Call<int>(Arena, "FindCopper", 100));
        Assert.AreEqual(spellCost * 0.78f, Player.SkillCostFactorFor(spell), 1e-4f);
        Assert.AreEqual(strikeCost, Player.SkillCostFactorFor(strike), 1e-4f);
        Modify();
        yield return null;
    }

    [UnityTest]
    public IEnumerator TheGuildsBonusesReachTheFight()
    {
        var g = ArenaBootstrap.BossGuild;
        g.ActiveWorldEvent = WorldEventKind.GoldRush;
        g.ActivePet = GuildPetKind.EmberFox;
        Assert.AreEqual(Mathf.RoundToInt(100 * Arena.Bonuses.Copper), Call<int>(Arena, "FindCopper", 100));
        Assert.Greater(Arena.Bonuses.Copper, 1.35f);

        // A blow with a sure critical shows the crit chance reaches the player's own blows.
        int Crits()
        {
            int n = 0;
            for (int i = 0; i < 2000; i++)
                if (Call<Blow>(Player, "WithStats", new Blow(10f, DamageKind.Slash, Element.None, 0f, 1f, false, 0), false, false, false).Crit) n++;
            return n;
        }
        g.ActivePet = GuildPetKind.None;
        int plain = Crits();
        g.BossPath = ClassPath.ThiefBlade; // +10% crit
        int blade = Crits();
        Assert.Greater(blade - plain, 100, $"{plain} -> {blade} of 2000");
        yield return null;
    }

    [UnityTest]
    public IEnumerator EliteAffixesBite()
    {
        IEnumerator HitBy(ArenaEnemy e)
        {
            Player.Heal(1e4f);
            Player.Statuses.Clear();
            yield return null;
            var attack = new EnemyAttack { Id = "prueba", Damage = 5f };
            var result = Player.ReceiveAttack(e, attack, 5f, false, e.transform.position);
            Assert.AreEqual(DefenceResult.Hit, result);
        }
        var vampire = Arena.Spawn(Elite(EliteAffix.Vampiric), Player.transform.position + Vector3.forward * 1.5f);
        vampire.Hurt(vampire.MaxHealth * 0.5f, "prueba");
        float health = vampire.Health;
        yield return HitBy(vampire);
        Assert.Greater(vampire.Health, health, "a vampiric elite heals with what it takes");
        vampire.Hurt(1e6f, "prueba");
        foreach (var (affix, status) in new[] { (EliteAffix.Blazing, Status.Burn), (EliteAffix.Frostbound, Status.Chill), (EliteAffix.Stormcharged, Status.Shock) })
        {
            var elite = Arena.Spawn(Elite(affix), Player.transform.position + Vector3.forward * 1.5f);
            yield return HitBy(elite);
            Assert.IsTrue(Player.Statuses.Has(status), affix.ToString());
            elite.Hurt(1e6f, "prueba");
        }
    }
}
