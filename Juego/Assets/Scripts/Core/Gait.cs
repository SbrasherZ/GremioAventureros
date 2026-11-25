using System;

namespace AdventurersGuild.Core
{
    // The three paces (DISENO «Andar: tres pasos, como en Skyrim», 2026-11-25): walk (Z toggles it, the same speed for everyone),
    // the standard trot (W, the character's own speed) and the run (Shift, spends stamina).
    public enum Gait { Walk, Trot, Run }

    public static class GaitTuning
    {
        public const float WalkSpeed = 1.4f;      // m/s, everyone
        public const float StandardSpeed = 4.4f;  // m/s: the trot before the character's factors (sheet, Hábito de Hierro, states)
        public const float FarMetres = 25f;       // an NPC trots to a destination farther than this, walks otherwise
        public const float WalkReadsUpTo = 1.75f; // m/s: a figure whose mover names no pace walks up to this (1.25 × WalkSpeed), trots above
    }

    public static class GaitRules
    {
        // Guild and town NPCs: walk by default, trot to a far destination. They run only fleeing on a mission (the arena's Flee).
        public static Gait Npc(float remainingMetres) => remainingMetres > GaitTuning.FarMetres ? Gait.Trot : Gait.Walk;

        // Walking caps the character's standard speed: slowing effects still slow it, nothing hurries it.
        public static float Speed(Gait gait, float standardSpeed, float runFactor) => gait switch
        {
            Gait.Walk => Math.Min(standardSpeed, GaitTuning.WalkSpeed),
            Gait.Run => standardSpeed * runFactor,
            _ => standardSpeed,
        };

        // The pace a figure shows when its mover does not say: walking speeds walk, faster ones trot; only the mover knows a run.
        public static Gait FromSpeed(float speed) => speed <= GaitTuning.WalkReadsUpTo ? Gait.Walk : Gait.Trot;
    }
}
