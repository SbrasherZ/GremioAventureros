using System;
using System.Globalization;
using System.Text;

namespace AdventurersGuild.Core
{
    public enum ChatCommand { None, Summon, Mission, Party, Plot, Style, Balloon, Request, Remove, Rename, Balloons, Look, Purse, Profile, Duel, Cheer, Vote, Top, Bid, Tournament, Armour }

    // Viewer commands from the stream chat. The words are what Spanish-speaking viewers type (input, not display text),
    // compared without case or accents: "!Misión" and "!mision" are the same command.
    public static class ChatCommands
    {
        public const int MaxNameLength = 25; // Twitch's own limit for user names
        const string ReservedNameSuffix = "_";

        static readonly (string word, ChatCommand command)[] Words =
        {
            ("unirse", ChatCommand.Summon), ("invocar", ChatCommand.Summon), ("invoca", ChatCommand.Summon),
            ("mision", ChatCommand.Mission), ("encargo", ChatCommand.Mission),
            ("grupo", ChatCommand.Party), ("mazmorra", ChatCommand.Party),
            ("parcela", ChatCommand.Plot), ("casa", ChatCommand.Plot),
            ("fachada", ChatCommand.Style),
            ("estilo", ChatCommand.Look), ("apariencia", ChatCommand.Look),
            ("bolsa", ChatCommand.Purse), ("dinero", ChatCommand.Purse),
            ("globo", ChatCommand.Balloon), ("dime", ChatCommand.Balloon), ("habla", ChatCommand.Balloon),
            ("pedido", ChatCommand.Request), ("solicitud", ChatCommand.Request), ("pedir", ChatCommand.Request),
            ("quitar", ChatCommand.Remove),
            ("renombrar", ChatCommand.Rename),
            ("globos", ChatCommand.Balloons),
            ("perfil", ChatCommand.Profile), ("rango", ChatCommand.Profile),
            ("duelo", ChatCommand.Duel),
            ("apoyar", ChatCommand.Cheer), ("animar", ChatCommand.Cheer), ("hype", ChatCommand.Cheer),
            ("votar", ChatCommand.Vote), ("voto", ChatCommand.Vote),
            ("top", ChatCommand.Top), ("ranking", ChatCommand.Top),
            ("pujar", ChatCommand.Bid), ("bid", ChatCommand.Bid),
            ("torneo", ChatCommand.Tournament), ("tournament", ChatCommand.Tournament),
            ("armadura", ChatCommand.Armour),
        };
        static readonly string[] ClassWords = { "guerrero", "caballero", "luchador", "ladron", "tirador", "hechicero", "brujo", "sanador" }; // AdventurerClass order

        // "!invocar Guerrero" → Summon with argument "Guerrero". Balloon, Request, Remove and Rename take the whole rest of the message; anything else → None.
        public static ChatCommand Parse(string text, out string argument)
        {
            argument = null;
            var parts = (text ?? "").Trim().Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0 || parts[0].Length < 2 || parts[0][0] != '!') return ChatCommand.None;
            string word = Fold(parts[0].Substring(1));
            foreach (var (w, command) in Words)
                if (w == word)
                {
                    argument = parts.Length <= 1 ? null
                        : command is ChatCommand.Balloon or ChatCommand.Request or ChatCommand.Remove or ChatCommand.Rename or ChatCommand.Duel
                            ? string.Join(" ", parts, 1, parts.Length - 1)
                        : parts[1];
                    return command;
                }
            return ChatCommand.None;
        }

        // Nobody reads the chat while the player is away on an outing. Half of what may wait is kept for commands, so that talk,
        // which the guild does not use, never pushes an early !unirse out.
        public static bool WorthQueueing(string text, int waiting, int max) => waiting < max / 2 || Parse(text, out _) != ChatCommand.None;

        // Who may summon: everyone, or only subscribers when the Boss says so; the streamer and moderators always may.
        public static bool MaySummon(bool subscribersOnly, bool isModerator, bool isSubscriber) => !subscribersOnly || isModerator || isSubscriber;

        public static bool IsModeratorCommand(ChatCommand command) =>
            command is ChatCommand.Remove or ChatCommand.Rename or ChatCommand.Balloons;

        public static bool? ParseBalloonsToggle(string argument) => Fold((argument ?? "").Trim()) switch
        {
            "on" or "encender" => true,
            "off" or "apagar" => false,
            _ => (bool?)null,
        };

        // Splits "@target new name" into target and newName; returns false if either part is missing.
        public static bool TrySplitRename(string argument, out string target, out string newName)
        {
            target = null;
            newName = null;
            if (string.IsNullOrWhiteSpace(argument)) return false;
            string trimmed = argument.Trim();
            int split = -1;
            for (int i = 0; i < trimmed.Length; i++)
                if (char.IsWhiteSpace(trimmed[i])) { split = i; break; }
            if (split <= 0) return false;
            target = trimmed.Substring(0, split);
            newName = trimmed.Substring(split + 1).Trim();
            return target.Length > 0 && newName.Length > 0;
        }

