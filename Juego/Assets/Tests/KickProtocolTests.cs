using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class KickProtocolTests
    {
        // The "data" field is JSON inside a JSON string, as Pusher sends it.
        const string ChatFrame = "{\"event\":\"App\\\\Events\\\\ChatMessageEvent\",\"data\":\"{\\\"id\\\":\\\"abc\\\",\\\"content\\\":\\\"!invocar guerrero [emote:37226:KEKW]\\\","
            + "\\\"sender\\\":{\\\"id\\\":4242,\\\"username\\\":\\\"Ana_Gamer\\\",\\\"identity\\\":{\\\"color\\\":\\\"#fff\\\",\\\"badges\\\":[{\\\"type\\\":\\\"moderator\\\",\\\"text\\\":\\\"Moderator\\\"}]}}}\",\"channel\":\"chatrooms.1.v2\"}";

        [Test]
        public void ParseFrameReadsDoubleEncodedChatMessage()
        {
            Assert.AreEqual(KickProtocol.FrameKind.Chat, KickProtocol.ParseFrame(ChatFrame, out string id, out string name, out string text, out bool mod));
            Assert.AreEqual("kick:4242", id);
            Assert.AreEqual("Ana_Gamer", name);
            Assert.AreEqual("!invocar guerrero KEKW", text);
            Assert.IsTrue(mod);
        }

        [Test]
        public void ParseFrameWithoutModeratorBadgeIsNotModerator()
        {
            string frame = "{\"event\":\"App\\\\Events\\\\ChatMessageEvent\",\"data\":{\"content\":\"hola\",\"sender\":{\"id\":7,\"username\":\"Pepe\",\"identity\":{\"badges\":[{\"type\":\"subscriber\"}]}}}}";
            Assert.AreEqual(KickProtocol.FrameKind.Chat, KickProtocol.ParseFrame(frame, out string id, out _, out string text, out bool mod));
            Assert.AreEqual("kick:7", id);
            Assert.AreEqual("hola", text);
            Assert.IsFalse(mod);
        }

        [Test]
        public void ParseFrameRecognisesPusherControlFramesAndIgnoresJunk()
        {
            Assert.AreEqual(KickProtocol.FrameKind.Ping, KickProtocol.ParseFrame("{\"event\":\"pusher:ping\",\"data\":{}}", out _, out _, out _, out _));
            Assert.AreEqual(KickProtocol.FrameKind.ConnectionEstablished,
                KickProtocol.ParseFrame("{\"event\":\"pusher:connection_established\",\"data\":\"{\\\"socket_id\\\":\\\"1.2\\\"}\"}", out _, out _, out _, out _));
            Assert.AreEqual(KickProtocol.FrameKind.SubscriptionSucceeded,
                KickProtocol.ParseFrame("{\"event\":\"pusher_internal:subscription_succeeded\",\"data\":\"{}\"}", out _, out _, out _, out _));
            Assert.AreEqual(KickProtocol.FrameKind.Other, KickProtocol.ParseFrame("not json", out _, out _, out _, out _));
            Assert.AreEqual(KickProtocol.FrameKind.Other, KickProtocol.ParseFrame("{\"event\":\"App\\\\Events\\\\ChatMessageEvent\",\"data\":\"{broken\"}", out _, out _, out _, out _));
            Assert.AreEqual(KickProtocol.FrameKind.Other, KickProtocol.ParseFrame(null, out _, out _, out _, out _));
        }

        [Test]
        public void NormalizeChannelAcceptsSlugUrlAndDigits()
        {
            Assert.AreEqual("ana_gamer", KickProtocol.NormalizeChannel("  Ana_Gamer "));
            Assert.AreEqual("ana", KickProtocol.NormalizeChannel("https://kick.com/Ana/videos?x=1"));
            Assert.AreEqual("12345", KickProtocol.NormalizeChannel("12345"));
            Assert.IsNull(KickProtocol.NormalizeChannel("bad name"));
            Assert.IsNull(KickProtocol.NormalizeChannel(""));
            Assert.IsTrue(KickProtocol.IsChatroomId("12345", out long id));
            Assert.AreEqual(12345, id);
            Assert.IsFalse(KickProtocol.IsChatroomId("ana", out _));
            Assert.AreEqual("ana-gamer", KickProtocol.ApiSlug("ana_gamer"));
        }

        [Test]
        public void ChatroomIdAndSubscribeFrame()
        {
            Assert.IsTrue(KickProtocol.TryParseChatroomId("{\"id\":9,\"slug\":\"ana\",\"chatroom\":{\"id\":555,\"chatable_type\":\"App\\\\Models\\\\Channel\"}}", out long room));
            Assert.AreEqual(555, room);
            Assert.IsFalse(KickProtocol.TryParseChatroomId("<html>Just a moment</html>", out _));
            StringAssert.Contains("chatrooms.555.v2", KickProtocol.SubscribeFrame(555));
        }
    }
}
