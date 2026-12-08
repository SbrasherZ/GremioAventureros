using System;
using System.Text;

namespace AdventurersGuild.Core
{
    /// <summary>
    /// Pure IRCv3 parsing helpers for anonymous read-only Twitch chat connections.
    /// </summary>
    public static class TwitchIrc
    {
        public const int MaxLineLength = 8192; // IRCv3 tags can make a legal line far longer than 512
        public const string AnonymousNickPrefix = "justinfan";
        public const int MinChannelLength = 3;
        public const int MaxChannelLength = 25;

        const string ActionPrefix = "\u0001ACTION ";
        const string EmptyAction = "\u0001ACTION\u0001";
        const char CtcpDelimiter = '\u0001';

        static readonly string[] ChannelUrlPrefixes =
        {
            "https://www.twitch.tv/",
            "http://www.twitch.tv/",
            "https://twitch.tv/",
            "http://twitch.tv/",
            "www.twitch.tv/",
            "twitch.tv/",
        };

        /// <summary>
        /// Parses a Twitch IRC PRIVMSG line (with optional IRCv3 tags) into viewer id, display name and text.
        /// Returns false for every other IRC line, malformed input, or lines exceeding <see cref="MaxLineLength"/>.
        /// </summary>
        public static bool TryParsePrivmsg(string line, out string userId, out string userName, out string text) =>
            TryParsePrivmsg(line, out userId, out userName, out text, out _);

        /// <summary>
        /// Parses a Twitch IRC PRIVMSG line (with optional IRCv3 tags) into viewer id, display name, text, and
        /// whether the sender is a channel moderator or the broadcaster (from mod=1 or badges tags).
        /// </summary>
        public static bool TryParsePrivmsg(string line, out string userId, out string userName, out string text, out bool isModerator) =>
            TryParsePrivmsg(line, out userId, out userName, out text, out isModerator, out _);

        /// <summary>Also whether the sender is subscribed to the channel (a subscriber or founder badge).</summary>
        public static bool TryParsePrivmsg(string line, out string userId, out string userName, out string text, out bool isModerator, out bool isSubscriber)
        {
            isSubscriber = false;
            userId = null;
            userName = null;
            text = null;
            isModerator = false;

            if (string.IsNullOrEmpty(line)) return false;
            string raw = line.TrimEnd('\r', '\n');
            if (raw.Length == 0 || raw.Length > MaxLineLength) return false;

            int pos = 0;
            string tagUserId = null;
            string tagDisplayName = null;
            bool tagIsModerator = false, tagIsSubscriber = false;

            // Optional IRCv3 tags block: @key=value;key2=value2
            if (raw[pos] == '@')
            {
                int space = raw.IndexOf(' ', pos + 1);
                if (space <= pos + 1) return false;
                ParseTags(raw, pos + 1, space, out tagUserId, out tagDisplayName, out tagIsModerator, out tagIsSubscriber);
                pos = SkipSpaces(raw, space + 1);
                if (pos >= raw.Length) return false;
            }

            // Required sender prefix: :login!login@login.tmi.twitch.tv
            if (raw[pos] != ':') return false;
            int prefixEnd = raw.IndexOf(' ', pos + 1);
            if (prefixEnd <= pos + 1) return false;
            string login = ExtractLogin(raw, pos + 1, prefixEnd);
            pos = SkipSpaces(raw, prefixEnd + 1);
            if (pos >= raw.Length) return false;

            // Command token must be PRIVMSG.
            int cmdEnd = raw.IndexOf(' ', pos);
            if (cmdEnd <= pos) return false;
            if (!EqualsSlice(raw, pos, cmdEnd - pos, "PRIVMSG")) return false;
            pos = SkipSpaces(raw, cmdEnd + 1);
            if (pos >= raw.Length) return false;

            // Target channel token, followed by space and trailing ':' message.
            int targetEnd = raw.IndexOf(' ', pos);
            if (targetEnd <= pos) return false;
            pos = SkipSpaces(raw, targetEnd + 1);
            if (pos >= raw.Length || raw[pos] != ':') return false;

            string body = UnwrapAction(raw.Substring(pos + 1));

            string resolvedId = !string.IsNullOrEmpty(tagUserId) ? tagUserId : login.ToLowerInvariant();
            if (string.IsNullOrEmpty(resolvedId)) return false;

            string resolvedName = !string.IsNullOrEmpty(tagDisplayName)
                ? tagDisplayName
                : (!string.IsNullOrEmpty(login) ? login : resolvedId);

            userId = resolvedId;
            userName = resolvedName;
            text = body;
            isModerator = tagIsModerator;
            isSubscriber = tagIsSubscriber;
            return true;
        }

