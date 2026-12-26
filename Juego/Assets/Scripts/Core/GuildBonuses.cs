using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    // Everything the Boss's fights earn from outside the fight, in one place: what a screen promises is read from here.
    public readonly struct BossBonuses
    {
        public readonly float Damage, Poise, Xp, Copper, ManaRegen, StaminaRegen; // factors
        public readonly float Crit;                                               // added chance

        public BossBonuses(float damage, float crit, float poise, float xp, float copper, float manaRegen, float staminaRegen)
        {
            Damage = damage; Crit = crit; Poise = poise; Xp = xp; Copper = copper; ManaRegen = manaRegen; StaminaRegen = staminaRegen;
        }
    }

    public static class GuildBonuses
    {
        public static readonly BossBonuses None = new BossBonuses(1f, 0f, 1f, 1f, 1f, 1f, 1f);

        // Shares of one kind add up; a world event and the party's synergy multiply on top.
        public static BossBonuses Of(Guild g, PartySynergyResult synergy, bool chatBlessing = false)
        {
            if (g == null) return None;
            var title = TitleCatalog.Of(g.EquippedTitle);
            bool path = g.BossPath != ClassPath.None;
            var way = ClassPathRules.Of(g.BossPath);
            var pet = GuildPetRules.SpecOf(g.ActivePet);
            bool feast = GuildFestivals.FeastActive(g), some = synergy.Kind != PartySynergyKind.None;
            float chatRegen = chatBlessing ? StreamTuning.HypeRegenBonus : 0f;
            return new BossBonuses(
                damage: (1f + title.DamageBonus) * (path ? way.DamageFactor : 1f) * (some ? synergy.DamageFactor : 1f),
                crit: title.CritBonus + (path ? way.CritBonus : 0f) + (pet?.CritBonus ?? 0f) + (some ? synergy.CritBonus : 0f),
                poise: (path ? way.PoiseFactor : 1f) * (some ? synergy.PoiseFactor : 1f),
                xp: (1f + title.XpBonus + (pet?.ExpBonus ?? 0f) + (feast ? GuildFestivalTuning.FeastXpBonus : 0f)
                    + (chatBlessing ? StreamTuning.HypeXpBonus : 0f)) * WorldEventRules.XpMultiplier(g.ActiveWorldEvent) * (some ? synergy.XpFactor : 1f),
                copper: (1f + title.GoldBonus + (pet?.CopperBonus ?? 0f)) * WorldEventRules.GoldMultiplier(g.ActiveWorldEvent),
                manaRegen: (1f + (pet?.ManaRegenBonus ?? 0f) + chatRegen) * WorldEventRules.ManaRegenMultiplier(g.ActiveWorldEvent),
                staminaRegen: 1f + (feast ? GuildFestivalTuning.FeastStaminaRegenBonus : 0f) + chatRegen);
        }

        public static PartySynergyResult SynergyOf(AdventurerClass boss, IReadOnlyList<Adventurer> party)
        {
            var classes = new List<AdventurerClass> { boss };
            for (int i = 0; i < (party?.Count ?? 0); i++)
                if (party[i] != null) classes.Add(party[i].Class);
            return PartySynergyRules.Evaluate(classes); // None below two members
        }
    }
}
