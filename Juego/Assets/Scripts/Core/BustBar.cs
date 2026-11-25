using System;

namespace AdventurersGuild.Core
{
    // The creator's "Busto" bar measured by the nipple's projection over the sternum (mm): 0 = Bust_Small,
    // 100 = Bust_Max, even growth in between (2026-11-24). The numbers come from personajes_vroid.generate('f')
    // (landmarks bust_chain_proj_mm); HumanBody blends the body's keys from them.
    public static class BustBar
    {
        public const float SmallMm = 9.5f;   // Bust_Small at 1
        public const float RestMm = 16.9f;   // the body with no bust key (bar value 7)
        public const float MaxMm = 112.2f;   // Bust_Max at 1
        public const float V9Mm = 85f;       // Bust_Big at 1: the bar's top before save version 43, still the garments' key

        // Women's heavy torso piece by bar (author, 2026-11-24): a plate that copies the bust reads as metal only up to
        // ~35 (45 mm); above it the half cup holds the lower half of the bust, and from 70 an under-bust corset.
        public const int ClosedPlateMax = 35;
        public const int CorsetFrom = 70;
        public const string ClosedPlate = "peto_placas", HalfCup = "peto_media_copa", Corset = "peto_corse";

        // binds: the player wears the binding ("venda"), which caps the bust at ClosedPlateMax: the closed plate always fits.
        public static string TorsoPiece(int bar, bool binds) =>
            binds || bar <= ClosedPlateMax ? ClosedPlate : bar < CorsetFrom ? HalfCup : Corset;

        public static float Mm(int bar) => SmallMm + (MaxMm - SmallMm) * Math.Max(0, Math.Min(100, bar)) / 100f;

        // Saves before version 43: 0 = Bust_Small, 50 = rest, 100 = Bust_Big. The same bust on the new bar.
        public static int FromOldBar(int old)
        {
            old = Math.Max(0, Math.Min(100, old));
            float mm = old <= 50 ? SmallMm + (RestMm - SmallMm) * old / 50f : RestMm + (V9Mm - RestMm) * (old - 50) / 50f;
            return (int)Math.Round((mm - SmallMm) / (MaxMm - SmallMm) * 100f);
        }
    }
}
