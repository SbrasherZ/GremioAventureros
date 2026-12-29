using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace AdventurersGuild.Core.Tests
{
    // What they say has to match what happened: the place, the hour, the house, the partner, who signed the paper.
    public class TextsThatFitTests
    {
        static string Res(params string[] p) => Path.Combine(new[] { Application.dataPath, "Resources" }.Concat(p).ToArray());
        static ErrandLibrary Lib() => ErrandLibrary.Parse(Directory.GetFiles(Res("Encargos"), "*.json").OrderBy(p => p, StringComparer.Ordinal).Select(File.ReadAllText));
        static NarrativeData Story() => NarrativeData.Parse(File.ReadAllText(Res("Narrativa.json")));
        static List<Conversation> Talks() => Directory.GetFiles(Res("Conversaciones"), "*.json").OrderBy(p => p, StringComparer.Ordinal)
            .SelectMany(f => Conversations.Parse(File.ReadAllText(f)).conversaciones).ToList();

        static (Guild g, Adventurer a, Adventurer b) Two()
        {
            var g = new Guild { Story = Story() };
            var a = new Adventurer("Bruno") { Copper = 100000 };
            var b = new Adventurer("Ana") { Gender = Gender.Female };
            g.Adventurers.Add(a); g.Adventurers.Add(b);
            return (g, a, b);
        }

        // Every talk the game can pick now for a -> b in any tone, with its lines as they are shown.
        static List<(Conversation c, string text)> Said(Guild g, Adventurer a, Adventurer b, int affinity, int tries = 1500)
        {
            var found = new Dictionary<Conversation, string>();
            Conversations.Clear();
            try
            {
                Conversations.Add(new ConversationFile { conversaciones = Talks() });
                var ctx = new TalkContext(g, a, b);
                var rng = new Random(7);
                foreach (ChatTone tone in Enum.GetValues(typeof(ChatTone)))
                    for (int i = 0; i < tries; i++)
                    {
                        var c = Conversations.Pick(tone, affinity, "Guerrero", "Sanador", rng, ctx.HasNeed, ctx.HasMemory, ctx.HasSituation);
                        if (c == null || found.ContainsKey(c)) continue;
                        var data = ctx.DataFor(c);
                        found[c] = string.Join(" / ", Enumerable.Range(0, c.lineas.Length).Select(t =>
                            Conversations.Turn(c, t, t % 2 == 0 ? "o" : "a", (t % 2 == 0 ? b : a).ShownName, "guerrero", "sanadora", data, t % 2 == 0 ? "a" : "o")));
                    }
            }
            finally { Conversations.Clear(); }
            return found.Select(kv => (kv.Key, kv.Value)).ToList();
        }

        static void None(IEnumerable<string> bad)
        {
            var l = bad.Distinct().ToList();
            Assert.AreEqual(0, l.Count, l.Count + " | " + string.Join(" || ", l.Take(6)));
        }

        [Test]
        public void NobodyTellsTheirPartnerAboutThemselves()
        {
            var (g, a, b) = Two();
            g.SetCouple(a, b);
            a.Memories.Add(MemoryKind.Couple, b.Name, null, 1, Feeling.Affection, MemoryWeights.Couple);
            None(Said(g, a, b, 85).Where(x => x.c.recuerdo == "Couple").Select(x => x.text));
        }

        [Test]
        public void ABrokenCoupleIsNotToldAsHappy()
        {
            var (g, a, b) = Two();
            var c = new Adventurer("Lena"); g.Adventurers.Add(c);
            a.Memories.Add(MemoryKind.Couple, b.Name, null, 1, Feeling.Affection, MemoryWeights.Couple); // PartnerOf(a) is null: they broke up
            None(Said(g, a, c, 30).Where(x => x.c.recuerdo == "Couple").Select(x => x.text));
        }

        [Test]
        public void ARefusedContractIsNotABrokenHeart()
        {
            var (g, a, b) = Two();
            g.PartyRefused(new[] { a }, new Mission("Limpiar la cantera", Rank.F, false, 100), true);
            None(Said(g, a, b, 30).Where(x => x.c.recuerdo == "RefusedByBoss" && Regex.IsMatch(x.text, "me gusta|coraz|entre nosotros|lo que uno siente|insistir|terquedad|hombro")).Select(x => x.text));
        }

        [Test]
        public void ABarePlotIsNotAFinishedHouse()
        {
            var (g, a, b) = Two();
            int plot = Enumerable.Range(0, 60).First(i => g.BuyPlot(a, i, 1));
            Assert.AreEqual(HomeStage.Plot, g.HomeOf(a).Stage);
            None(Said(g, a, b, 30).Where(x => x.c.recuerdo == "Home" && Regex.IsMatch(x.text, "ya tiene techo|Me mudé|Anoche dormí|ya está lista|Reformé")
                || (x.c.situacion ?? "").Split(',').Contains("casa")).Select(x => x.text));
        }

        [Test]
        public void AContractsTitleIsNotAPlace()
        {
            var g = new Guild { Story = Story(), Errands = Lib() };
            var a = new Adventurer("Bruno");
            g.Adventurers.Add(a);
            var narrator = new Narrator(g.Story);
            var bad = new List<string>();
            for (int s = 0; s < 40; s++)
            {
                var m = g.Job(Rank.F, "x", false, new Random(s));
                a.Memories.Entries.Clear();
                a.Memories.Add(MemoryKind.MissionWon, null, g.MemoryPlaceOf(m), g.Day, Feeling.Pride, 2);
                var rng = new Random(s);
                var (moment, slots) = PlayerTalk.Topic(g, a, rng);
                if (moment != "talk_won") continue;
                string line = narrator.Chatter(a.Traits, moment, rng, slots);
                if (line.Contains(m.Name) && !line.Contains("«")) bad.Add(line);
            }
            None(bad);
        }

        static IEnumerable<(Errand e, Guild g, Mission m, string text)> Told(MissionResult result)
        {
            var g = new Guild { Story = Story(), Errands = Lib() };
            var a = new Adventurer("Bruno"); var b = new Adventurer("Ana");
            g.Adventurers.Add(a); g.Adventurers.Add(b);
            var narrator = new Narrator(g.Story);
            for (int s = 0; s < 600; s++)
            {
                var rng = new Random(s);
                var m = g.Job(s % 2 == 0 ? Rank.F : Rank.E, "x", false, rng);
                if (m.Errand == null) continue;
                var r = new MissionReport { Mission = m, Party = new[] { a, b }, Outcome = new Outcome { Result = result, Chance = 0.9 }, Place = g.PlaceOf(m) };
                r.Haul = g.Gather(m, 2, result, rng); // as GuildBootstrap does before Narrate
                yield return (m.Errand, g, m, narrator.Report(r, rng, ""));
            }
        }

        // Eight wolves in the paper, and the report told of spiders.
        [Test]
        public void TheReportIsAboutTheContractsEnemies()
        {
            var names = new Dictionary<ErrandSpecies, string> { [ErrandSpecies.Slime] = "slime", [ErrandSpecies.Goblin] = "goblin", [ErrandSpecies.Wolf] = "lobo", [ErrandSpecies.Bandit] = "bandido" };
            var told = Told(MissionResult.Success).Concat(Told(MissionResult.Failure)).ToList();
            None(told.Where(x => x.g.Story.Enemies.Any(n => Regex.IsMatch(x.text, @"(?<!(gel|pieles|piel|orejas|oreja) de )\b(" + Regex.Escape(n.Many) + "|" + Regex.Escape(n.One.Split(new[] { ' ' }, 2)[1]) + @")\b", RegexOptions.IgnoreCase)
                && (x.e.Enemies == null || !x.e.Enemies.Any(g => n.One.EndsWith(" " + names[g.Species]))))).Select(x => "[" + x.m.Name + "] " + x.text));
            Assert.Greater(told.Select(x => x.text).Distinct().Count(), 20, "and they are still told in many ways");
        }

        // The other half: with a house, a partner told to a friend, and an escort, they do talk of it.
        [Test]
        public void WhatIsTrueIsStillTold()
        {
            var (g, a, b) = Two();
            var c = new Adventurer("Lena"); g.Adventurers.Add(c);
            g.SetCouple(a, c);
            a.Memories.Add(MemoryKind.Couple, c.Name, null, 1, Feeling.Affection, MemoryWeights.Couple);
            int plot = Enumerable.Range(0, 60).First(i => g.BuyPlot(a, i, 1));
            g.HomeOf(a).Stage = HomeStage.Cottage;
            var said = Said(g, a, b, 30);
            Assert.IsTrue(said.Any(x => x.c.recuerdo == "Couple" && x.text.Contains("Lena")));
            Assert.IsTrue(said.Any(x => x.c.recuerdo == "Home"));
            Assert.IsTrue(Told(MissionResult.Success).Any(x => x.text.Contains("Escolta cumplida")));
        }

        [Test]
        public void OnlyAnEscortIsToldAsAnEscort() =>
            None(Told(MissionResult.Success).Concat(Told(MissionResult.Failure)).Where(x => x.text.Contains("Escolta") && !x.e.Goals.Any(o => o.Kind == ErrandGoalKind.Escort || o.Kind == ErrandGoalKind.Cargo))
                .Select(x => "[" + x.m.Name + "] " + x.text));

        [Test]
        public void TheReportIsAboutTheContractsPlace() =>
            None(Told(MissionResult.Success).Where(x => x.g.Story.Places.Any(p => p.Kind == "job" && x.text.IndexOf(p.Name, StringComparison.OrdinalIgnoreCase) >= 0)).Select(x => "[" + x.m.Name + "] " + x.text));

        [Test]
        public void TheSunIsNotOutAtNight() => // "despejado" reads the sky, not the hour (Situations.OfGuild)
            None(Talks().Where(c => (c.situacion ?? "").Split(',').Contains("despejado") && !c.situacion.Contains("no:noche") && c.lineas.Any(l => Regex.IsMatch(l, @"\bsol\b|un día así"))).Select(c => string.Join(" / ", c.lineas)));

        [Test]
        public void TalksOfTheSkyWaitForThatSky() =>
            None(Talks().Where(c => string.IsNullOrEmpty(c.situacion) && c.lineas.Any(l => Regex.IsMatch(l, "Con este calor|Con esta llovizna|Esta noche la luna|Esta noche hay estrellas|hoy hay luna llena|Las estrellas se ven bien")))
                .Concat(Talks().Where(c => (c.situacion ?? "") == "noche,no:lluvia")).Select(c => string.Join(" / ", c.lineas)));

        [Test]
        public void TheFallenDidNotComeBackUnscratched()
        {
            var (g, a, b) = Two();
            a.Memories.Add(MemoryKind.MissionWon, null, "la cantera", g.Day, Feeling.Pride, 2);
            a.Memories.Add(MemoryKind.NearDeath, null, "la cantera", g.Day, Feeling.Fear, 5); // SettleOuting: won, and this one fell
            a.InjuredUntilDay = g.Day + 2;
            Assert.IsTrue(g.IsInjured(a));
            None(Said(g, a, b, 30).Where(x => x.text.Contains("sin un rasguño")).Select(x => x.text));
        }

        [Test]
        public void ThoseWhoSignSpeakOfTheirOwn()
        {
            var lib = Lib();
            var bad = new List<string>();
            foreach (var t in lib.Templates)
                foreach (var rank in t.Ranks)
                    for (int s = 0; s < 60; s++)
                    {
                        var e = lib.Generate(t.Id, rank, s);
                        if ((e.SignerId == "herbolaria_marta" && e.Body.StartsWith("Mi abuelo")) || (e.SignerId == "guardia_pueblo" && Regex.IsMatch(e.Body, "mis leñadores|Mis peones|Me robaron")))
                            bad.Add(e.SignerName + ": " + e.Body.Substring(0, 60));
                    }
            None(bad);
        }

        [Test]
        public void GeneratedContractsReadWell()
        {
            var lib = Lib();
            var bad = new List<string>();
            foreach (var t in lib.Templates)
                foreach (var rank in t.Ranks)
                    for (int s = 0; s < 120; s++)
                    {
                        var e = lib.Generate(t.Id, rank, s);
                        foreach (var x in new[] { e.Title, e.Body })
                            if (Regex.IsMatch(x, @"[{}]|\b[Dd]e el\b|\b[Aa] el\b|  |\b(el|un|del) (cueva|granjas|praderas|ruinas)\b|\b(la|las|una) (río|arroyo|puente|camino|claro|bosque|molino|fuerte)\b|\b1 \w+s\b")) bad.Add(x);
                    }
            None(bad);
        }

        [Test]
        public void EveryQuestionOpens() =>
            None(Talks().SelectMany(c => c.lineas).Where(l => l.Count(ch => ch == '¿') < l.Count(ch => ch == '?')));

        [Test]
        public void NobodyMeetsAReceptionistWhoWasNotHired()
        {
            var (g, a, b) = Two();
            Assert.IsFalse(g.ReceptionistHired);
            None(Said(g, a, b, 30, 6000).Where(x => Regex.IsMatch(x.text, "[Ll]a recepcionista (me|te|le|dice|hoy)")).Select(x => x.text));
        }

        [Test]
        public void PlacesKeepTheirArticle()
        {
            var bad = new List<string>();
            foreach (var t in Lib().Templates)
                foreach (var x in t.Titles.Concat(t.Bodies))
                    foreach (Match m in Regex.Matches(x, @"(\S+\s)?\{@(river|stream|bridge|path|clearing|trees|fort|mill|cave|farm|meadow|ruins)\}"))
                        if (!Regex.IsMatch(m.Value, @"^([Ee]l|[Ll]a|[Ll]as|[Dd]el|[Aa]l) ")) bad.Add(t.Id + ": " + x);
            None(bad);
        }

        [Test]
        public void AFriendWhoFellTodayDidNotFallAWeekAgo()
        {
            var (g, a, b) = Two();
            g.Hardcore = true;
            var c = new Adventurer("Lena"); g.Adventurers.Add(c); g.SetAffinity(a, c, 60);
            g.Bury(c);
            None(Said(g, a, b, 30).Where(x => x.c.recuerdo == "FriendDied" && x.text.Contains("hace una semana")).Select(x => x.text));
        }
    }
}
