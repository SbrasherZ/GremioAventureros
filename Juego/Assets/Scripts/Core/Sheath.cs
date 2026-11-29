namespace AdventurersGuild.Core
{
    // Where an equipped weapon hangs while it is not in the hand. Decided by the weapon, never by the class.
    public enum SheathSpot
    {
        Hip,        // a scabbard at the hip across from the hand that draws it (sword, katana, rapier)
        LowBack,    // across the waist behind, grip out to its hand (daggers: one each, one over the other and opposite ways)
        Belt,       // through the belt on the hand's own side (wand, a short focus)
        HipRing,    // head up in a ring at the hip (one-handed axe and mace)
        Back,       // across the back (greatsword, spear, staff, bow, crossbows, shield, two-handed axes and maces)
        BeltHang,   // hanging from the belt (grimoire, orb)
        Worn,       // never put away (gauntlets)
    }

    // The weapon in its sheath or in the hand, and the gesture between the two. Pure state: the owner ticks it.
    public sealed class Sheath
    {
        public const float DrawSeconds = 1f;   // the whole gesture, drawing or sheathing
        public const float SwapAt = 0.5f;      // share of the gesture at which the weapon changes from sheath to hand (or back)
        public const float LongFocus = 0.8f;   // m: a one-handed staff, totem or sceptre from this length goes on the back
        public const int NoKarma = 0;          // karma is not data yet: everyone is at 0

        public enum State { Sheathed, Drawing, Drawn, Sheathing }

        public State Current { get; private set; } = State.Sheathed;
        public float Progress { get; private set; } // 0..1 of the gesture under way

        public bool Busy => Current is State.Drawing or State.Sheathing;
        // Attacks, guard and skills need the weapon out and the gesture over; running and dashing never ask.
        public bool Ready => Current == State.Drawn;
        // The weapon is in the hand (drawn, or the half of a gesture on the hand's side of the swap).
        public bool InHand => Current == State.Drawn || (Current == State.Drawing && Progress >= SwapAt) || (Current == State.Sheathing && Progress < SwapAt);
        // 0 at the sheath .. 1 held ready: how far the hand with the weapon in it has come from the sheath.
        public float Travel => Current switch
        {
            State.Drawn => 1f,
            State.Drawing => Progress < SwapAt ? 0f : (Progress - SwapAt) / (1f - SwapAt),
            State.Sheathing => Progress < SwapAt ? 1f - Progress / SwapAt : 0f,
            _ => 0f,
        };

        // A click with the weapon sheathed: it comes out, and that click does not attack. False when there is nothing to start.
        public bool Draw()
        {
            if (Current != State.Sheathed) return false;
            Current = State.Drawing;
            Progress = 0f;
            return true;
        }

        public bool Stow()
        {
            if (Current != State.Drawn) return false;
            Current = State.Sheathing;
            Progress = 0f;
            return true;
        }

        public bool Toggle() => Current == State.Sheathed ? Draw() : Stow();

        // Entering the town or the guild: put away at once.
        public void PutAway() { Current = State.Sheathed; Progress = 0f; }
        // Out at once (gauntlets, which are worn; duels that start ready).
        public void DrawNow() { Current = State.Drawn; Progress = 0f; }

        public void Tick(float dt, float seconds = DrawSeconds)
        {
            if (!Busy) return;
            Progress += dt / seconds;
            if (Progress < 1f) return;
            Current = Current == State.Drawing ? State.Drawn : State.Sheathed;
            Progress = 0f;
        }

        // In the town a weapon may be drawn, but only those with karma (bandits, thieves) attack with it.
        public static bool MayAttack(bool inTown, int karma) => !inTown || karma != NoKarma;

        public static SheathSpot SpotOf(Weapon w) => w.Family switch
        {
            WeaponFamily.Gauntlets => SheathSpot.Worn,
            WeaponFamily.Katana or WeaponFamily.Rapier => SheathSpot.Hip,
            WeaponFamily.Sword => w.Hands == Handedness.TwoHanded ? SheathSpot.Back : SheathSpot.Hip,
            WeaponFamily.Dagger => SheathSpot.LowBack,
            WeaponFamily.Wand => SheathSpot.Belt,
            WeaponFamily.Axe or WeaponFamily.Mace => w.Hands == Handedness.TwoHanded ? SheathSpot.Back : SheathSpot.HipRing,
            WeaponFamily.Grimoire or WeaponFamily.Orb => SheathSpot.BeltHang,
            WeaponFamily.Staff or WeaponFamily.DarkFocus or WeaponFamily.HolySymbol =>
                w.Hands == Handedness.TwoHanded || w.Length >= LongFocus ? SheathSpot.Back : SheathSpot.Belt,
            _ => SheathSpot.Back, // spear, bow, crossbows, shield
        };
    }
}
