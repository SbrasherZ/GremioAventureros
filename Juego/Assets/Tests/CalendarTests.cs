using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class CalendarTests
    {
        static string Name(Rank tier, bool dungeon, bool night) => (night ? "Nocturna " : "") + (dungeon ? $"Mazmorra {tier}" : $"Encargo {tier}");

        [Test]
        public void SeasonBoundariesWeekdaysAndYearsFollowFourteenDaySeasons()
        {
            Assert.AreEqual((Season.Spring, 1, 1, 0),
                (CalendarRules.SeasonOf(0), CalendarRules.DayOfMonth(0), CalendarRules.Year(0), CalendarRules.Weekday(0)),
                "day 0 counts as day 1");
            Assert.AreEqual((Season.Spring, 1, 1, 0),
                (CalendarRules.SeasonOf(1), CalendarRules.DayOfMonth(1), CalendarRules.Year(1), CalendarRules.Weekday(1)));
            Assert.AreEqual((Season.Spring, 14, 1, 6),
                (CalendarRules.SeasonOf(14), CalendarRules.DayOfMonth(14), CalendarRules.Year(1), CalendarRules.Weekday(14)));
            Assert.AreEqual((Season.Summer, 1, 1, 0),
                (CalendarRules.SeasonOf(15), CalendarRules.DayOfMonth(15), CalendarRules.Year(1), CalendarRules.Weekday(15)));
            Assert.AreEqual((Season.Autumn, 1, 1), (CalendarRules.SeasonOf(29), CalendarRules.DayOfMonth(29), CalendarRules.Year(29)));
            Assert.AreEqual((Season.Winter, 1, 1), (CalendarRules.SeasonOf(43), CalendarRules.DayOfMonth(43), CalendarRules.Year(43)));
            Assert.AreEqual((Season.Winter, 14, 1), (CalendarRules.SeasonOf(56), CalendarRules.DayOfMonth(56), CalendarRules.Year(56)));
            Assert.AreEqual((Season.Spring, 1, 2), (CalendarRules.SeasonOf(57), CalendarRules.DayOfMonth(57), CalendarRules.Year(57)));

            Assert.AreEqual(0, CalendarRules.Weekday(1));
            Assert.AreEqual(0, CalendarRules.Weekday(8));
            Assert.AreEqual(2, CalendarRules.Year(57));
        }

        [Test]
        public void EachSeasonHasAtLeastOneDeterministicBloodMoonAndShareStaysInRange()
        {
            const int seeds = 20;
            const int seasons = 8;
            int totalDays = seeds * seasons * CalendarRules.DaysPerMonth;
            int bloodMoonDays = 0;

            for (int seed = 1; seed <= seeds; seed++)
            {
                for (int s = 0; s < seasons; s++)
                {
                    int start = s * CalendarRules.DaysPerMonth + 1;
                    int end = start + CalendarRules.DaysPerMonth - 1;
                    int countInSeason = 0;
                    for (int day = start; day <= end; day++)
                    {
                        bool first = CalendarRules.IsBloodMoon(day, seed);
                        bool second = CalendarRules.IsBloodMoon(day, seed);
                        Assert.AreEqual(first, second, $"deterministic for seed {seed}, day {day}");
                        if (first) countInSeason++;
                    }
                    Assert.GreaterOrEqual(countInSeason, 1, $"season {s} for seed {seed} has at least one Blood Moon day");
                    bloodMoonDays += countInSeason;
                }
            }

            double share = (double)bloodMoonDays / totalDays;
            Assert.That(share, Is.InRange(0.07, 0.16), $"actual Blood Moon share: {share:F4}");
        }

        [Test]
        public void BloodMoonLowersDungeonSuccessChanceAndEmpowersDungeonsOnceOnly()
        {
            var g = new Guild { Seed = 7 };
            var party = new[] { new Adventurer("Ana"), new Adventurer("Bram"), new Adventurer("Iris") };
            var normal = g.Dungeon(Rank.F, 1, "Mazmorra");
            var empowered = g.Dungeon(Rank.F, 1, "Mazmorra");
            int baseReward = empowered.Reward;

            g.EmpowerForBloodMoon(empowered);
            Assert.IsTrue(empowered.BloodMoon);
            Assert.AreEqual((int)Math.Round(baseReward * CalendarRules.BloodMoonReward), empowered.Reward);
            Assert.Less(Guild.SuccessChance(party, empowered), Guild.SuccessChance(party, normal));

            int afterFirst = empowered.Reward;
            g.EmpowerForBloodMoon(empowered);
            Assert.AreEqual(afterFirst, empowered.Reward, "EmpowerForBloodMoon raises the reward once only");

            var job = g.Job(Rank.F, "Encargo");
            int jobReward = job.Reward;
            g.EmpowerForBloodMoon(job);
            Assert.IsFalse(job.BloodMoon, "jobs are ignored");
            Assert.AreEqual(jobReward, job.Reward);
        }

        [Test]
        public void GuildPropertiesAndEnemyEmpowerMatchBloodMoonRules()
        {
            var g = new Guild { Seed = 11 };
            var d1 = g.Advance(0, new Random(1), Name);
            Assert.IsTrue(d1.NewSeason);
            var d2 = g.Advance(Guild.DaySeconds, new Random(1), Name);
            Assert.IsFalse(d2.NewSeason);

            int bmDay = 1;
            while (!CalendarRules.IsBloodMoon(bmDay, g.Seed)) bmDay++;
            while (g.Day < bmDay) g.Advance(Guild.DaySeconds, new Random(1), Name);

            Assert.IsTrue(g.BloodMoonToday);
            g.DayTime = Guild.TimeAt(12);
            Assert.IsFalse(g.IsBloodMoon, "not Blood Moon by day");
            g.DayTime = Guild.TimeAt(21);
            Assert.IsTrue(g.IsBloodMoon, "Blood Moon at 21:00 on a Blood Moon day");

            var goblin = new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club };
            float baseHp = goblin.MaxHealth;
            float baseDmg = goblin.DamageFactor;
            goblin.Empower = CalendarRules.BloodMoonEnemyFactor;
            Assert.AreEqual(baseHp * CalendarRules.BloodMoonEnemyFactor, goblin.MaxHealth, 1e-4f);
            Assert.AreEqual(baseDmg * CalendarRules.BloodMoonEnemyFactor, goblin.DamageFactor, 1e-4f);
        }
    }
}
