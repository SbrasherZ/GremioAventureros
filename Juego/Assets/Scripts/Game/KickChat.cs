using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using AdventurersGuild.Core;
using UnityEngine;

/// <summary>
/// Anonymous read-only Kick chat source (Pusher websocket, see <see cref="KickProtocol"/>) on a dedicated background thread.
/// Same shape as <see cref="TwitchChat"/>: bounded queue for incoming messages, guild replies kept locally for the on-screen feed.
/// Channel is a slug, or the numeric chatroom id typed by hand when Kick's API (Cloudflare) refuses the lookup.
/// </summary>
public sealed class KickChat : IChatLink
{
    public const int MaxQueuedMessages = 500;
    public const int MaxRecentReplies = 20;

    const int ReceiveBufferBytes = 4096;
    const int LookupTimeoutSeconds = 10;
    const int IdleTimeoutMs = 180000; // Pusher pings about every 2 minutes; silence for longer means a dead socket
    const int DisposeJoinTimeoutMs = 2000;
    const int MaxErrorLength = 120;
    const string LookupBlockedMessage = "No se pudo buscar el canal (Kick lo bloquea?). Escribe el id numerico del chat.";

    static readonly int[] BackoffSeconds = { 2, 4, 8, 16, 32, 60 };

    public string Platform => "Kick";
    public string Channel { get; }
    public TwitchStatus Status => status;
    public string LastError => lastError;

    // Main-thread only: recent guild answers shown in the bottom-left overlay.
    // shortcut: Kick only lets a logged-in (OAuth) client post, and this connection is anonymous, so Reply never reaches the chat;
    // upgrade to the official chat API with an OAuth token if the streamer wants the guild to answer in the chat itself.
    public readonly List<(string text, float time)> RecentReplies = new List<(string text, float time)>();
    List<(string text, float time)> IChatLink.RecentReplies => RecentReplies;

    readonly ConcurrentQueue<(string userId, string userName, string text)> incoming =
        new ConcurrentQueue<(string userId, string userName, string text)>();
    readonly ConcurrentDictionary<string, bool> subscribers = new ConcurrentDictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
    readonly ConcurrentDictionary<string, bool> moderators =
        new ConcurrentDictionary<string, bool>(StringComparer.Ordinal);
    readonly CancellationTokenSource cts = new CancellationTokenSource();
    readonly Thread worker;

    volatile TwitchStatus status = TwitchStatus.Connecting;
    volatile string lastError;
    long chatroomId; // 0 until known; kept across reconnects
    int disposedFlag;

    bool IsDisposed => Volatile.Read(ref disposedFlag) != 0;

    public KickChat(string channel)
    {
        string normalized = KickProtocol.NormalizeChannel(channel);
        if (normalized == null)
            throw new ArgumentException("Invalid Kick channel.", nameof(channel));
        Channel = normalized;
        if (KickProtocol.IsChatroomId(normalized, out long id)) chatroomId = id;

        worker = new Thread(RunLoop) { IsBackground = true, Name = "KickChat" };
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
        try { cts.Cancel(); }
        catch (ObjectDisposedException) { }

        bool joined = worker == null || !worker.IsAlive || Thread.CurrentThread == worker || worker.Join(DisposeJoinTimeoutMs);
        if (joined) cts.Dispose();
    }

