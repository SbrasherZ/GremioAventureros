using System;

namespace AdventurersGuild.Core
{
    public enum ShrineKind
    {
        WarAltar,
        ManaSpring,
        FortuneShrine,
        BloodPact,
        PurificationAltar,
    }

    public readonly struct ShrineEffect
    {
        public readonly ShrineKind Kind;
        public readonly float HealShare;
        public readonly float ManaRestoreShare;
        public readonly float HealthCostShare;
        public readonly Buff? BuffGranted;
        public readonly float BuffSeconds;
        public readonly bool CleanseAll;
        public readonly int BonusCopper;

        public ShrineEffect(
            ShrineKind kind,
            float healShare = 0f,
            float manaRestoreShare = 0f,
            float healthCostShare = 0f,
            Buff? buffGranted = null,
            float buffSeconds = 0f,
            bool cleanseAll = false,
            int bonusCopper = 0)
        {
            Kind = kind;
            HealShare = healShare;
            ManaRestoreShare = manaRestoreShare;
            HealthCostShare = healthCostShare;
            BuffGranted = buffGranted;
            BuffSeconds = buffSeconds;
            CleanseAll = cleanseAll;
            BonusCopper = bonusCopper;
        }
    }

    public static class ShrineRules
    {
        static readonly ShrineKind[] All = (ShrineKind[])Enum.GetValues(typeof(ShrineKind));

        public static ShrineKind Roll(int seed, int roomIndex)
        {
            var rng = new Random(unchecked(seed * 1597 + roomIndex * 313));
            return All[rng.Next(All.Length)];
        }

        public static ShrineEffect Activate(ShrineKind kind, Rank rank = Rank.F) => kind switch
        {
            ShrineKind.WarAltar => new ShrineEffect(kind, buffGranted: Buff.Might, buffSeconds: 45f),
            ShrineKind.ManaSpring => new ShrineEffect(kind, manaRestoreShare: 1f, buffGranted: Buff.Haste, buffSeconds: 30f),
            ShrineKind.FortuneShrine => new ShrineEffect(kind, bonusCopper: 40 * (1 + (int)rank), buffGranted: Buff.Bless, buffSeconds: 45f),
            ShrineKind.BloodPact => new ShrineEffect(kind, healthCostShare: 0.20f, buffGranted: Buff.Flurry, buffSeconds: 45f, bonusCopper: 75 * (1 + (int)rank)),
            ShrineKind.PurificationAltar => new ShrineEffect(kind, healShare: 0.45f, cleanseAll: true, buffGranted: Buff.Guard, buffSeconds: 35f),
            _ => new ShrineEffect(kind),
        };

        public static string Name(ShrineKind kind, bool english = false) => kind switch
        {
            ShrineKind.WarAltar => english ? "War Altar" : "Altar de Guerra",
            ShrineKind.ManaSpring => english ? "Mana Spring" : "Fuente de Maná",
            ShrineKind.FortuneShrine => english ? "Fortune Shrine" : "Santuario de Fortuna",
            ShrineKind.BloodPact => english ? "Blood Pact" : "Pacto de Sangre",
            ShrineKind.PurificationAltar => english ? "Purification Altar" : "Altar de Purificación",
            _ => "",
        };
    }
}
