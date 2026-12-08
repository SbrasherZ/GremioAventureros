using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    // Character creator shortcuts and per-zone caps, pure rules over CharacterLook bars (0..100, 50 = base body).
    // Maturity is a shortcut, not a model: it moves the bars towards a preset and every bar stays editable.
    public static class CreatorPresets
    {
        public const string MaturityId = "maturity";
        public const int BarMin = 0;
        public const int BarMax = 100;
        public const int BarBase = 50;
        public const int MaturityMax = 100;

        // Bar values at Maturity 100 (herramientas/blender/salida/madura/controles_f.json and controles_m.json, "madurez");
        // Maturity 0 leaves the bars where they are.
        static readonly (string Id, int Target)[] FemaleMaturityTargets =
        {
            ("eyelid", 74), ("eye_length", 58), ("eye_height", 40), ("eye_tilt", 50), ("eye_spacing", 50), ("eye_position", 50),
            ("brow_height", 28), ("face_long", 62), ("cheekbones", 36), ("chin_shape", 62), ("jaw_angle", 60),
            ("mouth_width", 50), ("mouth_height", 50), ("lips_full", 60), ("nose_length", 50), ("nose_height", 50), ("ear_size", 50),
            ("hips", 100), ("glutes", 76), ("thighs", 78), ("belly", 60), ("waist", 50),
        };

        static readonly (string Id, int Target)[] MaleMaturityTargets =
        {
            ("eyelid", 66), ("eye_length", 54), ("eye_height", 44), ("eye_tilt", 50), ("eye_spacing", 50), ("eye_position", 50),
            ("brow_height", 36), ("face_long", 60), ("cheekbones", 44), ("chin_shape", 66), ("jaw_angle", 72),
            ("mouth_width", 50), ("mouth_height", 50), ("lips_full", 46), ("nose_length", 56), ("nose_height", 50), ("ear_size", 50),
            ("belly", 56), ("waist", 56), ("weight", 58),
        };

        public static IReadOnlyList<(string Id, int Target)> Maturity(bool female) =>
            female ? FemaleMaturityTargets : MaleMaturityTargets;

        // Each preset bar's value at maturity 0 and the value last written, kept by a creator while the age bar is dragged.
        // A bar that no longer holds the written value was edited by hand, so its base is taken again from it.
        public sealed class MaturityMemory
        {
            internal readonly Dictionary<string, (int Base, int Written)> Bars =
                new Dictionary<string, (int Base, int Written)>(StringComparer.Ordinal);
        }

        // Moving the maturity bar sets each preset bar to its base plus the preset's pull times the maturity, so hand
        // edits survive; with a memory, one-unit drags add up exactly and a clamped bar returns to its base.
        public static void MoveMaturity(CharacterLook look, int to, bool female, MaturityMemory memory = null)
        {
            to = Math.Clamp(to, 0, MaturityMax);
            int from = Math.Clamp(look.Get(MaturityId, 0), 0, MaturityMax);
            foreach (var (id, target) in Maturity(female))
            {
                int pull = target - BarBase;
                int current = look.Get(id, BarBase);
                int baseValue;
                if (memory != null && memory.Bars.TryGetValue(id, out var kept) && kept.Written == current)
                    baseValue = kept.Base;
                else
                    baseValue = (int)Math.Round(current - pull * from / (float)MaturityMax);
                int value = Math.Clamp((int)Math.Round(baseValue + pull * to / (float)MaturityMax), BarMin, BarMax);
                look.Set(id, value);
                if (memory != null) memory.Bars[id] = (baseValue, value);
            }
            look.Set(MaturityId, to);
        }

        // Eye shape buttons: bars they set (eyelid, length, height, tilt); size, spacing and position stay as the player left them.
        public static readonly string[] EyeTypeNames = { "Almendrado", "Redondo", "Soñoliento", "Rasgado", "Caído" };

        static readonly (string Id, int[] Values)[] EyeTypeBars =
        {
            //             almendrado redondo soñoliento rasgado caído
            ("eyelid",     new[] { 45, 35, 80, 55, 60 }),
            ("eye_length", new[] { 62, 40, 55, 80, 55 }),
            ("eye_height", new[] { 45, 70, 40, 35, 50 }),
            ("eye_tilt",   new[] { 60, 50, 42, 72, 25 }),
        };

        public static void ApplyEyeType(CharacterLook look, int type)
        {
            if (type < 0 || type >= EyeTypeNames.Length) return;
            foreach (var (id, values) in EyeTypeBars) look.Set(id, values[type]);
        }

        // Zone caps. Each returns a scale 0..1 for the blend shapes that push a zone past what still reads as human;
        // the player is never refused, the combination is just pulled back. Millimetres come from controles_f.json
        // (HipsWideMm, the Eyes_* and Eyelid_* maxima); the base widths and the Eyes_Big gain are estimates, not yet measured.
        public const float HipToWaistMaxRatio = 1.9f;
        public const float EyeOpeningMinFraction = 0.55f;
        public const float EyeSizeMaxFraction = 1.25f;

        const float HipWidthBaseMm = 320f;
        const float WaistWidthBaseMm = 240f;
        const float HipsWideMm = 32.43f;      // per side at weight 1
        const float HipsNarrowMm = 15f;       // estimate
        const float WaistWideMm = 15f;        // estimate
        const float WaistNarrowMm = 15f;      // estimate
        const float EyeOpeningBaseMm = 24f;   // estimate
        const float EyeWidthBaseMm = 30f;     // estimate
        const float EyesFlatMm = 7.84f;
        const float EyelidHeavyMm = 10.34f;
        const float EyesTallMm = 3.92f;
        const float EyesLongMm = 5.31f;
        const float EyesBigGain = 0.18f;      // estimate: fraction of eye size added by Eyes_Big at weight 1

        public const string HipsWide = "Hips_Wide";
        public const string EyelidHeavy = "Eyelid_Heavy";
        public const string EyesFlat = "Eyes_Flat";
        public const string EyesTall = "Eyes_Tall";
        public const string EyesLong = "Eyes_Long";
        public const string EyesBig = "Eyes_Big";

        // The hip cap is the woman's (the man's Hips_Wide was not rebuilt, so he has none); the eye caps use the woman's millimetres for both.
        public static Dictionary<string, float> ZoneScales(CharacterLook look, bool female)
        {
            var scales = new Dictionary<string, float>(StringComparer.Ordinal);

            float hipsW = Plus(look, "hips"), hipsN = Minus(look, "hips");
            float waistW = Plus(look, "waist"), waistN = Minus(look, "waist");
            float waist = WaistWidthBaseMm + 2f * (WaistWideMm * waistW - WaistNarrowMm * waistN);
            float hipsRoom = HipToWaistMaxRatio * waist - (HipWidthBaseMm - 2f * HipsNarrowMm * hipsN);
            if (female && hipsW > 0f && 2f * HipsWideMm * hipsW > hipsRoom)
                scales[HipsWide] = Math.Clamp(hipsRoom / (2f * HipsWideMm * hipsW), 0f, 1f);

            float flat = Minus(look, "eye_height"), tall = Plus(look, "eye_height");
            float heavy = Plus(look, "eyelid");
            float lost = EyesFlatMm * flat + EyelidHeavyMm * heavy;
            float allowed = EyeOpeningBaseMm * (1f - EyeOpeningMinFraction) + EyesTallMm * tall;
            if (lost > allowed)
            {
                float s = allowed / lost;
                scales[EyesFlat] = s;
                scales[EyelidHeavy] = s;
            }

            float big = Plus(look, "eye_size"), longer = Plus(look, "eye_length");
            float gainBig = EyesBigGain * big;
            float gainTall = EyesTallMm / EyeOpeningBaseMm * tall;
            float gainLong = EyesLongMm / EyeWidthBaseMm * longer;
            float gain = gainBig + gainTall + gainLong;
            if (gain > EyeSizeMaxFraction - 1f)
            {
                float s = (EyeSizeMaxFraction - 1f) / gain;
                scales[EyesBig] = s;
                scales[EyesTall] = s;
                scales[EyesLong] = s;
            }
            return scales;
        }

        static float Plus(CharacterLook look, string id) =>
            Math.Clamp((look.Get(id, BarBase) - BarBase) / (float)BarBase, 0f, 1f);

        static float Minus(CharacterLook look, string id) =>
            Math.Clamp((BarBase - look.Get(id, BarBase)) / (float)BarBase, 0f, 1f);
    }
}
