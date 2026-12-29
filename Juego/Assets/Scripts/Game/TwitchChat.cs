using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using AdventurersGuild.Core;
using UnityEngine;

public enum TwitchStatus { Disconnected, Connecting, Connected, Error }

/// <summary>
/// Anonymous read-only Twitch IRC chat source running on a dedicated background thread.
/// Buffers incoming messages in a bounded lock-free queue and stores guild replies locally for on-screen display.
/// </summary>
public sealed class TwitchChat : IChatLink
{
    public const string DefaultHost = "irc.chat.twitch.tv";
    public const int DefaultPort = 6697;
    public const int MaxQueuedMessages = 500;
    public const int MaxRecentReplies = 20;
    public const string AnonymousPass = "SCHMOOPIIE";
    public const int JoinTimeoutSeconds = 10; // no ROOMSTATE by then: the channel does not exist (Twitch never says so)
    public const string ChannelNotFound = "canal no encontrado, revisa el nombre";

    const int AnonymousNickMin = 10000;
    const int AnonymousNickMaxExclusive = 100000;
    const int IdleTimeoutMs = 360000; // Twitch pings about every 5 minutes; silence for longer means a dead socket, and it connects again
    const int ReaderBufferBytes = 4096;
    const int WriterBufferBytes = 1024;
    const int DisposeJoinTimeoutMs = 2000;
    const int MaxErrorLength = 120;

    static readonly int[] BackoffSeconds = { 2, 4, 8, 16, 32, 60 };

    public string Platform => "Twitch";
    public string Channel { get; }
    public TwitchStatus Status => JoinTimedOut ? TwitchStatus.Error : status;
    public string LastError => JoinTimedOut ? ChannelNotFound : lastError;

    bool JoinTimedOut
    {
        get
        {
            long sent = Interlocked.Read(ref joinSentAt);
            return sent != 0 && Stopwatch.GetTimestamp() - sent > JoinTimeoutSeconds * Stopwatch.Frequency;
        }
    }

    // Main-thread only: recent guild answers shown in the bottom-left overlay (anonymous connections cannot post to Twitch).
    public readonly List<(string text, float time)> RecentReplies = new List<(string text, float time)>();
    List<(string text, float time)> IChatLink.RecentReplies => RecentReplies;

    readonly string host;
    readonly int port;
    readonly bool useTls;
    readonly ConcurrentQueue<(string userId, string userName, string text)> incoming =
        new ConcurrentQueue<(string userId, string userName, string text)>();
    readonly ConcurrentDictionary<string, bool> subscribers = new ConcurrentDictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
    readonly ConcurrentDictionary<string, bool> moderators =
        new ConcurrentDictionary<string, bool>(StringComparer.Ordinal);
    readonly object clientLock = new object();
    readonly ManualResetEventSlim stopSignal = new ManualResetEventSlim(false);
    readonly Thread worker;

    TcpClient activeClient;
    volatile TwitchStatus status = TwitchStatus.Connecting;
    volatile string lastError;
    int disposedFlag;
    long joinSentAt; // Stopwatch timestamp of a JOIN Twitch has not confirmed yet; 0 otherwise

    bool IsDisposed => Volatile.Read(ref disposedFlag) != 0;

    public TwitchChat(string channel, string host = DefaultHost, int port = DefaultPort, bool useTls = true)
    {
        string normalized = TwitchIrc.NormalizeChannel(channel);
        if (normalized == null)
            throw new ArgumentException("Invalid Twitch channel.", nameof(channel));
        if (string.IsNullOrWhiteSpace(host))
            throw new ArgumentException("Host must not be empty.", nameof(host));

        Channel = normalized;
        this.host = host;
        this.port = port;
        this.useTls = useTls;

        worker = new Thread(RunLoop)
        {
            IsBackground = true,
            Name = "TwitchChat",
        };
        worker.Start();
    }

    public bool TryRead(out (string userId, string userName, string text) message) =>
        incoming.TryDequeue(out message);

    public bool IsModerator(string userId) =>
        !string.IsNullOrEmpty(userId) && moderators.TryGetValue(userId, out bool isMod) && isMod;

    public bool IsSubscriber(string userId) =>
        !string.IsNullOrEmpty(userId) && subscribers.TryGetValue(userId, out bool isSub) && isSub;

