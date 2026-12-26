namespace AdventurersGuild.Core
{
    // Connects Weapon.Passive indices (0..3, DisplayText.PassiveNames) to real combat bonuses:
    // 0: Sed de sangre (Bloodlust)      -> lifesteal share on hit
    // 1: Filo eterno (Eternal Edge)     -> damage & crit bonus
    // 2: Bendición del héroe (Blessing) -> bonus vs elites/bosses & slight damage reduction
    // 3: Segundo aliento (Second Wind)  -> vigor restored on hit and kill
    public static class WeaponPassiveTuning
    {
        public const int Bloodlust = 0;
        public const int EternalEdge = 1;
        public const int HeroesBlessing = 2;
        public const int SecondWind = 3;

        public const float BloodlustLifestealBase = 0.06f;
        public const float BloodlustLifestealPerRarity = 0.015f;

        public const float EternalEdgeDamageFactor = 1.08f;
        public const float EternalEdgeCritBonus = 0.06f;

        public const float HeroesBlessingVsEliteBoss = 1.15f;
        public const float HeroesBlessingDamageTakenFactor = 0.92f;

        public const float SecondWindVigorOnHit = 4f;
        public const float SecondWindVigorOnKill = 18f;
    }

    public readonly struct WeaponPassiveBonus
    {
        public readonly float LifestealShare;
        public readonly float DamageFactor;
        public readonly float CritBonus;
        public readonly float VsEliteBossFactor;
        public readonly float DamageTakenFactor;
        public readonly float VigorOnHit;
        public readonly float VigorOnKill;

        public WeaponPassiveBonus(
            float lifestealShare = 0f,
            float damageFactor = 1f,
            float critBonus = 0f,
            float vsEliteBossFactor = 1f,
            float damageTakenFactor = 1f,
            float vigorOnHit = 0f,
            float vigorOnKill = 0f)
        {
            LifestealShare = lifestealShare;
            DamageFactor = damageFactor;
            CritBonus = critBonus;
            VsEliteBossFactor = vsEliteBossFactor;
            DamageTakenFactor = damageTakenFactor;
            VigorOnHit = vigorOnHit;
            VigorOnKill = vigorOnKill;
        }

        public static WeaponPassiveBonus None => new WeaponPassiveBonus(damageFactor: 1f, vsEliteBossFactor: 1f, damageTakenFactor: 1f);
    }

    public static class WeaponPassiveRules
    {
        public static WeaponPassiveBonus Evaluate(Weapon main, Weapon off = null)
        {
            float lifesteal = 0f, dmg = 1f, crit = 0f, vsBoss = 1f, taken = 1f, vigHit = 0f, vigKill = 0f;
            Accumulate(main, ref lifesteal, ref dmg, ref crit, ref vsBoss, ref taken, ref vigHit, ref vigKill);
            Accumulate(off, ref lifesteal, ref dmg, ref crit, ref vsBoss, ref taken, ref vigHit, ref vigKill);
            return new WeaponPassiveBonus(lifesteal, dmg, crit, vsBoss, taken, vigHit, vigKill);
        }

        static void Accumulate(
            Weapon w,
            ref float lifesteal, ref float dmg, ref float crit,
            ref float vsBoss, ref float taken, ref float vigHit, ref float vigKill)
        {
            if (w?.Passive == null) return;
            int r = (int)w.Rarity;
            switch (w.Passive.Value)
            {
                case WeaponPassiveTuning.Bloodlust:
                    lifesteal += WeaponPassiveTuning.BloodlustLifestealBase + WeaponPassiveTuning.BloodlustLifestealPerRarity * r;
                    break;
                case WeaponPassiveTuning.EternalEdge:
                    dmg *= WeaponPassiveTuning.EternalEdgeDamageFactor;
                    crit += WeaponPassiveTuning.EternalEdgeCritBonus;
                    break;
                case WeaponPassiveTuning.HeroesBlessing:
                    vsBoss *= WeaponPassiveTuning.HeroesBlessingVsEliteBoss;
                    taken *= WeaponPassiveTuning.HeroesBlessingDamageTakenFactor;
                    break;
                case WeaponPassiveTuning.SecondWind:
                    vigHit += WeaponPassiveTuning.SecondWindVigorOnHit;
                    vigKill += WeaponPassiveTuning.SecondWindVigorOnKill;
                    break;
            }
        }
    }
}
