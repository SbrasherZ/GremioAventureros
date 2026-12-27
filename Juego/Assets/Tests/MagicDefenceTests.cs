using System;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // Magic against armour (author, 2026-11-28): deflection is physical only, every enemy has DEF and DEF MAG, elemental
    // resistances replace the fixed element rule, barriers have their own life, and a caster's basic attack is magic.
    public class MagicDefenceTests
    {
        static EnemySpec Goblin(EnemyTrait t = EnemyTrait.None, Element e = Element.None, GoblinWeapon w = GoblinWeapon.Club) =>
            new EnemySpec { Species = Species.Goblin, Weapon = w, Trait = t, Element = e };
        static Blow Of(DamageKind kind, Element e = Element.None, float share = 0, bool heavy = false) => new Blow(10, kind, e, share, 1, heavy, 0);
        static float Front(EnemySpec target, Blow b) => CombatRules.DamageTo(target, b, false, false, false).Damage;

        static Loadout Focus(WeaponFamily f, Func<Loadout, bool> ok, Rarity rarity = Rarity.Common)
        {
            for (int seed = 1; seed < 10000; seed++)
            {
                var w = WeaponGenerator.Generate(f, seed * 7919, null, rarity);
                if (w.Traits.Hands == Handedness.OffHandOnly) continue;
                var l = new Loadout(w);
                if (ok(l)) return l;
            }
            throw new InvalidOperationException($"no {f}");
        }

        [Test]
        public void ArmourDeflectsOnlyPhysicalBlows()
        {
            var armoured = Goblin(EnemyTrait.Armoured);
            foreach (var kind in new[] { DamageKind.Slash, DamageKind.Pierce, DamageKind.Blunt })
            {
                var wound = CombatRules.DamageTo(armoured, Of(kind), false, false, false);
                Assert.IsTrue(wound.Deflected, $"{kind} from the front");
                Assert.AreEqual(10 * CombatRules.KindFactor(armoured, kind) * (1 - armoured.Reduction(false)) * CombatTuning.ArmourFrontFactor, wound.Damage, 1e-4, kind.ToString());
            }
            var spell = CombatRules.DamageTo(armoured, Of(DamageKind.Magic), false, false, false);
            Assert.IsFalse(spell.Deflected, "magic is not deflected");
            Assert.AreEqual(10 * (1 - armoured.Reduction(true)), spell.Damage, 1e-4, "only DEF MAG stands in a spell's way");
            Assert.AreEqual(1f, CombatRules.KindFactor(armoured, DamageKind.Magic), 1e-6, "the armoured kind factor is for slash and blunt");
            Assert.Greater(spell.Damage, 5 * Front(armoured, Of(DamageKind.Slash)), "a spell hurts it far more than a frontal cut");
        }

        [Test]
        public void EveryEnemyHasDefAndDefMagByThePlayersTable()
        {
            var armoured = Goblin(EnemyTrait.Armoured);
            Assert.AreEqual(DefenceRules.Defence(Armour.Plate, 0, false), armoured.PhysicalDefence, 1e-4);
            Assert.AreEqual(DefenceRules.Defence(Armour.Plate, 0, true), armoured.MagicalDefence, 1e-4);
            Assert.AreEqual(DefenceRules.Reduction(Armour.Plate, 0, false), armoured.Reduction(false), 1e-5);
            Assert.Less(armoured.Reduction(true), 0.1f, "an armoured goblin has little against magic");
            Assert.Greater(armoured.Reduction(false), 0.3f);

            var chief = new EnemySpec { Species = Species.HobgoblinChief };
            Assert.AreEqual(armoured.Reduction(false), chief.Reduction(false), 1e-6, "the chief wears the same plate");
            Assert.AreEqual(armoured.Reduction(true), chief.Reduction(true), 1e-6);

            var shaman = EnemyGenerator.Shaman(1);
            Assert.AreEqual(DefenceRules.Reduction(ShamanTuning.PhysicalDefence), shaman.Reduction(false), 1e-6);
            Assert.AreEqual(DefenceRules.Reduction(ShamanTuning.MagicalDefence), shaman.Reduction(true), 1e-6);
            Assert.Less(shaman.Reduction(false), 0.1f, "low physical");
            Assert.Greater(shaman.Reduction(true), 0.25f, "medium magical");
            Assert.Greater(shaman.Reduction(true), armoured.Reduction(true));

            foreach (var plain in new[] { Goblin(), new EnemySpec { Species = Species.Slime }, new EnemySpec { Species = Species.Wolf }, Goblin(w: GoblinWeapon.Bow) })
            {
                Assert.AreEqual(0f, plain.Reduction(false), 1e-6, plain.Species.ToString());
                Assert.AreEqual(0f, plain.Reduction(true), 1e-6, plain.Species.ToString());
            }

            // DEF takes its share of a weapon's blow and DEF MAG of a spell and of a weapon's elemental share.
            Assert.AreEqual(10 * (1 - shaman.Reduction(false)), CombatRules.DamageTo(Goblin(w: GoblinWeapon.Focus), Of(DamageKind.Pierce), false, false, false).Damage, 1e-4);
            Assert.AreEqual(10 * (1 - shaman.Reduction(true)), CombatRules.DamageTo(Goblin(w: GoblinWeapon.Focus), Of(DamageKind.Magic), false, false, false).Damage, 1e-4);
            Assert.AreEqual(10 * (1 - shaman.Reduction(false)) + 4 * (1 - shaman.Reduction(true)),
                CombatRules.DamageTo(Goblin(w: GoblinWeapon.Focus), Of(DamageKind.Pierce, Element.Light, 0.4f), false, false, false).Damage, 1e-4);
        }

        // The plate took the place of the Armoured trait's old ×1.4 health and of part of the chief's health.
        [Test]
        public void PlateKeepsTheOldToughnessAgainstWeapons()
        {
            float plain = Goblin().MaxHealth;
            var armoured = Goblin(EnemyTrait.Armoured);
            Assert.AreEqual(plain * 1.4f, armoured.MaxHealth / (1 - armoured.Reduction(false)), plain * 1.4f * 0.02f, "within 2 % of the old ×1.4 health");
            var chief = new EnemySpec { Species = Species.HobgoblinChief };
            Assert.AreEqual(25 * CombatTuning.ReferenceDamage, chief.MaxHealth / (1 - chief.Reduction(false)), 25 * CombatTuning.ReferenceDamage * 0.02f, "within 2 % of the old 25 blows");
            Assert.Less(armoured.MaxHealth / (1 - armoured.Reduction(true)), plain * 1.1f, "against magic it is no tougher than a plain goblin");
        }

        [Test]
        public void ResistancesReproduceTheOldElementFactors()
        {
            // The rule this replaces: 1 with no element on either side, 0.5 against its own element, 1.5 against its opposite.
            float Old(Element defender, Element attack) =>
                attack == Element.None || defender == Element.None ? 1 : attack == defender ? 0.5f : attack == CombatRules.Opposite(defender) ? 1.5f : 1;
            foreach (Element defender in Enum.GetValues(typeof(Element)))
                foreach (Element attack in Enum.GetValues(typeof(Element)))
                {
                    var spec = new EnemySpec { Species = Species.Wolf, Element = defender };
                    Assert.AreEqual(Old(defender, attack), CombatRules.ResistFactor(spec.Resistance(attack)), 1e-6, $"{attack} on {defender}");
                    // A weapon with that element's share, as before: the blow whole, the share by the factor.
                    if (attack != Element.None)
                        Assert.AreEqual(10 + 4 * Old(defender, attack), Front(spec, Of(DamageKind.Slash, attack, 0.4f)), 1e-4, $"{attack} sword on {defender}");
                }
            Assert.AreEqual(ResistTuning.OwnElement, new EnemySpec { Species = Species.Slime, Element = Element.Ice }.Resistance(Element.Ice), 1e-6);
            Assert.AreEqual(ResistTuning.OppositeElement, new EnemySpec { Species = Species.Slime, Element = Element.Ice }.Resistance(Element.Fire), 1e-6);
            foreach (Element e in Enum.GetValues(typeof(Element)))
                Assert.AreEqual(0f, Goblin().Resistance(e), 1e-6, $"a plain creature has no resistance to {e}");
        }

        [Test]
        public void AMagicBlowIsWhollyOfItsElement()
        {
            var fireWolf = new EnemySpec { Species = Species.Wolf, Element = Element.Fire };
            var iceWolf = new EnemySpec { Species = Species.Wolf, Element = Element.Ice };
            Assert.AreEqual(10 * 0.5f, Front(fireWolf, Of(DamageKind.Magic, Element.Fire)), 1e-4, "fire magic on a fire creature: half");
            Assert.AreEqual(10 * 1.5f, Front(iceWolf, Of(DamageKind.Magic, Element.Fire)), 1e-4, "fire magic on its opposite: half more");
            Assert.AreEqual(10f, Front(fireWolf, Of(DamageKind.Magic)), 1e-4, "plain mana meets no elemental resistance");
            Assert.AreEqual(20 * 1.5f, Front(iceWolf, Of(DamageKind.Magic, Element.Fire, 1)), 1e-4, "an elemental spell (share 1): all of it by the resistance");
        }

        [Test]
        public void ResistancesAreClamped()
        {
            Assert.AreEqual(-1f, ResistTuning.Min);
            Assert.AreEqual(0.9f, ResistTuning.Max);
            Assert.AreEqual(1f, CombatRules.ResistFactor(0), 1e-6);
            Assert.AreEqual(0.1f, CombatRules.ResistFactor(0.9f), 1e-6);
            Assert.AreEqual(0.1f, CombatRules.ResistFactor(5f), 1e-6, "never immune");
            Assert.AreEqual(2f, CombatRules.ResistFactor(-1f), 1e-6);
            Assert.AreEqual(2f, CombatRules.ResistFactor(-7f), 1e-6, "never more than double");
        }

        [Test]
        public void ThePlayersResistancesComeFromTheSheet()
        {
            var sheet = new StatSheet();
            foreach (Element e in Enum.GetValues(typeof(Element)))
                Assert.AreEqual(0f, sheet.Resistance(e), 1e-6, $"{e}: 0 by default");
            Assert.AreEqual(HiddenStat.ResistMana, StatSheet.ResistOf(Element.None));
            Assert.AreEqual(HiddenStat.ResistFire, StatSheet.ResistOf(Element.Fire));
            Assert.AreEqual(HiddenStat.ResistDark, StatSheet.ResistOf(Element.Dark));

            sheet.Add(HiddenStat.ResistFire, 0.3f, "ring");
            sheet.Add(HiddenStat.ResistFire, 0.2f, "spell", 5f);
            sheet.Add(HiddenStat.ResistIce, -0.25f, "curse");
            Assert.AreEqual(0.5f, sheet.Resistance(Element.Fire), 1e-6, "an item and a spell add up");
            Assert.AreEqual(-0.25f, sheet.Resistance(Element.Ice), 1e-6, "negative: vulnerable");
            Assert.AreEqual(0f, sheet.Resistance(Element.Lightning), 1e-6);
            sheet.Tick(6f);
            Assert.AreEqual(0.3f, sheet.Resistance(Element.Fire), 1e-6, "the spell ran out");
            sheet.Add(HiddenStat.ResistFire, 3f, "relic");
            Assert.AreEqual(ResistTuning.Max, sheet.Resistance(Element.Fire), 1e-6);
            sheet.Add(HiddenStat.ResistIce, -3f, "curse");
            Assert.AreEqual(ResistTuning.Min, sheet.Resistance(Element.Ice), 1e-6);
        }

        [Test]
        public void ABarrierAbsorbsUntilItBreaks()
        {
            var b = new Barrier();
            Assert.IsFalse(b.Active);
            Assert.AreEqual(7f, b.Absorb(7f, out bool broke), 1e-6, "no barrier: all of it gets through");
            Assert.IsFalse(broke);

            Assert.IsTrue(b.Raise(30, 20, "Ana"));
            Assert.IsTrue(b.Active);
            Assert.AreEqual("Ana", b.Owner);
            Assert.AreEqual(1f, b.Share, 1e-6);
            Assert.AreEqual(0f, b.Absorb(12, out broke), 1e-6, "all of the blow");
            Assert.IsFalse(broke);
            Assert.AreEqual(18f, b.Points, 1e-6);
            Assert.AreEqual(0.6f, b.Share, 1e-6);
            Assert.AreEqual(0f, b.Absorb(3.5f, out broke), 1e-6, "damage over time too: any damage");
            Assert.AreEqual(14.5f, b.Points, 1e-6);

            Assert.AreEqual(5.5f, b.Absorb(20, out broke), 1e-6, "what is left over reaches health");
            Assert.IsTrue(broke);
            Assert.IsFalse(b.Active);
            Assert.IsTrue(b.Broken);
            Assert.AreEqual(9f, b.Absorb(9, out broke), 1e-6, "broken: nothing absorbed");
            Assert.IsFalse(broke);

            Assert.IsTrue(b.Raise(10, 5));
            Assert.IsFalse(b.Broken, "a new one");
            Assert.AreEqual(0f, b.Absorb(10, out broke), 1e-6, "exactly its points: it breaks and nothing gets through");
            Assert.IsTrue(broke);
            Assert.AreEqual(0f, b.Absorb(-4, out _), 1e-6, "no negative damage");
        }

        [Test]
        public void ABarrierExpiresAndAWeakerOneDoesNotReplaceIt()
        {
            var b = new Barrier();
            Assert.IsFalse(b.Raise(0, 10) || b.Raise(10, 0) || b.Raise(float.NaN, 10), "nothing to raise");
            b.Raise(30, 20);
            Assert.IsFalse(b.Tick(19.5f));
            Assert.AreEqual(0.5f, b.Seconds, 1e-4);
            Assert.AreEqual(30f, b.Points, 1e-6, "time does not wear its points");
            Assert.IsTrue(b.Tick(0.6f), "true on the tick it runs out");
            Assert.IsFalse(b.Active);
            Assert.IsFalse(b.Broken, "it ran out, it was not broken");
            Assert.AreEqual(8f, b.Absorb(8, out _), 1e-6);
            Assert.IsFalse(b.Tick(1f), "nothing left to expire");

            b.Raise(30, 20);
            b.Absorb(5, out _);
            Assert.IsFalse(b.Raise(20, 15), "25 points left: a weaker one does not replace it");
            Assert.AreEqual(25f, b.Points, 1e-6);
            Assert.IsTrue(b.Raise(25, 15), "as strong as what is left: it does, with its own time");
            Assert.AreEqual(15f, b.Seconds, 1e-6);
            Assert.AreEqual(25f, b.Max, 1e-6);

            var endless = new Barrier();
            endless.Raise(18, float.PositiveInfinity);
            Assert.IsFalse(endless.Tick(1e6f), "an enemy's opening barrier lasts until broken");
            Assert.IsTrue(endless.Active);
        }

        [Test]
        public void HealingDoesNotTouchABarrier()
        {
            var b = new Barrier();
            b.Raise(30, 20);
            b.Absorb(10, out _);
            float health = SkillRules.Heal(40, 100, 25);
            Assert.AreEqual(65f, health, 1e-6);
            Assert.AreEqual(20f, b.Points, 1e-6, "a heal restores health, never the barrier");
        }

        [Test]
        public void MageBarrierReplacesManaWave()
        {
            Assert.IsNull(Array.Find(SkillCatalog.Sorcerer, r => r.Id == "mana_wave"));
            var r = SkillCatalog.Sorcerer[1];
            Assert.AreEqual("mage_barrier", r.Id);
            Assert.AreEqual(SkillTuning.UnlockLevels[1], r.Level, "the first choice's level");
            Assert.AreEqual(SkillShape.Self, r.Shape);
            Assert.AreEqual(SkillResource.Mana, r.Resource);
            Assert.IsTrue(SkillRules.Shields(r));
            Assert.AreEqual(20f, r.Duration, 1e-6);
            Assert.AreEqual(30f, BarrierTuning.MageBarrierManaPercent, 1e-6);
            Assert.AreEqual(0.30f * 172f, SkillRules.BarrierPoints(r, 172f, 0f), 1e-4, "30 % of max mana");
            Assert.AreEqual(0.30f * 172f, SkillRules.BarrierPoints(r, 172f, 999f), 1e-4, "healing power does not count for it");
            Assert.IsFalse(r.Has(SkillEffectKind.Damage) || r.Has(SkillEffectKind.Push));

            // A caster NPC raises it only with a foe near and no barrier standing.
            var step = EnemyCatalog.FromRecipe(r, DuelTuning.SorcererSkillPower)[0];
            var buffs = new BuffSet();
            Assert.IsTrue(DuelRules.SkillEligible(step, DuelTuning.BarrierWithin, buffs));
            Assert.IsFalse(DuelRules.SkillEligible(step, DuelTuning.BarrierWithin + 0.5f, buffs));
            Assert.IsFalse(DuelRules.SkillEligible(step, 3f, buffs, barrierUp: true));
        }

        [Test]
        public void ProtectiveBarrierReplacesSereneMantleAndTheCircleCleanses()
        {
            Assert.IsNull(Array.Find(SkillCatalog.Healer, r => r.Id == "serene_mantle"));
            var r = SkillCatalog.Healer[2];
            Assert.AreEqual("protective_barrier", r.Id);
            Assert.AreEqual(SkillTuning.UnlockLevels[2], r.Level, "the second choice's level");
            Assert.AreEqual(SkillShape.Ally, r.Shape, "on an ally, or on the caster with no ally to pick");
            Assert.AreEqual(SkillTuning.AllyTargetRange, r.Range, 1e-6);
            Assert.IsTrue(SkillRules.Shields(r));
            Assert.AreEqual(15f, r.Duration, 1e-6);
            // It scales with healing power as Toque de Alivio does; its share stayed at 80 % when Toque rose to 85 % (2026-12-23).
            var touch = SkillCatalog.Healer[0];
            Assert.AreEqual(85f, touch.Sum(SkillEffectKind.Heal), 1e-6);
            Assert.AreEqual(80f, r.Sum(SkillEffectKind.Barrier), 1e-6);
            Assert.AreEqual(SkillRules.HitHeal(50f, touch) * 80f / 85f, SkillRules.BarrierPoints(r, 300f, 50f), 1e-4, "max mana does not count for it");
            Assert.AreEqual(2 * SkillRules.BarrierPoints(r, 0f, 50f), SkillRules.BarrierPoints(r, 0f, 100f), 1e-4);

            var circle = SkillCatalog.Healer[3];
            Assert.AreEqual("relief_circle", circle.Id);
            Assert.IsTrue(SkillRules.Cleanses(circle), "Manto Sereno's cleanse moved here");
            Assert.IsTrue(SkillRules.Heals(circle));
            foreach (var skill in SkillCatalog.Healer)
                Assert.IsFalse(Array.Exists(skill.Effects, e => e.Kind == SkillEffectKind.Grant && e.Buff == Buff.Bless), $"{skill.Id}: no Healer skill grants Bless now");
        }

        [Test]
        public void ACastersBasicAttackIsMagicOfItsFocusElement()
        {
            foreach (var f in new[] { WeaponFamily.Wand, WeaponFamily.Staff, WeaponFamily.Grimoire, WeaponFamily.HolySymbol, WeaponFamily.DarkFocus })
            {
                var plain = Focus(f, l => l.MainProfile.Element == Element.None);
                var basic = CombatRules.Light(plain, 0);
                Assert.AreEqual(DamageKind.Magic, basic.Kind, $"{f}: magic");
                Assert.AreEqual(Element.None, basic.Element, $"{f}: plain mana");
                Assert.AreEqual(DamageKind.Magic, CombatRules.Heavy(plain, 1).Kind, $"{f}: its charged spell too");
                Assert.IsFalse(CombatRules.DamageTo(Goblin(EnemyTrait.Armoured), basic, false, false, false).Deflected, $"{f}: armour does not deflect it");
            }
            Assert.AreEqual(DamageKind.Magic, WeaponTraits.Of(WeaponType.Orb).Damage, "the orb is a magic focus as well (it never attacks: off hand)");

            var fire = Focus(WeaponFamily.Staff, l => l.MainProfile.Element == Element.Fire, Rarity.Rare);
            var blow = CombatRules.Light(fire, 0);
            Assert.AreEqual(DamageKind.Magic, blow.Kind);
            Assert.AreEqual(Element.Fire, blow.Element, "a fire focus deals fire");
            float neutral = Front(new EnemySpec { Species = Species.Wolf }, blow);
            Assert.AreEqual(neutral * 1.5f, Front(new EnemySpec { Species = Species.Wolf, Element = Element.Ice }, blow), 1e-3, "and hurts a fire-vulnerable enemy more");
            Assert.AreEqual(neutral * 0.5f, Front(new EnemySpec { Species = Species.Wolf, Element = Element.Fire }, blow), 1e-3, "and a fire creature less");
        }

        [Test]
        public void EnemyCastersUseTheSamePath()
        {
            foreach (var combo in EnemyCatalog.GoblinCombos(GoblinWeapon.Focus))
                foreach (var step in combo) Assert.IsTrue(step.Spell, $"{step.Id}: the shaman's bolt is magic");
            foreach (var w in new[] { GoblinWeapon.Club, GoblinWeapon.Spear, GoblinWeapon.Daggers, GoblinWeapon.Bow })
                foreach (var combo in EnemyCatalog.GoblinCombos(w))
                    foreach (var step in combo) Assert.IsFalse(step.Spell, $"{w} {step.Id}: a weapon's blow");

            // Recipes: a mana recipe is a spell, a vigor or ki one is not.
            Assert.IsTrue(EnemyCatalog.FromRecipe(SkillCatalog.Sorcerer[0], 16)[0].Spell);
            Assert.IsTrue(EnemyCatalog.FromRecipe(SkillCatalog.Healer[1], 16)[0].Spell);
            Assert.IsFalse(EnemyCatalog.FromRecipe(SkillCatalog.Warrior[0], 9)[0].Spell);
            Assert.IsFalse(EnemyCatalog.FromRecipe(SkillCatalog.Brawler[0], 8)[0].Spell);

            // Its element: the recipe's own, none when pure mana, else the caster's (its focus's); a weapon's blow has none.
            var fireShaman = new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Focus, Element = Element.Fire };
            var plainShaman = new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Focus };
            var bolt = EnemyCatalog.GoblinCombos(GoblinWeapon.Focus)[0][0];
            Assert.AreEqual(Element.Fire, fireShaman.ElementOf(bolt), "a fire shaman's bolt is fire");
            Assert.AreEqual(Element.None, plainShaman.ElementOf(bolt), "no element: mana");
            Assert.AreEqual(Element.None, fireShaman.ElementOf(EnemyCatalog.FromRecipe(SkillCatalog.Sorcerer[0], 16)[0]), "Dardos Mágicos are pure mana");
            Assert.AreEqual(Element.Fire, fireShaman.ElementOf(EnemyCatalog.FromRecipe(SkillCatalog.Sorcerer[2], 16)[0]), "Chispa del Foco takes the focus's element");
            Assert.AreEqual(Element.Light, fireShaman.ElementOf(EnemyCatalog.FromRecipe(SkillCatalog.Healer[1], 16)[0]), "a recipe's own element wins");
            Assert.AreEqual(Element.Dark, plainShaman.ElementOf(EnemyCatalog.FromRecipe(SkillCatalog.Warlock[0], 16)[0]));
            var fireClub = Goblin(e: Element.Fire);
            Assert.AreEqual(Element.None, fireClub.ElementOf(EnemyCatalog.GoblinCombos(GoblinWeapon.Club)[0][0]), "a club's blow carries no element");
        }

        [Test]
        public void TheShamanOpensUnderABarrier()
        {
            for (int seed = 1; seed <= 20; seed++)
                Assert.AreEqual(ShamanTuning.Mana * BarrierTuning.MageBarrierManaPercent / 100f, EnemyGenerator.Shaman(seed).OpeningBarrier, 1e-4, $"seed {seed}");
            Assert.AreEqual(18f, ShamanTuning.OpeningBarrier, 1e-4);
            Assert.AreEqual(0f, Goblin().OpeningBarrier, 1e-6, "nobody else carries one");
            Assert.AreEqual(0f, EnemyGenerator.Chief(1).OpeningBarrier, 1e-6);
            Assert.AreEqual(ShamanTuning.OpeningBarrier, EnemyGenerator.Shaman(3).CopyWithSeed(9).OpeningBarrier, 1e-6, "a copy keeps it");
        }
    }
}
