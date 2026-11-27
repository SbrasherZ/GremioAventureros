namespace AdventurersGuild.Core
{
    // Height range of the creator's «Altura» bar by race, in metres (author, 2026-11-26: humans 1.50 to 1.85; elves a bit
    // taller, dwarves much shorter, demons and beastfolk like humans). Only humans exist yet; the rest wait for the races.
    public enum Race { Human, Elf, Dwarf, Demon, Beastfolk }

    public static class RaceHeights
    {
        public static (float Min, float Max) Range(Race race) => race switch
        {
            Race.Elf => (1.60f, 1.95f),
            Race.Dwarf => (1.10f, 1.40f),
            _ => (1.50f, 1.85f), // Human, Demon, Beastfolk
        };

        // Bar 0..100: 0 is the race minimum, 50 the body's own base height, 100 the race maximum.
        public static float Metres(Race race, float baseHeight, int bar)
        {
            var (min, max) = Range(race);
            bar = System.Math.Clamp(bar, 0, 100);
            return bar <= 50 ? min + (baseHeight - min) * bar / 50f : baseHeight + (max - baseHeight) * (bar - 50) / 50f;
        }
    }
}
