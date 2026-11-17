using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public enum Rarity { Common, Uncommon, Rare, Epic, Legendary, Mythic }

    public enum BladeType { ShortSword, Greatsword, Saber, Sword }

    public class Sword
    {
        public int BlueprintSeed, ValueSeed;
        public Rarity Rarity;
        public int Material; // index 0..SwordGenerator.MaterialCount-1; display text lives in the presentation layer

        // Name parts as data; the presentation layer assembles the display name.
        public BladeType BladeType;
        public string ProperName; // only Legendary and above; null otherwise
        public int? NameEffect => Effects.Count > 0 ? Effects[0].type : (int?)null; // its suffix goes in the name

        // Shape, in meters. Used by the 3D model generator.
        public float BladeLength, BladeWidth, Curve, Tip, GuardWidth, GripLength, PommelSize;
        public int GuardShape, PommelShape;

        public int Damage;
        public readonly List<(int type, int value)> Effects = new List<(int, int)>(); // type: index 0..EffectCount-1
        public int? Passive, Active;  // index 0..PassiveCount-1 / 0..ActiveCount-1; null if none
        public int EstimatedValue;    // real value; the player does not see it
        public int? AppraisedValue;   // what the appraiser said; null if nobody appraised it
    }

    // A sword comes from two seeds: the blueprint seed fixes rarity, material, shape and which effects it has;
    // the value seed fixes how much each number is worth. Found loot: both equal.
    // Forging from a blueprint: same blueprint seed and a different value seed.
    public static class SwordGenerator
    {
        public const int MaterialCount = 6, EffectCount = 8, PassiveCount = 4, ActiveCount = 4;
        static readonly string[] SyllablesA = { "Val", "Kar", "Eld", "Mor", "Syl", "Dra", "Ast", "Fen" };
        static readonly string[] SyllablesB = { "dris", "gath", "ion", "wen", "thar", "mir", "ael", "zor" };

        // Per rarity: cumulative cap out of 1000, chance of passive and of active. Number of effects = rarity.
        static readonly int[] RarityCap = { 600, 850, 950, 990, 999, 1000 };
        static readonly double[] PassiveChance = { 0, 0, 0.3, 0.6, 1, 1 };
        static readonly double[] ActiveChance = { 0, 0, 0, 0.3, 0.7, 1 };

        public static Sword Generate(int blueprintSeed, int? valueSeed = null, Rarity? forcedRarity = null)
        {
            var shape = new Random(blueprintSeed);
            var values = new Random(valueSeed ?? blueprintSeed);
            var s = new Sword { BlueprintSeed = blueprintSeed, ValueSeed = valueSeed ?? blueprintSeed };

            int roll = shape.Next(1000);
            s.Rarity = forcedRarity ?? (Rarity)Array.FindIndex(RarityCap, cap => roll < cap);
            int r = (int)s.Rarity;
            s.Material = Math.Clamp(r + shape.Next(-1, 2), 0, MaterialCount - 1);

            s.BladeLength = Between(shape, 0.5f, 1.4f);
            s.BladeWidth = Between(shape, 0.05f, 0.12f);
            s.Curve = shape.NextDouble() < 0.3 ? Between(shape, 0.05f, 0.18f) : 0;
            s.Tip = Between(shape, 0.15f, 0.4f);
            s.GuardWidth = Between(shape, 0.15f, 0.35f);
            s.GripLength = Between(shape, 0.15f, 0.22f) + (s.BladeLength > 1.1f ? 0.12f : 0);
            s.PommelSize = Between(shape, 0.03f, 0.06f);
            s.GuardShape = shape.Next(3);
            s.PommelShape = shape.Next(3);

            var available = new List<int>();
            for (int i = 0; i < EffectCount; i++) available.Add(i);
            for (int i = 0; i < r; i++)
            {
                int chosen = shape.Next(available.Count);
                s.Effects.Add((available[chosen], values.Next(3, 11) * (r + 1)));
                available.RemoveAt(chosen);
            }
            if (shape.NextDouble() < PassiveChance[r]) s.Passive = shape.Next(PassiveCount);
            if (shape.NextDouble() < ActiveChance[r]) s.Active = shape.Next(ActiveCount);
            string proper = SyllablesA[shape.Next(SyllablesA.Length)] + SyllablesB[shape.Next(SyllablesB.Length)]; // always rolled, to keep the sequence
            if (s.Rarity >= Rarity.Legendary) s.ProperName = proper;

            double quality = 0.9 + 0.2 * values.NextDouble();
            s.Damage = (int)Math.Round(10 * (1 + 0.5 * s.Material) * (1 + 0.4 * r) * (0.6 + 0.5 * s.BladeLength) * quality);

            s.BladeType = s.BladeLength < 0.75f ? BladeType.ShortSword : s.BladeLength >= 1.1f ? BladeType.Greatsword : s.Curve > 0 ? BladeType.Saber : BladeType.Sword;

            int effectPower = 0;
            foreach (var effect in s.Effects) effectPower += effect.value;
            s.EstimatedValue = (s.Damage * 5 + effectPower * 10) * (r + 1)
                + (s.Passive != null ? 500 * r : 0) + (s.Active != null ? 1000 * r : 0);
            return s;
        }

        static float Between(Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);
    }
}
