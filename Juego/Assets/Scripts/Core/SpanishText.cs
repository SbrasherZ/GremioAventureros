using System.Text.RegularExpressions;

namespace AdventurersGuild.Core
{
    // An alias with its article ("el Hurón de Ondar") inside a sentence: "de el" and "a el" join, and the article that starts a
    // sentence takes its capital.
    public static class SpanishText
    {
        static readonly Regex Join = new Regex(@"\b(de|a|De|A) el (?=\p{Lu}|encargo «)", RegexOptions.CultureInvariant);
        static readonly Regex Start = new Regex(@"(^[\s·]*|(?<!\.)[.!?] )([¿¡«]?)([el])([al]) (?=\p{Lu})", RegexOptions.CultureInvariant);

        // "1 arma", "3 armas".
        public static string Count(int n, string one, string many) => $"{n} {(n == 1 ? one : many)}";

        public static string Polish(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            text = Join.Replace(text, m => m.Groups[1].Value + "l ");
            return Start.Replace(text, m => m.Groups[1].Value + m.Groups[2].Value + char.ToUpperInvariant(m.Groups[3].Value[0]) + m.Groups[4].Value + " ");
        }
    }
}