    void RunLoop()
    {
        int backoffIndex = 0;
        var ct = cts.Token;

        while (!IsDisposed)
        {
            status = TwitchStatus.Connecting;
            try
            {
                if (chatroomId == 0)
                {
                    chatroomId = LookupChatroomId(ct);
                    if (chatroomId == 0) throw new InvalidOperationException(LookupBlockedMessage);
                }

                using (var ws = new ClientWebSocket())
                {
                    ws.ConnectAsync(new Uri(KickProtocol.WebSocketUrl), ct).GetAwaiter().GetResult();
                    ReadLoop(ws, ct, ref backoffIndex);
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

            if (IsDisposed) break;
            int waitSeconds = BackoffSeconds[Math.Min(backoffIndex, BackoffSeconds.Length - 1)];
            if (backoffIndex < BackoffSeconds.Length - 1) backoffIndex++;
            if (ct.WaitHandle.WaitOne(waitSeconds * 1000)) break;
        }

        status = TwitchStatus.Disconnected;
    }

    void ReadLoop(ClientWebSocket ws, CancellationToken ct, ref int backoffIndex)
    {
        var buffer = new byte[ReceiveBufferBytes];
        var frame = new StringBuilder();
        var utf8 = new UTF8Encoding(false);
        // One decoder per message: a multi-byte character split across two receives must not turn into U+FFFD.
        var decoder = utf8.GetDecoder();
        var chars = new char[utf8.GetMaxCharCount(ReceiveBufferBytes)];

        while (!IsDisposed && ws.State == WebSocketState.Open)
        {
            frame.Clear();
            decoder.Reset();
            bool overflow = false;
            WebSocketReceiveResult result;
            do
            {
                // A silent socket for IdleTimeoutMs is treated as dead: the cancellation falls out as an exception and we reconnect.
                using (var idle = CancellationTokenSource.CreateLinkedTokenSource(ct))
                {
                    idle.CancelAfter(IdleTimeoutMs);
                    result = ws.ReceiveAsync(new ArraySegment<byte>(buffer), idle.Token).GetAwaiter().GetResult();
                }
                if (result.MessageType == WebSocketMessageType.Close) return;
                if (frame.Length < KickProtocol.MaxFrameLength)
                    frame.Append(chars, 0, decoder.GetChars(buffer, 0, result.Count, chars, 0, result.EndOfMessage));
                else overflow = true;
            } while (!result.EndOfMessage);
            if (overflow) continue;

            switch (KickProtocol.ParseFrame(frame.ToString(), out string userId, out string userName, out string text, out bool isMod, out bool isSub))
            {
                case KickProtocol.FrameKind.ConnectionEstablished:
                    Send(ws, KickProtocol.SubscribeFrame(chatroomId), ct);
                    break;
                case KickProtocol.FrameKind.SubscriptionSucceeded:
                    backoffIndex = 0;
                    lastError = null;
                    status = TwitchStatus.Connected;
                    break;
                case KickProtocol.FrameKind.Ping:
                    Send(ws, KickProtocol.PongFrame, ct);
                    break;
                case KickProtocol.FrameKind.Chat:
                    moderators[userId] = isMod;
                    subscribers[userId] = isSub;
                    if (!ChatCommands.WorthQueueing(text, incoming.Count, MaxQueuedMessages)) break;
                    incoming.Enqueue((userId, userName, text));
                    while (incoming.Count > MaxQueuedMessages && incoming.TryDequeue(out _)) { }
                    break;
            }
        }
    }

    static void Send(ClientWebSocket ws, string json, CancellationToken ct) =>
        ws.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(json)), WebSocketMessageType.Text, true, ct).GetAwaiter().GetResult();

    // Returns 0 when Kick's API refuses or answers something unreadable (Cloudflare challenge, unknown channel).
    long LookupChatroomId(CancellationToken ct)
    {
        try
        {
            using (var http = new HttpClient { Timeout = TimeSpan.FromSeconds(LookupTimeoutSeconds) })
            using (var request = new HttpRequestMessage(HttpMethod.Get, KickProtocol.ChannelApiUrl + Uri.EscapeDataString(KickProtocol.ApiSlug(Channel))))
            {
                request.Headers.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0 Safari/537.36");
                request.Headers.TryAddWithoutValidation("Accept", "application/json");
                using (var response = http.SendAsync(request, ct).GetAwaiter().GetResult())
                {
                    if (!response.IsSuccessStatusCode) return 0;
                    string body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    return KickProtocol.TryParseChatroomId(body, out long id) ? id : 0;
                }
            }
        }
        catch (Exception) when (!IsDisposed) { return 0; }
    }

    static string FormatError(Exception e)
    {
        string msg = (e.InnerException?.Message ?? e.Message ?? "").Trim();
        if (msg.Length > MaxErrorLength) msg = msg.Substring(0, MaxErrorLength);
        return msg;
    }
}
