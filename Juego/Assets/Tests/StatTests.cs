using System;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // The character's stats (Core/Stats.cs) and the balance check the author asked for: classes not too far from each other,
    // and players not too strong at low levels (docs/borradores/estadisticas.md §5 and §6.2). Tables go to the test output.
    public class StatTests
    {
        static readonly int[] Levels = { 1, 10, 30, 60, 100 };
        static readonly AdventurerClass[] Classes = (AdventurerClass[])Enum.GetValues(typeof(AdventurerClass));

        // The draft's comparison measure, not game numbers: armour of the class's tier as damage taken off (light, medium, heavy)
        // and as attack speed kept; the reference weapon's damage.
        static readonly float[] ArmourReduction = { 0.17f, 0.26f, 0.36f };
        static readonly float[] ArmourSpeed = { 1f, 0.9f, 0.85f };
        const float ReferenceWeapon = CombatTuning.ReferenceDamage;
        const float SpreadTolerance = 0.15f;  // every typical build within ±15 % of the mean index
        const float LevelTenRatioMax = 1.3f;  // level 10 over level 1: damage and effective health
        const float IndexTenRatioMax = 1.7f;  // the draft's ×1.61, with a margin
        const float CasterTenRatioMax = 1.5f; // the draft's ×1.42-1.46 for what a caster can spend in a fight
        const float DumpRatioMax = 1.35f;     // no legal build out-damages the typical one by more
        const float GlassCannonShareMax = 0.6f;
        const float FightSeconds = 30;

        static int ArmourOf(AdventurerClass c) => c is AdventurerClass.Knight ? 2 : c is AdventurerClass.Warrior or AdventurerClass.Healer ? 1 : 0;
        static bool Caster(AdventurerClass c) => c is AdventurerClass.Sorcerer or AdventurerClass.Warlock or AdventurerClass.Healer;
        // The stat a class's attacks scale with: its largest share, but the Knight's is Constitution and it hits with Strength.
        static Stat MainStat(AdventurerClass c) => c == AdventurerClass.Knight ? Stat.Strength : StatTuning.ClassShares[(int)c][0].stat;

        // Potency of the class's main stat × attack speed (physical only, and the armour's) × the critical hits' average.
        static float DamageOf(StatBlock b, AdventurerClass c) =>
            StatRules.Potency(b.E(MainStat(c))) * (Caster(c) ? 1 : StatRules.AttackSpeedFactor(b)) * ArmourSpeed[ArmourOf(c)]
            * StatRules.CritFactor(b, Caster(c));
        static float EffectiveHealth(StatBlock b, AdventurerClass c) => StatRules.MaxHealth(b) / (1 - ArmourReduction[ArmourOf(c)]);
        static float Index(StatBlock b, AdventurerClass c) => DamageOf(b, c) * EffectiveHealth(b, c);

        [Test]
        public void TenInEveryStatReproducesTodaysArena()
        {
            var b = StatBlock.Reference();
            Assert.AreEqual(100, StatRules.MaxHealth(b), 1e-3);
            Assert.AreEqual(100, StatRules.MaxStamina(b), 1e-3);
            Assert.AreEqual(170, StatRules.MaxMana(b), 1e-3);
            Assert.AreEqual(0.7f, StatRules.ManaRegen(b, inCombat: true), 1e-4);
            Assert.AreEqual(2.5f, StatRules.ManaRegen(b, inCombat: false), 1e-4);
            Assert.AreEqual(1, StatRules.Potency(b.E(Stat.Strength)), 1e-4);
            Assert.AreEqual(1, StatRules.AttackSpeedFactor(b), 1e-4);
            Assert.AreEqual(1, StatRules.Quickness(b), 1e-4);
            Assert.AreEqual(1, StatRules.BlockVigorFactor(b), 1e-4);
            Assert.AreEqual(1, StatRules.Agility(b), 1e-4);
            Assert.AreEqual(0.24f, StatRules.DodgeInvulnerable(b), 1e-4);
            Assert.AreEqual(CombatTuning.EnemyStrength, StatRules.Push(b), 1e-4);
            Assert.AreEqual(CombatTuning.EnemyConstitution, StatRules.Poise(b), 1e-4);
            Assert.IsFalse(b.Legal, "more points than a level 1 has: a test build");
        }

        [Test]
        public void PointsCapsAndTheHalfValueRule()
        {
            int[] points = { 20, 38, 78, 138, 218 }, caps = { 11, 20, 40, 70, 99 };
            for (int i = 0; i < Levels.Length; i++)
            {
                Assert.AreEqual(points[i], StatRules.PointsAt(Levels[i]), $"points at {Levels[i]}");
                Assert.AreEqual(caps[i], StatRules.CapAt(Levels[i]), $"cap at {Levels[i]}");
            }
            Assert.AreEqual(50, StatRules.Effective(50), 1e-4);
            Assert.AreEqual(74.5f, StatRules.Effective(99), 1e-4);

            var b = new StatBlock(1);
            while (b.Spend(Stat.Dexterity)) { }
            Assert.AreEqual(11, b[Stat.Dexterity], "the cap stops it");
            Assert.AreEqual(10, b.Unspent);
            while (b.Spend(Stat.Luck)) { }
            Assert.AreEqual(11, b[Stat.Luck]);
            Assert.AreEqual(0, b.Unspent);
            Assert.IsFalse(b.Spend(Stat.Constitution), "no points left");
            Assert.IsTrue(b.Legal);
            while (b.Refund(Stat.Luck)) { }
            Assert.AreEqual(StatTuning.StatStart, b[Stat.Luck], "never under the start");
            Assert.AreEqual(10, b.Unspent);

            var high = StatRules.Suggested(AdventurerClass.Warrior, 30);
            high.SetLevel(10);
            Assert.IsTrue(high.Legal, "lowering the level starts over when the build no longer fits");
            Assert.AreEqual(StatRules.PointsAt(10), high.Unspent);
        }

        [Test]
        public void SuggestedBuildsSpendEveryPointWithinTheCapAsTheDraftLists()
        {
            foreach (var c in Classes)
                foreach (int level in Levels)
                {
                    var b = StatRules.Suggested(c, level);
                    Assert.IsTrue(b.Legal, $"{c} {level}");
                    Assert.AreEqual(0, b.Unspent, $"{c} {level}");
                }
            void Is(AdventurerClass c, int level, params (Stat s, int v)[] want)
            {
                var b = StatRules.Suggested(c, level);
                foreach (var (s, v) in want) Assert.AreEqual(v, b[s], $"{c} {level} {s}");
            }
            Is(AdventurerClass.Warrior, 1, (Stat.Strength, 11), (Stat.Dexterity, 4), (Stat.Constitution, 8));
            Is(AdventurerClass.Warrior, 100, (Stat.Strength, 99), (Stat.Dexterity, 39), (Stat.Constitution, 83));
            Is(AdventurerClass.Thief, 10, (Stat.Dexterity, 20), (Stat.Constitution, 9), (Stat.Luck, 12));
            Is(AdventurerClass.Marksman, 1, (Stat.Dexterity, 11), (Stat.Constitution, 7), (Stat.Luck, 5));
            Is(AdventurerClass.Marksman, 60, (Stat.Dexterity, 70), (Stat.Constitution, 39), (Stat.Luck, 32));
            Is(AdventurerClass.Sorcerer, 10, (Stat.Intelligence, 20), (Stat.Wisdom, 10), (Stat.Constitution, 11));
            Is(AdventurerClass.Warlock, 100, (Stat.Intelligence, 99), (Stat.Wisdom, 45), (Stat.Constitution, 77));
            Is(AdventurerClass.Healer, 1, (Stat.Intelligence, 4), (Stat.Wisdom, 11), (Stat.Constitution, 8));
        }

        // (a) The classes' typical builds stay within ±15 % of the mean index at every level.
        [Test]
        public void NoClassIsFarFromTheOthers()
        {
            TestContext.WriteLine("Index (damage × effective health), difference from the mean:");
            TestContext.WriteLine("level | " + string.Join(" | ", Classes) + " | mean | max/min");
            foreach (int level in Levels)
            {
                var index = Classes.Select(c => Index(StatRules.Suggested(c, level), c)).ToArray();
                float mean = index.Average();
                TestContext.WriteLine($"{level} | " + string.Join(" | ", index.Select(x => $"{(x / mean - 1) * 100:+0.0;-0.0} %")) + $" | {mean:0} | {index.Max() / index.Min():0.00}");
                for (int i = 0; i < Classes.Length; i++)
                    Assert.AreEqual(1, index[i] / mean, SpreadTolerance, $"{Classes[i]} at level {level}: {index[i]:0} vs mean {mean:0}");
            }
            // Casters in their own terms: what they can spend in a fight (mana and its regeneration) × potency.
            TestContext.WriteLine($"Casters, (mana + {FightSeconds} s of regeneration) × potency:");
            foreach (var c in Classes.Where(Caster))
            {
                float Spend(int level)
                {
                    var b = StatRules.Suggested(c, level);
                    return (StatRules.MaxMana(b) + FightSeconds * StatRules.ManaRegen(b, inCombat: true)) * StatRules.Potency(b.E(MainStat(c)));
                }
                TestContext.WriteLine($"{c}: " + string.Join(" | ", Levels.Select(l => $"{l}: {Spend(l):0} (×{Spend(l) / Spend(1):0.00})")));
                Assert.LessOrEqual(Spend(10) / Spend(1), CasterTenRatioMax, $"{c}");
                for (int i = 1; i < Levels.Length; i++) Assert.Greater(Spend(Levels[i]), Spend(Levels[i - 1]), $"{c} grows");
            }
        }

        // (b) A level 10 is not much stronger than a level 1: the mean of the eight builds.
        [Test]
        public void LevelTenIsNotMuchStrongerThanLevelOne()
        {
            float Mean(int level, Func<StatBlock, AdventurerClass, float> f) => Classes.Average(c => f(StatRules.Suggested(c, level), c));
            TestContext.WriteLine("level | damage | effective health | index (×level 1)");
            foreach (int level in Levels)
                TestContext.WriteLine($"{level} | ×{Mean(level, (b, c) => DamageOf(b, c)) / Mean(1, (b, c) => DamageOf(b, c)):0.00} | ×{Mean(level, EffectiveHealth) / Mean(1, EffectiveHealth):0.00} | ×{Mean(level, Index) / Mean(1, Index):0.00}");
            Assert.LessOrEqual(Mean(10, (b, c) => DamageOf(b, c)) / Mean(1, (b, c) => DamageOf(b, c)), LevelTenRatioMax, "damage");
            Assert.LessOrEqual(Mean(10, EffectiveHealth) / Mean(1, EffectiveHealth), LevelTenRatioMax, "effective health");
            Assert.LessOrEqual(Mean(10, Index) / Mean(1, Index), IndexTenRatioMax, "index");
        }

        // (c) Everything into one stat stops at the cap; the strongest legal damage build against the typical one.
        [Test]
        public void DumpingPointsIsContainedByTheCap()
        {
            foreach (int level in Levels)
                foreach (Stat s in Enum.GetValues(typeof(Stat)))
                {
                    var b = new StatBlock(level);
                    while (b.Spend(s)) { }
                    Assert.AreEqual(StatRules.CapAt(level), b[s], $"{s} at {level}");
                    Assert.AreEqual(StatRules.PointsAt(level) - (StatRules.CapAt(level) - StatTuning.StatStart), b.Unspent, $"{s} at {level}: the rest stays to spend");
                }

            // "Typical" is the most damaging typical build that hits with the same stat, worn as this class wears it: the Knight's
            // own typical build is a tank (Constitution first), so against it any Strength build would look strong.
            TestContext.WriteLine("level | class | typical damage (same stat) | best legal (main to the cap, then greedy) | ratio | all in the main stat without the cap | ratio");
            foreach (int level in new[] { 10, 30 })
                foreach (var c in Classes)
                {
                    float typical = Classes.Where(k => MainStat(k) == MainStat(c)).Max(k => DamageOf(StatRules.Suggested(k, level), c));
                    var best = new StatBlock(level);
                    while (best.Spend(MainStat(c))) { }
                    while (best.Unspent > 0)
                    {
                        Stat pick = MainStat(c);
                        float most = -1;
                        foreach (Stat s in Enum.GetValues(typeof(Stat)))
                        {
                            if (!best.CanSpend(s)) continue;
                            var t = best.Copy();
                            t.Spend(s);
                            float d = DamageOf(t, c);
                            if (d > most) { most = d; pick = s; }
                        }
                        if (most < 0) break;
                        best.Spend(pick);
                    }
                    var uncapped = new StatBlock(level);
                    uncapped.Set(MainStat(c), StatTuning.StatStart + StatRules.PointsAt(level));
                    float bestDamage = DamageOf(best, c), uncappedDamage = DamageOf(uncapped, c);
                    TestContext.WriteLine($"{level} | {c} | {typical:0.000} | {bestDamage:0.000} | ×{bestDamage / typical:0.00} | {uncappedDamage:0.000} | ×{uncappedDamage / typical:0.00}");
                    Assert.IsTrue(best.Legal);
                    Assert.LessOrEqual(bestDamage / typical, DumpRatioMax, $"{c} at {level}");
                }

            // The draft's glass cannon at level 100 has much less effective health than the typical builds.
            var glass = new StatBlock(100);
            glass.Set(Stat.Dexterity, 99);
            glass.Set(Stat.Luck, 99);
            glass.Set(Stat.Strength, 23);
            Assert.IsTrue(glass.Legal);
            float meanHealth = Classes.Average(c => EffectiveHealth(StatRules.Suggested(c, 100), c));
            Assert.Less(EffectiveHealth(glass, AdventurerClass.Thief), meanHealth * GlassCannonShareMax);
        }

        // The ceilings: no critical chance over its cap, no dodge without risk, no attacks too fast, no immunity to statuses.
        [Test]
        public void EveryStatEffectHasItsCeiling()
        {
            var max = new StatBlock(100);
            foreach (Stat s in Enum.GetValues(typeof(Stat))) max.Set(s, StatTuning.StatCapMax);
            Assert.LessOrEqual(StatRules.CritChance(max), StatTuning.CritCap);
            Assert.LessOrEqual(StatRules.DodgeInvulnerable(max), StatTuning.DodgeInvulnMax);
            Assert.Less(StatRules.DodgeInvulnerable(max), CombatTuning.DodgeTime, "the step ends before its invulnerability can");
            Assert.LessOrEqual(StatRules.Agility(max), StatTuning.AgilityMax);
            Assert.Greater(StatRules.Quickness(max), 0.75f);
            var dagger = new Loadout(WeaponGenerator.Generate(WeaponFamily.Dagger, 1, null, Rarity.Common));
            Assert.LessOrEqual(CombatRules.AttackSpeed(dagger, StatRules.AttackSpeedFactor(max)), CombatTuning.MaxAttackSpeed);
            foreach (Status s in Enum.GetValues(typeof(Status))) Assert.Less(StatRules.StatusResist(max, s), 0.34f, $"{s}");
        }

        // Stats change the arena's numbers where they should: potency, crits, shoves, resistance, the step and getting up.
        [Test]
        public void StatsReachTheCombatNumbers()
        {
            var weak = new StatBlock(1);
            var strong = StatBlock.Reference();
            strong.Set(Stat.Strength, 40);
            strong.Set(Stat.Constitution, 40);
            strong.Set(Stat.Dexterity, 40);
            var sword = WeaponGenerator.Generate(WeaponFamily.Sword, 1, null, Rarity.Common);
            Assert.Greater(StatRules.DamageFactor(strong, sword, false), StatRules.DamageFactor(weak, sword, false));
            Assert.Greater(StatRules.DamageFactor(strong, sword, true), StatRules.DamageFactor(strong, sword, false), "a crit hits harder");
            var rng = new Random(5);
            int crits = Enumerable.Range(0, 4000).Count(_ => StatRules.RollCrit(weak, rng));
            Assert.AreEqual(StatRules.CritChance(weak), crits / 4000f, 0.015f);
            Assert.Greater(StatRules.Push(strong), StatRules.Push(weak));
            Assert.Greater(StatRules.StatusResist(strong, Status.Poison), StatRules.StatusResist(weak, Status.Poison));
            Assert.Less(StatRules.Quickness(strong), StatRules.Quickness(weak), "cheaper step, quicker to get up");
            Assert.Greater(StatRules.Agility(strong), StatRules.Agility(weak), "a longer step, a faster run");
            var statuses = new StatusSet();
            statuses.Apply(Status.Poison, 1 - StatRules.StatusResist(strong, Status.Poison));
            Assert.AreEqual(CombatTuning.PoisonTime * (1 - StatRules.StatusResist(strong, Status.Poison)), statuses.Remaining(Status.Poison), 1e-4);
        }

        // Sprint: Dexterity decides most of it, the weight some. A cloth mage of Dexterity 1 runs slower than a level 10 thief;
        // plate still runs clearly faster than walking but never catches a light build of the same level.
        [Test]
        public void RunningSpeedFallsWithWeightAndRisesWithDexterity()
        {
            Weapon Find(WeaponFamily f, WeaponType t)
            {
                for (int seed = 1; seed < 5000; seed++)
                {
                    var w = WeaponGenerator.Generate(f, seed * 7919, null, Rarity.Common);
                    if (w.Type == t) return w;
                }
                throw new InvalidOperationException($"no {t}");
            }
            var plate = new Loadout(Find(WeaponFamily.Sword, WeaponType.Sword), Find(WeaponFamily.Shield, WeaponType.Shield));
            var light = new Loadout(Find(WeaponFamily.Sword, WeaponType.Sword), Find(WeaponFamily.Dagger, WeaponType.Dagger));
            var cloth = new Loadout(Find(WeaponFamily.Staff, WeaponType.Staff));
            var great = new Loadout(Find(WeaponFamily.Sword, WeaponType.Greatsword));
            var greatPlate = new Loadout(great.Main, null, Armour.Plate);
            var greatLeather = new Loadout(great.Main, null, Armour.Leather);
            float Run(Loadout l, StatBlock b) => CombatRules.GearSpeed(l.Weight) * CombatRules.RunFactor(CombatRules.PlayerKg(l), StatRules.RunDexterity(b));
            const float Walk = 4.4f; // ArenaPlayer.Speed
            var mage = new StatBlock(1); // Dexterity 1, the rest anywhere
            var sorcerer10 = StatRules.Suggested(AdventurerClass.Sorcerer, 10);
            var thief10 = StatRules.Suggested(AdventurerClass.Thief, 10);
            var thief60 = StatRules.Suggested(AdventurerClass.Thief, 60);
            var knight10 = StatRules.Suggested(AdventurerClass.Knight, 10);
            var warrior10 = StatRules.Suggested(AdventurerClass.Warrior, 10);
            TestContext.WriteLine("build | DES | gear kg | class | trot m/s | run m/s");
            foreach (var (name, l, b) in new[] { ("mage DES 1, cloth", cloth, mage), ("Sorcerer 10, cloth", cloth, sorcerer10), ("Thief 10, leather", light, thief10),
                ("Thief 60, leather", light, thief60), ("Knight 10, plate", plate, knight10), ("Warrior 10, leather greatsword", greatLeather, warrior10),
                ("Warrior 10, mail greatsword", great, warrior10), ("Warrior 10, plate greatsword", greatPlate, warrior10) })
                TestContext.WriteLine($"{name} | {b[Stat.Dexterity]} | {l.Weight:0.0} | {l.WeightClass} | {Walk * CombatRules.GearSpeed(l.Weight):0.00} | {Walk * Run(l, b):0.00}");

            // The same warrior, the same Dexterity: each heavier armour trots and runs slower.
            Assert.Greater(CombatRules.GearSpeed(greatLeather.Weight), CombatRules.GearSpeed(great.Weight));
            Assert.Greater(CombatRules.GearSpeed(great.Weight), CombatRules.GearSpeed(greatPlate.Weight));
            Assert.Greater(Run(greatLeather, warrior10), Run(great, warrior10));
            Assert.Greater(Run(great, warrior10), Run(greatPlate, warrior10));
            // The real reference: a 21.6 kg load makes a soldier's sprint about 32 % slower (CombatTuning.TrotLossPerKg).
            Assert.That(CombatRules.GearSpeed(21.6f) * CombatRules.RunFactor(CombatTuning.PlayerBodyKg + 21.6f) / CombatTuning.RunFactorAtBody, Is.InRange(0.66f, 0.70f));

            Assert.Less(Run(cloth, mage), Run(light, thief10), "a scrawny mage runs slower than a level 10 thief");
            Assert.That(Walk * Run(cloth, mage), Is.InRange(5.8f, 6.6f));
            Assert.That(Walk * Run(light, thief10), Is.InRange(7f, 8f));
            foreach (var lightBuild in new[] { (cloth, sorcerer10), (light, thief10) })
                Assert.Less(Run(plate, knight10), Run(lightBuild.Item1, lightBuild.Item2), "plate never out-runs a light build of the same level");
            Assert.Greater(CombatRules.RunFactor(CombatRules.PlayerKg(plate), StatRules.RunDexterity(knight10)), 1.05f, "plate still runs over its own trot");
            Assert.Greater(Run(light, thief60), Run(light, thief10), "more Dexterity, faster still");
            Assert.LessOrEqual(StatRules.RunDexterity(thief60), StatTuning.RunDexMax);
            Assert.Greater(CombatRules.RunFactor(CombatRules.PlayerKg(light)), CombatRules.RunFactor(CombatRules.PlayerKg(plate)), "weight still counts");
            Assert.Less(CombatTuning.SprintVigorPerSecond, CombatTuning.DodgeVigor / 2, "a second of running is far cheaper than a step");
        }

        // (d) A typical Warrior of level 1 and 10 (and today's arena) against today's goblin, wolf and chief: a common weapon of
        // ReferenceDamage, no armour on either side (the chief's front armour and guard left out), averages without crits.
        [Test]
        public void ALowLevelWarriorAgainstTheArenaEnemies()
        {
            var goblin = new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club };
            var wolf = new EnemySpec { Species = Species.Wolf };
            var chief = new EnemySpec { Species = Species.HobgoblinChief };
            float club = EnemyCatalog.GoblinCombos(GoblinWeapon.Club)[0][0].Damage, lunge = wolf.Combos[0][0].Damage;
            float slam = chief.Combos[1][0].Damage, quake = chief.Combos[1][2].Damage;
            float chain = CombatTuning.ComboMultiplier.Average(), charged = CombatTuning.ChargeMultiplier[CombatTuning.ChargeLevels - 1];
            int Hits(float health, float damage) => (int)Math.Ceiling(health / damage - 1e-4);
            // The chief's plate took the place of part of its health (EnemyDefenceTuning): what a weapon has to get through is both.
            float chiefHealth = chief.MaxHealth / (1 - chief.Reduction(false));

            TestContext.WriteLine("build | basic | heavy (3) | basics: goblin, wolf, chief | heavies: chief | dies to: clubs, lunges, slams, quakes | health");
            var rows = new (string name, StatBlock b)[]
            {
                ("today (all 10)", StatBlock.Reference()), ("Warrior 1", StatRules.Suggested(AdventurerClass.Warrior, 1)), ("Warrior 10", StatRules.Suggested(AdventurerClass.Warrior, 10)),
            };
            var results = rows.Select(r =>
            {
                float p = StatRules.Potency(r.b.E(Stat.Strength)), basic = ReferenceWeapon * p * chain, heavy = ReferenceWeapon * p * charged, hp = StatRules.MaxHealth(r.b);
                var res = (basic: basic, heavy: heavy, goblin: Hits(goblin.MaxHealth, basic), wolf: Hits(wolf.MaxHealth, basic), chief: Hits(chiefHealth, basic),
                    chiefHeavy: Hits(chiefHealth, heavy), clubs: Hits(hp, club), lunges: Hits(hp, lunge), slams: Hits(hp, slam), quakes: Hits(hp, quake), hp: hp);
                TestContext.WriteLine($"{r.name} | {res.basic:0.0} | {res.heavy:0.0} | {res.goblin}, {res.wolf}, {res.chief} | {res.chiefHeavy} | {res.clubs}, {res.lunges}, {res.slams}, {res.quakes} | {res.hp:0}");
                return res;
            }).ToArray();
            var one = results[1];
            var ten = results[2];
            Assert.GreaterOrEqual(one.goblin, 4, "a level 1 needs a full chain and more for a goblin");
            Assert.GreaterOrEqual(ten.goblin, 3, "a level 10 still needs a chain of three");
            Assert.GreaterOrEqual(one.chief, 20, "a level 1 cannot kill the chief in fewer than 20 basic blows");
            Assert.GreaterOrEqual(one.chiefHeavy, 9);
            Assert.GreaterOrEqual(ten.chief, 15, "nor a level 10 in fewer than 15");
            Assert.GreaterOrEqual(ten.chiefHeavy, 7);
            Assert.LessOrEqual(ten.quakes, 6, "a level 10 cannot stand in the chief's red blows");
            Assert.LessOrEqual(ten.slams, 8);
            Assert.GreaterOrEqual(one.clubs, 7, "a level 1 can take a few mistakes against goblins");
        }

        [Test]
        public void DamageFactorWithoutPotencyEqualsOneOrCritMultiplier()
        {
            var highInt = StatBlock.Reference();
            highInt.Set(Stat.Intelligence, 40);
            var wand = WeaponGenerator.Generate(WeaponFamily.Wand, 1, null, Rarity.Common);
            Assert.Greater(StatRules.Potency(highInt, wand), 1f, "sanity: high Intelligence gives potency > 1");
            Assert.AreEqual(1f, StatRules.DamageFactor(highInt, wand, crit: false, potency: false), 1e-4f);
            Assert.AreEqual(StatRules.CritMultiplier(highInt, magic: true), StatRules.DamageFactor(highInt, wand, crit: true, potency: false), 1e-4f);
            Assert.AreEqual(StatRules.CritMultiplier(highInt, magic: true, factor: 1.2f), StatRules.DamageFactor(highInt, wand, crit: true, critMultFactor: 1.2f, potency: false), 1e-4f);
        }

        [Test]
        public void DefenceReductionHasDiminishingReturnsAndCap()
        {
            Assert.AreEqual(0.5f, DefenceRules.Reduction(100f), 1e-5f);
            Assert.AreEqual(0f, DefenceRules.Reduction(0f));
            Assert.AreEqual(0f, DefenceRules.Reduction(-25f));
            Assert.AreEqual(DefenceTuning.Cap, DefenceRules.Reduction(1e6f));

            const float Step = 25f;
            for (float d = 0f; d <= 800f; d += Step)
            {
                float r0 = DefenceRules.Reduction(d);
                float r1 = DefenceRules.Reduction(d + Step);
                float r2 = DefenceRules.Reduction(d + 2f * Step);
                Assert.Greater(r1, r0, $"reduction rises at {d}");
                Assert.Greater(r2, r1, $"reduction rises at {d + Step}");
                Assert.Less((r2 - r1) - (r1 - r0), 0f, $"diminishing returns (second difference negative) at {d}");
            }
        }

        [Test]
        public void TierZeroArmourSetsMatchBaseFormula()
        {
            Assert.AreEqual(20f / 120f, DefenceRules.Reduction(Armour.Cloth, 0, false), 1e-5f);
            Assert.AreEqual(0.1667f, DefenceRules.Reduction(Armour.Cloth, 0, false), 1e-4f);
            Assert.AreEqual(20f / 120f, DefenceRules.Reduction(Armour.Cloth, 0, true), 1e-5f);
            Assert.AreEqual(36f / 136f, DefenceRules.Reduction(Armour.Leather, 0, false), 1e-5f);
            Assert.AreEqual(14f / 114f, DefenceRules.Reduction(Armour.Leather, 0, true), 1e-5f);
            Assert.AreEqual(56f / 156f, DefenceRules.Reduction(Armour.Plate, 0, false), 1e-5f);
            Assert.AreEqual(8f / 108f, DefenceRules.Reduction(Armour.Plate, 0, true), 1e-5f);
        }

        [Test]
        public void HeavyArmourLeadsPhysicalAndLightLeadsMagicalAtEveryTier()
        {
            for (int tier = 0; tier <= DefenceTuning.MaxTier; tier++)
            {
                Assert.Greater(DefenceRules.Reduction(Armour.Plate, tier, false), DefenceRules.Reduction(Armour.Leather, tier, false), $"physical plate > leather at tier {tier}");
                Assert.Greater(DefenceRules.Reduction(Armour.Leather, tier, false), DefenceRules.Reduction(Armour.Cloth, tier, false), $"physical leather > cloth at tier {tier}");
                Assert.Greater(DefenceRules.Reduction(Armour.Cloth, tier, true), DefenceRules.Reduction(Armour.Leather, tier, true), $"magical cloth > leather at tier {tier}");
                Assert.Greater(DefenceRules.Reduction(Armour.Leather, tier, true), DefenceRules.Reduction(Armour.Plate, tier, true), $"magical leather > plate at tier {tier}");
            }
        }

        [Test]
        public void DefenceTierTableMatchesDesign()
        {
            Assert.AreEqual(0.359f, DefenceRules.Reduction(Armour.Plate, 0, false), 0.01f);
            Assert.AreEqual(0.52f, DefenceRules.Reduction(Armour.Plate, 2, false), 0.01f);
            Assert.AreEqual(0.81f, DefenceRules.Reduction(Armour.Plate, 6, false), 0.01f);
            Assert.AreEqual(0.60f, DefenceRules.Reduction(Armour.Cloth, 6, false), 0.01f);
        }

        [Test]
        public void DefenceTierIsClampedToValidRange()
        {
            Assert.AreEqual(DefenceRules.Reduction(Armour.Plate, DefenceTuning.MaxTier, false), DefenceRules.Reduction(Armour.Plate, 99, false), 1e-6f);
            Assert.AreEqual(DefenceRules.Reduction(Armour.Cloth, DefenceTuning.MaxTier, true), DefenceRules.Reduction(Armour.Cloth, 99, true), 1e-6f);
            Assert.AreEqual(DefenceRules.Reduction(Armour.Plate, 0, false), DefenceRules.Reduction(Armour.Plate, -3, false), 1e-6f);
            Assert.AreEqual(DefenceRules.Reduction(Armour.Leather, 0, true), DefenceRules.Reduction(Armour.Leather, -3, true), 1e-6f);
        }
    }
}
