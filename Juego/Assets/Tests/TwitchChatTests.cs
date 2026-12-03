using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class TwitchChatTests
    {
        const int TimeoutMs = 3000;
        const int ReconnectTimeoutMs = 4500;
        const int PollSleepMs = 10;
        const int MaxHandshakeLines = 10;

        [Test]
        public void ConnectsAnonymouslyHandlesPingReceivesPrivmsgAndReconnectsOnDisconnect()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            TwitchChat chat = null;
            TcpClient serverClient = null;
            TcpClient reconnectClient = null;

            try
            {
                listener.Start();
                int port = ((IPEndPoint)listener.LocalEndpoint).Port;
                chat = new TwitchChat("canal", "127.0.0.1", port, useTls: false);

                serverClient = AcceptWithTimeout(listener, TimeoutMs);
                serverClient.ReceiveTimeout = TimeoutMs;
                serverClient.SendTimeout = TimeoutMs;

                var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
                using (var reader = new StreamReader(serverClient.GetStream(), utf8, detectEncodingFromByteOrderMarks: false, bufferSize: 1024, leaveOpen: true))
                using (var writer = new StreamWriter(serverClient.GetStream(), utf8, bufferSize: 1024, leaveOpen: true) { NewLine = "\r\n", AutoFlush = true })
                {
                    var handshake = new List<string>();
                    bool sawJoin = false;
                    for (int i = 0; i < MaxHandshakeLines; i++)
                    {
                        string line = reader.ReadLine();
                        Assert.IsNotNull(line, "client disconnected before JOIN");
                        handshake.Add(line);
                        if (line == "JOIN #canal")
                        {
                            sawJoin = true;
                            break;
                        }
                    }

                    Assert.IsTrue(sawJoin, "expected JOIN #canal in handshake");

                    string capLine = handshake.Find(l => l.StartsWith("CAP REQ ", StringComparison.Ordinal));
                    Assert.IsNotNull(capLine, "expected CAP REQ line");
                    StringAssert.Contains("twitch.tv/tags", capLine);
                    StringAssert.Contains("twitch.tv/commands", capLine);

                    string passLine = handshake.Find(l => l.StartsWith("PASS ", StringComparison.Ordinal));
                    Assert.AreEqual("PASS " + TwitchChat.AnonymousPass, passLine);
                    Assert.IsFalse(passLine.IndexOf("oauth:", StringComparison.OrdinalIgnoreCase) >= 0, "PASS must not carry an oauth token");

                    string nickLine = handshake.Find(l => l.StartsWith("NICK ", StringComparison.Ordinal));
                    Assert.IsNotNull(nickLine, "expected NICK line");
                    string expectedNickPrefix = "NICK " + TwitchIrc.AnonymousNickPrefix;
                    StringAssert.StartsWith(expectedNickPrefix, nickLine);
                    Assert.AreEqual(expectedNickPrefix.Length + 5, nickLine.Length, "expected 5-digit anonymous suffix");

                    // Connected only once Twitch confirms the channel with a ROOMSTATE; a JOIN alone proves nothing.
                    Thread.Sleep(PollSleepMs * 10);
                    Assert.AreEqual(TwitchStatus.Connecting, chat.Status, "status must wait for the ROOMSTATE");
                    writer.WriteLine("@emote-only=0;followers-only=-1;r9k=0;room-id=1;slow=0;subs-only=0 :tmi.twitch.tv ROOMSTATE #canal");
                    Assert.IsTrue(WaitUntil(() => chat.Status == TwitchStatus.Connected, TimeoutMs), "status did not reach Connected");

                    // Server PING must get a matching PONG.
                    writer.WriteLine("PING :tmi.twitch.tv");
                    string pong = reader.ReadLine();
                    Assert.AreEqual("PONG :tmi.twitch.tv", pong);

                    // Oversized line must be ignored without breaking subsequent messages.
                    writer.WriteLine("@display-name=Spam;user-id=1 :spam!spam@spam.tmi.twitch.tv PRIVMSG #canal :" + new string('x', TwitchIrc.MaxLineLength + 50));

                    // Tagged PRIVMSG must arrive through TryRead with parsed fields.
                    writer.WriteLine(@"@badge-info=;display-name=Ana\sGamer;user-id=12345 :ana_gamer!ana_gamer@ana_gamer.tmi.twitch.tv PRIVMSG #canal :!invocar guerrero");

                    (string userId, string userName, string text) message = default;
                    Assert.IsTrue(WaitUntil(() => chat.TryRead(out message), TimeoutMs), "PRIVMSG did not arrive via TryRead");
                    Assert.AreEqual("12345", message.userId);
                    Assert.AreEqual("Ana Gamer", message.userName);
                    Assert.AreEqual("!invocar guerrero", message.text);
                }

                // Closing the server socket must move the status away from Connected and trigger a reconnect attempt.
                serverClient.Close();
                serverClient = null;

                Assert.IsTrue(WaitUntil(() => chat.Status != TwitchStatus.Connected, TimeoutMs), "status stayed Connected after disconnect");

                reconnectClient = AcceptWithTimeout(listener, ReconnectTimeoutMs);
                Assert.IsNotNull(reconnectClient, "client did not attempt to reconnect");
            }
            finally
            {
                try { chat?.Dispose(); } catch { }
                try { serverClient?.Close(); } catch { }
                try { reconnectClient?.Close(); } catch { }
                try { listener.Stop(); } catch { }
            }

            Assert.AreEqual(TwitchStatus.Disconnected, chat.Status);
        }

        static TcpClient AcceptWithTimeout(TcpListener listener, int timeoutMs)
        {
            var task = listener.AcceptTcpClientAsync();
            Assert.IsTrue(task.Wait(timeoutMs), $"timed out waiting {timeoutMs} ms for TCP client");
            return task.Result;
        }

        static bool WaitUntil(Func<bool> predicate, int timeoutMs)
        {
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < timeoutMs)
            {
                if (predicate()) return true;
                Thread.Sleep(PollSleepMs);
            }
            return predicate();
        }
    }
}
