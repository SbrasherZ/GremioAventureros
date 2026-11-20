using System;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // Seasonal weather, dark cloud warnings, cloud cover and rain strength (Weather.cs).
    public class WeatherTests
    {
        static string Name(Rank tier, bool dungeon, bool night) => (night ? "Nocturna " : "") + (dungeon ? $"Mazmorra {tier}" : $"Encargo {tier}");

        [Test]
        public void SeasonalRainSharesWarningsEndTimesAndStormRulesHoldOverFourThousandDays()
        {
            const int days = 4000;
            var expected = new[] { 0.35, 0.15, 0.40, 0.25 };
            var rng = new Random(42);

            for (int si = 0; si < 4; si++)
            {
                var season = (Season)si;
                int rainDays = 0;
                for (int i = 0; i < days; i++)
                {
                    var d = WeatherRules.Roll(season, rng);
                    Assert.That(d.Cover, Is.InRange(WeatherRules.MinCover[si], WeatherRules.MaxCover[si]));
                    if (d.Rains)
                    {
                        rainDays++;
                        Assert.IsTrue(d.Front, "rain requires a front");
                        Assert.GreaterOrEqual(d.RainHour - d.FrontHour, 1.0 - 1e-9, "every rain is preceded by at least 1 hour of DarkClouds");
                        Assert.AreEqual(Weather.DarkClouds, WeatherRules.At(d, d.FrontHour));
                        Assert.AreEqual(Weather.DarkClouds, WeatherRules.At(d, d.RainHour - 1e-6));
                        Assert.AreEqual(Weather.DarkClouds, WeatherRules.At(d, d.RainHour - 1.0 + 1e-6));
                        Assert.LessOrEqual(d.RainEndHour, 24.0, "every rain ends at or before hour 24");
                        Assert.Greater(d.RainEndHour, d.RainHour);
                        if (season == Season.Summer) Assert.IsTrue(d.Storm, "Summer rain is always Storm");
                        else Assert.IsFalse(d.Storm);
                        Assert.AreEqual(season == Season.Autumn, d.Fog);
                    }
                    else
                    {
                        Assert.IsFalse(d.Storm);
                        Assert.IsFalse(d.Fog);
                    }

                    // RainAt is 0 whenever Weather is Clear or Cloudy.
                    for (int q = 0; q <= 96; q++)
                    {
                        double h = q * 0.25;
                        var w = WeatherRules.At(d, h);
                        if (w == Weather.Clear || w == Weather.Cloudy)
                            Assert.AreEqual(0.0, WeatherRules.RainAt(d, h), 1e-12, $"season {season} hour {h} ({w})");
                    }
                }

                double share = (double)rainDays / days;
                Assert.That(share, Is.InRange(expected[si] - 0.04, expected[si] + 0.04), $"{season} rain share {share:F4}");
            }
        }

        [Test]
        public void TransitionsCloudCoverAndRainFadeFollowWeatherRules()
        {
            var rainDay = new WeatherDay
            {
                Cover = 0.3, Front = true, FrontHour = 8, RainHour = 9.5, RainEndHour = 11.5, Rains = true, Storm = false,
            };
            Assert.AreEqual(Weather.Clear, WeatherRules.At(rainDay, 5.9));
            Assert.AreEqual(0.3, WeatherRules.CoverAt(rainDay, 5.9), 1e-9);
            Assert.AreEqual(0.0, WeatherRules.RainAt(rainDay, 5.9), 1e-9);

            Assert.AreEqual(Weather.Cloudy, WeatherRules.At(rainDay, 6.0));
            Assert.AreEqual(Weather.Cloudy, WeatherRules.At(rainDay, 7.0));
            Assert.That(WeatherRules.CoverAt(rainDay, 7.0), Is.InRange(0.31, 0.99));
            Assert.AreEqual(0.0, WeatherRules.RainAt(rainDay, 7.0), 1e-9);

            Assert.AreEqual(Weather.DarkClouds, WeatherRules.At(rainDay, 8.0));
            Assert.AreEqual(Weather.DarkClouds, WeatherRules.At(rainDay, 9.4));
            Assert.AreEqual(1.0, WeatherRules.CoverAt(rainDay, 8.5), 1e-9);
            Assert.AreEqual(0.0, WeatherRules.RainAt(rainDay, 9.4), 1e-9);

            Assert.AreEqual(Weather.Rain, WeatherRules.At(rainDay, 9.5));
            Assert.AreEqual(0.0, WeatherRules.RainAt(rainDay, 9.5), 1e-9);
            Assert.AreEqual(0.3, WeatherRules.RainAt(rainDay, 9.625), 1e-9);
            Assert.AreEqual(0.6, WeatherRules.RainAt(rainDay, 9.75), 1e-9);
            Assert.AreEqual(0.6, WeatherRules.RainAt(rainDay, 10.5), 1e-9);
            Assert.AreEqual(0.3, WeatherRules.RainAt(rainDay, 11.375), 1e-9);
            Assert.AreEqual(1.0, WeatherRules.CoverAt(rainDay, 10.5), 1e-9);

            Assert.AreEqual(Weather.Cloudy, WeatherRules.At(rainDay, 11.5));
            Assert.AreEqual(0.0, WeatherRules.RainAt(rainDay, 11.5), 1e-9);
            Assert.That(WeatherRules.CoverAt(rainDay, 12.0), Is.InRange(0.31, 0.99));

            Assert.AreEqual(Weather.Clear, WeatherRules.At(rainDay, 12.5));
            Assert.AreEqual(0.3, WeatherRules.CoverAt(rainDay, 12.5), 1e-9);
            Assert.AreEqual(0.0, WeatherRules.RainAt(rainDay, 12.5), 1e-9);

            var stormDay = new WeatherDay
            {
                Cover = 0.2, Front = true, FrontHour = 8, RainHour = 9.5, RainEndHour = 11.5, Rains = true, Storm = true,
            };
            Assert.AreEqual(Weather.Storm, WeatherRules.At(stormDay, 10.5));
            Assert.AreEqual(1.0, WeatherRules.RainAt(stormDay, 10.5), 1e-9);

            var dryFront = new WeatherDay
            {
                Cover = 0.6, Front = true, FrontHour = 8, RainHour = 9.5, RainEndHour = 9.5, Rains = false,
            };
            Assert.AreEqual(Weather.Cloudy, WeatherRules.At(dryFront, 2.0));
            Assert.AreEqual(Weather.DarkClouds, WeatherRules.At(dryFront, 8.5));
            Assert.AreEqual(Weather.Cloudy, WeatherRules.At(dryFront, 9.5), "returns to Cloudy when Cover >= 0.5");
            Assert.AreEqual(0.0, WeatherRules.RainAt(dryFront, 9.5), 1e-9);
        }

        [Test]
        public void GuildRollsWeatherAtDawnAndRollsMissingPlanOnFirstAdvance()
        {
            var g = new Guild();
            var rng = new Random(7);
            g.Advance(0, rng, Name);
            Assert.IsNotNull(g.WeatherToday);
            Assert.AreEqual(WeatherRules.At(g.WeatherToday, 0), g.Weather);
            Assert.AreEqual(WeatherRules.CoverAt(g.WeatherToday, 0), g.CloudCover, 1e-9);
            Assert.AreEqual(WeatherRules.RainAt(g.WeatherToday, 0), g.RainStrength, 1e-9);

            var firstDay = g.WeatherToday;
            g.Advance(Guild.DaySeconds, rng, Name);
            Assert.AreNotSame(firstDay, g.WeatherToday);

            // An older save with a Day > 0 and no weather plan rolls one on the first Advance.
            var old = SaveFormat.Restore(SaveFormat.Read("{\"Version\":18,\"Day\":15,\"DayTime\":120}"));
            Assert.IsNull(old.WeatherToday);
            old.Advance(10, rng, Name);
            Assert.IsNotNull(old.WeatherToday);
            Assert.That(old.WeatherToday.Cover, Is.InRange(WeatherRules.MinCover[(int)Season.Summer], WeatherRules.MaxCover[(int)Season.Summer]));
        }
    }
}
