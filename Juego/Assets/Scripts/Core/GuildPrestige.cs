namespace AdventurersGuild.Core
{
    public readonly struct GuildPrestigeInfo
    {
        public readonly int TierIndex;
        public readonly string TitleEs;
        public readonly string TitleEn;
        public readonly float LightWarmth;
        public readonly float DustIntensity;
        public readonly float ReputationBonusShare;

        public GuildPrestigeInfo(int tierIndex, string titleEs, string titleEn, float lightWarmth, float dustIntensity, float reputationBonusShare)
        {
            TierIndex = tierIndex;
            TitleEs = titleEs;
            TitleEn = titleEn;
            LightWarmth = lightWarmth;
            DustIntensity = dustIntensity;
            ReputationBonusShare = reputationBonusShare;
        }
    }

    public static class GuildPrestigeRules
    {
        public static GuildPrestigeInfo ForRank(Rank r) => r switch
        {
            Rank.F => new GuildPrestigeInfo(0, "Refugio Humilde", "Humble Shelter", 0.0f, 0.35f, 0.00f),
            Rank.E => new GuildPrestigeInfo(1, "Posada Emergente", "Rising Inn", 0.15f, 0.50f, 0.05f),
            Rank.D => new GuildPrestigeInfo(2, "Sede Respetada", "Respected Hall", 0.30f, 0.65f, 0.10f),
            Rank.C => new GuildPrestigeInfo(3, "Baluarte del Reino", "Realm Bastion", 0.50f, 0.80f, 0.15f),
            Rank.B => new GuildPrestigeInfo(4, "Salón Dorado", "Golden Hall", 0.72f, 0.92f, 0.22f),
            Rank.A => new GuildPrestigeInfo(5, "Cámara Real", "Royal Chamber", 0.88f, 1.00f, 0.30f),
            _ => new GuildPrestigeInfo(6, "Leyenda Imperial", "Imperial Legend", 1.00f, 1.15f, 0.40f),
        };
    }
}