        /// <summary>
        /// Matches IRC PING lines (e.g. "PING :tmi.twitch.tv") and extracts the payload for the PONG reply.
        /// </summary>
        public static bool IsPing(string line, out string payload)
        {
            payload = null;
            if (string.IsNullOrEmpty(line)) return false;
            string raw = line.TrimEnd('\r', '\n');
            if (raw.Length < 4 || raw.Length > MaxLineLength) return false;
            if (!raw.StartsWith("PING", StringComparison.Ordinal)) return false;
            if (raw.Length == 4)
            {
                payload = "";
                return true;
            }
            if (raw[4] != ' ') return false;

            int pos = SkipSpaces(raw, 5);
            if (pos < raw.Length && raw[pos] == ':') pos++;
            payload = pos < raw.Length ? raw.Substring(pos) : "";
            return true;
        }

        /// <summary>
        /// Matches Twitch IRC RECONNECT directives (with optional tags and prefix).
        /// </summary>
        public static bool IsReconnect(string line)
        {
            if (string.IsNullOrEmpty(line)) return false;
            string raw = line.TrimEnd('\r', '\n');
            if (raw.Length == 0 || raw.Length > MaxLineLength) return false;

            int pos = 0;
            if (raw[pos] == '@')
            {
                int space = raw.IndexOf(' ', pos + 1);
                if (space < 0) return false;
                pos = SkipSpaces(raw, space + 1);
                if (pos >= raw.Length) return false;
            }

            if (raw[pos] == ':')
            {
                int space = raw.IndexOf(' ', pos + 1);
                if (space < 0) return false;
                pos = SkipSpaces(raw, space + 1);
                if (pos >= raw.Length) return false;
            }

            int end = raw.IndexOf(' ', pos);
            int len = end < 0 ? raw.Length - pos : end - pos;
            return EqualsSlice(raw, pos, len, "RECONNECT");
        }

