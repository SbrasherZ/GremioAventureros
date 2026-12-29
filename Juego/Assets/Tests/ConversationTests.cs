using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using AdventurersGuild.Core;

namespace AdventurersGuild.Tests
{
    public class ConversationTests
    {
        static readonly string[] ClassNames = { "Guerrero", "Caballero", "Luchador", "Ladrón", "Tirador", "Hechicero", "Brujo", "Sanador" };
        static readonly string[] Slots = { "{o}", "{oOtro}", "{a}", "{aOtro}", "{nombre}", "{clase}", "{claseOtro}" };
        static readonly string[] MemorySlots = { "{lugar}", "{otro}", "{veces}" }, MoneySlots = { "{falta}", "{meta}" }, SituationSlots = { "{apodo}", "{jugador}", "{reino}" };
        static readonly string[] Needs = { "hambre", "sed", "social", "cansancio", "plata" };

        static List<Conversation> LoadAll()
        {
            var all = new List<Conversation>();
            foreach (var asset in Resources.LoadAll<TextAsset>("Conversaciones"))
            {
                var file = Conversations.Parse(asset.text);
                Assert.IsNotNull(file.conversaciones, asset.name);
                foreach (var c in file.conversaciones) { Assert.IsNotNull(c, asset.name); all.Add(c); }
            }
            return all;
        }

        [Test]
        public void EveryConversationIsWellFormed()
        {
            var all = LoadAll();
            Assert.GreaterOrEqual(all.Count, 1960);
            Assert.GreaterOrEqual(all.Count(c => !string.IsNullOrEmpty(c.situacion)), 350);
            foreach (var c in all)
            {
                string who = c?.lineas != null && c.lineas.Length > 0 ? c.lineas[0] : "(no lines)";
                Assert.IsTrue(Conversations.IsWellFormed(c), "2 to 4 non-empty lines: " + who);
                Assert.IsTrue(Enum.TryParse<ChatTone>(c.tono, out _), "tone: " + who);
                Assert.IsFalse(string.IsNullOrWhiteSpace(c.tema), "topic: " + who);
                Assert.LessOrEqual(c.afinidadMin, c.afinidadMax, who);
                Assert.IsTrue(string.IsNullOrEmpty(c.necesita) || Needs.Contains(c.necesita), "need: " + who);
                Assert.IsTrue(string.IsNullOrEmpty(c.situacion) || Situations.Known(c.situacion), "situation " + c.situacion + ": " + who);
                Assert.IsTrue(string.IsNullOrEmpty(c.recuerdo) || Enum.TryParse<MemoryKind>(c.recuerdo, out _), "memory: " + who);
                foreach (var cls in new[] { c.claseA, c.claseB }) Assert.IsTrue(string.IsNullOrEmpty(cls) || ClassNames.Contains(cls), "class: " + who);
                foreach (var l in c.lineas)
                {
                    Assert.LessOrEqual(l.Length, 110, l);
                    Assert.IsFalse(l.Contains("\""), l);
                    var allowed = Slots.Concat(string.IsNullOrEmpty(c.recuerdo) ? new string[0] : MemorySlots)
                        .Concat(c.necesita == "plata" ? MoneySlots : new string[0]).Concat(string.IsNullOrEmpty(c.situacion) ? new string[0] : SituationSlots);
                    var left = allowed.Aggregate(l, (s, slot) => s.Replace(slot, ""));
                    Assert.IsFalse(left.Contains("{") || left.Contains("}"), "unknown slot: " + l);
                }
            }
        }

        // What a talk says about oneself, or of whoever listens, goes in their gender: {o} and {oOtro}, never one written down.
        [Test]
        public void NobodyIsGivenAFixedGender()
        {
            string[] fixedOnes =
            {
                "Me siento millonario", "Me siento un inútil", " ir solo", "estar solo", "estoy agotada", "Estoy corto", "ando corto", "el más feliz", "Me sentí seguro", "siento más tranquilo",
                "soy el único", "estaba loca", "jefa de grupo", "tú solo.", "Ve tranquilo", "ve tranquilo", "tú mismo", "Qué amargado", "Eres un grande", "mi mejor amigo en este", "Era mi compañero",
            };
            var said = LoadAll().Concat(LoadRecruitment()).SelectMany(c => c.lineas).Where(l => fixedOnes.Any(l.Contains)).ToList();
            Assert.IsEmpty(said, string.Join(" | ", said));
        }

