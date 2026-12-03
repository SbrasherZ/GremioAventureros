using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace AdventurersGuild.Core
{
    /// <summary>
    /// Pure helpers for anonymous read-only Kick chat. Kick has no public read protocol for chat without OAuth,
    /// so this follows the unofficial one the kick.com web client uses: a Pusher websocket.
    /// Protocol checked 2026-11-27 against the community crate kick-api 0.1.7 (docs.rs/crate/kick-api/0.1.7/source/src/live_chat.rs):
    /// connect to <see cref="WebSocketUrl"/>, wait for pusher:connection_established, send pusher:subscribe for
    /// chatrooms.{chatroomId}.v2, answer pusher:ping with pusher:pong, chat arrives as event App\Events\ChatMessageEvent
    /// whose "data" is a JSON document encoded inside a JSON string (double-encoded). The chatroom id comes from
    /// https://kick.com/api/v2/channels/{slug} (chatroom.id). Not verified against a live channel; it may change without notice.
    /// </summary>
    public static class KickProtocol
    {
        // Kick retired the old key (32cbd69e...) in October 2026; this one subscribed to a chatroom from the author's PC on 2026-12-03.
        // shortcut: hard-coded key and Kick rotates it; if it stops connecting, ask web.kick.com/api/v1/realtime/connection for the
        // current one, or move to Centrifugo.
        public const string WebSocketUrl = "wss://ws-us2.pusher.com/app/34bf7a0ff419a2a775b9?protocol=7&client=js&version=8.4.0&flash=false";
        public const string ChannelApiUrl = "https://kick.com/api/v2/channels/";
        public const string ChatEvent = "App\\Events\\ChatMessageEvent";
        public const string PongFrame = "{\"event\":\"pusher:pong\",\"data\":{}}";
        public const string ViewerIdPrefix = "kick:"; // keeps Kick ids from colliding with raw Twitch ids already in saves
        public const int MaxFrameLength = 16384;
        public const int MaxChannelLength = 25;

        const int MaxJsonDepth = 24;

        static readonly string[] UrlPrefixes =
        {
            "https://www.kick.com/", "http://www.kick.com/", "https://kick.com/", "http://kick.com/", "www.kick.com/", "kick.com/",
        };

        static readonly Regex Emote = new Regex(@"\[emote:\d+:([^\]]*)\]", RegexOptions.Compiled);

        public enum FrameKind { Other, ConnectionEstablished, Ping, SubscriptionSucceeded, Chat }

        public static string SubscribeFrame(long chatroomId) =>
            "{\"event\":\"pusher:subscribe\",\"data\":{\"auth\":\"\",\"channel\":\"chatrooms." + chatroomId.ToString(CultureInfo.InvariantCulture) + ".v2\"}}";

        /// <summary>
        /// Accepts a channel slug, a kick.com URL or a numeric chatroom id (typed by hand when the lookup is blocked).
        /// Returns the lower-cased slug or the digits, or null when the input is not usable.
        /// </summary>
        public static string NormalizeChannel(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return null;
            string s = input.Trim().ToLowerInvariant();
            foreach (string prefix in UrlPrefixes)
                if (s.StartsWith(prefix, StringComparison.Ordinal)) { s = s.Substring(prefix.Length); break; }
            int cut = s.IndexOfAny(new[] { '/', '?', '#' });
            if (cut >= 0) s = s.Substring(0, cut);
            s = s.TrimStart('@');
            if (s.Length == 0 || s.Length > MaxChannelLength) return null;
            foreach (char c in s)
                if (!((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-')) return null;
            return s;
        }

        // shortcut: an all-digit input is always read as a chatroom id, so a channel whose slug is only digits cannot be reached by name; fine until one shows up.
        public static bool IsChatroomId(string normalized, out long id)
        {
            id = 0;
            if (string.IsNullOrEmpty(normalized)) return false;
            foreach (char c in normalized) if (c < '0' || c > '9') return false;
            return long.TryParse(normalized, NumberStyles.None, CultureInfo.InvariantCulture, out id) && id > 0;
        }

        // Kick's API uses hyphens where the display name has underscores.
        public static string ApiSlug(string normalized) => normalized.Replace('_', '-');

        /// <summary>Reads user.profile_pic (the photo's address) out of the channels API response.</summary>
        public static bool TryParseProfilePic(string json, out string url)
        {
            url = null;
            if (!(TryParseJson(json) is Dictionary<string, object> root)) return false;
            url = root.TryGetValue("user", out object user) && user is Dictionary<string, object> u
                && u.TryGetValue("profile_pic", out object pic) ? pic as string : null;
            return !string.IsNullOrEmpty(url);
        }

        /// <summary>Reads chatroom.id out of the channels API response.</summary>
        public static bool TryParseChatroomId(string json, out long chatroomId)
        {
            chatroomId = 0;
            if (!(TryParseJson(json) is Dictionary<string, object> root)) return false;
            return root.TryGetValue("chatroom", out object room) && room is Dictionary<string, object> r
                && TryGetLong(r, "id", out chatroomId) && chatroomId > 0;
        }

        /// <summary>
        /// Classifies one websocket text frame. For <see cref="FrameKind.Chat"/> the out values are filled
        /// (userId carries <see cref="ViewerIdPrefix"/>); a chat event that cannot be read is <see cref="FrameKind.Other"/>.
        /// </summary>
        public static FrameKind ParseFrame(string frame, out string userId, out string userName, out string text, out bool isModerator) =>
            ParseFrame(frame, out userId, out userName, out text, out isModerator, out _);

        /// <summary>Also whether the sender is subscribed to the channel (a subscriber, founder or og badge).</summary>
        public static FrameKind ParseFrame(string frame, out string userId, out string userName, out string text, out bool isModerator, out bool isSubscriber)
        {
            isSubscriber = false;
            userId = userName = text = null;
            isModerator = false;
            if (string.IsNullOrEmpty(frame) || frame.Length > MaxFrameLength) return FrameKind.Other;
            if (!(TryParseJson(frame) is Dictionary<string, object> root)) return FrameKind.Other;
            string ev = GetString(root, "event");
            switch (ev)
            {
                case "pusher:connection_established": return FrameKind.ConnectionEstablished;
                case "pusher:ping": return FrameKind.Ping;
                case "pusher_internal:subscription_succeeded": return FrameKind.SubscriptionSucceeded;
                case ChatEvent: break;
                default: return FrameKind.Other;
            }

            root.TryGetValue("data", out object data);
            if (data is string inner) data = TryParseJson(inner); // double-encoded
            if (!(data is Dictionary<string, object> msg)) return FrameKind.Other;
            if (!(msg.TryGetValue("sender", out object s) && s is Dictionary<string, object> sender)) return FrameKind.Other;
            if (!TryGetLong(sender, "id", out long id) || id <= 0) return FrameKind.Other;
            string name = GetString(sender, "username");
            string content = GetString(msg, "content");
            if (string.IsNullOrWhiteSpace(name) || content == null) return FrameKind.Other;
            content = Emote.Replace(content, "$1").Trim();
            if (content.Length == 0) return FrameKind.Other;

            if (sender.TryGetValue("identity", out object ident) && ident is Dictionary<string, object> identity
                && identity.TryGetValue("badges", out object b) && b is List<object> badges)
                foreach (object badge in badges)
                    if (badge is Dictionary<string, object> bd)
                    {
                        string type = GetString(bd, "type");
                        if (type == "moderator" || type == "broadcaster") isModerator = true;
                        if (type == "subscriber" || type == "founder" || type == "og") isSubscriber = true;
                    }

            userId = ViewerIdPrefix + id.ToString(CultureInfo.InvariantCulture);
            userName = name.Trim();
            text = content;
            return FrameKind.Chat;
        }

        static string GetString(Dictionary<string, object> o, string key) =>
            o.TryGetValue(key, out object v) ? v as string : null;

        static bool TryGetLong(Dictionary<string, object> o, string key, out long value)
        {
            value = 0;
            if (!o.TryGetValue(key, out object v)) return false;
            if (v is double d) { value = (long)d; return true; }
            return v is string str && long.TryParse(str, NumberStyles.None, CultureInfo.InvariantCulture, out value);
        }

        // ---- minimal JSON reader: objects -> Dictionary, arrays -> List, numbers -> double, null on malformed input ----

        public static object TryParseJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                int i = 0;
                return ReadValue(json, ref i, 0);
            }
            catch (FormatException) { return null; }
        }

        static void SkipWs(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        static object ReadValue(string s, ref int i, int depth)
        {
            if (depth > MaxJsonDepth) throw new FormatException();
            SkipWs(s, ref i);
            if (i >= s.Length) throw new FormatException();
            char c = s[i];
            if (c == '{')
            {
                var o = new Dictionary<string, object>();
                i++;
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == '}') { i++; return o; }
                while (true)
                {
                    SkipWs(s, ref i);
                    if (i >= s.Length || s[i] != '"') throw new FormatException();
                    string key = ReadString(s, ref i);
                    SkipWs(s, ref i);
                    if (i >= s.Length || s[i] != ':') throw new FormatException();
                    i++;
                    o[key] = ReadValue(s, ref i, depth + 1);
                    SkipWs(s, ref i);
                    if (i >= s.Length) throw new FormatException();
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == '}') { i++; return o; }
                    throw new FormatException();
                }
            }
            if (c == '[')
            {
                var l = new List<object>();
                i++;
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == ']') { i++; return l; }
                while (true)
                {
                    l.Add(ReadValue(s, ref i, depth + 1));
                    SkipWs(s, ref i);
                    if (i >= s.Length) throw new FormatException();
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == ']') { i++; return l; }
                    throw new FormatException();
                }
            }
            if (c == '"') return ReadString(s, ref i);
            if (Literal(s, ref i, "true")) return true;
            if (Literal(s, ref i, "false")) return false;
            if (Literal(s, ref i, "null")) return null;
            int start = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            if (i == start || !double.TryParse(s.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture, out double num))
                throw new FormatException();
            return num;
        }

        static bool Literal(string s, ref int i, string word)
        {
            if (string.CompareOrdinal(s, i, word, 0, word.Length) != 0) return false;
            i += word.Length;
            return true;
        }

        static string ReadString(string s, ref int i)
        {
            i++; // opening quote
            var sb = new StringBuilder();
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') return sb.ToString();
                if (c != '\\') { sb.Append(c); continue; }
                if (i >= s.Length) break;
                char e = s[i++];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 't': sb.Append('\t'); break;
                    case 'r': sb.Append('\r'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u':
                        if (i + 4 > s.Length || !int.TryParse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int code))
                            throw new FormatException();
                        sb.Append((char)code);
                        i += 4;
                        break;
                    default: sb.Append(e); break; // \" \\ \/
                }
            }
            throw new FormatException();
        }
    }
}