        // Normalizes a target name for lookup: trims, strips a leading '@', collapses spaces, and removes case and accents.
        public static string NormalizeTargetName(string raw)
        {
            string s = StripAndCollapse(raw);
            if (s.Length > 0 && s[0] == '@') s = s.Substring(1).TrimStart();
            return Fold(LoginOf(s));
        }

        // The guild keeps a viewer called "Carta" as "Carta_" (SanitizeName): the chat goes on writing, and being answered, by the account's own name.
        public static string LoginOf(string name)
        {
            if (name == null || !name.EndsWith(ReservedNameSuffix, StringComparison.Ordinal)) return name;
            string login = name.Substring(0, name.Length - ReservedNameSuffix.Length);
            return IsReserved(login) ? login : name;
        }

        static bool IsReserved(string name) =>
            string.Equals(name, Memory.BossId, StringComparison.OrdinalIgnoreCase) || Array.IndexOf(LogWords, Fold(name)) >= 0;

        public static AdventurerClass? ParseClass(string word)
        {
            int i = Array.IndexOf(ClassWords, Fold(word ?? ""));
            return i < 0 ? (AdventurerClass?)null : (AdventurerClass)i;
        }

        internal static string Fold(string s)
        {
            var folded = new StringBuilder();
            foreach (char c in DropLoneSurrogates(s).Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) folded.Append(char.ToLowerInvariant(c));
            return folded.ToString();
        }

        // A malformed chat message can carry half of a surrogate pair; string.Normalize throws on it.
        static bool IsLoneSurrogate(string s, int i) =>
            char.IsHighSurrogate(s[i]) ? i + 1 >= s.Length || !char.IsLowSurrogate(s[i + 1])
            : char.IsLowSurrogate(s[i]) && (i == 0 || !char.IsHighSurrogate(s[i - 1]));

        static string DropLoneSurrogates(string s)
        {
            StringBuilder clean = null;
            for (int i = 0; i < s.Length; i++)
            {
                if (IsLoneSurrogate(s, i)) { clean ??= new StringBuilder(s, 0, i, s.Length); continue; }
                clean?.Append(s[i]);
            }
            return clean?.ToString() ?? s;
        }

        internal static string StripAndCollapse(string raw)
        {
            var clean = new StringBuilder();
            raw = DropLoneSurrogates(raw ?? "");
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (c == '\uDB40') { i++; continue; } // U+E0000 and its tags: invisible, chat clients add one to a repeated message
                if (char.IsControl(c) || c == '<' || c == '>' || CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.Format) continue;
                if (char.IsWhiteSpace(c)) { if (clean.Length > 0 && clean[clean.Length - 1] != ' ') clean.Append(' '); continue; }
                clean.Append(c);
            }
            return clean.ToString().Trim();
        }

        internal static string TruncateSurrogateSafe(string text, int maxLength)
        {
            if (text.Length <= maxLength) return text;
            return text.Substring(0, char.IsHighSurrogate(text[maxLength - 1]) ? maxLength - 1 : maxLength).TrimEnd();
        }

        // Names are shown on stream: no control or invisible formatting characters (newlines, right-to-left overrides),
        // no rich-text markup characters, runs of spaces collapsed, bounded length. Empty if nothing usable is left.
        // Configurable profanity filter hook: blocks obvious slurs/offensive tokens for stream safety.
        public static readonly string[] BlockedNameTokens = { "nazi", "hitler", "puta", "mierda", "fuck", "shit" };

        public const string FilteredName = "Aventurero", NoName = "Anónimo"; // stand in for a name that cannot be shown

        static readonly string[] LogWords =
        {
            "a", "al", "con", "de", "del", "el", "ella", "en", "es", "la", "las", "lo", "los", "no", "para", "por", "que", "se", "si", "su", "sus", "un", "una", "y",
            "aventurero", "aventurera", "caja", "carta", "casa", "contrato", "corona", "dia", "encargo", "gremio", "grupo", "jefe", "mazmorra", "mision", "nivel", "oro",
            "parcela", "pedido", "pueblo", "rango", "recepcionista", "registro", "reino", "reputacion", "salon", "tablon", "tienda", "viewer",
        };

        public static string SanitizeName(string name)
        {
            string text = TruncateSurrogateSafe(StripAndCollapse(name), MaxNameLength);
            string folded = Fold(text);
            for (int i = 0; i < BlockedNameTokens.Length; i++)
            {
                if (folded.Contains(BlockedNameTokens[i]))
                    return FilteredName;
            }
            // Memories name the Boss with a reserved id; a viewer called that would read as the Boss.
            // And a viewer called like a word of the log would change every line that has it when they are renamed or removed.
            if (IsReserved(text)) text += ReservedNameSuffix;
            return text;
        }

        // Names stand for people in memories, in the log and in the moderators' commands: a second "pepe" becomes "pepe 2".
        public static string FreeName(string name, Func<string, bool> taken)
        {
            if (!taken(name)) return name;
            for (int i = 2; ; i++)
            {
                string tail = " " + i, free = TruncateSurrogateSafe(name, MaxNameLength - tail.Length) + tail;
                if (!taken(free)) return free;
            }
        }
    }
}
