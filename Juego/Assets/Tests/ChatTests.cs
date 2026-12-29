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
            Assert.AreEqual((ChatCommand.Summon, "guerrero"), Parse("!unirse guerrero"));
            Assert.AreEqual((ChatCommand.Look, (string)null), Parse("!Estilo"));
            Assert.AreEqual((ChatCommand.Purse, (string)null), Parse("!bolsa"));
            Assert.AreEqual((ChatCommand.Armour, (string)null), Parse("!Armadura"));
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
            Assert.AreEqual("Boss_", ChatCommands.SanitizeName(" Boss "), "the Boss's memory id is not a viewer name");
            Assert.AreEqual("bossa", ChatCommands.SanitizeName("bossa"));
            Assert.AreEqual("ab", ChatCommands.SanitizeName("a\uD800b\uDC00"), "lone surrogate halves are dropped");
            Assert.AreEqual("\U0001F600", ChatCommands.SanitizeName("\U0001F600"), "a whole pair stays");
            Assert.AreEqual("ana", ChatCommands.NormalizeTargetName("@An\uDC00a"), "a malformed message cannot throw in Normalize");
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

        // The same filter guards the names a moderator gives.
        [TestCase("son unas putas")]
        [TestCase("¡MIERDAS!")]
        [TestCase("qué cabrones")]
        [TestCase("fucking noob")]
        [TestCase("vengan a twitch.tv/otro")]
        [TestCase("mira algo.net")]
        [TestCase("tienda.com.ar tiene ofertas")]
        [TestCase("entra en sitio.es/oferta")]
        public void BalloonTextStopsPluralInsultsAndLinksWithoutHttp(string text) => Assert.IsNull(BalloonText.Clean(text));

        [TestCase("todo bien.como estas")]
        [TestCase("vamos.es tarde")]
        [TestCase("ya llegué...gracias")]
        [TestCase("saqué 3.5/10")]
        [TestCase("computadoras y disputas")]
        [TestCase("me gusta .net y la zorrera")]
        public void BalloonTextLetsNormalSentencesThrough(string text) => Assert.AreEqual(text, BalloonText.Clean(text));

        [Test]
        public void ModeratorCommandsParseArgumentsAndHelpers()
        {
            Assert.AreEqual((ChatCommand.Remove, "@Ana"), Parse("!quitar @Ana"));
            Assert.AreEqual((ChatCommand.Remove, "Sir Ana"), Parse("  !QUITAR   Sir   Ana "));
            Assert.AreEqual((ChatCommand.Remove, (string)null), Parse("!quitar"));

            Assert.AreEqual((ChatCommand.Rename, "@Ana Nuevo Nombre"), Parse("!renombrar @Ana Nuevo Nombre"));
            Assert.AreEqual((ChatCommand.Rename, "bruno Caballero"), Parse("!RENOMBRAR bruno Caballero"));
            Assert.AreEqual((ChatCommand.Rename, (string)null), Parse("!renombrar"));

            Assert.AreEqual((ChatCommand.Balloons, "off"), Parse("!globos off"));
            Assert.AreEqual((ChatCommand.Balloons, "on"), Parse("!GLOBOS on"));
            Assert.AreEqual((ChatCommand.Balloons, "apagar"), Parse("!globos apagar"));
            Assert.AreEqual((ChatCommand.Balloons, "encender"), Parse("!globos encender"));

            Assert.IsTrue(ChatCommands.IsModeratorCommand(ChatCommand.Remove));
            Assert.IsTrue(ChatCommands.IsModeratorCommand(ChatCommand.Rename));
            Assert.IsTrue(ChatCommands.IsModeratorCommand(ChatCommand.Balloons));
            Assert.IsFalse(ChatCommands.IsModeratorCommand(ChatCommand.Summon));
            Assert.IsFalse(ChatCommands.IsModeratorCommand(ChatCommand.Balloon));

            Assert.AreEqual(true, ChatCommands.ParseBalloonsToggle("on"));
            Assert.AreEqual(true, ChatCommands.ParseBalloonsToggle("ENCENDER"));
            Assert.AreEqual(false, ChatCommands.ParseBalloonsToggle("off"));
            Assert.AreEqual(false, ChatCommands.ParseBalloonsToggle("Apagar"));
            Assert.IsNull(ChatCommands.ParseBalloonsToggle("talvez"));
            Assert.IsNull(ChatCommands.ParseBalloonsToggle(null));

            Assert.IsTrue(ChatCommands.TrySplitRename("@Ana Sir Ana", out string target, out string newName));
            Assert.AreEqual(("@Ana", "Sir Ana"), (target, newName));
            Assert.IsFalse(ChatCommands.TrySplitRename("@Ana", out _, out _));
            Assert.IsFalse(ChatCommands.TrySplitRename("   ", out _, out _));

            Assert.AreEqual("jose", ChatCommands.NormalizeTargetName("@José"));
            Assert.AreEqual("ana", ChatCommands.NormalizeTargetName("  @ANA  "));
            Assert.AreEqual("ana", ChatCommands.NormalizeTargetName("ana"));
        }

        // Chat clients add an invisible U+E0000 to a message sent twice, or the platform drops it.
        [Test]
        public void ARepeatedCommandStillFindsItsTarget()
        {
            const string repeated = " \U000E0000";
            Assert.AreEqual(ChatCommand.Remove, ChatCommands.Parse("!quitar @pepe" + repeated, out string target));
            Assert.AreEqual("pepe", ChatCommands.NormalizeTargetName(target));
            Assert.AreEqual("José 🎲", ChatCommands.SanitizeName("José 🎲" + repeated), "other emoji stay");
        }

        // While the player is away nobody reads the chat: talk never takes the place of a command that waits.
        [Test]
        public void TalkLeavesRoomForTheCommandsWaiting()
        {
            const int max = 500;
            var queue = new System.Collections.Generic.List<string>();
            void Say(string text) { if (ChatCommands.WorthQueueing(text, queue.Count, max)) queue.Add(text); }
            Say("!unirse guerrero");
            for (int i = 0; i < max * 2; i++) Say("jaja " + i);
            Say("!mision");
            Assert.Less(queue.Count, max);
            Assert.AreEqual(("!unirse guerrero", "!mision"), (queue[0], queue[queue.Count - 1]));
        }

        // A viewer called like a word of the log would take that word off every line when removed.
        [Test]
        public void ANameThatIsAWordOfTheLogIsMarked()
        {
            Assert.AreEqual("gremio_", ChatCommands.SanitizeName("gremio"));
            Assert.AreEqual("Jefe_", ChatCommands.SanitizeName("Jefe"));
            Assert.AreEqual("del_", ChatCommands.SanitizeName("del"));
            Assert.AreEqual("Gremlin", ChatCommands.SanitizeName("Gremlin"));
        }

        [Test]
        public void SomeoneWhoLeftTheGuildBuysNoPlot()
        {
            var guild = new Guild();
            var a = new Adventurer("Pepe") { ViewerId = "1", Copper = 1000000 };
            guild.Adventurers.Add(a);
            guild.Depart(a);
            Assert.IsFalse(guild.BuyPlot(a, 3, 1, 1.0));
        }

        // Every name the filter turned into "Aventurero" used to be the same person for memories, the log and !quitar.
        [Test]
        public void ANameAlreadyTakenGetsANumber()
        {
            var names = new System.Collections.Generic.List<string>();
            for (int i = 0; i < 12; i++) names.Add(ChatCommands.FreeName(ChatCommands.SanitizeName("fuck" + i), names.Contains));
            Assert.AreEqual("Aventurero", names[0]);
            Assert.AreEqual("Aventurero 2", names[1]);
            CollectionAssert.AllItemsAreUnique(names);
            Assert.AreEqual("pepe", ChatCommands.FreeName("pepe", names.Contains));
            string longest = new string('x', ChatCommands.MaxNameLength);
            Assert.AreEqual(ChatCommands.MaxNameLength, ChatCommands.FreeName(longest, n => n == longest).Length);
        }

        [TestCase("Carta")]
        [TestCase("Grupo")]
        [TestCase("Boss")]
        public void AViewerCalledLikeAWordOfTheLogIsFoundAndAnsweredByTheirLogin(string login)
        {
            string kept = ChatCommands.SanitizeName(login);
            Assert.AreNotEqual(login, kept, "kept apart from the word");
            Assert.AreEqual(ChatCommands.NormalizeTargetName(kept), ChatCommands.NormalizeTargetName("@" + login));
            Assert.AreEqual(login, ChatCommands.LoginOf(kept));
            Assert.AreEqual("pepe_", ChatCommands.LoginOf("pepe_"), "an ordinary name that ends like that stays");
        }
    }
}
