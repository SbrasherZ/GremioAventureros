using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    // Cause of a combat knock-down, deciding which scar shape can mark the Boss.
    public enum ScarSource { Beast, Bladed, Blunt }

    // One rolled scar mark ready to be written into a CharacterLook mark slot.
    public readonly struct ScarMark
    {
        public readonly int Shape;
        public readonly int Place;
        public readonly int Size;
        public readonly int Rot;
        public readonly int Color;
        public readonly int Mirror;

        public ScarMark(int shape, int place, int size, int rot, int color, int mirror)
        {
            Shape = shape;
            Place = place;
            Size = size;
            Rot = rot;
            Color = color;
            Mirror = mirror;
        }
    }

    // Pure rules for battle scars gained on knock-down and healed at the guild Temple.
    public static class ScarRules
    {
        public const double ScarChance = 0.05;          // 5 % per knock-down
        public const double StitchedScarShare = 0.5;    // bladed weapons split evenly between plain and stitched scars
        public const int SlotCount = 3;
        public const int PlaceCount = 14;               // matches HumanBody.MarkPlaceCount (0..13)

        public const int ShapeNone = 0;
        public const int ShapeScar = 1;                 // Cicatriz
        public const int ShapeClaw = 2;                 // Garra
        public const int ShapeStitched = 3;             // Cicatriz cosida
        public const int ShapeBruise = 9;               // Moretón

        public const int SizeMin = 25;                  // within the normal 0..100 mark size slider range
        public const int SizeMax = 75;
        public const int RotMin = 0;                    // full normal 0..100 rotation slider range (-90..+90 deg)
        public const int RotMax = 100;
        public const int ScarColor = 0;                 // index 0: scar tone (resolved to bruise purple for ShapeBruise)
        public const int MirrorOff = 0;

        public static readonly string[] ShapeLookIds = { "mark1_shape", "mark2_shape", "mark3_shape" };
        public static readonly string[] PlaceLookIds = { "mark1_place", "mark2_place", "mark3_place" };
        public static readonly string[] SizeLookIds = { "mark1_size", "mark2_size", "mark3_size" };
        public static readonly string[] RotLookIds = { "mark1_rot", "mark2_rot", "mark3_rot" };
        public static readonly string[] ColorLookIds = { "mark1_color", "mark2_color", "mark3_color" };
        public static readonly string[] MirrorLookIds = { "mark1_mirror", "mark2_mirror", "mark3_mirror" };
        // Day (+1, so 0 means none) a bruise from a fight appeared; such bruises fade on their own after BruiseDays.
        public static readonly string[] DayLookIds = { "mark1_day", "mark2_day", "mark3_day" };
        public const int BruiseDays = 5;

        // Same order as HumanBody mark zones (0..13), phrased with preposition for player-facing notes.
        static readonly string[] PlacePhrases =
        {
            "en la mejilla derecha",
            "en la mejilla izquierda",
            "en la frente",
            "en el ojo derecho",
            "en el cuello",
            "en el pecho derecho",
            "en el pecho izquierdo",
            "en la espalda",
            "en el hombro derecho",
            "en el hombro izquierdo",
            "en el brazo derecho",
            "en el brazo izquierdo",
            "en el muslo derecho",
            "en el muslo izquierdo",
        };

        public static bool IsScarShape(int shape) =>
            shape == ShapeScar || shape == ShapeClaw || shape == ShapeStitched || shape == ShapeBruise;

        public static bool HasScars(CharacterLook look)
        {
            if (look == null) return false;
            for (int s = 0; s < SlotCount; s++)
                if (IsScarShape(look.Get(ShapeLookIds[s]))) return true;
            return false;
        }

        public static int FirstEmptySlot(CharacterLook look)
        {
            if (look == null) return -1;
            for (int s = 0; s < SlotCount; s++)
                if (look.Get(ShapeLookIds[s]) <= ShapeNone) return s;
            return -1;
        }

        // Decides whether an enemy's knock-down leaves beast claws, a bladed cut, or a blunt bruise.
        public static ScarSource SourceFor(EnemySpec attacker, EnemyAttack attack = null)
        {
            if (attacker == null) return ScarSource.Blunt;
            if (attacker.Species == Species.Wolf || attacker.Species == Species.Boar || attacker.Species == Species.Bear) return ScarSource.Beast;
            if (attacker.Species == Species.Slime || attacker.Species == Species.HobgoblinChief || attacker.IsPrey) return ScarSource.Blunt;
            if (attack != null && attack.Body) return ScarSource.Blunt;
            if (attacker.Duelist != null)
            {
                return attacker.Duelist.Class switch
                {
                    AdventurerClass.Warrior or AdventurerClass.Knight or AdventurerClass.Thief or AdventurerClass.Marksman => ScarSource.Bladed,
                    _ => ScarSource.Blunt,
                };
            }
            return attacker.Weapon switch
            {
                GoblinWeapon.Spear or GoblinWeapon.Daggers or GoblinWeapon.Bow => ScarSource.Bladed,
                _ => ScarSource.Blunt,
            };
        }

        public static int PickShape(Random rng, ScarSource source)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            return source switch
            {
                ScarSource.Beast => ShapeClaw,
                ScarSource.Bladed => rng.NextDouble() < StitchedScarShare ? ShapeStitched : ShapeScar,
                _ => ShapeBruise,
            };
        }

        public static string Describe(int shape, int place)
        {
            string kind = shape switch
            {
                ShapeClaw => "una marca de garras",
                ShapeScar => "una cicatriz",
                ShapeStitched => "una cicatriz cosida",
                ShapeBruise => "un moretón",
                _ => "una marca",
            };
            string where = place >= 0 && place < PlacePhrases.Length ? PlacePhrases[place] : PlacePhrases[0];
            return $"{kind} {where}";
        }

        // Writes a rolled mark into the first empty slot (mark1..mark3); false if look is null, shape is empty or all slots are full.
        public static bool Apply(CharacterLook look, ScarMark mark)
        {
            if (look == null || mark.Shape <= ShapeNone) return false;
            // the arena may share this look object with the guild: a mark it already wrote is not added twice
            for (int s = 0; s < SlotCount; s++)
                if (IsMarkOf(look, s, mark)) return false;
            int slot = FirstEmptySlot(look);
            if (slot < 0) return false;
            look.Set(ShapeLookIds[slot], mark.Shape);
            look.Set(PlaceLookIds[slot], Math.Clamp(mark.Place, 0, PlaceCount - 1));
            look.Set(SizeLookIds[slot], Math.Clamp(mark.Size, SizeMin, SizeMax));
            look.Set(RotLookIds[slot], Math.Clamp(mark.Rot, RotMin, RotMax));
            look.Set(ColorLookIds[slot], mark.Color);
            look.Set(MirrorLookIds[slot], mark.Mirror);
            look.Values?.Remove(DayLookIds[slot]); // a stamp left by an earlier bruise in this slot would fade the new one early
            return true;
        }

        static bool IsMarkOf(CharacterLook look, int slot, ScarMark mark) =>
            look.Get(ShapeLookIds[slot]) == mark.Shape && look.Get(PlaceLookIds[slot]) == mark.Place
            && look.Get(SizeLookIds[slot]) == mark.Size && look.Get(RotLookIds[slot]) == mark.Rot;

        // Rolls for a scar on knock-down, writes it into the first empty slot of look, and returns a short Spanish description (or null).
        public static string TryInflict(Random rng, ScarSource source, CharacterLook look, out ScarMark mark)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            mark = default;
            if (look == null || FirstEmptySlot(look) < 0) return null;
            if (rng.NextDouble() >= ScarChance) return null;

            int shape = PickShape(rng, source);
            int place = rng.Next(PlaceCount);
            int size = rng.Next(SizeMin, SizeMax + 1);
            int rot = rng.Next(RotMin, RotMax + 1);
            mark = new ScarMark(shape, place, size, rot, ScarColor, MirrorOff);
            Apply(look, mark);
            return Describe(shape, place);
        }

        public static string TryInflict(Random rng, ScarSource source, CharacterLook look) =>
            TryInflict(rng, source, look, out _);

        // Removes all scar shapes (1, 2, 3, 9) while keeping tattoos (4..8). Returns how many slots were cleared.
        // Gives today's day to the fight's bruises that have none yet (called when the guild takes the Boss's new marks: fromFight).
        // A bruise picked in the creator is never stamped, so it stays until the player changes it.
        public static void StampBruises(CharacterLook look, int day, IReadOnlyCollection<ScarMark> fromFight)
        {
            if (look == null) return;
            for (int s = 0; s < SlotCount; s++)
                if (look.Get(ShapeLookIds[s]) == ShapeBruise && look.Get(DayLookIds[s]) <= 0 && fromFight.Any(m => IsMarkOf(look, s, m)))
                    look.Set(DayLookIds[s], day + 1);
        }

        // At dawn: stamped bruises at least BruiseDays old are gone. True when one faded.
        public static bool FadeBruises(CharacterLook look, int day)
        {
            if (look == null) return false;
            bool faded = false;
            for (int s = 0; s < SlotCount; s++)
            {
                int stamp = look.Get(DayLookIds[s]);
                if (look.Get(ShapeLookIds[s]) != ShapeBruise || stamp <= 0 || day - (stamp - 1) < BruiseDays) continue;
                look.Set(ShapeLookIds[s], ShapeNone);
                look.Values?.Remove(DayLookIds[s]);
                faded = true;
            }
            return faded;
        }

        public static int ClearScars(CharacterLook look)
        {
            if (look == null) return 0;
            int cleared = 0;
            for (int s = 0; s < SlotCount; s++)
            {
                if (!IsScarShape(look.Get(ShapeLookIds[s]))) continue;
                look.Set(ShapeLookIds[s], ShapeNone);
                look.Values?.Remove(PlaceLookIds[s]);
                look.Values?.Remove(SizeLookIds[s]);
                look.Values?.Remove(RotLookIds[s]);
                look.Values?.Remove(ColorLookIds[s]);
                look.Values?.Remove(MirrorLookIds[s]);
                look.Values?.Remove(DayLookIds[s]);
                cleared++;
            }
            return cleared;
        }
    }
}
