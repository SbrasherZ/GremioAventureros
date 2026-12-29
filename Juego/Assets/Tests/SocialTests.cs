using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class SocialTests
    {
        static NarrativeData Data(params Trait[] traits) => NarrativeData.Parse("{}").With(traits);

        static Adventurer Person(string name, Gender gender, params string[] traits) =>
            new Adventurer(name) { Gender = gender, Traits = traits.Length > 0 ? traits.ToList() : null };

        static Adventurer ManWithSameGenderPref(string prefix, bool likesSame)
        {
            for (int i = 0; i < 10000; i++)
            {
                var a = new Adventurer($"{prefix}_{i}") { Gender = Gender.Male };
                if (Guild.LikesSameGender(a) == likesSame) return a;
            }
            Assert.Fail($"Could not find a name with LikesSameGender == {likesSame}");
            return null;
        }

        static Adventurer WomanWithSameGenderPref(string prefix, bool likesSame)
        {
            for (int i = 0; i < 10000; i++)
            {
                var a = new Adventurer($"{prefix}_{i}") { Gender = Gender.Female };
                if (Guild.LikesSameGender(a) == likesSame) return a;
            }
            Assert.Fail($"Could not find a name with LikesSameGender == {likesSame}");
            return null;
        }

        [Test]
        public void PositiveChatsRaiseAffinityAndNegativeLowerIt()
        {
            var g = new Guild();
            var a = Person("Aldric", Gender.Male);
            var b = Person("Bram", Gender.Male);

            g.ApplyChat(a, b, ChatTone.Positive);
            Assert.AreEqual(Guild.ChatPositive, g.Affinity(a, b));

            g.ApplyChat(a, b, ChatTone.Neutral);
            Assert.AreEqual(Guild.ChatPositive + Guild.ChatNeutral, g.Affinity(a, b));

            g.ApplyChat(a, b, ChatTone.Negative);
            Assert.AreEqual(Guild.ChatPositive + Guild.ChatNeutral + Guild.ChatNegative, g.Affinity(a, b));
        }

        [Test]
        public void HighAffinityRollsMorePositiveThanLowOverSeededRolls()
        {
            var g = new Guild();
            var a = Person("Aldric", Gender.Male);
            var b = Person("Elena", Gender.Female);

            int highPos = 0, lowPos = 0;
            g.SetAffinity(a, b, 80);
            var rngHigh = new Random(12345);
            for (int i = 0; i < 1000; i++)
                if (g.RollTone(a, b, rngHigh) == ChatTone.Positive) highPos++;

            g.SetAffinity(a, b, -80);
            var rngLow = new Random(12345);
            for (int i = 0; i < 1000; i++)
                if (g.RollTone(a, b, rngLow) == ChatTone.Positive) lowPos++;

            Assert.Greater(highPos, lowPos * 2);

            // Clashing and liked traits also shift the rolled tone distribution.
            var socialData = Data(
                new Trait { Id = "warm", Likes = new[] { "kind" } },
                new Trait { Id = "kind" },
                new Trait { Id = "grumpy", Clashes = new[] { "loud" } },
                new Trait { Id = "loud" });
            var liked = new Guild { Story = socialData };
            var x = Person("X", Gender.Male, "warm");
            var y = Person("Y", Gender.Female, "kind");
            var z = Person("Z", Gender.Male, "grumpy");
            var w = Person("W", Gender.Female, "loud");
            int likedPos = 0, clashedNeg = 0, neutralNeg = 0;
            var r1 = new Random(77);
            var r2 = new Random(77);
            var r3 = new Random(77);
            for (int i = 0; i < 1000; i++)
            {
                if (liked.RollTone(x, y, r1) == ChatTone.Positive) likedPos++;
                if (liked.RollTone(z, w, r2) == ChatTone.Negative) clashedNeg++;
                if (liked.RollTone(x, z, r3) == ChatTone.Negative) neutralNeg++;
            }
            Assert.Greater(likedPos, 400);
            Assert.Greater(clashedNeg, neutralNeg);
        }

        [Test]
        public void CoupleFormsOnlyWhenAttractedBothWays()
        {
            var man = ManWithSameGenderPref("m_opp", false);
            var woman = WomanWithSameGenderPref("w_opp", false);
            var gayMan1 = ManWithSameGenderPref("m_same1", true);
            var gayMan2 = ManWithSameGenderPref("m_same2", true);
            var straightMan = ManWithSameGenderPref("m_str", false);

            Assert.IsTrue(Guild.Attracted(man, woman) && Guild.Attracted(woman, man));
            Assert.IsFalse(Guild.Attracted(straightMan, gayMan1));
            Assert.IsTrue(Guild.Attracted(gayMan1, gayMan2) && Guild.Attracted(gayMan2, gayMan1));

            var g = new Guild();
            g.SetAffinity(man, woman, Guild.CoupleAffinity - Guild.ChatPositive);
            string momentMW = g.ApplyChat(man, woman, ChatTone.Positive);
            Assert.AreEqual(Guild.Couple, momentMW);
            Assert.AreEqual(woman, g.PartnerOf(man));
            Assert.AreEqual(man, g.PartnerOf(woman));

            // Two men who do not like the same gender never form a couple.
            g.SetAffinity(man, straightMan, Guild.CoupleAffinity - Guild.ChatPositive);
            string momentMS = g.ApplyChat(man, straightMan, ChatTone.Positive);
            Assert.AreNotEqual(Guild.Couple, momentMS);
            Assert.IsNull(g.PartnerOf(straightMan));

            // One likes same gender and the other does not: no couple.
            g.SetAffinity(gayMan1, straightMan, Guild.CoupleAffinity - Guild.ChatPositive);
            string momentMixed = g.ApplyChat(gayMan1, straightMan, ChatTone.Positive);
            Assert.AreNotEqual(Guild.Couple, momentMixed);
            Assert.IsNull(g.PartnerOf(gayMan1));

            // Two men who both like the same gender form a couple.
            g.SetAffinity(gayMan1, gayMan2, Guild.CoupleAffinity - Guild.ChatPositive);
            string momentGG = g.ApplyChat(gayMan1, gayMan2, ChatTone.Positive);
            Assert.AreEqual(Guild.Couple, momentGG);
            Assert.AreEqual(gayMan2, g.PartnerOf(gayMan1));
            Assert.AreEqual(gayMan1, g.PartnerOf(gayMan2));
        }

        [Test]
        public void CouplesSurviveSaveAndLoadAndOlderSavesLoadNone()
        {
            var g = new Guild();
            var a = ManWithSameGenderPref("save_m", false);
            var b = WomanWithSameGenderPref("save_w", false);
            g.Adventurers.AddRange(new[] { a, b });
            g.SetAffinity(a, b, Guild.CoupleAffinity);
            Assert.AreEqual(Guild.Couple, g.ApplyChat(a, b, ChatTone.Positive));

            string json = SaveFormat.Write(SaveFormat.Capture(g));
            var loaded = SaveFormat.Restore(SaveFormat.Read(json));
            Assert.AreEqual(loaded.Adventurers[1], loaded.PartnerOf(loaded.Adventurers[0]));
            Assert.AreEqual(loaded.Adventurers[0], loaded.PartnerOf(loaded.Adventurers[1]));

            var oldData = SaveFormat.Capture(g);
            oldData.Version = 27;
            var loadedOld = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(oldData)));
            Assert.IsNull(loadedOld.PartnerOf(loadedOld.Adventurers[0]));
            Assert.IsEmpty(loadedOld.Couples().ToList());
        }

        [Test]
        public void CoupleBreaksUpBelowFriendAffinityAndForgetDropsCouple()
        {
            var g = new Guild();
            var a = ManWithSameGenderPref("brk_m", false);
            var b = WomanWithSameGenderPref("brk_w", false);
            g.Adventurers.AddRange(new[] { a, b });
            g.SetAffinity(a, b, Guild.CoupleAffinity);
            Assert.AreEqual(Guild.Couple, g.ApplyChat(a, b, ChatTone.Positive));

            // Drop affinity just above FriendAffinity: still a couple.
            g.SetAffinity(a, b, Guild.FriendAffinity - Guild.ChatNegative); // one negative chat leaves it exactly at FriendAffinity
            Assert.AreNotEqual(Guild.Breakup, g.ApplyChat(a, b, ChatTone.Negative));
            Assert.AreEqual(b, g.PartnerOf(a));

            // Drop below FriendAffinity: breakup!
            string breakup = g.ApplyChat(a, b, ChatTone.Negative);
            Assert.AreEqual(Guild.Breakup, breakup);
            Assert.IsNull(g.PartnerOf(a));
            Assert.IsNull(g.PartnerOf(b));

            // Re-form couple and verify Forget drops it.
            g.SetAffinity(a, b, Guild.CoupleAffinity);
            Assert.AreEqual(Guild.Couple, g.ApplyChat(a, b, ChatTone.Positive));
            Assert.AreEqual(b, g.PartnerOf(a));

            g.Forget(a);
            Assert.IsNull(g.PartnerOf(a));
            Assert.IsNull(g.PartnerOf(b));
            Assert.IsEmpty(g.Couples().ToList());
        }

        [Test]
        public void FriendsAndRivalsReflectThresholdsAndSmallTalkCoversTones()
        {
            var g = new Guild();
            var a = Person("A", Gender.Male);
            var friend = Person("Friend", Gender.Female);
            var rival = Person("Rival", Gender.Male);
            var neutral = Person("Neutral", Gender.Female);

            g.SetAffinity(a, friend, Guild.FriendAffinity);
            g.SetAffinity(a, rival, Guild.RivalAffinity);
            g.SetAffinity(a, neutral, 10);

            CollectionAssert.AreEqual(new[] { friend }, g.FriendsOf(a).ToList());
            CollectionAssert.AreEqual(new[] { rival }, g.RivalsOf(a).ToList());

            var rng = new Random(9);
            foreach (ChatTone tone in Enum.GetValues(typeof(ChatTone)))
                Assert.IsFalse(string.IsNullOrEmpty(SmallTalk.Line(tone, rng)));
        }

        [Test]
        public void SmallTalkLinesAreWellFormedAndSlotsAreFilled()
        {
            var all = new[] { SmallTalk.Lines, SmallTalk.PositiveLines, SmallTalk.NegativeLines, SmallTalk.MissionLines, SmallTalk.StrollLines, SmallTalk.SunnyStrollLines, SmallTalk.BackLines, SmallTalk.WonBackLines };
            foreach (var arr in all)
                foreach (var line in arr)
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(line));
                    Assert.LessOrEqual(line.Length, 110, line);
                }
            Assert.GreaterOrEqual(SmallTalk.Lines.Length + SmallTalk.PositiveLines.Length + SmallTalk.NegativeLines.Length + SmallTalk.MissionLines.Length, 280);

            var rng = new Random(5);
            for (int i = 0; i < 2000; i++)
            {
                foreach (ChatTone tone in Enum.GetValues(typeof(ChatTone)))
                    StringAssert.DoesNotContain("{", SmallTalk.Line(tone, rng, "a", i % 2 == 0 ? "Lía" : null, i % 3 == 0 ? "Cueva" : null));
                StringAssert.DoesNotContain("{", SmallTalk.Stroll(rng, "a"));
                StringAssert.DoesNotContain("{", SmallTalk.Back(rng, "a"));
            }
        }

        // Someone carried in after a defeat said "Misión cumplida", and the sun shone at midnight.
        [Test]
        public void NobodyBoastsAfterADefeatNorPraisesTheSunAtNight()
        {
            var rng = new Random(5);
            var won = new HashSet<string>();
            for (int i = 0; i < 2000; i++)
            {
                CollectionAssert.DoesNotContain(SmallTalk.WonBackLines, SmallTalk.Back(rng));
                CollectionAssert.DoesNotContain(SmallTalk.SunnyStrollLines, SmallTalk.Stroll(rng));
                won.Add(SmallTalk.Back(rng, won: true));
                won.Add(SmallTalk.Stroll(rng, sunny: true));
            }
            CollectionAssert.IsSubsetOf(SmallTalk.WonBackLines, won);
            CollectionAssert.IsSubsetOf(SmallTalk.SunnyStrollLines, won);
        }

        // The hall's talks rolled the tone apart and never told anything: nobody heard of a place from anybody.
        [Test]
        public void InTheHallsTalksSomebodyTellsWhatTheyLived()
        {
            var g = new Guild { Day = 5 };
            Adventurer mira = new Adventurer("Mira"), ren = new Adventurer("Ren");
            g.Adventurers.Add(mira);
            g.Adventurers.Add(ren);
            mira.Memories.Add(MemoryKind.MissionLost, "Ren", "La Cripta", g.Day, Feeling.Shame, MemoryWeights.MissionLost); // they were together: no news
            var rng = new Random(3);
            for (int i = 0; i < 40; i++) g.ApplyChat(mira, ren, ChatTone.Neutral, rng);
            Assert.IsFalse(ren.Memories.Entries.Exists(m => m.HeardFrom == "Mira"));
            mira.Memories.Add(MemoryKind.MissionLost, null, "Mina Vieja", g.Day, Feeling.Shame, MemoryWeights.MissionLost);
            for (int i = 0; i < 40; i++) g.ApplyChat(mira, ren, ChatTone.Neutral, rng);
            Assert.IsTrue(ren.Memories.Entries.Exists(m => m.HeardFrom == "Mira" && m.Place == "Mina Vieja"));
        }

        // A mate told them three falls beside the Boss, and a neighbour who never went out with them shut the door.
        [Test]
        public void WhatOthersLivedWithTheBossIsNotOnesOwnAndIsNotToldBack()
        {
            var g = new Guild();
            var ana = new Adventurer("Ana");
            var beto = new Adventurer("Beto");
            g.Adventurers.Add(ana);
            g.Adventurers.Add(beto);
            foreach (var place in new[] { "Cueva", "Cripta", "Bosque" })
                ana.Memories.Add(MemoryKind.NearDeath, Memory.BossId, place, g.Day, Feeling.Fear, MemoryWeights.NearDeath);
            var rng = new Random(5);
            for (int i = 0; i < 40; i++)
            {
                g.ApplyChat(ana, beto, ChatTone.Positive, rng);
                g.ApplyChat(beto, ana, ChatTone.Positive, rng);
            }
            Assert.IsTrue(beto.Memories.Entries.Any(m => m.HeardFrom == "Ana" && m.Other == Memory.BossId), "she told it");
            Assert.AreEqual(0, DoorKnock.Regard(beto));
            Assert.IsFalse(ana.Memories.Entries.Any(m => m.HeardFrom == "Beto" && m.Other == Memory.BossId), "her own story, told back to her");
        }
    }
}
