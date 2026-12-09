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

        // The elven archer's motifs, all nature (author, 2026-12-09: "if it's elven cloth, look for things related to them, nature, not random
        // logos"): vine, scattered leaves, fern fronds, blossoming branch. Same mask folder; the witch keeps Motifs.
        public static readonly string[] ElvenMotifs = { "enredadera", "hojas", "helecho", "flores" };

        // Thread colours, 0xRRGGBB: gold, silver, copper, crimson, ivory, emerald, sapphire.
        public static readonly uint[] Threads = { 0xCDA04E, 0xC8C8D2, 0xB87346, 0xAA1E2D, 0xEBE1C8, 0x288C5A, 0x3250AA };

        public static bool Has(GearItem piece) =>
            piece != null && piece.Kind == GearKind.Armour && piece.Weight == Armour.Cloth && piece.Rarity >= MinRarity;

        // Seed bits apart from the model variant (seed % 8), so the same cut comes in every motif and colour.
        public static int Motif(int seed) => (int)(Mix(seed) % (uint)Motifs.Length);
        public static int ElvenMotif(int seed) => (int)(Mix(seed) % (uint)ElvenMotifs.Length);
        // One of count options from seed bits apart from the motif's and the thread's (the elven archer's print zones).
        public static int Choice(int seed, int count) => (int)((Mix(seed) >> 16) % (uint)count);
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
