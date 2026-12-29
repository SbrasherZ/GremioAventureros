using System;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class SituationTests
    {
        [Test]
        public void EachConditionReadsTheGameAsItIs()
        {
            var g = new Guild();
            var a = new Adventurer("Mira") { Gender = Gender.Female, Level = 2, Traits = new System.Collections.Generic.List<string> { "glutton" } };
            var b = new Adventurer("Ren") { Level = BossXp.MaxLevel };
            g.Adventurers.Add(a);
            g.Adventurers.Add(b);
            g.EnsureNames();
            bool Holds(string s) => Situations.Hold(s, g, a, b);

            Assert.IsTrue(Holds("apodo,otro:apodo"));
            Assert.IsFalse(Holds("apreton"));
            Assert.IsTrue(Holds("no:apreton"));
            g.ShakeHands(a);
            Assert.IsTrue(Holds("apreton,no:otro:apreton"));
            Assert.IsTrue(Holds("novato"));
            Assert.IsTrue(Holds("otro:tope,otro:definitiva,hayTope"));
            Assert.IsFalse(Holds("tope"));
            Assert.IsTrue(Holds("rasgo:glutton"));
            Assert.IsFalse(Holds("otro:rasgo:glutton"));
            Assert.IsFalse(Holds("puertaCerrada"));
            g.HallDoorClosed = true;
            Assert.IsTrue(Holds("puertaCerrada"));
            Assert.IsFalse(Holds("tiendaArmaduras"));
            g.CrownArmourPack = true;
            Assert.IsTrue(Holds("tiendaArmaduras"));
            Assert.IsTrue(Holds("uniforme"));
            a.Armour[(int)GearSlot.Chest] = GearItem.OfArmour(GearSlot.Chest, Armour.Leather, Rarity.Rare, 1);
            Assert.IsTrue(Holds("armadura,cuero,zarza,no:halcon,no:uniforme"));
            a.Armour[(int)GearSlot.Head] = GearItem.OfArmour(GearSlot.Head, Armour.Cloth, Rarity.Common, 1);
            Assert.IsTrue(Holds("sombrero,tela"));
            Assert.IsFalse(Holds("armado"));
            a.Equip(WeaponGenerator.Generate(WeaponFamily.Bow, 3, null, Rarity.Common));
            Assert.IsTrue(Holds("armado,arco,no:ballesta"));
            g.Kingdom = KingdomId.Ascuria;
            Assert.IsTrue(Holds("reino:Ascuria"));
            Assert.IsTrue(Holds("jefe,no:jugador"));
            Assert.IsFalse(Holds("hayViewers"));
            b.ViewerId = "9";
            Assert.IsTrue(Holds("hayViewers,otro:viewer"));
            Assert.IsFalse(Holds("algoQueNoExiste"), "an unknown condition never holds");
            Assert.IsFalse(Situations.Hold("otro:viewer", g, a, null));
        }

        [Test]
        public void UnknownConditionsAreCaught()
        {
            Assert.IsTrue(Situations.Known("apodo, no:otro:rasgo:coward, reino:Ondar"));
            Assert.IsFalse(Situations.Known("apodos"));
            Assert.IsFalse(Situations.Known("reino:Narnia"));
            Assert.IsFalse(Situations.Known("otro:puertaCerrada"));
            Assert.IsFalse(Situations.Known(""));
        }

        // A talk about one's partner is for somebody else, not for the partner.
        [Test]
        public void NobodyTellsThePartnerAboutThePartner()
        {
            var g = new Guild();
            Adventurer a = new Adventurer("Ana") { Gender = Gender.Female }, b = new Adventurer("Beto") { Gender = Gender.Male }, c = new Adventurer("Caro");
            g.Adventurers.AddRange(new[] { a, b, c });
            g.SetAffinity(a, b, 100);
            Assert.AreEqual(Guild.Couple, g.ApplyChat(a, b, ChatTone.Positive));
            Assert.AreSame(b, g.PartnerOf(a));
            Assert.IsTrue(Situations.Hold("pareja", g, a, c));
            Assert.IsFalse(Situations.Hold("pareja", g, a, b));
            Assert.IsFalse(Situations.Hold("no:pareja", g, a, b));
        }

        // Left waiting at the counter is no refused contract.
        [Test]
        public void ARefusalWithNoContractIsNotToldAsOne()
        {
            var g = new Guild();
            var a = new Adventurer("Ana");
            var ctx = new TalkContext(g, a);
            a.Memories.Add(MemoryKind.RefusedByBoss, Memory.BossId, null, g.Day, Feeling.Grudge, HandSaleTuning.ForgottenWeight);
            Assert.IsFalse(ctx.HasMemory("RefusedByBoss"));
            a.Memories.Add(MemoryKind.RefusedByBoss, Memory.BossId, "Cueva", g.Day, Feeling.Grudge, 1);
            Assert.IsTrue(ctx.HasMemory("RefusedByBoss"));
        }

        [Test]
        public void ATalkAboutASituationOnlyComesUpWhileItHolds()
        {
            Conversations.Clear();
            try
            {
                Conversations.Add(Conversations.Parse("{\"conversaciones\":[{\"tema\":\"a\",\"tono\":\"Neutral\",\"lineas\":[\"plain\",\"x\"]},"
                    + "{\"tema\":\"a\",\"tono\":\"Neutral\",\"situacion\":\"puertaCerrada\",\"lineas\":[\"door\",\"x\"]}]}"));
                var g = new Guild();
                var a = new Adventurer("Mira");
                var ctx = new TalkContext(g, a, new Adventurer("Ren"));
                var rng = new Random(3);
                int Doors() => Enumerable.Range(0, 200).Count(_ => Conversations.Pick(ChatTone.Neutral, 0, "", "", rng, ctx.HasNeed, ctx.HasMemory, ctx.HasSituation).lineas[0] == "door");
                Assert.AreEqual(0, Doors());
                g.HallDoorClosed = true;
                Assert.That(Doors(), Is.InRange(50, 130));
                Assert.AreEqual("plain", Conversations.Pick(ChatTone.Neutral, 0, "", "", rng).lineas[0], "nobody to ask: never");
            }
            finally { Conversations.Clear(); }
        }
    }
}
