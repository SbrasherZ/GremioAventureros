using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class TwitchIrcTests
    {
        [Test]
        public void TryParsePrivmsgParsesTaggedMessageAndPreservesColons()
        {
            string line = "@badge-info=;display-name=Ana_Gamer;user-id=12345 :ana_gamer!ana_gamer@ana_gamer.tmi.twitch.tv PRIVMSG #canal :!invocar guerrero";
            Assert.IsTrue(TwitchIrc.TryParsePrivmsg(line, out string userId, out string userName, out string text));
            Assert.AreEqual("12345", userId);
            Assert.AreEqual("Ana_Gamer", userName);
            Assert.AreEqual("!invocar guerrero", text);

            string withColons = "@color=#FF0000;display-name=Luis;user-id=77 :luis!luis@luis.tmi.twitch.tv PRIVMSG #canal :hora 12:30 : vamos";
            Assert.IsTrue(TwitchIrc.TryParsePrivmsg(withColons, out userId, out userName, out text));
            Assert.AreEqual("77", userId);
            Assert.AreEqual("Luis", userName);
            Assert.AreEqual("hora 12:30 : vamos", text);
        }

        [Test]
        public void TryParsePrivmsgUnescapesDisplayNameTags()
        {
            string line = @"@display-name=Ana\sGamer\:1\\2\r\n;user-id=99 :ana!ana@ana.tmi.twitch.tv PRIVMSG #canal :!grupo";
            Assert.IsTrue(TwitchIrc.TryParsePrivmsg(line, out string userId, out string userName, out string text));
            Assert.AreEqual("99", userId);
            Assert.AreEqual("Ana Gamer;1\\2\r\n", userName);
            Assert.AreEqual("!grupo", text);

            // Escaped backslash before 's' must become literal "\s", not a space.
            string doubleSlash = @"@display-name=A\\sB;user-id=100 :ab!ab@ab.tmi.twitch.tv PRIVMSG #canal :hola";
            Assert.IsTrue(TwitchIrc.TryParsePrivmsg(doubleSlash, out _, out userName, out _));
            Assert.AreEqual(@"A\sB", userName);
        }

        [Test]
        public void TryParsePrivmsgFallsBackToLoginWhenTagsMissingOrEmpty()
        {
            string untagged = ":Ana_Login!ana_login@ana_login.tmi.twitch.tv PRIVMSG #canal :!mision";
            Assert.IsTrue(TwitchIrc.TryParsePrivmsg(untagged, out string userId, out string userName, out string text));
            Assert.AreEqual("ana_login", userId);
            Assert.AreEqual("Ana_Login", userName);
            Assert.AreEqual("!mision", text);

            string emptyTags = "@badge-info=;display-name=;user-id= :Pepe_99!pepe_99@pepe_99.tmi.twitch.tv PRIVMSG #canal :!parcela";
            Assert.IsTrue(TwitchIrc.TryParsePrivmsg(emptyTags, out userId, out userName, out text));
            Assert.AreEqual("pepe_99", userId);
            Assert.AreEqual("Pepe_99", userName);
            Assert.AreEqual("!parcela", text);
        }

        [Test]
        public void TryParsePrivmsgUnwrapsCtcpAction()
        {
            string line = "@display-name=Ana;user-id=42 :ana!ana@ana.tmi.twitch.tv PRIVMSG #canal :\u0001ACTION !globo hola mundo\u0001";
            Assert.IsTrue(TwitchIrc.TryParsePrivmsg(line, out string userId, out string userName, out string text));
            Assert.AreEqual("42", userId);
            Assert.AreEqual("Ana", userName);
            Assert.AreEqual("!globo hola mundo", text);
        }

        [Test]
        public void TryParsePrivmsgRejectsNonPrivmsgEmptyGarbageAndOversizedLines()
        {
            string oversized = "@display-name=Ana;user-id=1 :ana!ana@ana.tmi.twitch.tv PRIVMSG #canal :" + new string('a', TwitchIrc.MaxLineLength);
            string[] rejected =
            {
                null,
                "",
                "   ",
                "garbage without irc structure",
                "@only-tags-no-rest",
                ":prefix-only",
                ":ana!ana@ana.tmi.twitch.tv JOIN #canal",
                ":ana!ana@ana.tmi.twitch.tv PART #canal",
                ":tmi.twitch.tv NOTICE #canal :Welcome",
                ":tmi.twitch.tv 001 justinfan12345 :Welcome, GLHF!",
                "@room-id=1 :tmi.twitch.tv ROOMSTATE #canal",
                "PING :tmi.twitch.tv",
                ":tmi.twitch.tv RECONNECT",
                ":ana!ana@ana.tmi.twitch.tv PRIVMSG #canal",
                ":ana!ana@ana.tmi.twitch.tv PRIVMSG #canal sin_dos_puntos",
                oversized,
            };

            foreach (string line in rejected)
                Assert.IsFalse(TwitchIrc.TryParsePrivmsg(line, out _, out _, out _), line ?? "<null>");
        }

        [Test]
        public void IsPingMatchesPingLinesAndExtractsPayload()
        {
            Assert.IsTrue(TwitchIrc.IsPing("PING :tmi.twitch.tv", out string payload));
            Assert.AreEqual("tmi.twitch.tv", payload);

            Assert.IsTrue(TwitchIrc.IsPing("PING tmi.twitch.tv", out payload));
            Assert.AreEqual("tmi.twitch.tv", payload);

            Assert.IsTrue(TwitchIrc.IsPing("PING :hola mundo\r\n", out payload));
            Assert.AreEqual("hola mundo", payload);

            string oversized = "PING :" + new string('x', TwitchIrc.MaxLineLength);
            foreach (string line in new[] { null, "", "PONG :tmi.twitch.tv", "PINGPONG :x", ":ana!ana@ana.tmi.twitch.tv PRIVMSG #c :PING :x", oversized })
                Assert.IsFalse(TwitchIrc.IsPing(line, out _), line ?? "<null>");
        }

        [Test]
        public void IsReconnectMatchesDirectiveOnly()
        {
            Assert.IsTrue(TwitchIrc.IsReconnect(":tmi.twitch.tv RECONNECT"));
            Assert.IsTrue(TwitchIrc.IsReconnect("RECONNECT"));
            Assert.IsFalse(TwitchIrc.IsReconnect(":ana!ana@ana.tmi.twitch.tv PRIVMSG #c :RECONNECT"));
            Assert.IsFalse(TwitchIrc.IsReconnect(""));
            Assert.IsFalse(TwitchIrc.IsReconnect(null));
        }

        [Test]
        public void NormalizeChannelHandlesUrlsHashCaseAndRejectsInvalid()
        {
            Assert.AreEqual("canal", TwitchIrc.NormalizeChannel("canal"));
            Assert.AreEqual("mi_canal_99", TwitchIrc.NormalizeChannel("  #Mi_Canal_99  "));
            Assert.AreEqual("ana_gamer", TwitchIrc.NormalizeChannel("https://www.twitch.tv/Ana_Gamer"));
            Assert.AreEqual("ana_gamer", TwitchIrc.NormalizeChannel("http://twitch.tv/Ana_Gamer/"));
            Assert.AreEqual("abc", TwitchIrc.NormalizeChannel("twitch.tv/ABC"));
            Assert.AreEqual("test_1", TwitchIrc.NormalizeChannel("www.twitch.tv/Test_1"));
            Assert.AreEqual(new string('a', 25), TwitchIrc.NormalizeChannel(new string('A', 25)));

            string[] invalid =
            {
                null,
                "",
                "   ",
                "#",
                "ab",
                new string('a', 26),
                "mi-canal",
                "mi canal",
                "café",
                "##canal",
                "https://twitch.tv/canal/videos",
                "https://youtube.com/canal",
            };

            foreach (string raw in invalid)
                Assert.IsNull(TwitchIrc.NormalizeChannel(raw), raw ?? "<null>");
        }
    }
}
