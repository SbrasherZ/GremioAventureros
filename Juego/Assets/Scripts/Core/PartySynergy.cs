using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public enum PartySynergyKind { None, ClassicTrinity, SteelVanguard, ArcaneConclave, SwiftPack, GuildBonds }

    public readonly struct PartySynergyResult
    {
        public readonly PartySynergyKind Kind;
        public readonly float DamageFactor;
        public readonly float PoiseFactor;
        public readonly float CritBonus;
        public readonly float XpFactor;

        public PartySynergyResult(PartySynergyKind kind, float damageFactor = 1f, float poiseFactor = 1f, float critBonus = 0f, float xpFactor = 1f)
        {
            Kind = kind;
            DamageFactor = damageFactor;
            PoiseFactor = poiseFactor;
            CritBonus = critBonus;
            XpFactor = xpFactor;
        }
    }

    public static class PartySynergyRules
    {
        public static PartySynergyResult Evaluate(IReadOnlyList<AdventurerClass> members)
        {
            if (members == null || members.Count < 2) return new PartySynergyResult(PartySynergyKind.None);
            int tanks = 0, healers = 0, casters = 0, agile = 0, melee = 0;
            for (int i = 0; i < members.Count; i++)
            {
                switch (members[i])
                {
                    case AdventurerClass.Knight: tanks++; melee++; break;
                    case AdventurerClass.Warrior: melee++; break;
                    case AdventurerClass.Brawler: agile++; melee++; break;
                    case AdventurerClass.Thief: agile++; break;
                    case AdventurerClass.Marksman: agile++; break;
                    case AdventurerClass.Sorcerer:
                    case AdventurerClass.Warlock: casters++; break;
                    case AdventurerClass.Healer: healers++; casters++; break;
                }
            }

            if (tanks >= 1 && healers >= 1 && (casters >= 2 || agile >= 1 || melee >= 2))
                return new PartySynergyResult(PartySynergyKind.ClassicTrinity, damageFactor: 1.08f, poiseFactor: 1.12f, xpFactor: 1.08f);
            if (melee >= 3)
                return new PartySynergyResult(PartySynergyKind.SteelVanguard, poiseFactor: 1.20f, damageFactor: 1.06f);
            if (casters >= 2)
                return new PartySynergyResult(PartySynergyKind.ArcaneConclave, damageFactor: 1.10f, critBonus: 0.04f);
            if (agile >= 2)
                return new PartySynergyResult(PartySynergyKind.SwiftPack, critBonus: 0.06f, xpFactor: 1.05f);
            return new PartySynergyResult(PartySynergyKind.GuildBonds, xpFactor: 1.05f);
        }

        public static string Name(PartySynergyKind kind, bool english = false) => kind switch
        {
            PartySynergyKind.ClassicTrinity => english ? "Classic Trinity" : "Trinidad Clásica",
            PartySynergyKind.SteelVanguard => english ? "Steel Vanguard" : "Vanguardia de Acero",
            PartySynergyKind.ArcaneConclave => english ? "Arcane Conclave" : "Cónclave Arcano",
            PartySynergyKind.SwiftPack => english ? "Swift Pack" : "Manada Veloz",
            PartySynergyKind.GuildBonds => english ? "Guild Bonds" : "Lazos del Gremio",
            _ => "",
        };
    }
}
