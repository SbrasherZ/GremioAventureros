using System;

namespace AdventurersGuild.Core
{
    public enum Weather { Clear, Cloudy, DarkClouds, Rain, Storm }

    // One day's weather plan, rolled at dawn. Hours are measured since dawn (0..24).
    public class WeatherDay
    {
        public double Cover; // base cloud cover 0..1
        public bool Front;   // dark clouds come today
        public double FrontHour, RainHour, RainEndHour;
        public bool Rains;   // the front turns into rain
        public bool Storm;
        public bool Fog;
    }

    // Seasonal weather rules, transitions and intensities.
    public static class WeatherRules
    {
        // Spring, Summer, Autumn, Winter order.
        public static readonly double[] FrontChance = { 0.50, 0.21, 0.57, 0.36 };
        public const double RainsChance = 0.7;
        public const double MinWarnHours = 1.0, MaxWarnHours = 2.0;
        public const double CloudyBeforeHours = 2.0;
        public const double CloudyAfterHours = 1.0;
        public const double MinFrontHour = 1.0, MaxFrontHour = 18.0;
        public static readonly double[] MinRainHours = { 1.0, 1.0, 2.0, 1.0 };
        public static readonly double[] MaxRainHours = { 2.0, 2.0, 4.0, 4.0 };
        public static readonly double[] MinCover = { 0.20, 0.00, 0.35, 0.30 };
        public static readonly double[] MaxCover = { 0.60, 0.35, 0.80, 0.70 };
        public const double CloudyCoverThreshold = 0.5;
        public const double RainFadeHours = 0.25; // 15 minutes
        public const double RainStrength = 0.6;
        public const double StormStrength = 1.0;

        public static WeatherDay Roll(Season s, Random rng)
        {
            int i = (int)s;
            double cover = MinCover[i] + (MaxCover[i] - MinCover[i]) * rng.NextDouble();
            bool front = rng.NextDouble() < FrontChance[i];
            if (!front) return new WeatherDay { Cover = cover };

            double frontHour = MinFrontHour + (MaxFrontHour - MinFrontHour) * rng.NextDouble();
            double warn = MinWarnHours + (MaxWarnHours - MinWarnHours) * rng.NextDouble();
            double rainHour = frontHour + warn;
            bool rains = rng.NextDouble() < RainsChance;
            double rainEndHour = rainHour;
            if (rains)
            {
                double length = MinRainHours[i] + (MaxRainHours[i] - MinRainHours[i]) * rng.NextDouble();
                rainEndHour = Math.Min(24.0, rainHour + length);
            }
            return new WeatherDay
            {
                Cover = cover,
                Front = true,
                FrontHour = frontHour,
                RainHour = rainHour,
                RainEndHour = rainEndHour,
                Rains = rains,
                Storm = rains && s == Season.Summer,
                Fog = rains && s == Season.Autumn,
            };
        }

        public static Weather At(WeatherDay d, double hoursSinceDawn)
        {
            if (d == null) return Weather.Clear;
            Weather baseWeather = d.Cover >= CloudyCoverThreshold ? Weather.Cloudy : Weather.Clear;
            if (!d.Front) return baseWeather;
            if (hoursSinceDawn < d.FrontHour - CloudyBeforeHours) return baseWeather;
            if (hoursSinceDawn < d.FrontHour) return Weather.Cloudy;
            if (hoursSinceDawn < d.RainHour) return Weather.DarkClouds;
            if (d.Rains)
            {
                if (hoursSinceDawn < d.RainEndHour) return d.Storm ? Weather.Storm : Weather.Rain;
                if (hoursSinceDawn < d.RainEndHour + CloudyAfterHours) return Weather.Cloudy;
            }
            return baseWeather;
        }

        public static double CoverAt(WeatherDay d, double hoursSinceDawn)
        {
            if (d == null) return 0;
            double baseCover = Math.Clamp(d.Cover, 0, 1);
            if (!d.Front) return baseCover;

            double riseStart = d.FrontHour - CloudyBeforeHours;
            double peakEnd = d.Rains ? d.RainEndHour : d.RainHour;
            double easeEnd = peakEnd + CloudyAfterHours;

            if (hoursSinceDawn <= riseStart) return baseCover;
            if (hoursSinceDawn < d.FrontHour)
                return baseCover + (1.0 - baseCover) * SmoothStep((hoursSinceDawn - riseStart) / CloudyBeforeHours);
            if (hoursSinceDawn <= peakEnd) return 1.0;
            if (hoursSinceDawn < easeEnd)
                return 1.0 - (1.0 - baseCover) * SmoothStep((hoursSinceDawn - peakEnd) / CloudyAfterHours);
            return baseCover;
        }

        public static double RainAt(WeatherDay d, double hoursSinceDawn)
        {
            if (d == null || !d.Front || !d.Rains) return 0;
            if (hoursSinceDawn <= d.RainHour || hoursSinceDawn >= d.RainEndHour) return 0;
            double fadeIn = Math.Min(1.0, (hoursSinceDawn - d.RainHour) / RainFadeHours);
            double fadeOut = Math.Min(1.0, (d.RainEndHour - hoursSinceDawn) / RainFadeHours);
            double strength = d.Storm ? StormStrength : RainStrength;
            return strength * Math.Min(fadeIn, fadeOut);
        }

        static double SmoothStep(double t)
        {
            t = Math.Clamp(t, 0, 1);
            return t * t * (3 - 2 * t);
        }
    }
}
