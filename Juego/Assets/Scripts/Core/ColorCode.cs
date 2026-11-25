using System;

namespace AdventurersGuild.Core
{
    // Free colours for anything dyed (crafted cloth, hair in the creator): #RRGGBB codes, HSV <-> RGB,
    // and how a creator value tells a palette index from a free colour. Channels are 0..1 floats; rgb is packed 0xRRGGBB.
    public static class ColorCode
    {
        // Creator values (CharacterLook ints) below this are palette indices; at or above, a free colour 0xRRGGBB plus this flag.
        // Palettes are short, so old saves (indices) keep loading with no version bump.
        public const int FreeColourFlag = 1 << 24;

        public static bool IsFree(int lookValue) => lookValue >= FreeColourFlag;
        public static int FreeValue(uint rgb) => FreeColourFlag | (int)(rgb & 0xFFFFFF);
        public static uint RgbOfFree(int lookValue) => (uint)lookValue & 0xFFFFFF;

        public static string ToHex(uint rgb) => "#" + (rgb & 0xFFFFFF).ToString("X6");

        // Accepts "#RRGGBB", "RRGGBB" and the short "#RGB"; spaces around are ignored.
        public static bool TryParseHex(string text, out uint rgb)
        {
            rgb = 0;
            if (text == null) return false;
            string t = text.Trim();
            if (t.StartsWith("#")) t = t.Substring(1);
            if (t.Length == 3) t = new string(new[] { t[0], t[0], t[1], t[1], t[2], t[2] });
            if (t.Length != 6) return false;
            foreach (char c in t)
                if (!Uri.IsHexDigit(c)) return false;
            rgb = Convert.ToUInt32(t, 16);
            return true;
        }

        public static uint Pack(float r, float g, float b) => (Byte(r) << 16) | (Byte(g) << 8) | Byte(b);

        public static (float r, float g, float b) Unpack(uint rgb) =>
            (((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);

        static uint Byte(float v) => (uint)Math.Round(Math.Clamp(v, 0f, 1f) * 255f);

        // h, s, v in 0..1 (h wraps).
        public static (float r, float g, float b) HsvToRgb(float h, float s, float v)
        {
            h = h - (float)Math.Floor(h);
            float F(int n)
            {
                float k = (n + h * 6f) % 6f;
                return v - v * s * Math.Max(0f, Math.Min(Math.Min(k, 4f - k), 1f));
            }
            return (F(5), F(3), F(1));
        }

        // Grey has no hue (h = 0); black has no saturation either (s = 0).
        public static (float h, float s, float v) RgbToHsv(float r, float g, float b)
        {
            float max = Math.Max(r, Math.Max(g, b));
            float min = Math.Min(r, Math.Min(g, b));
            float d = max - min;
            float h = 0f;
            if (d > 0f)
            {
                if (max == r) h = (g - b) / d % 6f;
                else if (max == g) h = (b - r) / d + 2f;
                else h = (r - g) / d + 4f;
                h /= 6f;
                if (h < 0f) h += 1f;
            }
            return (h, max > 0f ? d / max : 0f, max);
        }
    }
}
