namespace AdventurersGuild.Core
{
    // An awake hostile gives up the chase (decision 2026-12-08): unseen for a while or too far from home, it searches a
    // little and walks back to its place awake and alert, not asleep. A pack (a mate of its kind close by) holds on longer.
    public static class PursuitTuning
    {
        public const float LoseInterestSeconds = 20f; // without seeing the player
        public const float LeashDistance = 40f;       // metres from its home (lair, den, post)
        public const float PackPatienceFactor = 1.5f; // a pack holds on 30 s and 60 m
        public const float PackRadius = 12f;          // a mate of its kind this close makes a pack
        public const float SearchSeconds = 6f;        // looking around the last spot before heading home
        public const float SightCheckSeconds = 0.5f;  // how often it checks for a line of sight to the player
        public const float FightBackSeconds = 5f;     // after a blow it fights on this long, even past the leash
    }

    public static class PursuitRules
    {
        public static bool GivesUp(float secondsUnseen, float distanceFromHome, bool inPack)
        {
            float f = inPack ? PursuitTuning.PackPatienceFactor : 1f;
            return secondsUnseen > PursuitTuning.LoseInterestSeconds * f || distanceFromHome > PursuitTuning.LeashDistance * f;
        }
    }
}