        // The party of an ascension is of four and leaves from the square at once.
        [Test]
        public void AnAscensionTalkAgreesWithTheParty()
        {
            string[] false_ = { "de a dos", "pide dos", "exige dos", "examina a dos", "ormamos pareja", "ñana", "A las ocho", "en dos días", "esta noche.", "al amanecer" };
            var said = LoadRecruitment().Where(c => c.resultado == "acepta" && c.tipo.StartsWith("ascenso")).SelectMany(c => c.lineas).Where(l => false_.Any(l.Contains)).ToList();
            Assert.IsEmpty(said, string.Join(" | ", said));
        }

        static List<Conversation> LoadRecruitment() =>
            Resources.LoadAll<TextAsset>("Reclutamiento").SelectMany(f => Conversations.Parse(f.text).conversaciones).ToList();

        // Who talks says their own class, and what they say of the other one goes in the other one's gender.
        [Test]
        public void EachOneSpeaksOfTheRightPerson()
        {
            var bad = new List<string>();
            foreach (var c in LoadAll().Concat(LoadRecruitment()))
                foreach (var l in c.lineas)
                {
                    if (System.Text.RegularExpressions.Regex.IsMatch(l, @"\b([Ss]oy|[Mm]i) \{claseOtro\}|\b([Ee]res|[Tt]u) \{clase\}|\b[Uu]n \{clase")) bad.Add(l);
                    if (System.Text.RegularExpressions.Regex.IsMatch(l, @"\b([Ee]res|[Ee]stás|[Aa]ndas|[Ee]stabas|[Ss]eas|[Tt]e ves) (tan |muy )?\w+\{o\}")) bad.Add(l);
                }
            Assert.IsEmpty(bad, string.Join(" | ", bad));

            var talk = new Conversation { lineas = new[] { "Soy un{a} {clase} list{o}; tú, un{aOtro} {claseOtro} list{oOtro}", "x" } };
            Assert.AreEqual("Soy una maga lista; tú, un guerrero listo", Conversations.Turn(talk, 0, "a", "Beto", "maga", "guerrero", null, "o"));
            Assert.AreEqual("Soy un guerrero listo; tú, una maga lista", Conversations.Turn(talk, 0, "o", "Ana", "guerrero", "maga", null, "a"));
        }

