using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // The enemy combat AI (Core/EnemyMind.cs, docs/borradores/ia_enemigos.md): Pericia, memory, reads, parry and fairness rules.
    public class EnemyMindTests
    {
        static readonly EnemySpec Slime = new EnemySpec { Species = Species.Slime, Seed = 1 };
        static readonly EnemySpec Wolf = new EnemySpec { Species = Species.Wolf, Seed = 2 };
        static readonly EnemySpec Chief = new EnemySpec { Species = Species.HobgoblinChief, Seed = 3 };
        static EnemySpec Goblin(GoblinWeapon w, int seed = 4) => new EnemySpec { Species = Species.Goblin, Weapon = w, Seed = seed };

        static IEnumerable<EnemySpec> Everyone()
        {
            yield return Slime;
            yield return new EnemySpec { Species = Species.Slime, Trait = EnemyTrait.Agile, Seed = 5 };
            yield return Wolf;
            yield return Chief;
            foreach (var w in new[] { GoblinWeapon.Club, GoblinWeapon.Spear, GoblinWeapon.Daggers, GoblinWeapon.Bow }) yield return Goblin(w);
            yield return new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Daggers, Trait = EnemyTrait.Agile, Seed = 6 };
        }

        static EnemyMind Mind(EnemySpec s, int seed, int? pericia = null)
        {
            var m = new EnemyMind(s, new Random(seed));
            if (pericia is int p) m.Pericia = p;
            return m;
        }

        static readonly PlayerMove[] Moves = (PlayerMove[])Enum.GetValues(typeof(PlayerMove));

        // A long fight of random visible moves, step seconds apart; every answer it gave.
        static List<(PlayerMove move, Reaction r, double at)> Fight(EnemyMind m, int seed, int count = 2000, double step = 0.4)
        {
            var r = new Random(seed);
            var list = new List<(PlayerMove, Reaction, double)>();
            for (int i = 0; i < count; i++)
            {
                var move = r.NextDouble() < 0.4 ? PlayerMove.Basic : Moves[r.Next(Moves.Length)];
                list.Add((move, m.See(move, i * step, true), i * step));
            }
            return list;
        }

        [Test]
        public void PericiaRollsInTheSpeciesRangeFromTheSeed()
        {
            for (int seed = 0; seed < 300; seed++)
            {
                int Roll(EnemySpec s) => EnemyPericia.Roll(s);
                Assert.That(Roll(new EnemySpec { Species = Species.Slime, Seed = seed }), Is.InRange(1, 3));
                Assert.That(Roll(Goblin(GoblinWeapon.Club, seed)), Is.InRange(5, 10));
                Assert.That(Roll(new EnemySpec { Species = Species.Wolf, Seed = seed }), Is.InRange(12, 15));
                Assert.That(Roll(new EnemySpec { Species = Species.HobgoblinChief, Seed = seed }), Is.InRange(55, 65), "hobgoblin 35-45 + boss 20");
                Assert.AreEqual(Roll(Goblin(GoblinWeapon.Spear, seed)), Roll(Goblin(GoblinWeapon.Spear, seed)));
            }
            Assert.AreEqual(PericiaBand.Brute, EnemyPericia.Band(10));
            Assert.AreEqual(PericiaBand.Instinctive, EnemyPericia.Band(11));
            Assert.AreEqual(PericiaBand.Veteran, EnemyPericia.Band(56));
        }

        [Test]
        public void WolfPericiaDropsWhenPackmatesDie()
        {
            var m = Mind(Wolf, 1);
            m.SetPackmates(2);
            int pack = m.Pericia;
            Assert.AreEqual(m.BasePericia + 2 * EnemyAiTuning.PackPericiaPerMate, pack);
            m.SetPackmates(1);
            Assert.Less(m.Pericia, pack);
            m.SetPackmates(0);
            Assert.AreEqual(m.BasePericia - EnemyAiTuning.AlonePericiaMalus, m.Pericia, "alone it fights worse");
            m.SetPackmates(10);
            Assert.AreEqual(m.BasePericia + EnemyAiTuning.PackPericiaMax, m.Pericia, "the pack bonus is capped");
        }

        [Test]
        public void ReadChanceAndParryChanceNeverPassTheirCaps()
        {
            for (int p = 1; p <= 100; p++)
            {
                Assert.LessOrEqual(EnemyPericia.ReadChance(p), EnemyAiTuning.ReadChanceAtMax);
                Assert.LessOrEqual(EnemyPericia.ParryChance(p), EnemyAiTuning.MaxParryChance);
                Assert.That(EnemyPericia.ReactionDelay(p), Is.InRange(EnemyAiTuning.ReactionDelayMin, EnemyAiTuning.ReactionDelayMax));
                if (p <= 10) Assert.AreEqual(0, EnemyPericia.ReadChance(p), "a brute reads nothing");
            }
            Assert.AreEqual(EnemyAiTuning.ReactionDelayMin, EnemyPericia.ReactionDelay(100), 1e-5);

            // A master chief against heavies far apart (no cooldown in the way): it parries about MaxParryChance of them, never more.
            var m = Mind(Chief, 7, 100);
            int parries = 0, n = 3000;
            for (int i = 0; i < n; i++)
                if (m.See(PlayerMove.Heavy, i * 10.0, true).Response == EnemyResponse.Parry) parries++;
            Assert.That(parries / (double)n, Is.InRange(EnemyAiTuning.MaxParryChance - 0.05, EnemyAiTuning.MaxParryChance + 0.03));
        }

        [Test]
        public void ABruteNeverReadsNorParries()
        {
            foreach (var s in Everyone())
                for (int seed = 0; seed < 20; seed++)
                {
                    var m = Mind(s, seed, 1 + seed % 10);
                    foreach (var (move, r, _) in Fight(m, seed, 600))
                    {
                        Assert.AreNotEqual(EnemyResponse.Parry, r.Response, $"{s.Species} {move}");
                        Assert.AreEqual(Habit.None, r.Read, $"{s.Species} {move}: a brute reads nothing");
                        Assert.AreNotEqual(EnemyResponse.Strike, r.Response);
                    }
                    Assert.AreEqual(0, m.Memory.Count, "and remembers nothing");
                }
            Assert.AreEqual(PericiaBand.Brute, Mind(Goblin(GoblinWeapon.Daggers), 1).Band, "dagger goblins are brutes: no parry any more");
        }

        [Test]
        public void NobodyParriesABasicAndOnlyHeavyEventsAreParried()
        {
            foreach (var s in Everyone())
                foreach (int p in new[] { 5, 20, 40, 60, 90, 100 })
                {
                    var m = Mind(s, p, p);
                    foreach (var (move, r, _) in Fight(m, p))
                        if (r.Response == EnemyResponse.Parry)
                            Assert.That(move, Is.EqualTo(PlayerMove.ChargeStart).Or.EqualTo(PlayerMove.Heavy), $"{s.Species} p{p} parried a {move}");
                    var basics = Mind(s, p, p);
                    for (int i = 0; i < 1000; i++) Assert.AreNotEqual(EnemyResponse.Parry, basics.See(PlayerMove.Basic, i * 0.3, true).Response);
                }
            // and the chief does parry heavies
            var chief = Mind(Chief, 1, 70);
            Assert.IsTrue(Enumerable.Range(0, 200).Any(i => chief.See(PlayerMove.Heavy, i * 5.0, true).Response == EnemyResponse.Parry));
        }

        [Test]
        public void WolvesAndSlimesFollowTheirInstinct()
        {
            for (int p = 1; p <= 100; p += 3)
            {
                foreach (var (move, r, _) in Fight(Mind(Wolf, p, p), p))
                {
                    Assert.AreNotEqual(EnemyResponse.Parry, r.Response, $"wolf p{p}: no parry");
                    Assert.AreNotEqual(EnemyResponse.Guard, r.Response, $"wolf p{p}: no guard");
                }
                foreach (var (_, r, _) in Fight(Mind(Slime, p, p), p))
                    Assert.AreNotEqual(EnemyResponse.Parry, r.Response, "slimes never parry");
            }
        }

        [Test]
        public void CooldownsHold()
        {
            void Gaps(IEnumerable<double> times, double min, string what)
            {
                var t = times.ToList();
                Assert.Greater(t.Count, 1, $"{what} happened");
                for (int i = 1; i < t.Count; i++) Assert.GreaterOrEqual(t[i] - t[i - 1], min - 1e-9, what);
            }
            var chief = Fight(Mind(Chief, 1, 100), 1, 3000, 0.25);
            Gaps(chief.Where(x => x.r.Response == EnemyResponse.Parry).Select(x => x.at), EnemyAiTuning.ParryCooldown, "parry");
            Gaps(chief.Where(x => x.r.Response == EnemyResponse.Guard).Select(x => x.at), EnemyAiTuning.GuardCooldown, "guard");
            Gaps(chief.Where(x => x.r.Response == EnemyResponse.Guard && x.r.Correct && x.r.Read != Habit.None).Select(x => x.at), EnemyAiTuning.SameCounterCooldown, "the same counter");
            var wolf = Fight(Mind(Wolf, 2, 60), 2, 3000, 0.25);
            Gaps(wolf.Where(x => x.r.Response is EnemyResponse.Sidestep or EnemyResponse.StepBack).Select(x => x.at), EnemyAiTuning.DodgeCooldown, "dodge");
            var goblin = Fight(Mind(Goblin(GoblinWeapon.Club), 3), 3, 3000, 0.25);
            Gaps(goblin.Where(x => x.r.Response == EnemyResponse.Guard).Select(x => x.at), EnemyAiTuning.GuardCooldown, "a brute's guard");
        }

        [Test]
        public void ABruteIgnoresAFeintAndAnInstinctiveOneBitesIt()
        {
            int Bites(EnemySpec s, int? pericia)
            {
                int bites = 0;
                for (int seed = 0; seed < 400; seed++)
                {
                    var m = Mind(s, seed, pericia);
                    m.See(PlayerMove.ChargeStart, 0, true);
                    if (m.See(PlayerMove.Feint, 0.5, true).Read == Habit.Feint) bites++;
                }
                return bites;
            }
            Assert.AreEqual(0, Bites(Goblin(GoblinWeapon.Daggers), null), "a brute does not watch the charge");
            Assert.AreEqual(0, Bites(Slime, null));
            Assert.Greater(Bites(Wolf, 15), 400 * 0.75, "an instinctive wolf almost always bites");
        }

        [Test]
        public void HabitsNeedEnoughOfTheSameMove()
        {
            (PlayerMove, double)[] Seq(params PlayerMove[] m) => m.Select((x, i) => (x, (double)i)).ToArray();
            Assert.AreEqual(Habit.BasicSpam, EnemyMind.HabitOf(Seq(PlayerMove.Dash, PlayerMove.Guard, PlayerMove.Basic, PlayerMove.Basic, PlayerMove.Basic)), "3 basics in a row always");
            Assert.AreEqual(Habit.None, EnemyMind.HabitOf(Seq(PlayerMove.Basic, PlayerMove.Basic, PlayerMove.Dash, PlayerMove.Guard, PlayerMove.Shot)));
            Assert.AreEqual(Habit.DashSpam, EnemyMind.HabitOf(Seq(PlayerMove.Dash, PlayerMove.Basic, PlayerMove.Dash, PlayerMove.Dash)));
            Assert.AreEqual(Habit.Turtle, EnemyMind.HabitOf(Seq(PlayerMove.Guard, PlayerMove.Guard, PlayerMove.Guard)));
            Assert.AreEqual(Habit.None, EnemyMind.HabitOf(Seq(PlayerMove.Dash, PlayerMove.Dash)), "at least 3");

            // Memory: the band's length and the 8 s window; a charge replaces the basic it grew from.
            var wolf = Mind(Wolf, 1, 15);
            for (int i = 0; i < 6; i++) wolf.See(PlayerMove.Dash, i, true);
            Assert.AreEqual(EnemyAiTuning.MemoryLengthByBand[(int)PericiaBand.Instinctive], wolf.Memory.Count);
            wolf.See(PlayerMove.Basic, 20, true);
            Assert.AreEqual(1, wolf.Memory.Count, "older than 8 s is forgotten");
            wolf.See(PlayerMove.ChargeStart, 20.2, true);
            Assert.AreEqual(PlayerMove.ChargeStart, wolf.Memory.Single().move);
        }

        [Test]
        public void AReaderAnswersBasicSpamWithItsCounter()
        {
            // A master chief has a shield and no dodge: against a chain of basics it raises the guard far more than by chance.
            int guards = 0;
            for (int seed = 0; seed < 200; seed++)
            {
                var m = Mind(Chief, seed, 100);
                Reaction last = default;
                for (int i = 0; i < 3; i++) last = m.See(PlayerMove.Basic, i * 0.4, true);
                Assert.AreEqual(Habit.BasicSpam, last.Read);
                if (last.Response == EnemyResponse.Guard) guards++;
            }
            Assert.Greater(guards, 200 * EnemyAiTuning.ReadChanceAtMax * 0.85);
        }

        // Kiting: the chief charges once the player has kept at range long enough (sooner if it saw shots), only when free, then
        // not again for the cooldown; coming close resets the clock; nobody else charges.
        [Test]
        public void TheChiefChargesAPlayerWhoKeepsAtRange()
        {
            float far = EnemyAiTuning.KitingRange + 1, near = EnemyAiTuning.KitingRange - 1;
            double wait = EnemyAiTuning.KitingSeconds;

            var m = Mind(Chief, 1);
            Assert.IsFalse(m.WantsCharge(0, far, true));
            Assert.IsFalse(m.WantsCharge(wait - 0.1, far, true), "not yet");
            Assert.IsFalse(m.WantsCharge(wait, far, false), "busy: waits");
            Assert.IsTrue(m.WantsCharge(wait + 0.1, far, true));
            Assert.AreEqual(Habit.Kiting, m.LastRead);
            Assert.IsFalse(m.WantsCharge(wait + 0.2, far, true), "the clock starts again");
            Assert.IsFalse(m.WantsCharge(wait + 0.1 + EnemyAiTuning.ChargeCooldown - 0.1, far, true), "cooldown");
            Assert.IsTrue(m.WantsCharge(wait + 0.1 + EnemyAiTuning.ChargeCooldown, far, true), "far all along since the last charge, cooldown over");

            var close = Mind(Chief, 2);
            Assert.IsFalse(close.WantsCharge(0, far, true));
            Assert.IsFalse(close.WantsCharge(wait * 0.5, near, true), "came close: the clock resets");
            Assert.IsFalse(close.WantsCharge(wait * 0.6, far, true));
            Assert.IsFalse(close.WantsCharge(wait + 0.1, far, true), "not long enough at range since it came close");
            Assert.IsTrue(close.WantsCharge(wait * 0.6 + wait + 0.1, far, true));

            var shot = Mind(Chief, 3);
            Assert.IsFalse(shot.WantsCharge(0, far, true));
            shot.See(PlayerMove.Shot, 0.2, false);
            Assert.IsFalse(shot.WantsCharge(EnemyAiTuning.KitingSecondsShooting - 0.1, far, true));
            Assert.IsTrue(shot.WantsCharge(EnemyAiTuning.KitingSecondsShooting, far, true), "shooting at range: sooner");

            foreach (var s in Everyone().Where(s => !s.IsBoss))
            {
                var o = Mind(s, 4);
                for (int i = 0; i <= 100; i++) Assert.IsFalse(o.WantsCharge(i * 0.5, far, true), $"{s.Species} {s.Weapon} does not charge");
            }
        }

        // ---------- Vigor ----------

        // A Brute fights on low vigor until it cannot pay for a blow, then stands spent until it has its breath back;
        // a Veteran backs off well before that and comes back nearly full.
        [Test]
        public void ABruteRunsDryWhileAVeteranBacksOffEarly()
        {
            var spec = Goblin(GoblinWeapon.Club);
            float max = spec.MaxVigor, cheapest = spec.OpenerVigor;
            var brute = Mind(spec, 1, 5);
            var veteran = Mind(spec, 1, 70);
            Assert.AreEqual(PericiaBand.Brute, brute.Band);
            Assert.AreEqual(PericiaBand.Veteran, veteran.Band);

            Assert.AreEqual(VigorMood.Fight, brute.Pace(max * 0.4f, max, cheapest));
            Assert.AreEqual(VigorMood.Rest, veteran.Pace(max * 0.4f, max, cheapest), "the veteran backs off before running dry");
            Assert.AreEqual(VigorMood.Fight, brute.Pace(cheapest, max, cheapest), "the brute fights while it can pay for a blow");
            Assert.AreEqual(VigorMood.Spent, brute.Pace(cheapest - 1, max, cheapest));
            Assert.AreEqual(VigorMood.Spent, brute.Mood);
            Assert.AreEqual(VigorMood.Spent, brute.Pace(max * (EnemyAiTuning.BruteRecoverShare - 0.05f), max, cheapest), "spent until it has its breath back");
            Assert.AreEqual(VigorMood.Fight, brute.Pace(max * (EnemyAiTuning.BruteRecoverShare + 0.01f), max, cheapest));

            Assert.AreEqual(VigorMood.Rest, veteran.Pace(max * (EnemyAiTuning.VeteranResumeAt - 0.05f), max, cheapest), "rests until nearly full");
            Assert.AreEqual(VigorMood.Fight, veteran.Pace(max * (EnemyAiTuning.VeteranResumeAt + 0.01f), max, cheapest));
            Assert.AreEqual(VigorMood.Fight, veteran.Pace(max * (EnemyAiTuning.VeteranRestFrom + 0.01f), max, cheapest));
            Assert.AreEqual(VigorMood.Rest, veteran.Pace(max * (EnemyAiTuning.VeteranRestFrom - 0.01f), max, cheapest));
        }

        // Instinctive and Trained stop attacking when low and keep away until partly recovered; never "spent".
        [Test]
        public void InstinctiveAndTrainedRestWhenLowUntilPartlyRecovered()
        {
            float max = Wolf.MaxVigor, cheapest = Wolf.OpenerVigor;
            foreach (int pericia in new[] { 20, 40 })
            {
                var m = Mind(Wolf, 1, pericia);
                Assert.That(m.Band, Is.EqualTo(PericiaBand.Instinctive).Or.EqualTo(PericiaBand.Trained));
                Assert.AreEqual(VigorMood.Fight, m.Pace(max * (EnemyAiTuning.TiredRestFrom + 0.05f), max, cheapest));
                Assert.AreEqual(VigorMood.Rest, m.Pace(max * (EnemyAiTuning.TiredRestFrom - 0.05f), max, cheapest));
                Assert.AreEqual(VigorMood.Rest, m.Pace(0, max, cheapest), "empty, it still rests: only a brute stands spent");
                Assert.AreEqual(VigorMood.Rest, m.Pace(max * (EnemyAiTuning.TiredResumeAt - 0.05f), max, cheapest));
                Assert.AreEqual(VigorMood.Fight, m.Pace(max * (EnemyAiTuning.TiredResumeAt + 0.01f), max, cheapest));
            }
        }

        [Test]
        public void VeteranPressesWhileBuffedUnlessOutOfVigor()
        {
            var spec = Goblin(GoblinWeapon.Club);
            float max = spec.MaxVigor, cheapest = spec.OpenerVigor;
            var veteran = Mind(spec, 1, 70);
            Assert.AreEqual(PericiaBand.Veteran, veteran.Band);

            Assert.AreEqual(VigorMood.Rest, veteran.Pace(max * 0.3f, max, cheapest, pressing: false));
            Assert.AreEqual(VigorMood.Fight, veteran.Pace(max * 0.3f, max, cheapest, pressing: true), "leaves Rest at once while pressing");
            Assert.AreNotEqual(VigorMood.Fight, veteran.Pace(cheapest - 1, max, cheapest, pressing: true), "does not fight below cheapest");
        }
    }
}
