using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace AdventurersGuild.Core.Tests
{
    public class LetterTests
    {
        static ErrandLibrary RealLibrary()
        {
            string dir = Directory.Exists("Assets/Resources/Encargos")
                ? "Assets/Resources/Encargos"
                : Path.Combine(Application.dataPath, "Resources", "Encargos");
            var files = Directory.GetFiles(dir, "*.json").OrderBy(p => p, StringComparer.Ordinal).ToArray();
            Assert.IsNotEmpty(files, "Expected JSON files under Resources/Encargos");
            return ErrandLibrary.Parse(files.Select(File.ReadAllText));
        }

        static NarrativeData RealStory()
        {
            string path = File.Exists("Assets/Resources/Narrativa.json")
                ? "Assets/Resources/Narrativa.json"
                : Path.Combine(Application.dataPath, "Resources", "Narrativa.json");
            return NarrativeData.Parse(File.ReadAllText(path));
        }

        static string ContractName(Rank tier, bool dungeon, bool night) =>
            (night ? "Nocturna " : "") + (dungeon ? $"Mazmorra {tier}" : $"Encargo {tier}");

        static Guild MakeGuildWithSeed(int seed, int copper = 2000)
        {
            var story = RealStory();
            var baseGuild = new Guild { Copper = copper, Story = story, Errands = RealLibrary() };
            var data = SaveFormat.Capture(baseGuild);
            data.MarketSeed = seed;
            var g = SaveFormat.Restore(data, story);
            g.Errands = baseGuild.Errands;
            return g;
        }

        static Letter CreateSampleRequest(Guild g, string resourceId = Guild.WoodId, int count = 10, int offer = 360, int dueDay = 8)
        {
            var l = new Letter
            {
                Id = g.NextLetterId++,
                Kind = LetterKind.Request,
                State = LetterState.Unread,
                FromName = "Maese Corwin",
                FromTitle = "el herrero",
                ToName = "Jefe del Gremio",
                Subject = "Pedido de madera",
                Body = "Necesitamos material.",
                ResourceId = resourceId,
                Count = count,
                Offer = offer,
                ArrivalDay = g.Day,
                DueDay = dueDay,
            };
            g.Letters.Add(l);
            return l;
        }

        [Test]
        public void DailyLettersDoNotArriveBeforeDayTwoAreDeterministicAndRespectPendingCap()
        {
            var g1 = MakeGuildWithSeed(77);
            var g2 = MakeGuildWithSeed(77);

            // Day 0 and Day 1: no requests may arrive.
            g1.RollDailyLetters(new Random(5));
            Assert.IsEmpty(g1.Letters);

            g1.Advance(0, new Random(10), ContractName); // starts Day 1
            g2.Advance(0, new Random(10), ContractName);
            Assert.AreEqual(1, g1.Day);
            Assert.IsEmpty(g1.Letters);
            g1.RollDailyLetters(new Random(5));
            Assert.IsEmpty(g1.Letters);

            // Day 2+: deterministic across identical guilds and capped at MaxUnreadRequests.
            for (int day = 2; day <= 25; day++)
            {
                g1.Advance(Guild.DaySeconds, new Random(10 + day), ContractName);
                g2.Advance(Guild.DaySeconds, new Random(10 + day), ContractName);
                Assert.LessOrEqual(g1.PendingRequestCount, LetterTuning.MaxUnreadRequests);
            }

            Assert.IsNotEmpty(g1.Letters);
            Assert.AreEqual(g1.Letters.Count, g2.Letters.Count);
            for (int i = 0; i < g1.Letters.Count; i++)
            {
                Assert.AreEqual(g1.Letters[i].ResourceId, g2.Letters[i].ResourceId);
                Assert.AreEqual(g1.Letters[i].Count, g2.Letters[i].Count);
                Assert.AreEqual(g1.Letters[i].Offer, g2.Letters[i].Offer);
                Assert.AreEqual(g1.Letters[i].FromName, g2.Letters[i].FromName);
                Assert.IsNotNull(g1.Story.FindResource(g1.Letters[i].ResourceId));
                Assert.AreEqual(g1.Letters[i].ArrivalDay + LetterTuning.DueDays, g1.Letters[i].DueDay);
                Assert.That(g1.Letters[i].Count, Is.InRange(LetterTuning.MinCount, LetterTuning.MaxCountCap));
            }
        }

        [Test]
        public void ReadAcceptDeclineAndMaxAcceptedLimitBehaveProperly()
        {
            var g = MakeGuildWithSeed(1);
            g.Day = 3;
            g.Reputation = 20;

            var l1 = CreateSampleRequest(g, dueDay: 9);
            var l2 = CreateSampleRequest(g, dueDay: 9);
            var l3 = CreateSampleRequest(g, dueDay: 9);
            var l4 = CreateSampleRequest(g, dueDay: 9);
            var l5 = CreateSampleRequest(g, dueDay: 9);

            Assert.IsTrue(g.ReadLetter(l1.Id));
            Assert.AreEqual(LetterState.Read, l1.State);
            Assert.IsFalse(g.ReadLetter(l1.Id));

            Assert.IsTrue(g.AcceptLetter(l1.Id));
            Assert.IsTrue(g.AcceptLetter(l2.Id));
            Assert.IsTrue(g.AcceptLetter(l3.Id));

            // 4th accept blocked by MaxAccepted = 3.
            Assert.IsNotNull(g.AcceptLetterBlocker(l4.Id));
            Assert.IsFalse(g.AcceptLetter(l4.Id));
            Assert.AreEqual(LetterState.Unread, l4.State);

            // Decline has no penalty.
            Assert.IsTrue(g.DeclineLetter(l5.Id));
            Assert.AreEqual(LetterState.Declined, l5.State);
            Assert.AreEqual(20, g.Reputation);
        }

        [Test]
        public void PostLetterErrandEnforcesPayCapTemplateMatchAndLinksMission()
        {
            var g = MakeGuildWithSeed(11, copper: 1000);
            g.Day = 3;
            var letter = CreateSampleRequest(g, Guild.WoodId, count: 12, offer: 200, dueDay: 9);

            // Must be accepted before posting.
            Assert.IsNull(g.PostLetterErrand(letter.Id, "acopio_madera", Rank.F, 100));

            Assert.IsTrue(g.AcceptLetter(letter.Id));

            // Wrong template for madera_roble.
            Assert.IsNotNull(g.PostLetterErrandBlocker(letter.Id, "acopio_piedra", Rank.F, 100));
            Assert.IsNull(g.PostLetterErrand(letter.Id, "acopio_piedra", Rank.F, 100));

            // Pay above 85% margin cap (200 * 0.85 = 170).
            Assert.IsNotNull(g.PostLetterErrandBlocker(letter.Id, "acopio_madera", Rank.F, 171));
            Assert.IsNull(g.PostLetterErrand(letter.Id, "acopio_madera", Rank.F, 171));

            // Valid post at max margin (170).
            var m = g.PostLetterErrand(letter.Id, "acopio_madera", Rank.F, 170, minParty: 2);
            Assert.IsNotNull(m);
            Assert.AreEqual(LetterState.Posted, letter.State);
            Assert.AreEqual(m.MissionId, letter.MissionLink);
            Assert.IsTrue(m.Custom);
            Assert.IsTrue(m.DeliverToGuild);
            Assert.AreEqual(letter.Id, m.LetterId);
            Assert.AreEqual(12, m.Errand.Goals[0].Count);
            Assert.AreEqual(830, g.Copper);
        }

        [Test]
        public void FulfillLetterTakesStockPaysOfferAddsReputationAndQueuesNextDayReply()
        {
            var g = MakeGuildWithSeed(22, copper: 300);
            g.Day = 4;
            var letter = CreateSampleRequest(g, Guild.WoodId, count: 10, offer: 360, dueDay: 10);
            Assert.IsTrue(g.AcceptLetter(letter.Id));

            // Insufficient stock fails cleanly.
            g.Stock[Guild.WoodId] = 4;
            Assert.IsFalse(g.FulfillLetter(letter.Id));
            Assert.AreEqual(300, g.Copper);

            g.Stock[Guild.WoodId] = 15;
            int repBefore = g.Reputation;
            Assert.IsTrue(g.FulfillLetter(letter.Id));

            Assert.AreEqual(LetterState.Filled, letter.State);
            Assert.AreEqual(5, g.Stock[Guild.WoodId]);
            Assert.AreEqual(660, g.Copper);
            Assert.AreEqual(repBefore + LetterTuning.FilledReputation, g.Reputation);

            // Reply arrives the next day.
            Assert.IsFalse(g.Letters.Any(l => l.Kind == LetterKind.Reply));
            g.Advance(Guild.DaySeconds, new Random(1), ContractName);
            var reply = g.Letters.FirstOrDefault(l => l.Kind == LetterKind.Reply);
            Assert.IsNotNull(reply);
            Assert.AreEqual(LetterState.Unread, reply.State);
            Assert.That(reply.Body, Does.Contain("Gracias").IgnoreCase);
        }

        [Test]
        public void ExpiryCancelsUnstartedLinkedCustomMissionAndRefundsWithoutPenalty()
        {
            var g = MakeGuildWithSeed(33, copper: 1000);
            g.Advance(0, new Random(1), ContractName); // Day 1
            int repBefore = g.Reputation;

            var duePosted = CreateSampleRequest(g, Guild.WoodId, count: 10, offer: 300, dueDay: 1);
            Assert.IsTrue(g.AcceptLetter(duePosted.Id));
            var unstartedMission = g.PostLetterErrand(duePosted.Id, "acopio_madera", Rank.F, 120);
            Assert.AreEqual(880, g.Copper);

            var takenPosted = CreateSampleRequest(g, Guild.StoneId, count: 10, offer: 300, dueDay: 1);
            Assert.IsTrue(g.AcceptLetter(takenPosted.Id));
            var awayMission = g.PostLetterErrand(takenPosted.Id, "acopio_piedra", Rank.F, 100);
            Assert.AreEqual(780, g.Copper);
            g.Away.Add(new AwayParty { Mission = awayMission });

            g.Advance(Guild.DaySeconds, new Random(2), ContractName); // Day 2 > DueDay 1

            Assert.AreEqual(LetterState.Expired, duePosted.State);
            Assert.IsFalse(g.Board.Contains(unstartedMission));
            Assert.AreEqual(0, unstartedMission.Escrow);

            Assert.AreEqual(LetterState.Expired, takenPosted.State);
            Assert.AreEqual(100, awayMission.Escrow, "away mission keeps its escrow until settled");

            Assert.AreEqual(900, g.Copper, "only unstarted mission's 120 escrow is refunded");
            Assert.AreEqual(repBefore, g.Reputation, "expiring letters causes no reputation penalty");
        }

        [Test]
        public void SendNoteRequiresMetAdventurerRespectsCooldownTakesGiftAndRepliesNextDay()
        {
            var g = MakeGuildWithSeed(44, copper: 200);
            g.Day = 2;
            var adv = new Adventurer("Kira", Rank.F) { Copper = 10 };
            g.Adventurers.Add(adv);

            // Unmet adventurer blocked.
            Assert.IsNotNull(g.SendNote(adv, LetterTuning.NoteKindGreeting));
            Assert.AreEqual(-1, adv.LastNoteDay);
            Assert.AreEqual(0, adv.BossRelation);

            adv.Met = true;

            // Gift bounds and copper check.
            Assert.IsNotNull(g.SendNote(adv, LetterTuning.NoteKindGift, LetterTuning.MaxGift + 1));
            g.Copper = 15;
            Assert.IsNotNull(g.SendNote(adv, LetterTuning.NoteKindGift, 30));
            g.Copper = 200;

            // Valid gift takes copper, boosts relation +2, sets cooldown.
            Assert.IsNull(g.SendNote(adv, LetterTuning.NoteKindGift, 40));
            Assert.AreEqual(160, g.Copper);
            Assert.AreEqual(50, adv.Copper);
            Assert.AreEqual(LetterTuning.RegaloRelation, g.RelationWithPlayer(adv));
            Assert.AreEqual(2, adv.LastNoteDay);

            // Blocked during cooldown (Day 2, 3, 4).
            Assert.IsNotNull(g.SendNote(adv, LetterTuning.NoteKindGreeting));
            g.Advance(Guild.DaySeconds, new Random(1), ContractName); // Day 3
            var reply = g.Letters.FirstOrDefault(l => l.Kind == LetterKind.Reply);
            Assert.IsNotNull(reply);
            Assert.That(reply.Body, Does.Contain("Kira"));

            Assert.IsNotNull(g.SendNote(adv, LetterTuning.NoteKindGreeting)); // Day 3 (elapsed 1)
            g.Advance(Guild.DaySeconds, new Random(2), ContractName); // Day 4
            Assert.IsNotNull(g.SendNote(adv, LetterTuning.NoteKindGreeting)); // Day 4 (elapsed 2)
            g.Advance(Guild.DaySeconds, new Random(3), ContractName); // Day 5 (elapsed 3)

            // Cooldown elapsed: greeting allowed (the relation cools a little each day, so compare with just before).
            int before = g.RelationWithPlayer(adv);
            Assert.IsNull(g.SendNote(adv, LetterTuning.NoteKindGreeting));
            Assert.AreEqual(before + LetterTuning.SaludoRelation, g.RelationWithPlayer(adv));
        }

        [Test]
        public void SaveRoundTripPreservesLettersPendingRepliesAndNoteCooldowns()
        {
            var g = MakeGuildWithSeed(55, copper: 500);
            g.Day = 3;
            var adv = new Adventurer("Taro", Rank.F) { Met = true };
            g.Adventurers.Add(adv);

            var req = CreateSampleRequest(g, Guild.WoodId, count: 8, offer: 290, dueDay: 9);
            Assert.IsTrue(g.AcceptLetter(req.Id));
            Assert.IsNull(g.SendNote(adv, LetterTuning.NoteKindOfferErrand));

            string json = SaveFormat.Write(SaveFormat.Capture(g));
            var loaded = SaveFormat.Restore(SaveFormat.Read(json), g.Story);
            loaded.Errands = g.Errands;

            Assert.AreEqual(2, loaded.Letters.Count);
            Assert.AreEqual(LetterState.Accepted, loaded.FindLetter(req.Id).State);
            Assert.AreEqual(1, loaded.PendingReplies.Count);
            Assert.AreEqual(3, loaded.Adventurers[0].LastNoteDay);

            // Still respects cooldown after load and delivers queued reply next dawn.
            Assert.IsNotNull(loaded.SendNote(loaded.Adventurers[0], LetterTuning.NoteKindGreeting));
            loaded.Advance(Guild.DaySeconds, new Random(1), ContractName);
            var reply = loaded.Letters.FirstOrDefault(l => l.Kind == LetterKind.Reply);
            Assert.IsNotNull(reply);
            Assert.That(reply.Body, Does.Contain("Taro"));
        }
    }
}
