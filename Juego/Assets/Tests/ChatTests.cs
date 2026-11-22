using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class ChatTests
    {
        static (ChatCommand, string) Parse(string text) => (ChatCommands.Parse(text, out var argument), argument);

        [Test]
        public void CommandsIgnoreCaseAccentsAndExtraWords()
        {
            Assert.AreEqual((ChatCommand.Summon, "guerrero"), Parse("!invocar guerrero"));
            Assert.AreEqual((ChatCommand.Summon, "Sanador"), Parse("  !INVOCAR   Sanador  y más"));
            Assert.AreEqual((ChatCommand.Summon, (string)null), Parse("!invoca"));
            Assert.AreEqual((ChatCommand.Mission, (string)null), Parse("!Misión"));
            Assert.AreEqual((ChatCommand.Mission, "ya"), Parse("!mision ya"));
            Assert.AreEqual((ChatCommand.Mission, (string)null), Parse("!encargo"));
            Assert.AreEqual((ChatCommand.Party, (string)null), Parse("!grupo"));
            Assert.AreEqual((ChatCommand.Party, (string)null), Parse("!MAZMORRA"));
            Assert.AreEqual((ChatCommand.Style, (string)null), Parse("!estilo"));
            Assert.AreEqual((ChatCommand.Style, (string)null), Parse("!FACHADA"));

            foreach (var text in new[] { "hola", "invocar", "!", "! invocar", "!bailar", "!invocarr", "", "   ", null, "gg !grupo" })
                Assert.AreEqual(ChatCommand.None, ChatCommands.Parse(text, out _), text);
        }

        [Test]
        public void ClassesBySpanishNameWithOrWithoutAccent()
        {
            var expected = new[] { ("Guerrero", AdventurerClass.Warrior), ("caballero", AdventurerClass.Knight), ("LUCHADOR", AdventurerClass.Brawler),
                ("Ladrón", AdventurerClass.Thief), ("ladron", AdventurerClass.Thief), ("Tirador", AdventurerClass.Marksman),
                ("hechicero", AdventurerClass.Sorcerer), ("Brujo", AdventurerClass.Warlock), ("sanador", AdventurerClass.Healer) };
            foreach (var (word, type) in expected) Assert.AreEqual(type, ChatCommands.ParseClass(word), word);
            foreach (var word in new[] { "mago", "", null, "guerrera" }) Assert.IsNull(ChatCommands.ParseClass(word), word);
        }

        [Test]
        public void NamesCannotCarryMarkupControlCharactersOrLength()
        {
            Assert.AreEqual("pepe", ChatCommands.SanitizeName("  pepe \t"));
            Assert.AreEqual("bEvil/b", ChatCommands.SanitizeName("<b>Evil</b>"));
            Assert.AreEqual("ab", ChatCommands.SanitizeName("a\nb\r\u0007"));
            Assert.AreEqual("a b", ChatCommands.SanitizeName("a    b"));
            Assert.AreEqual("abc", ChatCommands.SanitizeName("‮a​bc﻿")); // right-to-left override, zero-width space, BOM
            Assert.AreEqual("Ñandú_99", ChatCommands.SanitizeName("Ñandú_99"));
            Assert.AreEqual(new string('x', ChatCommands.MaxNameLength), ChatCommands.SanitizeName(new string('x', 60)));
            Assert.AreEqual(new string('x', 24), ChatCommands.SanitizeName(new string('x', 24) + "\U0001F600"), "never splits a surrogate pair");
            Assert.AreEqual("", ChatCommands.SanitizeName("\n<>‮ "));
            Assert.AreEqual("", ChatCommands.SanitizeName(null));
        }

        [Test]
        public void BalloonCommandsTakeWholeRestOfMessage()
        {
            Assert.AreEqual((ChatCommand.Balloon, "hola mundo"), Parse("!globo hola mundo"));
            Assert.AreEqual((ChatCommand.Balloon, "qué tal"), Parse("  !DIME   qué   tal "));
            Assert.AreEqual((ChatCommand.Balloon, "vamos al gremio"), Parse("!Hablá vamos al gremio"));
            Assert.AreEqual((ChatCommand.Balloon, (string)null), Parse("!globo"));
            Assert.AreEqual((ChatCommand.Balloon, (string)null), Parse("!glóbó   "));
        }

        [Test]
        public void RequestCommandsTakeWholeRestOfMessage()
        {
            Assert.AreEqual((ChatCommand.Request, "jaja que miedo"), Parse("!pedido jaja que miedo"));
            Assert.AreEqual((ChatCommand.Request, "voy con todo"), Parse("  !SOLICITUD   voy   con   todo "));
            Assert.AreEqual((ChatCommand.Request, "dame algo bueno"), Parse("!Pedír dame algo bueno"));
            Assert.AreEqual((ChatCommand.Request, (string)null), Parse("!pedido"));
            Assert.AreEqual((ChatCommand.Request, (string)null), Parse("!pédídó   "));
        }

        [Test]
        public void BalloonTextCleansTruncatesAndFilters()
        {
            Assert.AreEqual("¡Hola, cómo estás? ¿Todo bien!", BalloonText.Clean("¡Hola, cómo estás? ¿Todo bien!"));
            Assert.AreEqual("hola mundo", BalloonText.Clean("  hola   \t  mundo \n "));
            Assert.AreEqual("bhola/b abc", BalloonText.Clean("<b>hola</b> \u0007‮a​bc﻿"));

            Assert.AreEqual(new string('x', BalloonText.MaxLength), BalloonText.Clean(new string('x', 120)));
            Assert.AreEqual(new string('x', 79), BalloonText.Clean(new string('x', 79) + "\U0001F600"), "never splits a surrogate pair");

            Assert.IsNull(BalloonText.Clean(null));
            Assert.IsNull(BalloonText.Clean("   \n<>‮ "));
            Assert.IsNull(BalloonText.Clean("¡Pútà!"));
            Assert.IsNull(BalloonText.Clean("qué mierda pasó"));
            Assert.IsNull(BalloonText.Clean("what the FUCK"));
            Assert.IsNotNull(BalloonText.Clean("la computadora funciona"));

            Assert.IsNull(BalloonText.Clean("mira https://ejemplo.org"));
            Assert.IsNull(BalloonText.Clean("entra en www.ejemplo.org"));
            Assert.IsNull(BalloonText.Clean("visita ejemplo.com"));
            Assert.IsNull(BalloonText.Clean("únete a discord.gg/abc"));
        }
    }
}
