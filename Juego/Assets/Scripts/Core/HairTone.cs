using System;

namespace AdventurersGuild.Core
{
    // Two-colour hair (creator «Dos colores»): which part of each strand takes the second colour.
    // Each hair vertex knows how far it hangs from its strand's root (0 root .. 1 tip), a per-strand hash (0..1)
    // and the strand's zone; Mix gives how much of the second colour it takes. AnimeToon.shader mirrors Mix.
    public enum HairToneStyle { Tips, Roots, Streaks, BackAndTails, Bangs }

    public static class HairToneTuning
    {
        public const int DefaultStart = 55;   // «Dónde empieza el cambio», 0..100 along the strand
        public const int DefaultSoft = 60;    // «Difuminado», 0 hard cut .. 100 widest blend
        public const int DefaultStreaks = 25; // «Cantidad de mechas», percent of strands
        public const float SoftSpan = 0.5f;   // Difuminado 100 blends over half the strand on each side of the start
        public const int DefaultColour2 = 0x121216; // near black
        // Zones as HairSpring's HairZone numbers.
        public const int ZoneBangs = 0, ZoneBack = 2, ZoneLocks = 3;
    }

    public readonly struct HairToneLook
    {
        public readonly bool On;
        public readonly HairToneStyle Style;
        public readonly uint Rgb2;
        public readonly float Start, Soft, Streaks; // 0..1

        public HairToneLook(bool on, HairToneStyle style, uint rgb2, float start, float soft, float streaks)
        {
            On = on; Style = style; Rgb2 = rgb2; Start = start; Soft = soft; Streaks = streaks;
        }

        // Creator ids: hair_two_tone (0/1), hair_tone_style, hair_color_2 (ColorCode free value), hair_tone_start/soft/streaks (0..100).
        public static HairToneLook From(CharacterLook look)
        {
            if (look == null || look.Get("hair_two_tone") != 1) return default;
            int style = look.Get("hair_tone_style");
            int c2 = look.Get("hair_color_2", ColorCode.FreeValue(HairToneTuning.DefaultColour2));
            return new HairToneLook(true,
                Enum.IsDefined(typeof(HairToneStyle), style) ? (HairToneStyle)style : HairToneStyle.Tips,
                ColorCode.IsFree(c2) ? ColorCode.RgbOfFree(c2) : HairToneTuning.DefaultColour2,
                Percent(look.Get("hair_tone_start", HairToneTuning.DefaultStart)),
                Percent(look.Get("hair_tone_soft", HairToneTuning.DefaultSoft)),
                Percent(look.Get("hair_tone_streaks", HairToneTuning.DefaultStreaks)));
        }

        static float Percent(int v) => Math.Clamp(v, 0, 100) / 100f;
    }

    public static class HairTone
    {
        // How much of the second colour a hair point takes (0..1): which strands (StrandMask, per vertex on the CPU)
        // times where along them (Ramp, per pixel in AnimeToon.shader HairToneRamp).
        public static float Mix(in HairToneLook look, float along, float strandHash, int zone) =>
            StrandMask(look, strandHash, zone) * Ramp(look, along);

        public static float StrandMask(in HairToneLook look, float strandHash, int zone)
        {
            if (!look.On) return 0f;
            switch (look.Style)
            {
                case HairToneStyle.Streaks: return strandHash < look.Streaks ? 1f : 0f;
                case HairToneStyle.BackAndTails: return zone == HairToneTuning.ZoneBack || zone == HairToneTuning.ZoneLocks ? 1f : 0f;
                case HairToneStyle.Bangs: return zone == HairToneTuning.ZoneBangs ? 1f : 0f;
                default: return 1f;
            }
        }

        public static float Ramp(in HairToneLook look, float along)
        {
            float soft = look.Soft * HairToneTuning.SoftSpan;
            switch (look.Style)
            {
                case HairToneStyle.Tips: return SmoothStep(look.Start - soft, look.Start + soft, along);
                case HairToneStyle.Roots: return 1f - SmoothStep(look.Start - soft, look.Start + soft, along);
                case HairToneStyle.BackAndTails: return SmoothStep(0f, soft * 2f, along); // soft entry from the root
                default: return 1f;
            }
        }

        // A stable 0..1 hash of a strand's index (the same strands are streaks every time).
        public static float StrandHash(int strand)
        {
            uint h = (uint)strand * 2654435761u;
            h ^= h >> 16;
            return (h & 0xFFFF) / 65536f;
        }

        // HLSL smoothstep, with a hard step when both edges meet (Difuminado 0).
        public static float SmoothStep(float e0, float e1, float x)
        {
            if (e1 - e0 < 1e-4f) return x >= e0 ? 1f : 0f;
            float t = Math.Clamp((x - e0) / (e1 - e0), 0f, 1f);
            return t * t * (3f - 2f * t);
        }
    }
}
