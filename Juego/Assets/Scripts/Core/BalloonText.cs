using System;
using System.Text.RegularExpressions;

namespace AdventurersGuild.Core
{
    // Cleans and filters viewer !globo messages before showing them in a speech bubble over an adventurer.
    public static class BalloonText
    {
        public const int MaxLength = 80;
        public const float CooldownSeconds = 20f;

        // PROFANITY FILTER: extend as needed
        static readonly string[] BlockedWords =
        {
            "puta", "puto", "mierda", "pendejo", "pendeja", "gilipollas", "cabron", "maricon", "zorra",
            "fuck", "fucking", "fucker", "shit", "bitch", "asshole", "faggot", "nigger"
        };

        static readonly string[] UrlTokens = { "http", "www." };
        // A site without http: "x.com", "x.tv/y". A word that merely starts like one after a missing space ("bien.como") is not;
        // endings that are also Spanish words (.es, .me) count only with a slash.
        static readonly Regex Site = new Regex(@"[a-z0-9]\.(?:[a-z]{2,}/|(?:com|net|org|tv|gg|io|xyz|ly|app|dev|live|shop|link|stream|ru)(?![a-z0-9]))", RegexOptions.CultureInvariant);

        /// <summary>
        /// Removes control/format characters and rich-text brackets, collapses spaces, rejects URLs and blocked
        /// whole words (and their plurals), and trims to <see cref="MaxLength"/> without splitting a surrogate pair.
        /// </summary>
        public static string Clean(string text)
        {
            string cleaned = ChatCommands.StripAndCollapse(text);
            if (cleaned.Length == 0) return null;

            string folded = ChatCommands.Fold(cleaned);
            foreach (var token in UrlTokens)
                if (folded.Contains(token)) return null;
            if (Site.IsMatch(folded) || ContainsBlockedWord(folded)) return null;

            cleaned = ChatCommands.TruncateSurrogateSafe(cleaned, MaxLength);
            return cleaned.Length == 0 ? null : cleaned;
        }

        static bool ContainsBlockedWord(string folded)
        {
            int i = 0;
            while (i < folded.Length)
            {
                while (i < folded.Length && !char.IsLetterOrDigit(folded[i])) i++;
                int start = i;
                while (i < folded.Length && char.IsLetterOrDigit(folded[i])) i++;
                if (i > start && IsBlocked(folded.Substring(start, i - start))) return true;
            }
            return false;
        }

        static bool IsBlocked(string word) =>
            Array.Exists(BlockedWords, b => word == b || word == b + "s" || word == b + "es");
    }
}
