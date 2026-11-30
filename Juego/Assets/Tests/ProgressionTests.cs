using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // Chosen skills, passive points, the level 20 cap, the experience of a kill and who may summon (DECISIONES.md, 2026-11-30).
    public class ProgressionTests
    {
        static Guild BossAt(int level, AdventurerClass c = AdventurerClass.Warrior)
        {
            var g = new Guild { BossClass = c };
            g.PlayerStats.SetLevel(level);
            return g;
        }

        static Guild Reload(Guild g, int? version = null)
        {
            var data = SaveFormat.Capture(g);
            if (version != null) data.Version = version.Value;
            return SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(data)));
        }

        static string[] Ids(IEnumerable<SkillRecipe> skills) => skills.Select(r => r.Id).ToArray();

        [Test]
        public void LevelsThreeSixAndTenEachGiveOneFreeChoiceOfTheMiddleSkills()
        {
            var g = BossAt(2);
            Assert.AreEqual(0, g.PendingSkillChoices);
            Assert.IsFalse(g.ChooseSkill("breaker"), "nothing to choose yet");
            g.PlayerStats.SetLevel(3);
            Assert.AreEqual(1, g.PendingSkillChoices);
            Assert.IsFalse(g.ChooseSkill("wide_slash"), "the fixed one");
            Assert.IsFalse(g.ChooseSkill("steel_whirl"), "the ultimate");
            Assert.IsFalse(g.ChooseSkill("ambush"), "another class's");
            Assert.IsTrue(g.ChooseSkill("breaker"), "the last of the three can be first");
            Assert.IsFalse(g.ChooseSkill("war_cry"), "one per level");
            g.PlayerStats.SetLevel(10);
            Assert.AreEqual(2, g.PendingSkillChoices);
            Assert.IsFalse(g.ChooseSkill("breaker"), "already chosen");
            Assert.IsTrue(g.ChooseSkill("shoulder_charge"));
            CollectionAssert.AreEqual(new[] { "wide_slash", "breaker", "shoulder_charge", "war_cry", "steel_whirl" }, Ids(SkillChoice.Order(g.PlayerClass, g.PlayerSkillPicks)));
            g.ClassPending = true;
            Assert.AreEqual(0, g.PendingSkillChoices, "no class, nothing to choose");
        }

        [Test]
        public void TheBarKeepsTheChoiceOrderAndLocksWhatIsNotChosen()
        {
            var bar = new SkillBar(SkillChoice.Order(AdventurerClass.Warrior, new[] { "breaker" }), 1);
            Assert.AreEqual((true, true, false, false, false), (bar.Unlocked(0, 14), bar.Unlocked(1, 14), bar.Unlocked(2, 14), bar.Unlocked(3, 14), bar.Unlocked(4, 14)));
            Assert.IsTrue(bar.Unchosen(2) && bar.Unchosen(3) && !bar.Unchosen(1) && !bar.Unchosen(4));
            Assert.IsTrue(bar.Unlocked(4, 15), "the ultimate comes by itself");
            Assert.IsTrue(bar.Unlocked(1, 3) && !bar.Unlocked(1, 2), "the slot's level, not the recipe's place in the catalog");
            var vigor = new Vigor(200);
            Assert.AreEqual(SkillRefusal.Locked, bar.Use(2, vigor, 0, level: 20));
            Assert.AreEqual(SkillRefusal.None, bar.Use(1, vigor, 0, level: 3));
            Assert.IsTrue(new SkillBar(SkillCatalog.Warrior).Unlocked(3, 10), "with nothing to choose, the level alone");
        }

        [Test]
        public void NpcsChooseByThemselvesAlwaysTheSameAndNeverLoseOne()
        {
            foreach (var c in DuelRules.Classes)
            {
                var a = new Adventurer("Aldric") { Class = c };
                var before = new string[0];
                for (int level = 1; level <= BossXp.MaxLevel; level++)
                {
                    a.Level = level;
                    var known = Ids(SkillChoice.Known(a));
                    CollectionAssert.AreEqual(known, Ids(SkillChoice.Known(new Adventurer("Aldric") { Class = c, Level = level })));
                    CollectionAssert.IsSubsetOf(before, known);
                    Assert.AreEqual(1 + SkillChoice.Earned(level) + (level >= 15 ? 1 : 0), known.Length, $"{c} at {level}");
                    before = known;
                }
            }
            var orders = Enumerable.Range(0, 20).Select(i => string.Join(",", SkillChoice.AutoPicks(new Adventurer($"npc{i}") { Class = AdventurerClass.Warrior }))).Distinct();
            Assert.Greater(orders.Count(), 2, "different people choose differently");
            foreach (int i in Enumerable.Range(0, 20))
                Assert.AreEqual("smoke_veil", SkillChoice.AutoPicks(new Adventurer($"npc{i}") { Class = AdventurerClass.Thief })[2], "NPCs cannot use stealth: last");
        }

        [Test]
        public void ACompanionFightsWithWhatItKnowsAndItsOwnPassives()
        {
            var a = new Adventurer("Lia") { Class = AdventurerClass.Sorcerer, Level = 6 };
            var spec = new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Focus, Duelist = OutingRules.Companion(a) };
            CollectionAssert.AreEquivalent(Ids(SkillChoice.Known(a)), spec.Combos.Where(x => x[0].Recipe != null).Select(x => x[0].Recipe.Id));
            Assert.AreEqual(PassivePlan.For(a).Ranks(), spec.PassiveBuild.Ranks());
            Assert.IsNull(new EnemySpec { Species = Species.Goblin, Duelist = new Duelist { Stats = new StatBlock(20) } }.PassiveBuild, "a rolled duelist has none");
        }

        [Test]
        public void EveryLevelFromTheSecondGivesAPassivePointAndAnyCanBeMaximised()
        {
            var g = BossAt(1);
            Assert.AreEqual(0, g.PlayerPassives.Left);
            g.PlayerStats.SetLevel(20);
            Assert.AreEqual(19, g.PlayerPassives.Left);
            for (int i = 0; i < PassiveTuning.Ranks; i++) Assert.IsTrue(g.PlayerPassives.Raise(PassiveId.AnvilArm));
            Assert.AreEqual(19 - 9, g.PlayerPassives.Left);
            Assert.IsFalse(g.PlayerPassives.CanRaise(PassiveId.DeepShield), "another class's");
            Assert.IsTrue(g.ReassignPassives());
            Assert.AreEqual(19, g.PlayerPassives.Left);
            Assert.IsFalse(g.ReassignPassives(), "nothing to take back");
        }

        [Test]
        public void ReassigningGivesEveryChoiceBack()
        {
            var g = BossAt(6);
            Assert.IsFalse(g.ReassignSkills());
            g.ChooseSkill("war_cry");
            g.ChooseSkill("breaker");
            Assert.IsTrue(g.ReassignSkills());
            Assert.AreEqual(2, g.PendingSkillChoices);
        }

        [Test]
        public void NpcPassivesFollowTheClassAndSeedAndOnlyGrow()
        {
            var a = new Adventurer("Nadia") { Class = AdventurerClass.Knight };
            var before = new Dictionary<string, int>();
            for (int level = 1; level <= BossXp.MaxLevel; level++)
            {
                a.Level = level;
                var b = PassivePlan.For(a);
                Assert.LessOrEqual(b.Spent, level - 1);
                Assert.GreaterOrEqual(b.Spent, level - 3, "at most what the next rank still costs is left");
                foreach (var p in before) Assert.GreaterOrEqual(b.Ranks()[p.Key], p.Value, $"level {level}");
                before = b.Ranks();
            }
            Assert.IsTrue(before.Keys.All(id => PassiveCatalog.Of((PassiveId)Enum.Parse(typeof(PassiveId), id)).Class == AdventurerClass.Knight));
        }

        [Test]
        public void TheSaveKeepsChoicesAndPassives()
        {
            var g = BossAt(10, AdventurerClass.Thief);
            g.ChooseSkill("advantage_leap");
            g.ChooseSkill("thrown_dagger");
            g.PlayerPassives.Raise(PassiveId.Reflexes);
            g.PlayerPassives.Raise(PassiveId.Adrenaline);
            g.PlayerPassives.Raise(PassiveId.Adrenaline);
            var r = Reload(g);
            CollectionAssert.AreEqual(new[] { "advantage_leap", "thrown_dagger" }, r.PlayerSkillPicks);
            Assert.AreEqual(1, r.PendingSkillChoices);
            Assert.AreEqual((1, 2, 6), (r.PlayerPassives.Rank(PassiveId.Reflexes), r.PlayerPassives.Rank(PassiveId.Adrenaline), r.PlayerPassives.Left));
        }

        [Test]
        public void ASaveThatBreaksTheRulesGivesNothingFree()
        {
            var data = SaveFormat.Capture(BossAt(3));
            data.PlayerSkillPicks = new List<string> { "steel_whirl", "ambush", "breaker", "breaker", "war_cry" };
            data.PlayerPassives = new Dictionary<string, int> { ["AnvilArm"] = 5, ["DeepShield"] = 2, ["no"] = 1 };
            var r = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(data)));
            CollectionAssert.AreEqual(new[] { "breaker" }, r.PlayerSkillPicks);
            Assert.AreEqual((2, 0), (r.PlayerPassives.Spent, r.PlayerPassives.Rank(PassiveId.DeepShield)));
        }

        [Test]
        public void OlderSavesKeepTheSkillsTheirLevelHadGivenInTheSameOrder()
        {
            foreach (int level in new[] { 1, 3, 4, 7, 8, 11, 12, 15 })
            {
                var g = BossAt(level, AdventurerClass.Healer);
                g.Adventurers.Add(new Adventurer("Vieja") { Class = AdventurerClass.Marksman, Level = level });
                var r = Reload(g, 66);
                int had = new[] { 4, 8, 12 }.Count(l => level >= l);
                CollectionAssert.AreEqual(Ids(SkillCatalog.Healer).Skip(1).Take(had), r.PlayerSkillPicks, $"Boss at {level}");
                Assert.AreEqual(SkillChoice.Earned(level) - had, r.PendingSkillChoices);
                CollectionAssert.AreEqual(Ids(SkillCatalog.Marksman).Skip(1).Take(had), SkillChoice.AutoPicks(r.Adventurers[0]).Take(had), $"NPC at {level}");
                CollectionAssert.IsSubsetOf(Ids(SkillCatalog.Marksman).Take(1 + had), Ids(SkillChoice.Known(r.Adventurers[0])));
                Assert.AreEqual((0, Math.Max(0, level - 1)), (r.PlayerPassives.Spent, r.PlayerPassives.Left));
            }
        }

        [Test]
        public void EveryoneStopsAtTwentyAndOnlyAdventurersNeedTheirAscensionAtFifteen()
        {
            Assert.AreEqual(20, BossXp.MaxLevel);
            var g = new Guild();
            g.GainPlayerExperience(1000000);
            Assert.AreEqual((20, 0), (g.PlayerStats.Level, g.PlayerExperience), "the Boss goes past 15 with no mission");
            var a = new Adventurer("Aldric");
            a.GainExperience(1000000);
            Assert.AreEqual((15, true), (a.Level, a.CanAscend));
            a.Rank = Rank.E;
            a.Level = Adventurer.MinLevel(Rank.E);
            a.GainExperience(1000000);
            Assert.AreEqual((20, 0, false), (a.Level, a.Experience, a.CanAscend));
        }

        [Test]
        public void AKillGivesTwentyPercentMoreAndTheThreatStaysTheSame()
        {
            var goblin = new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club };
            Assert.AreEqual((16, 19), (goblin.Xp, goblin.XpFor(KingdomId.None)), "16 × 1.2 = 19.2");
            Assert.AreEqual(240, new EnemySpec { Species = Species.HobgoblinChief }.XpFor(KingdomId.None));
        }

        [Test]
        public void OnlySubscribersSummonWhenTheBossSaysSoExceptModerators()
        {
            Assert.IsTrue(ChatCommands.MaySummon(false, false, false));
            Assert.IsFalse(ChatCommands.MaySummon(true, false, false));
            Assert.IsTrue(ChatCommands.MaySummon(true, true, false));
            Assert.IsTrue(ChatCommands.MaySummon(true, false, true));
        }

        [TestCase("subscriber/12", true)]
        [TestCase("founder/0", true)]
        [TestCase("vip/1,subscriber/0", true)]
        [TestCase("sub-gifter/5,notsubscriber/1", false)]
        [TestCase("", false)]
        public void TwitchSubscribersAreReadFromTheBadges(string badges, bool expected)
        {
            Assert.IsTrue(TwitchIrc.TryParsePrivmsg($"@badges={badges};mod=0;user-id=9 :a!a@a.tmi.twitch.tv PRIVMSG #c :!invocar", out _, out _, out _, out bool mod, out bool sub));
            Assert.AreEqual((false, expected), (mod, sub));
        }

        [TestCase("subscriber", true)]
        [TestCase("founder", true)]
        [TestCase("og", true)]
        [TestCase("sub_gifter", false)]
        public void KickSubscribersAreReadFromTheBadges(string badge, bool expected)
        {
            string frame = "{\"event\":\"App\\\\Events\\\\ChatMessageEvent\",\"data\":{\"content\":\"!invocar\",\"sender\":{\"id\":7,\"username\":\"Pepe\",\"identity\":{\"badges\":[{\"type\":\"" + badge + "\"}]}}}}";
            Assert.AreEqual(KickProtocol.FrameKind.Chat, KickProtocol.ParseFrame(frame, out _, out _, out _, out bool mod, out bool sub));
            Assert.AreEqual((false, expected), (mod, sub));
        }
    }
}
