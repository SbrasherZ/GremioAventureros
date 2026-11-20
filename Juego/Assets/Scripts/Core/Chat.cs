using System;
using System.Globalization;
using System.Text;

namespace AdventurersGuild.Core
{
    public enum ChatCommand { None, Summon, Mission, Party, Plot, Style }

    // Viewer commands from the stream chat. The words are what Spanish-speaking viewers type (input, not display text),
    // compared without case or accents: "!Misión" and "!mision" are the same command.
    public static class ChatCommands
    {
        public const int MaxNameLength = 25; // Twitch's own limit for user names

        static readonly (string word, ChatCommand command)[] Words =
        {
            ("invocar", ChatCommand.Summon), ("invoca", ChatCommand.Summon),
            ("mision", ChatCommand.Mission), ("encargo", ChatCommand.Mission),
            ("grupo", ChatCommand.Party), ("mazmorra", ChatCommand.Party),
            ("parcela", ChatCommand.Plot), ("casa", ChatCommand.Plot),
            ("estilo", ChatCommand.Style), ("fachada", ChatCommand.Style),
        };
        static readonly string[] ClassWords = { "guerrero", "caballero", "luchador", "ladron", "tirador", "hechicero", "brujo", "sanador" }; // AdventurerClass order

        // "!invocar Guerrero" → Summon with argument "Guerrero". Anything else (no "!", unknown word) → None.
        public static ChatCommand Parse(string text, out string argument)
        {
            argument = null;
            var parts = (text ?? "").Trim().Split((char[])null, 3, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0 || parts[0].Length < 2 || parts[0][0] != '!') return ChatCommand.None;
            string word = Fold(parts[0].Substring(1));
            foreach (var (w, command) in Words)
                if (w == word)
                {
                    argument = parts.Length > 1 ? parts[1] : null;
                    return command;
                }
            return ChatCommand.None;
        }

        public static AdventurerClass? ParseClass(string word)
        {
            int i = Array.IndexOf(ClassWords, Fold(word ?? ""));
            return i < 0 ? (AdventurerClass?)null : (AdventurerClass)i;
        }

        static string Fold(string s)
        {
            var folded = new StringBuilder();
            foreach (char c in s.Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) folded.Append(char.ToLowerInvariant(c));
            return folded.ToString();
        }

        // Names are shown on stream: no control or invisible formatting characters (newlines, right-to-left overrides),
        // no rich-text markup characters, runs of spaces collapsed, bounded length. Empty if nothing usable is left.
        public static string SanitizeName(string name)
        {
            var clean = new StringBuilder();
            foreach (char c in name ?? "")
            {
                if (char.IsControl(c) || c == '<' || c == '>' || CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.Format) continue;
                if (char.IsWhiteSpace(c)) { if (clean.Length > 0 && clean[clean.Length - 1] != ' ') clean.Append(' '); continue; }
                clean.Append(c);
            }
            string text = clean.ToString().Trim();
            if (text.Length > MaxNameLength)
                text = text.Substring(0, char.IsHighSurrogate(text[MaxNameLength - 1]) ? MaxNameLength - 1 : MaxNameLength).TrimEnd();
            // PROFANITY FILTER HOOK: a blocklist check on the sanitized name goes here (none for now).
            return text;
        }
    }
}
