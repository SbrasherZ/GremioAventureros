using System;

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
            "fuck", "shit", "bitch", "asshole", "faggot", "nigger"
        };

        static readonly string[] UrlTokens = { "http", "www.", ".com", ".gg/" };

        /// <summary>
        /// Removes control/format characters and rich-text brackets, collapses spaces, rejects URLs and blocked
        /// whole words, and trims to <see cref="MaxLength"/> without splitting a surrogate pair.
        /// </summary>
        public static string Clean(string text)
        {
            string cleaned = ChatCommands.StripAndCollapse(text);
            if (cleaned.Length == 0) return null;

            string folded = ChatCommands.Fold(cleaned);
            foreach (var token in UrlTokens)
                if (folded.Contains(token)) return null;
            if (ContainsBlockedWord(folded)) return null;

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
                if (i > start && Array.IndexOf(BlockedWords, folded.Substring(start, i - start)) >= 0) return true;
            }
            return false;
        }
    }
}
