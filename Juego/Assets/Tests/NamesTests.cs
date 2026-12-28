using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class NamesTests
    {
        static readonly string[] Traits = { "coward", "reckless", "greedy", "loyal", "glutton", "lazy", "braggart", "proud", "spiteful", "optimist", "doomsayer", "lucky", "protector", "loner", "nostalgic", "knowitall" };

        [Test]
        public void AliasesComeInThousandsFitAndRepeatForTheSameSeed()
        {
            var made = new HashSet<string>();
            for (int seed = 0; seed < 20000; seed++)
            {
                var gender = (Gender)(seed % 2);
                var c = (AdventurerClass)(seed % 8);
                var traits = new[] { Traits[seed % Traits.Length] };
                string Roll() => AliasGen.Make(new Random(seed), gender, c, traits, (KingdomId)(seed % 6), null, Names[seed % Names.Length]);
                string alias = Roll();
                Assert.AreEqual(alias, Roll(), "same seed, same alias");
                Assert.LessOrEqual(alias.Length, AliasGen.MaxLength, alias);
                Assert.IsTrue(char.IsUpper(alias[0]) || alias.StartsWith("el ") || alias.StartsWith("la ") || Regex.IsMatch(alias, "^x[A-Z]\\w+x$"), alias);
                Assert.AreNotEqual(Names[seed % Names.Length], alias, "a nickname, not the name itself");
                made.Add(alias);
            }
            Assert.Greater(made.Count, 5000);
        }

        [Test]
        public void AliasesAgreeWithTheirNounOrTheirOwner()
        {
            for (int seed = 0; seed < 5000; seed++)
            {
                string his = AliasGen.Make(new Random(seed), Gender.Male, null, null, KingdomId.None), hers = AliasGen.Make(new Random(seed), Gender.Female, null, null, KingdomId.None);
                Assert.IsFalse(his.StartsWith("la "), his);
                Assert.IsFalse(hers.StartsWith("el "), hers);
                foreach (string a in new[] { his, hers })
                {
                    Assert.IsFalse(Regex.IsMatch(a, "^(Garra|Zarpa|Pluma|Sombra|Espada|Torre|Flecha|Luz|Loba|Osa|Leona|Garza) \\w+o$"), a);
                    Assert.IsFalse(Regex.IsMatch(a, "^(Colmillo|Trueno|Viento|Escudo|Puño|Arco|Lobo|Oso|Ciervo|Cuervo) (?!de)\\w+a$"), a);
                    Assert.IsFalse(a.StartsWith("Zorr"), "the fox only with its place: " + a);
                }
            }
        }

        static readonly string[] Names = { "Aldric", "Tobias", "Haruto", "Dorian", "Bram", "Ren", "Mira", "Kaede", "Lyra", "Yuki", "Elise", "Marric", "Corwen", "Aldric 2" };

        [Test]
        public void NicknamesComeInEveryStyleAndTraitsPullTowardsTheirs()
        {
            int With(string[] traits, Func<string, bool> of)
            {
                int n = 0;
                for (int seed = 0; seed < 4000; seed++)
                    if (of(AliasGen.Make(new Random(seed), (Gender)(seed % 2), (AdventurerClass)(seed % 8), traits, KingdomId.None, null, "Mira"))) n++;
                return n;
            }
            bool Spaced(string a) => a.Contains(" ");
            bool Handle(string a) => Regex.IsMatch(a, "[_0-9]|^x[A-Z]|[a-z][A-Z]");
            bool Pet(string a) => a == "Mirita" || a == "Mirito" || a == "Miri";
            Assert.That(With(null, Spaced), Is.InRange(1200, 1700), "about a third keep two or three words");
            Assert.That(With(null, Handle), Is.InRange(450, 800));
            Assert.That(With(null, Pet), Is.InRange(250, 550));
            Assert.Greater(With(new[] { "braggart" }, Handle), With(null, Handle) * 1.4);
            Assert.Greater(With(new[] { "optimist" }, Pet), With(null, Pet) * 1.4);
        }

        static Guild With(params Adventurer[] people)
        {
            var g = new Guild();
            g.Adventurers.AddRange(people);
            return g;
        }

        [Test]
        public void EveryNpcGetsAUniqueAliasAndASurnameAndViewersAndThePlayerDoNot()
        {
            var g = new Guild();
            var used = new HashSet<string>();
            var rng = new Random(5);
            for (int i = 0; i < 300; i++)
            {
                string name = NameGen.Make(rng, used);
                used.Add(name);
                g.Adventurers.Add(new Adventurer(name) { Class = (AdventurerClass)(i % 8), Gender = (Gender)(i % 2) });
            }
            var viewer = new Adventurer("xX_Nico_Xx") { ViewerId = "42" };
            var player = new Adventurer("Lena") { ViewerId = Guild.PlayerViewerId, Alias = "Garra Gris", Surname = "Torvado" };
            g.Adventurers.Add(viewer);
            g.Adventurers.Add(player);
            g.EnsureNames();
            var npcs = g.Adventurers.Where(a => a.ViewerId == null).ToList();
            Assert.AreEqual(npcs.Count, npcs.Select(a => a.Alias).Distinct(StringComparer.OrdinalIgnoreCase).Count());
            Assert.IsTrue(npcs.All(a => !string.IsNullOrEmpty(a.Surname) && a.ShownName == a.Alias && a.RealName == $"{a.Name} {a.Surname}"));
            Assert.IsNull(viewer.Alias);
            Assert.AreEqual("xX_Nico_Xx", viewer.ShownName);
            Assert.AreEqual("xX_Nico_Xx", viewer.WorldName, "the streamer finds viewers by their chat name");
            Assert.AreEqual("Garra Gris", player.ShownName);
            var before = npcs.Select(a => a.Alias).ToList();
            g.EnsureNames();
            CollectionAssert.AreEqual(before, npcs.Select(a => a.Alias).ToList(), "kept, not made again");
        }

        [Test]
        public void NothingShowsBeforeTheHandshakeThenTheAliasThenTheRealName()
        {
            var a = new Adventurer("Mira");
            var g = With(a);
            g.EnsureNames();
            Assert.IsNull(a.WorldName);
            Assert.IsFalse(g.LearnRealName(a), "strangers tell nothing");
            Assert.AreEqual(Handshake.Done, g.ShakeHands(a));
            Assert.AreEqual(a.Alias, a.WorldName);
            Assert.AreEqual(Guild.HandshakeRelationGain, a.BossRelation);
            Assert.AreEqual(Handshake.AlreadyMet, g.ShakeHands(a));
            Assert.AreEqual(Guild.HandshakeRelationGain, a.BossRelation, "only the first one counts");
            Assert.IsFalse(g.LearnRealName(a));
            Guild.AddBossRelation(a, Guild.RealNameBossRelation - a.BossRelation);
            Assert.IsTrue(g.LearnRealName(a));
            Assert.IsFalse(g.LearnRealName(a), "told once");
            Guild.AddBossRelation(a, -50);
            Assert.IsTrue(a.RealNameKnown, "a name is not forgotten");
        }

        [Test]
        public void TalkingAfterTheHandshakeTellsOneThingAtATime()
        {
            var a = new Adventurer("Mira") { Traits = new List<string> { "greedy", "braggart" } };
            var g = With(a);
            g.Story = new NarrativeData { Traits = new List<Trait> { new Trait { Id = "greedy", Name = "Codicioso" }, new Trait { Id = "braggart", Name = "Fanfarrón" } } };
            Assert.IsFalse(g.LearnAbout(a, out _), "a stranger tells nothing");
            Assert.IsEmpty(g.KnownTraitsOf(a));
            g.ShakeHands(a);
            Assert.IsTrue(g.LearnAbout(a, out var first));
            Assert.AreEqual("greedy", first.Id);
            Assert.IsFalse(g.KnowsGoalOf(a));
            Assert.IsTrue(g.LearnAbout(a, out var goal));
            Assert.IsNull(goal, "then what they are after");
            Assert.IsTrue(g.KnowsGoalOf(a));
            Assert.IsFalse(g.KnowsAllOf(a));
            var back = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g)))).Adventurers[0];
            Assert.AreEqual((1, true), (back.TraitsKnown, back.GoalKnown));
            Assert.IsTrue(g.LearnAbout(a, out var second));
            Assert.AreEqual("braggart", second.Id);
            Assert.IsTrue(g.KnowsAllOf(a));
            Assert.IsFalse(g.LearnAbout(a, out _));
        }

        [Test]
        public void SomeoneWhoDislikesThePlayerRefusesTheHand()
        {
            var a = new Adventurer("Bram") { BossRelation = Guild.HandshakeRefuseRelation };
            var g = With(a);
            g.EnsureNames();
            Assert.AreEqual(Handshake.Refused, g.ShakeHands(a));
            Assert.IsFalse(a.Met);
            Assert.AreEqual(Guild.HandshakeRefuseRelation, a.BossRelation);
        }

        [Test]
        public void AnAdventurerPlayerIsJudgedByAffinity()
        {
            var a = new Adventurer("Ren");
            var me = new Adventurer("Lena") { ViewerId = Guild.PlayerViewerId, Alias = "Luna Serena" };
            var g = With(me, a);
            g.EnsureNames();
            Assert.AreEqual(Handshake.Done, g.ShakeHands(a));
            Assert.AreEqual(Guild.HandshakeRelationGain, g.Affinity(me, a));
            Assert.AreEqual(0, a.BossRelation);
            g.SetAffinity(me, a, Guild.RealNameAffinity);
            Assert.IsTrue(g.LearnRealName(a));
        }

        [Test]
        public void TheSaveKeepsNamesAndAnOlderOneLosesNothing()
        {
            var a = new Adventurer("Kaede") { Gender = Gender.Female };
            var g = With(a);
            g.PlayerLook = new CharacterLook { Name = "Lena", Surname = "Torvado", Alias = "Garra Gris" };
            g.EnsureNames();
            g.ShakeHands(a);
            var back = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))));
            var b = back.Adventurers[0];
            Assert.AreEqual((a.Name, a.Surname, a.Alias, true, false), (b.Name, b.Surname, b.Alias, b.Met, b.RealNameKnown));
            Assert.AreEqual(("Lena", "Torvado", "Garra Gris"), (back.PlayerLook.Name, back.PlayerLook.Surname, back.PlayerLook.Alias));
            Assert.AreEqual(a.Alias, back.Aliases["Kaede"]);

            const string old = "{\"Version\":67,\"PlayerName\":\"Lena\",\"Adventurers\":[{\"Name\":\"Kaede\",\"Gender\":1,\"BossRelation\":40,\"Hunger\":100,\"Thirst\":100},"
                + "{\"Name\":\"Bram\",\"Hunger\":100,\"Thirst\":100},{\"Name\":\"Nico\",\"ViewerId\":\"7\",\"BossRelation\":40}]}";
            var was = SaveFormat.Restore(SaveFormat.Read(old));
            was.EnsureNames();
            Assert.AreEqual("Lena", was.PlayerLook.Name, "the name they had is the real one");
            Assert.IsNull(was.PlayerLook.Alias);
            Assert.AreEqual("Kaede", was.Adventurers[0].Name);
            Assert.IsTrue(was.Adventurers[0].Met && was.Adventurers[0].RealNameKnown, "already a friend");
            Assert.IsFalse(was.Adventurers[1].Met);
            Assert.IsTrue(was.Adventurers.Take(2).All(x => !string.IsNullOrEmpty(x.Alias) && !string.IsNullOrEmpty(x.Surname)));
            Assert.IsTrue(was.Adventurers[2].Alias == null && !was.Adventurers[2].Met);
        }

        [Test]
        public void AnAliasWithItsArticleReadsWellInASentence()
        {
            Assert.AreEqual("La Zorra de Ascuria paga", SpanishText.Polish("la Zorra de Ascuria paga"));
            Assert.AreEqual("La casa del Hurón de Ondar", SpanishText.Polish("La casa de el Hurón de Ondar"));
            Assert.AreEqual("Vi al Jefe. El Jefe salió... el Jefe, digo", SpanishText.Polish("Vi a el Jefe. el Jefe salió... el Jefe, digo"));
            Assert.AreEqual("   El Lirón: +3", SpanishText.Polish("   el Lirón: +3"));
            Assert.AreEqual("a él no, a la mesa", SpanishText.Polish("a él no, a la mesa"));
            Assert.AreEqual("¿La Osa de Ondar?", SpanishText.Polish("¿la Osa de Ondar?"));
        }

        [Test]
        public void ThoseWhoLeftAreStillCalledByTheirAlias()
        {
            var a = new Adventurer("Elise") { Gender = Gender.Female };
            var b = new Adventurer("Ren");
            var g = With(a, b);
            g.EnsureNames();
            string alias = a.Alias;
            g.Adventurers.Remove(a);
            Assert.AreEqual(alias, g.ShownNameOf("Elise"));
            Assert.AreEqual("Nico", g.ShownNameOf("Nico"), "a viewer who left");
            b.Memories.Add(MemoryKind.FriendDied, "Elise", null, 1, Feeling.Affection, MemoryWeights.FriendDied);
            var data = new TalkContext(g, b).DataFor(new Conversation { recuerdo = "FriendDied", lineas = new[] { "x", "y" } });
            Assert.AreEqual(alias, data["otro"]);
            // An older save's memory of someone gone before there were aliases.
            b.Memories.Add(MemoryKind.FriendDied, "Aldric", null, 1, Feeling.Affection, MemoryWeights.FriendDied);
            g.EnsureNames();
            Assert.AreNotEqual("Aldric", g.ShownNameOf("Aldric"));
        }
    }
}
