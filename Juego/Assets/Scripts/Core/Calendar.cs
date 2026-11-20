using System;

namespace AdventurersGuild.Core
{
    public enum Season { Spring, Summer, Autumn, Winter }

    // Calendar rules (4 seasons of 14 days, 7-day weeks) and Blood Moon schedule.
    public static class CalendarRules
    {
        public const int DaysPerMonth = 14;
        public const int MonthsPerYear = 4;
        public const int DaysPerWeek = 7;
        public const int BloodMoonWarnHour = 18;
        public const double ExtraBloodMoonChance = 0.05;
        public const double BloodMoonDifficulty = 1.3;
        public const double BloodMoonReward = 1.5;
        public const float BloodMoonEnemyFactor = 1.3f;
        public const double BloodMoonEliteFactor = 1.5;

        static int NormalizeDay(int day) => Math.Max(1, day);

        public static Season SeasonOf(int day) =>
            (Season)((NormalizeDay(day) - 1) / DaysPerMonth % MonthsPerYear);

        public static int DayOfMonth(int day) =>
            (NormalizeDay(day) - 1) % DaysPerMonth + 1;

        public static int Year(int day) =>
            (NormalizeDay(day) - 1) / (DaysPerMonth * MonthsPerYear) + 1;

        public static int Weekday(int day) =>
            (NormalizeDay(day) - 1) % DaysPerWeek;

        // Each season has one guaranteed Blood Moon day between its days 2 and 14, plus an extra chance on every other day.
        public static bool IsBloodMoon(int day, int seed)
        {
            int d = NormalizeDay(day);
            int seasonIndex = (d - 1) / DaysPerMonth;
            int dayOfMonth = (d - 1) % DaysPerMonth + 1;
            int guaranteed = 2 + new Random(SaveFormat.StableHash($"{seed}/bloodmoon/season/{seasonIndex}")).Next(DaysPerMonth - 1);
            if (dayOfMonth == guaranteed) return true;
            return new Random(SaveFormat.StableHash($"{seed}/bloodmoon/day/{d}")).NextDouble() < ExtraBloodMoonChance;
        }
    }
}
