using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // Party power against mission threat: the one function behind the roll and the counter's appraisal.
    public class MissionPowerTests
    {
        static Adventurer Fresh(string name, int level = 1, AdventurerClass c = AdventurerClass.Warrior) =>
            new Adventurer(name) { Class = c, Level = level, Traits = new List<string>(), MainHand = new Weapon { Type = WeaponType.Sword, Damage = 10 } };

        static Adventurer[] Four(int level = 1) => Enumerable.Range(0, 4).Select(i => Fresh("M" + i, level)).ToArray();

        static Mission Errand(Random rng, params (ErrandSpecies species, int count)[] enemies) => new Mission("Encargo", Rank.F, false, 100)
        {
            Errand = new Errand
            {
                Seed = rng.Next(), Rank = Rank.F, Type = ErrandType.Hunt,
                Enemies = enemies.Select(e => new ErrandEnemyGroup { Species = e.species, Spot = ErrandSpot.Camp, Count = e.count }).ToList(),
            },
        };

        [Test]
        public void AloneAFreshAdventurerUsuallyFailsARankFDungeonAndAPartyOfFourUsuallyClearsIt()
        {
            var g = new Guild();
            foreach (double difficulty in new[] { Mission.MinDifficulty, 1.0, Mission.MaxDifficulty })
            {
                var dungeon = g.Dungeon(Rank.F, difficulty, "Cueva");
                foreach (int level in new[] { 1, 2 })
                {
                    double alone = Guild.SuccessChance(new[] { Fresh("Sola", level) }, dungeon);
                    double four = Guild.SuccessChance(Four(level), dungeon);
                    Assert.Less(alone, 0.30, $"alone, level {level}, difficulty {difficulty}");
                    Assert.Greater(four, 0.50, $"four, level {level}, difficulty {difficulty}");
                    Assert.Greater(four, alone + 0.40);
                }
            }
            var average = g.Dungeon(Rank.F, 1.0, "Cueva");
            Assert.That(Guild.SuccessChance(new[] { Fresh("Sola") }, average), Is.InRange(0.08, 0.20));
            Assert.That(Guild.SuccessChance(Four(), average), Is.InRange(0.62, 0.82));
        }

        [Test]
        public void ErrandsAndJobsAreEasierThanDungeons()
        {
            var g = new Guild();
            var solo = new[] { Fresh("Sola") };
            double easiestDungeon = Guild.SuccessChance(solo, g.Dungeon(Rank.F, Mission.MinDifficulty, "Cueva"));
            var rng = new Random(3);
            // The biggest hunts the board rolls at rank F are about eight enemies.
            foreach (var errand in new[] { Errand(rng, (ErrandSpecies.Slime, 3)), Errand(rng, (ErrandSpecies.Wolf, 5)), Errand(rng, (ErrandSpecies.Goblin, 8)) })
                Assert.Greater(Guild.SuccessChance(solo, errand), easiestDungeon);
            Assert.Greater(Guild.SuccessChance(solo, Errand(rng, (ErrandSpecies.Slime, 3))), Guild.SuccessChance(solo, Errand(rng, (ErrandSpecies.Goblin, 8))),
                "the errand's own enemies set its threat");
            Assert.That(Guild.SuccessChance(solo, new Mission("Encargo", Rank.F, false, 100)), Is.InRange(0.60, 0.80), "a plain job alone");
            Assert.Greater(Guild.SuccessChance(solo, new Mission("Leña", Rank.F, false, 100) { Gathers = Guild.WoodId }),
                Guild.SuccessChance(solo, new Mission("Encargo", Rank.F, false, 100)), "gathering is the safest");
        }

        [Test]
        public void TheSamePartyAndMissionAlwaysGiveTheSameNumbers()
        {
            var g = new Guild();
            var dungeon = g.Dungeon(Rank.F, 1.13, "Cueva");
            var party = Four(2);
            double threat = MissionPower.Threat(dungeon), power = MissionPower.Party(party, dungeon), chance = Guild.SuccessChance(party, dungeon);
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(threat, MissionPower.Threat(g.Dungeon(Rank.F, 1.13, "Otra")));
                Assert.AreEqual(power, MissionPower.Party(Four(2), dungeon));
                Assert.AreEqual(chance, Guild.SuccessChance(Four(2), dungeon));
            }
            Assert.AreEqual(chance, MissionPower.Chance(power, threat), 1e-12);
            Assert.AreEqual(threat, MissionPower.ThreatFor(power, chance), threat * 1e-9, "the shown threat is the inverse of the chance");
            Assert.AreEqual(0.5, MissionPower.Chance(100, 100), 1e-12, "even power is a coin toss");
        }

        [Test]
        public void WhatAPerfectAppraisalShowsIsTheChanceTheRollUses()
        {
            foreach (var make in new Func<Guild, Mission>[] { g => g.Dungeon(Rank.F, 1.0, "Cueva"), g => g.Dungeon(Rank.E, 0.9, "Mina"), g => new Mission("Encargo", Rank.E, false, 200) })
            {
                var g = new Guild();
                var party = Four();
                party[0].Potions = 1;
                g.Adventurers.AddRange(party);
                g.SetAffinity(party[0], party[1], Guild.FriendAffinity); // a friendship moves the real chance; the shown one follows
                var mission = make(g);
                var shown = g.RealRisk(party, mission);
                Assert.AreEqual(shown.success, Guild.Appraise(shown.success, 1.0, new Random(1)), 1e-12, "full precision adds no error");
                Assert.AreNotEqual(Guild.SuccessChance(party, mission), shown.success, "the friendship counts");
                var outcome = g.Resolve(party, mission, new Random(1));
                Assert.AreEqual(shown.success, outcome.Chance, 1e-12, mission.Name);
            }
            var guild = new Guild();
            var alone = Fresh("Sola");
            guild.Adventurers.Add(alone);
            var job = new Mission("Encargo", Rank.F, false, 100);
            Assert.AreEqual(guild.RealRisk(new[] { alone }, job).success, guild.ResolveAlone(alone, job, new Random(2)).Chance, 1e-12, "a solo job rolls what is shown too");
        }

        [Test]
        public void PowerReadsLevelWeaponPotionHealerAndHunger()
        {
            var dungeon = new Guild().Dungeon(Rank.F, 1.0, "Cueva");
            var plain = Fresh("Ana");
            double basePower = MissionPower.Member(plain);
            Assert.Greater(MissionPower.Member(Fresh("Ana", 10)), basePower, "level");
            var unarmed = Fresh("Ana");
            unarmed.MainHand = null;
            Assert.Less(MissionPower.Member(unarmed), basePower, "weapon");
            Assert.Greater(MissionPower.Member(unarmed), 0);
            var carrying = Fresh("Ana");
            carrying.Potions = 1;
            Assert.Greater(MissionPower.Member(carrying, dungeon: true), basePower, "a potion counts in a dungeon");
            Assert.AreEqual(basePower, MissionPower.Member(carrying), 1e-12, "and only there");
            var hungry = Fresh("Ana");
            hungry.Hunger = 0;
            Assert.AreEqual(basePower * NeedsTuning.StarvingPower, MissionPower.Member(hungry), 1e-9);

            var withHealer = new[] { Fresh("A"), Fresh("B"), Fresh("C", c: AdventurerClass.Healer) };
            double sum = withHealer.Sum(a => MissionPower.Member(a));
            Assert.AreEqual(sum + PowerTuning.HealerSupport * (sum - MissionPower.Member(withHealer[2])), MissionPower.Party(withHealer, dungeon), 1e-9);
            Assert.AreEqual(MissionPower.Member(withHealer[2]), MissionPower.Party(new[] { withHealer[2] }, dungeon), 1e-9, "a healer alone supports nobody");
        }

        [Test]
        public void ThreatReadsTheEnemiesTheRankTheNightAndTheBloodMoon()
        {
            var g = new Guild();
            var chief = EnemyGenerator.Chief(1);
            var slime = new EnemySpec { Species = Species.Slime };
            Assert.Greater(MissionPower.Enemy(chief), 2 * MissionPower.Enemy(slime), "the boss weighs more than a slime");
            Assert.Greater(MissionPower.Enemy(EnemyGenerator.Elite(Species.Goblin, EliteKind.Armoured, 1)), MissionPower.Enemy(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club }));

            double f = MissionPower.Threat(g.Dungeon(Rank.F, 1.0, "Cueva"));
            Assert.Less(MissionPower.Threat(g.Dungeon(Rank.F, 0.8, "Cueva")), f);
            Assert.Greater(MissionPower.Threat(g.Dungeon(Rank.F, 1.3, "Cueva")), f);
            Assert.Greater(MissionPower.Threat(g.Dungeon(Rank.E, 1.0, "Mina")), PowerTuning.RankStep * f);
            Assert.AreEqual(f * Guild.NightDifficulty, MissionPower.Threat(g.Dungeon(Rank.F, 1.0, "Cueva", night: true)), 1e-9);
            Assert.AreEqual(f * CalendarRules.BloodMoonDifficulty, MissionPower.Threat(new Mission("Cueva", Rank.F, true, 400) { BloodMoon = true }), 1e-9);
            Assert.AreEqual(0, MissionPower.Threat(g.ForestTrip(Guild.WoodId, "Leña")), "a personal trip has its own fixed chance");

            // The same dungeon is to a fresh party of its rank what the rank F one is to a fresh rank F party.
            Adventurer[] FreshOf(Rank rank) => Enumerable.Range(0, 4).Select(i =>
            {
                var a = Fresh("M" + i, Adventurer.MinLevel(rank));
                a.Rank = rank;
                return a;
            }).ToArray();
            foreach (Rank rank in Enum.GetValues(typeof(Rank)))
                Assert.AreEqual(Guild.SuccessChance(FreshOf(Rank.F), g.Dungeon(Rank.F, 1.0, "Cueva")),
                    Guild.SuccessChance(FreshOf(rank), g.Dungeon(rank, 1.0, "Cueva")), 1e-9, rank.ToString());
        }
    }
}
