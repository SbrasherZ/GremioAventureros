using System;

namespace AdventurersGuild.Core
{
    public enum Rank { F, E, D, C, B, A, S }

    public enum MissionResult { Success, Failure, Defeat }

    public enum Building { Table, MissionBoard, AppraisalCrystal, Tavern }

    // All money in the game is stored in copper (fields named Copper too).
    // 100 copper = 1 silver; 100 silver = 1 gold.
    public static class Currency
    {
        public static string Format(long copper)
        {
            if (copper < 0) return "-" + Format(-copper);
            long gold = copper / 10000, silver = copper / 100 % 100, rest = copper % 100;
            string text = (gold > 0 ? $"{gold}o " : "") + (silver > 0 ? $"{silver}p " : "") + (rest > 0 ? $"{rest}c" : "");
            return text == "" ? "0c" : text.TrimEnd();
        }
    }

    public class Adventurer
    {
        public string Name;
        public Rank Rank;
        public int Experience;
        public int Copper;
        public int Gear; // gear level; lost on defeat
        public Sword Weapon;

        public void Equip(Sword sword) { Weapon = sword; Gear = 1 + (int)sword.Rarity; }

        public Adventurer(string name, Rank rank = Rank.F) { Name = name; Rank = rank; }

        public void GainExperience(int amount)
        {
            Experience += amount;
            while (Rank < Rank.S && Experience >= ExperienceToRankUp(Rank))
            {
                Experience -= ExperienceToRankUp(Rank);
                Rank++;
            }
        }

        public static int ExperienceToRankUp(Rank rank) => 100 * ((int)rank + 1);
    }

    public class Mission
    {
        public const int MaxParty = 4;
        public const double MinDifficulty = 0.8, MaxDifficulty = 1.3;
        public string Name;
        public Rank Rank;          // tier assigned by the Crown; public
        public bool IsDungeon;     // true: party of 1 to MaxParty. false: solo job
        public int Reward;         // in a dungeon it is split among the party
        public double Difficulty;  // multiplier within the tier (1 = average); the Boss only sees an estimate

        public Mission(string name, Rank rank, bool isDungeon, int reward, double difficulty = 1)
        {
            Name = name; Rank = rank; IsDungeon = isDungeon; Reward = reward; Difficulty = difficulty;
        }
    }
}