    public void Reply(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        RecentReplies.Add((text, Time.unscaledTime));
        while (RecentReplies.Count > MaxRecentReplies)
            RecentReplies.RemoveAt(0);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref disposedFlag, 1) != 0) return;
        status = TwitchStatus.Disconnected;

        try { stopSignal.Set(); }
        catch (ObjectDisposedException) { }

        TcpClient toClose;
        lock (clientLock)
        {
            toClose = activeClient;
            activeClient = null;
        }
        CloseQuietly(toClose);

        bool joined = worker == null || !worker.IsAlive || Thread.CurrentThread == worker || worker.Join(DisposeJoinTimeoutMs);
        if (joined)
            stopSignal.Dispose();
    }

    void RunLoop()
    {
        int backoffIndex = 0;
        var rng = new System.Random();
        var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        while (!IsDisposed)
        {
            status = TwitchStatus.Connecting;
            TcpClient client = null;
            try
            {
                client = new TcpClient();
                lock (clientLock)
                {
                    if (IsDisposed) break;
                    activeClient = client;
                }

                client.ReceiveTimeout = IdleTimeoutMs;
                client.Connect(host, port);
                if (IsDisposed) break;

                Stream stream = client.GetStream();
                if (useTls)
                {
                    var ssl = new SslStream(stream, leaveInnerStreamOpen: false);
                    ssl.AuthenticateAsClient(host);
                    stream = ssl;
                }

                using (var reader = new StreamReader(stream, utf8, detectEncodingFromByteOrderMarks: false, bufferSize: ReaderBufferBytes, leaveOpen: true))
                using (var writer = new StreamWriter(stream, utf8, bufferSize: WriterBufferBytes, leaveOpen: true) { NewLine = "\r\n", AutoFlush = true })
                {
                    string nick = TwitchIrc.AnonymousNickPrefix + rng.Next(AnonymousNickMin, AnonymousNickMaxExclusive);
                    writer.WriteLine("CAP REQ :twitch.tv/tags twitch.tv/commands");
                    writer.WriteLine($"PASS {AnonymousPass}");
                    writer.WriteLine($"NICK {nick}");
                    writer.WriteLine($"JOIN #{Channel}");

                    backoffIndex = 0;
                    lastError = null;
                    Interlocked.Exchange(ref joinSentAt, Stopwatch.GetTimestamp()); // Connected only once Twitch confirms

                    while (!IsDisposed)
                    {
                        string line = ReadLineBounded(reader, TwitchIrc.MaxLineLength);
                        if (line == null) break;
                        if (line.Length == 0) continue;

                        if (TwitchIrc.IsPing(line, out string payload))
                        {
                            writer.WriteLine(string.IsNullOrEmpty(payload) ? "PONG" : $"PONG :{payload}");
                            continue;
                        }

                        if (TwitchIrc.IsReconnect(line))
                            break;

                        if (TwitchIrc.IsRoomState(line, Channel))
                        {
                            Interlocked.Exchange(ref joinSentAt, 0);
                            status = TwitchStatus.Connected;
                            continue;
                        }

                        if (TwitchIrc.TryParsePrivmsg(line, out string userId, out string userName, out string text, out bool isMod, out bool isSub))
                        {
                            moderators[userId] = isMod;
                            subscribers[userId] = isSub;
                            EnqueueMessage(userId, userName, text);
                        }
                    }
                }

                if (IsDisposed) break;
                status = TwitchStatus.Disconnected;
            }
            catch (Exception e)
            {
                if (IsDisposed) break;
                lastError = FormatError(e);
                status = TwitchStatus.Error;
            }
            finally
            {
                Interlocked.Exchange(ref joinSentAt, 0);
                lock (clientLock)
                {
                    if (activeClient == client) activeClient = null;
                }
                CloseQuietly(client);
            }

            if (IsDisposed) break;
            int waitSeconds = BackoffSeconds[Math.Min(backoffIndex, BackoffSeconds.Length - 1)];
            if (backoffIndex < BackoffSeconds.Length - 1) backoffIndex++;
            try { stopSignal.Wait(waitSeconds * 1000); }
            catch (ObjectDisposedException) { break; }
        }

        status = TwitchStatus.Disconnected;
    }

    void EnqueueMessage(string userId, string userName, string text)
    {
        if (!ChatCommands.WorthQueueing(text, incoming.Count, MaxQueuedMessages)) return;
        incoming.Enqueue((userId, userName, text));
        while (incoming.Count > MaxQueuedMessages && incoming.TryDequeue(out _)) { }
    }

    // Reads one line without allocating unbounded memory when an oversized line arrives.
    // Returns null on EOF, empty string for empty or oversized lines, and the trimmed line otherwise.
    static string ReadLineBounded(StreamReader reader, int maxLength)
    {
        var sb = new StringBuilder();
        bool hasAny = false;
        bool overflow = false;
        int bufferCap = maxLength + 1; // +1 allows a trailing '\r' right before '\n'

        while (true)
        {
            int ch = reader.Read();
            if (ch < 0)
            {
                if (!hasAny) return null;
                break;
            }
            hasAny = true;
            if (ch == '\n') break;
            if (overflow) continue;

            if (sb.Length < bufferCap)
                sb.Append((char)ch);
            else
                overflow = true;
        }

        if (overflow) return "";
        if (sb.Length > 0 && sb[sb.Length - 1] == '\r') sb.Length--;
        return sb.Length > maxLength ? "" : sb.ToString();
    }

    static string FormatError(Exception e)
    {
        string msg = (e.InnerException?.Message ?? e.Message ?? "").Trim();
        if (msg.Length > MaxErrorLength) msg = msg.Substring(0, MaxErrorLength);
        return msg;
    }

    static void CloseQuietly(TcpClient client)
    {
        if (client == null) return;
        try { client.Close(); }
        catch { }
    }
}
