using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    // Procedural Spanish-fantasy names for summoned adventurers beyond the initial fixed list.
    public static class NameGen
    {
        static readonly string[] Starts =
        {
            "Al", "Bri", "Cor", "Da", "El", "Fen", "Gar", "Hel", "Is", "Jor",
            "Ka", "Lor", "Mar", "Nor", "Or", "Ser", "Syl", "Tal", "Val", "Zan"
        };

        static readonly string[] FemaleEnds =
        {
            "na", "wen", "ia", "riel", "beth", "la", "ith", "len", "ra", "ys", "elle", "ara"
        };

        static readonly string[] MaleEnds =
        {
            "ric", "dor", "mir", "ion", "rak", "drin", "van", "os", "ton", "en", "gar", "us"
        };

        static readonly string[] FemaleSuffixes =
        {
            "a", "ia", "na", "la", "ra", "wen", "beth", "riel", "ith", "len", "ys", "elle"
        };

        static readonly Dictionary<string, Gender> StartingGenders = new Dictionary<string, Gender>(StringComparer.OrdinalIgnoreCase)
        {
            ["Aldric"] = Gender.Male, ["Tobias"] = Gender.Male, ["Sen"] = Gender.Male, ["Haruto"] = Gender.Male,
            ["Dorian"] = Gender.Male, ["Bram"] = Gender.Male, ["Ren"] = Gender.Male,
            ["Mira"] = Gender.Female, ["Kaede"] = Gender.Female, ["Lyra"] = Gender.Female, ["Yuki"] = Gender.Female, ["Elise"] = Gender.Female,
        };

        static readonly string[] SurnameStarts =
        {
            "Ar", "Bel", "Cas", "Dor", "Es", "Fal", "Gren", "Hal", "Lan", "Mon", "Nar", "Or", "Pel", "Quin", "Ros", "Sal", "Tor", "Ul", "Ver", "Zar"
        };
        static readonly string[] SurnameEnds =
        {
            "amar", "avel", "dano", "enza", "ilar", "onte", "quera", "salde", "tegui", "vado", "bero", "zano", "dival", "galde", "mera", "tiel", "varro", "condo", "landa", "brisa"
        };

        const int Retries = 16;

        public static Gender? StartingGender(string name) =>
            !string.IsNullOrEmpty(name) && StartingGenders.TryGetValue(name, out var gender) ? gender : (Gender?)null;

        public static Gender GuessGender(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return Gender.Male;
            string clean = name.Trim();
            int space = clean.LastIndexOf(' ');
            if (space > 0 && int.TryParse(clean.Substring(space + 1), out _))
                clean = clean.Substring(0, space);
            foreach (var suffix in FemaleSuffixes)
                if (clean.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) return Gender.Female;
            return Gender.Male;
        }

        public static string Make(Random rng) => Make(rng, null);

        public static string Make(Random rng, ICollection<string> used)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            return Make(rng, rng.Next(2) == 0 ? Gender.Male : Gender.Female, used);
        }

        public static string Make(Random rng, Gender gender, ICollection<string> used = null)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            var ends = gender == Gender.Female ? FemaleEnds : MaleEnds;
            for (int i = 0; i < Retries; i++)
            {
                string candidate = Starts[rng.Next(Starts.Length)] + ends[rng.Next(ends.Length)];
                if (GuessGender(candidate) == gender && !IsUsed(used, candidate)) return candidate;
            }
            string baseName;
            do { baseName = Starts[rng.Next(Starts.Length)] + ends[rng.Next(ends.Length)]; }
            while (GuessGender(baseName) != gender);
            for (int n = 2; ; n++)
            {
                string numbered = $"{baseName} {n}";
                if (!IsUsed(used, numbered)) return numbered;
            }
        }

        public static string Surname(Random rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            return SurnameStarts[rng.Next(SurnameStarts.Length)] + SurnameEnds[rng.Next(SurnameEnds.Length)];
        }

        // One of the guild's own names: a starting one or one Make can give (not a viewer's chat name).
        public static bool IsOurs(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            if (StartingGenders.ContainsKey(name)) return true;
            int space = name.LastIndexOf(' ');
            if (space > 0 && int.TryParse(name.Substring(space + 1), out _)) name = name.Substring(0, space);
            foreach (var start in Starts)
                if (name.StartsWith(start, StringComparison.Ordinal)
                    && (Array.IndexOf(FemaleEnds, name.Substring(start.Length)) >= 0 || Array.IndexOf(MaleEnds, name.Substring(start.Length)) >= 0)) return true;
            return false;
        }

        static bool IsUsed(ICollection<string> used, string name)
        {
            if (used == null || used.Count == 0) return false;
            if (used is HashSet<string> set) return set.Contains(name);
            foreach (var existing in used)
                if (string.Equals(existing, name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }
}
