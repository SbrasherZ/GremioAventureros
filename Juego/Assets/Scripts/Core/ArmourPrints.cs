namespace AdventurersGuild.Core
{
    /// <summary>
    /// The thread print on Rare-and-up cloth (DECISIONES 2026-12-08, estampados y Tinte Mágico): its motif and thread colour come
    /// from the piece's seed, so each crafted or found piece has its own. The Tinte Mágico (to design) will override the colour.
    /// </summary>
    public static class ArmourPrints
    {
        public const Rarity MinRarity = Rarity.Rare;

        // Mask names under Resources/Armaduras/texturas/estampado_<motif>_mask (herramientas/estampados.py, same order).
        public static readonly string[] Motifs = { "rombos", "enredadera", "estrellas" };

        // Thread colours, 0xRRGGBB: gold, silver, copper, crimson, ivory, emerald, sapphire.
        public static readonly uint[] Threads = { 0xCDA04E, 0xC8C8D2, 0xB87346, 0xAA1E2D, 0xEBE1C8, 0x288C5A, 0x3250AA };

        public static bool Has(GearItem piece) =>
            piece != null && piece.Kind == GearKind.Armour && piece.Weight == Armour.Cloth && piece.Rarity >= MinRarity;

        // Seed bits apart from the model variant (seed % 8), so the same cut comes in every motif and colour.
        public static int Motif(int seed) => (int)(Mix(seed) % (uint)Motifs.Length);
        public static uint Thread(int seed) => Threads[(Mix(seed) >> 8) % (uint)Threads.Length];

        static uint Mix(int seed)
        {
            unchecked
            {
                uint h = (uint)seed * 0x9E3779B1u;
                h = (h ^ (h >> 16)) * 0x45d9f3b;
                h = (h ^ (h >> 16)) * 0x45d9f3b;
                return h ^ (h >> 16);
            }
        }
    }
}