        /// <summary>
        /// Matches the ROOMSTATE Twitch sends right after a JOIN to an existing channel (needs the twitch.tv/commands
        /// capability). A channel that does not exist gets no answer at all, so this is the only sign the JOIN worked.
        /// </summary>
        public static bool IsRoomState(string line, string channel)
        {
            if (string.IsNullOrEmpty(line) || string.IsNullOrEmpty(channel)) return false;
            string raw = line.TrimEnd('\r', '\n');
            if (raw.Length == 0 || raw.Length > MaxLineLength) return false;

            int pos = 0;
            if (raw[pos] == '@' || raw[pos] == ':')
            {
                int space = raw.IndexOf(' ', pos + 1);
                if (space < 0) return false;
                pos = SkipSpaces(raw, space + 1);
                if (pos < raw.Length && raw[pos] == ':')
                {
                    space = raw.IndexOf(' ', pos + 1);
                    if (space < 0) return false;
                    pos = SkipSpaces(raw, space + 1);
                }
            }
            int end = raw.IndexOf(' ', pos);
            if (end < 0 || !EqualsSlice(raw, pos, end - pos, "ROOMSTATE")) return false;
            pos = SkipSpaces(raw, end + 1);
            if (pos >= raw.Length || raw[pos] != '#') return false;
            end = raw.IndexOf(' ', pos);
            string target = raw.Substring(pos + 1, (end < 0 ? raw.Length : end) - pos - 1);
            return string.Equals(target, channel, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Normalizes a Twitch channel input: trims, strips a twitch.tv URL prefix and a leading '#',
        /// lower-cases, and validates 3-25 ASCII letters, digits or underscores. Returns null if invalid.
        /// </summary>
        public static string NormalizeChannel(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return null;
            string s = input.Trim();

            for (int i = 0; i < ChannelUrlPrefixes.Length; i++)
            {
                string prefix = ChannelUrlPrefixes[i];
                if (s.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    s = s.Substring(prefix.Length);
                    if (s.EndsWith("/", StringComparison.Ordinal))
                        s = s.Substring(0, s.Length - 1);
                    break;
                }
            }

            if (s.Length > 0 && s[0] == '#')
                s = s.Substring(1);

            s = s.ToLowerInvariant();
            if (s.Length < MinChannelLength || s.Length > MaxChannelLength) return null;

            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                bool ok = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_';
                if (!ok) return null;
            }
            return s;
        }

        static void ParseTags(string raw, int start, int end, out string userId, out string displayName, out bool isModerator, out bool isSubscriber)
        {
            userId = null;
            displayName = null;
            isModerator = false;
            isSubscriber = false;

            int pos = start;
            while (pos < end)
            {
                int semi = raw.IndexOf(';', pos, end - pos);
                int entryEnd = semi < 0 ? end : semi;
                int eq = raw.IndexOf('=', pos, entryEnd - pos);
                if (eq > pos)
                {
                    int keyLen = eq - pos;
                    int valStart = eq + 1;
                    int valLen = entryEnd - valStart;
                    if (EqualsSlice(raw, pos, keyLen, "user-id"))
                        userId = valLen > 0 ? UnescapeTagValue(raw, valStart, valLen) : null;
                    else if (EqualsSlice(raw, pos, keyLen, "display-name"))
                        displayName = valLen > 0 ? UnescapeTagValue(raw, valStart, valLen) : null;
                    else if (EqualsSlice(raw, pos, keyLen, "mod"))
                        isModerator |= valLen == 1 && raw[valStart] == '1';
                    else if (EqualsSlice(raw, pos, keyLen, "badges") && valLen > 0)
                    {
                        isModerator |= HasBadge(raw, valStart, valLen, "broadcaster/", "moderator/");
                        isSubscriber |= HasBadge(raw, valStart, valLen, "subscriber/", "founder/");
                    }
                }
                pos = entryEnd + 1;
            }
        }

        static bool HasBadge(string raw, int start, int length, string badgeA, string badgeB)
        {
            int end = start + length;
            int pos = start;
            while (pos < end)
            {
                int comma = raw.IndexOf(',', pos, end - pos);
                int itemEnd = comma < 0 ? end : comma;
                int itemLen = itemEnd - pos;
                if (StartsWithSlice(raw, pos, itemLen, badgeA) || StartsWithSlice(raw, pos, itemLen, badgeB))
                    return true;
                pos = itemEnd + 1;
            }
            return false;
        }

        static bool StartsWithSlice(string raw, int start, int length, string prefix) =>
            length >= prefix.Length && string.CompareOrdinal(raw, start, prefix, 0, prefix.Length) == 0;

        static string UnescapeTagValue(string raw, int start, int length)
        {
            int end = start + length;
            if (raw.IndexOf('\\', start, length) < 0)
                return raw.Substring(start, length);

            var sb = new StringBuilder(length);
            for (int i = start; i < end; i++)
            {
                char c = raw[i];
                if (c != '\\')
                {
                    sb.Append(c);
                    continue;
                }
                if (i + 1 >= end) break;
                char next = raw[++i];
                switch (next)
                {
                    case ':': sb.Append(';'); break;
                    case 's': sb.Append(' '); break;
                    case '\\': sb.Append('\\'); break;
                    case 'r': sb.Append('\r'); break;
                    case 'n': sb.Append('\n'); break;
                    default: sb.Append(next); break;
                }
            }
            return sb.ToString();
        }

        static string ExtractLogin(string raw, int start, int end)
        {
            int bang = raw.IndexOf('!', start, end - start);
            if (bang >= 0) return raw.Substring(start, bang - start);
            int at = raw.IndexOf('@', start, end - start);
            if (at >= 0) return raw.Substring(start, at - start);
            return raw.Substring(start, end - start);
        }

        static string UnwrapAction(string text)
        {
            if (text.StartsWith(ActionPrefix, StringComparison.Ordinal))
            {
                int innerLen = text.Length - ActionPrefix.Length;
                if (innerLen > 0 && text[text.Length - 1] == CtcpDelimiter) innerLen--;
                return text.Substring(ActionPrefix.Length, innerLen);
            }
            return text == EmptyAction ? "" : text;
        }

        static int SkipSpaces(string raw, int pos)
        {
            while (pos < raw.Length && raw[pos] == ' ') pos++;
            return pos;
        }

        static bool EqualsSlice(string raw, int start, int length, string expected) =>
            length == expected.Length && string.CompareOrdinal(raw, start, expected, 0, length) == 0;
    }
}
