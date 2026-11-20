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
    }
}
