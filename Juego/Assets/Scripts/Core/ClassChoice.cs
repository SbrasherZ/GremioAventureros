using System;

namespace AdventurersGuild.Core
{
    // Whoever reincarnates arrives with no class and empty hands, and verifies it at the guild's vocation crystal (author,
    // 2026-11-25): chosen once and never changed (the only later change is the path within it).
    public static class ClassGuide
    {
        // What to raise, in AdventurerClass order: the stat to put first, then the second one (either, when there are two).
        // It follows StatTuning.ClassShares and docs/HABILIDADES.md; the Warrior's two seconds are the author's own example.
        public static readonly (Stat[] First, Stat[] Second)[] Advice =
        {
            (new[] { Stat.Strength }, new[] { Stat.Constitution, Stat.Dexterity }),  // Warrior
            (new[] { Stat.Constitution }, new[] { Stat.Strength }),                  // Knight
            (new[] { Stat.Dexterity }, new[] { Stat.Constitution }),                 // Brawler
            (new[] { Stat.Dexterity }, new[] { Stat.Luck }),                         // Thief
            (new[] { Stat.Dexterity }, new[] { Stat.Constitution }),                 // Marksman
            (new[] { Stat.Intelligence }, new[] { Stat.Constitution }),              // Sorcerer
            (new[] { Stat.Intelligence }, new[] { Stat.Constitution }),              // Warlock
            (new[] { Stat.Wisdom }, new[] { Stat.Constitution }),                    // Healer
        };

        // What the crystal hands over, common: a main-hand weapon of the class's first family (never off-hand-only such as a reliquary);
        // the Knight also gets a shield (its skills use it), so its weapon is the first one-handed one from the seed on.
        public static (Weapon Main, Weapon Off) StarterWeapons(AdventurerClass c, int seed = GearTuning.StarterWeaponSeed)
        {
            bool shield = c == AdventurerClass.Knight;
            var main = Starter(ClassWeapons.Of(c)[0], seed);
            while (main.Hands == Handedness.OffHandOnly || (shield && main.Hands != Handedness.OneHanded))
                main = Starter(main.Family, unchecked(++seed));
            return (main, shield ? Starter(WeaponFamily.Shield, seed) : null);
        }

        static Weapon Starter(WeaponFamily family, int seed) => WeaponGenerator.Generate(family, seed, null, Rarity.Common);
    }

    public partial class Guild
    {
        public bool ClassPending; // the player's: true from the character creator until the crystal; a new Guild and older saves are verified
        public AdventurerClass BossClass = AdventurerClass.Warrior; // the player's class as the Boss
        public AdventurerClass PlayerClass => PlayerAdventurer?.Class ?? BossClass;

        // The player's character just made: no class yet, nothing in hand (nor on the guild member it is, in adventurer mode).
        public void AwaitClassChoice()
        {
            ClassPending = true;
            BossClass = AdventurerClass.Warrior;
            PlayerSkillPicks.Clear();
            playerPassives.Clear();
            PlayerGear.MainHand = null;
            PlayerGear.OffHand = null;
            var me = PlayerAdventurer;
            if (me == null) return;
            me.ClassPending = true;
            me.Equip(null);
        }

        // The player's one choice: false once a class is set. Empty hands get the class's weapons.
        public bool ChooseClass(AdventurerClass c)
        {
            if (!ClassPending || !Enum.IsDefined(typeof(AdventurerClass), c)) return false;
            ClassPending = false;
            BossClass = c;
            if (PlayerGear.MainHand == null && PlayerGear.OffHand == null)
            {
                var (main, off) = ClassGuide.StarterWeapons(c);
                PlayerGear.MainHand = GearItem.OfWeapon(main);
                if (off != null) PlayerGear.OffHand = GearItem.OfWeapon(off);
                PlayerGear.GrantStarterAmmo(); // a Marksman's first arrows
            }
            var me = PlayerAdventurer;
            if (me != null) // adventurer mode: that guild member takes the class and its own copy of the weapons
            {
                me.Class = c;
                me.ClassPending = false;
                var (main, off) = ClassGuide.StarterWeapons(c);
                me.Equip(main, off);
            }
            return true;
        }

        // An NPC's or a viewer's adventurer arriving through the circle: the day's coins, no weapon until the crystal.
        public static void Reincarnate(Adventurer a)
        {
            a.ClassPending = true;
            a.Copper += StarterCopper;
        }

        // At the crystal: the class it already had (rolled, or asked for in the chat) is revealed and armed.
        public static bool VerifyClass(Adventurer a, Random rng)
        {
            if (!a.ClassPending) return false;
            a.ClassPending = false;
            var (main, off) = ClassGuide.StarterWeapons(a.Class, rng.Next());
            a.Equip(main, off);
            return true;
        }
    }
}
