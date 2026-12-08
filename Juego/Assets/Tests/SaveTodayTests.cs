using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // Version 77: a reload neither gives the temple blessing back nor resets what was done since dawn.
    public class SaveTodayTests
    {
        static Guild Reload(Guild g) => SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))));

        [Test]
        public void BlessingAndDailyCountersSurviveAReloadTheSameDay()
        {
            var g = new Guild { Day = 4 };
            var a = new Adventurer("Ana", Rank.F) { Blessed = true, SuppliesToday = 2 };
            g.Adventurers.Add(a);
            g.WeaponsSoldToday = 3;

            var data = SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g)));
            Assert.AreEqual(0, data.Adventurers[0].TrainingsToday);
            data.Adventurers[0].TrainingsToday = 1; // as if trained and renting a stall before saving
            data.Adventurers[0].RentsStallToday = true;
            var back = Reload(SaveFormat.Restore(data));
            var b = back.Adventurers[0];
            Assert.IsTrue(b.Blessed);
            Assert.AreEqual(2, b.SuppliesToday);
            Assert.AreEqual(1, back.TrainingsToday(b));
            Assert.IsTrue(back.RentsStallToday(b));
            Assert.AreEqual(3, back.WeaponsSoldToday);
        }

        [Test]
        public void CountersFromAnotherDayAndOlderSavesLoadAsZero()
        {
            var g = new Guild { Day = 4 };
            var a = new Adventurer("Ana", Rank.F) { Blessed = true, SuppliesToday = 2 };
            g.Adventurers.Add(a);
            g.WeaponsSoldToday = 3;

            var data = SaveFormat.Capture(g);
            data.Today.Day = 3;
            var back = SaveFormat.Restore(data);
            Assert.AreEqual(0, back.WeaponsSoldToday);
            Assert.AreEqual(0, back.Adventurers[0].SuppliesToday);
            Assert.IsTrue(back.Adventurers[0].Blessed); // not a daily counter

            var old = SaveFormat.Capture(g);
            old.Version = 76;
            back = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(old)));
            Assert.IsFalse(back.Adventurers[0].Blessed);
            Assert.AreEqual(0, back.WeaponsSoldToday);
            Assert.AreEqual(0, back.Adventurers[0].SuppliesToday);
        }
    }
}
