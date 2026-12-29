namespace AdventurersGuild.Core
{
    public sealed class AdventurerCardData
    {
        public string Name;
        public string GuildName;
        public KingdomId Kingdom;
        public AdventurerClass Class;
        public Rank Rank;
        public int Level;
        public int Copper;
        public string BestWeaponName;
        public string WeaponEpithet;
        public string Title;
        public int BestiaryKills;
        public int DungeonsCompleted;
    }

    public static class AdventurerCardBuilder
    {
        public static AdventurerCardData Build(Guild guild, string weaponName, string title = "")
        {
            if (guild == null) return new AdventurerCardData();
            var main = guild.PlayerGear?.MainHand?.Weapon;
            return new AdventurerCardData
            {
                Name = guild.PlayerLook?.Name ?? "Jefe",
                GuildName = guild.Name ?? Guild.DefaultGuildName,
                Kingdom = guild.Kingdom,
                Class = guild.PlayerClass,
                Rank = guild.PlayerAdventurer?.Rank ?? guild.Rank, // the Boss's is his guild's
                Level = guild.PlayerStats?.Level ?? 1,
                Copper = guild.PlayerCopper,
                BestWeaponName = weaponName ?? "—",
                WeaponEpithet = main != null ? WeaponHistoryRules.Epithet(main) : "",
                Title = title ?? "",
                BestiaryKills = guild.Bestiary.TotalKills,
                DungeonsCompleted = guild.DungeonsCompleted,
            };
        }
    }
}