        // A sale, a house or a date keeps no place, so nobody can say where it was; an errand is told by its title.
        [Test]
        public void NobodySaysAPlaceTheMemoryDoesNotHold()
        {
            var placeless = new[] { MemoryKind.GoodSale, MemoryKind.BadSale, MemoryKind.Home, MemoryKind.Couple }.Select(k => k.ToString()).ToArray();
            foreach (var c in LoadAll().Where(c => placeless.Contains(c.recuerdo)))
                foreach (var l in c.lineas) Assert.IsFalse(l.Contains("{lugar}"), l);

            var g = new Guild { Story = NarrativeData.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath, "Resources", "Narrativa.json"))) };
            var a = new Adventurer("Ana");
            var talk = new Conversation { recuerdo = nameof(MemoryKind.NearDeath), lineas = new[] { "Casi me muero en {lugar}.", "x" } };
            a.Memories.Add(MemoryKind.NearDeath, null, "Se busca escolta para la carreta", 1, Feeling.Fear, 3);
            Assert.AreEqual("Casi me muero en el encargo «Se busca escolta para la carreta».", Conversations.Turn(talk, 0, "a", "Beto", data: new TalkContext(g, a, null).DataFor(talk)));
            var back = new Conversation { recuerdo = nameof(MemoryKind.NearDeath), lineas = new[] { "Volví de {lugar}. No vuelvo a {lugar}.", "x" } };
            Assert.AreEqual("Volví del encargo «Se busca escolta para la carreta». No vuelvo al encargo «Se busca escolta para la carreta».",
                Conversations.Turn(back, 0, "a", "Beto", data: new TalkContext(g, a, null).DataFor(back)));
            var b = new Adventurer("Beto");
            b.Memories.Add(MemoryKind.NearDeath, null, g.Story.Places[0].Name, 1, Feeling.Fear, 3);
            StringAssert.DoesNotContain("encargo", Conversations.Turn(talk, 0, "o", "Ana", data: new TalkContext(g, b, null).DataFor(talk)));
        }

        // Nobody says a real name in the world: talks name people only through slots, which carry aliases (or a viewer's chat name).
        [Test]
        public void NoTalkSaysARealName()
        {
            var names = new[] { "Aldric", "Tobias", "Haruto", "Dorian", "Bram", "Kaede", "Lyra", "Yuki", "Elise" };
            foreach (var c in LoadAll())
                foreach (var l in c.lineas)
                    foreach (var n in names) Assert.IsFalse(System.Text.RegularExpressions.Regex.IsMatch(l, "\\b" + n + "\\b"), l);
            var a = new Adventurer("Kaede") { Alias = "Luna Serena", Surname = "Torvado" };
            var b = new Adventurer("Bram") { Alias = "Puño de Roble", Surname = "Casamar" };
            var g = new Guild();
            g.Adventurers.Add(a);
            g.Adventurers.Add(b);
            foreach (var c in LoadAll())
                for (int i = 0; i < c.lineas.Length; i++)
                {
                    var speaker = i % 2 == 0 ? a : b;
                    string line = Conversations.Turn(c, i, "o", (i % 2 == 0 ? b : a).ShownName, "guerrero", "guerrero", new TalkContext(g, speaker, a).DataFor(c));
                    Assert.IsFalse(line.Contains("Kaede") || line.Contains("Bram") || line.Contains("Torvado") || line.Contains("Casamar"), line);
                }
        }

        [Test]
        public void EveryRecruitmentTalkIsWellFormedAndEveryCaseHasTalksForAnyone()
        {
            var all = new List<Conversation>();
            foreach (var asset in Resources.LoadAll<TextAsset>("Reclutamiento"))
                all.AddRange(Conversations.Parse(asset.text).conversaciones);
            foreach (var c in all)
            {
                string who = c?.lineas != null && c.lineas.Length > 0 ? c.lineas[0] : "(no lines)";
                Assert.IsTrue(Conversations.IsWellFormed(c), "2 to 4 lines: " + who);
                Assert.Contains(c.tipo, Conversations.RecruitKinds, who);
                Assert.Contains(c.resultado, Conversations.RecruitOutcomes, who);
                foreach (var cls in new[] { c.claseA, c.claseB }) Assert.IsTrue(string.IsNullOrEmpty(cls) || ClassNames.Contains(cls), "class: " + who);
                var allowed = Slots.Concat(new[] { "{mision}", "{rango}" }).Concat(c.resultado == "roce" ? new[] { "{otro}" } : new string[0]);
                foreach (var l in c.lineas)
                {
                    Assert.LessOrEqual(l.Length, 110, l);
                    var left = allowed.Aggregate(l, (s, slot) => s.Replace(slot, ""));
                    Assert.IsFalse(left.Contains("{") || left.Contains("}"), "unknown slot: " + l);
                }
            }
            foreach (var kind in Conversations.RecruitKinds)
                foreach (var outcome in Conversations.RecruitOutcomes)
                    Assert.GreaterOrEqual(all.Count(c => c.tipo == kind && c.resultado == outcome && string.IsNullOrEmpty(c.claseA) && string.IsNullOrEmpty(c.claseB)), 10,
                        $"{kind} / {outcome}");
        }

        [Test]
        public void EveryToneHasConversationsForAnyone()
        {
            var all = LoadAll();
            foreach (ChatTone t in Enum.GetValues(typeof(ChatTone)))
                Assert.GreaterOrEqual(all.Count(c => c.Tone == t && string.IsNullOrEmpty(c.claseA) && string.IsNullOrEmpty(c.claseB)), 50, t.ToString());
        }

        [Test]
        public void ReplyComesFromTheSameConversation()
        {
            Conversations.Clear();
            var conv = new Conversation { tema = "t", tono = "Positive", lineas = new[] { "Hola {nombre}", "Hola, soy {clase}", "Qué {o}" } };
            Conversations.Add(new ConversationFile { conversaciones = new List<Conversation> { conv } });
            var picked = Conversations.Pick(ChatTone.Positive, 50, "Guerrero", "Sanador", new System.Random(1));
            Assert.AreSame(conv, picked);
            Assert.AreEqual("Hola Ana", Conversations.Turn(picked, 0, "o", "Ana"));
            Assert.AreEqual("Hola, soy sanadora", Conversations.Turn(picked, 1, "a", "Luis", "sanadora", "guerrero"));
            Conversations.Clear();
        }

        [Test]
        public void NeedTalksOnlyForSpeakersWithThatNeed()
        {
            Conversations.Clear();
            var hungry = new Conversation { tema = "t", tono = "Neutral", necesita = "hambre", lineas = new[] { "Tengo hambre", "Toma pan" } };
            var plain = new Conversation { tema = "t", tono = "Neutral", lineas = new[] { "Hola", "Hola" } };
            Conversations.Add(new ConversationFile { conversaciones = new List<Conversation> { hungry, plain } });
            for (int i = 0; i < 20; i++)
                Assert.AreSame(plain, Conversations.Pick(ChatTone.Neutral, 0, "Guerrero", "Sanador", new System.Random(i), n => false, k => false));
            bool sawHungry = false;
            for (int i = 0; i < 40; i++)
                sawHungry |= Conversations.Pick(ChatTone.Neutral, 0, "Guerrero", "Sanador", new System.Random(i), n => n == "hambre", k => false) == hungry;
            Assert.IsTrue(sawHungry);
            var data = new Dictionary<string, string> { ["lugar"] = "la Cueva" };
            Assert.AreEqual("Fui a la Cueva", Conversations.Turn(new Conversation { lineas = new[] { "Fui a {lugar}", "x" } }, 0, "o", "Ana", null, null, data));
            var meta = new Dictionary<string, string> { ["meta"] = "la cima" };
            Assert.AreEqual("Hola {meta}, vamos a la cima", Conversations.Turn(new Conversation { lineas = new[] { "Hola {nombre}, vamos a {meta}", "x" } }, 0, "o", "{meta}", null, null, meta),
                "a viewer name that looks like a slot is not filled in");
            Assert.AreEqual(ChatTone.Neutral, new Conversation { tono = "7" }.Tone, "a number is not a tone");
            Assert.AreEqual(ChatTone.Negative, new Conversation { tono = "Negative" }.Tone);
            Conversations.Clear();
        }

        [Test]
        public void ClassFiltersAreRespected()
        {
            Conversations.Clear();
            var conv = new Conversation { tema = "t", tono = "Neutral", claseA = "Hechicero", claseB = "Caballero", lineas = new[] { "a", "b" } };
            var generic = new Conversation { tema = "t", tono = "Neutral", lineas = new[] { "c", "d" } };
            Conversations.Add(new ConversationFile { conversaciones = new List<Conversation> { conv, generic } });
            for (int i = 0; i < 20; i++) Assert.AreSame(generic, Conversations.Pick(ChatTone.Neutral, 0, "Guerrero", "Caballero", new System.Random(i)));
            Conversations.Clear();
        }

        [Test]
        public void RecruitBusyTalksMatchReasonAndEveryBusyTalkHasMotivo()
        {
            Conversations.Clear();
            foreach (var asset in Resources.LoadAll<TextAsset>("Reclutamiento"))
                Conversations.AddRecruit(Conversations.Parse(asset.text));
            var busy = Conversations.Recruit.Where(c => c.resultado == "ocupado").ToList();
            Assert.IsNotEmpty(busy);
            foreach (var c in busy)
            {
                string who = c.lineas != null && c.lineas.Length > 0 ? c.lineas[0] : "(no lines)";
                Assert.IsFalse(string.IsNullOrWhiteSpace(c.motivo), "missing motivo: " + who);
                Assert.Contains(c.motivo, Conversations.RecruitReasons, "invalid motivo: " + who);
            }
            var realReasons = new[] { "dormir", "salida", "grupo", "vuelve", "lleno" };
            var rng = new System.Random(1);
            foreach (var kind in Conversations.RecruitKinds)
                foreach (var reason in realReasons)
                {
                    var picked = Conversations.PickRecruit(kind, "ocupado", "Guerrero", "Sanador", rng, reason);
                    Assert.IsNotNull(picked, $"{kind} / {reason}");
                    Assert.AreEqual(reason, picked.motivo, $"{kind} / {reason}");
                }
            Conversations.Clear();
        }
    }
}
