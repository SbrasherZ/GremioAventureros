namespace AdventurersGuild.Game { } // reserved

/// <summary>
/// Lightweight runtime ES/EN string selector driven by <see cref="GameSettings.IsEnglish"/>.
/// Spanish remains the default so core gameplay and existing Spanish-asserting tests are unaffected.
/// </summary>
public static class Loc
{
    public static bool IsEnglish => GameSettings.IsEnglish;

    public static string T(string es, string en) => IsEnglish ? en : es;

    public static string[] Pick(string[] es, string[] en) => IsEnglish ? en : es;
}
