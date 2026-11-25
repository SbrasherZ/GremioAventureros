using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    // Faces (author, 2026-11-25): a resting face each character keeps (the player picks it in the creator and in Expresividad,
    // an NPC gets it from their personality traits) and short facial gestures for role play that ease back to it.
    // Both are mixes of the VRoid face keys every body already has (Fcl_BRW_*, Fcl_EYE_*, Fcl_MTH_*, Blink), weights 0..100.
    public static class FaceMoods
    {
        public const string LookId = "face_mood"; // CharacterLook value: index into Moods; missing = Neutral

        public readonly struct Face
        {
            public readonly string Id;
            public readonly (string Key, float Weight)[] Keys;
            public Face(string id, params (string, float)[] keys) { Id = id; Keys = keys; }
        }

        public static readonly Face[] Moods =
        {
            new Face("neutral"),
            new Face("happy", ("Fcl_MTH_Fun", 45), ("Fcl_EYE_Joy", 15), ("Fcl_BRW_Joy", 35)),
            new Face("serious", ("Fcl_BRW_Angry", 22), ("Fcl_MTH_Down", 35)),
            new Face("stern", ("Fcl_BRW_Angry", 75), ("Fcl_EYE_Angry", 35), ("Fcl_MTH_Angry", 25)),
            new Face("shy", ("Fcl_BRW_Sorrow", 45), ("Fcl_EYE_Sorrow", 15), ("Fcl_MTH_Sorrow", 15)),
            new Face("sad", ("Fcl_BRW_Sorrow", 85), ("Fcl_EYE_Sorrow", 50), ("Fcl_MTH_Sorrow", 50)),
            new Face("poker", ("Fcl_MTH_Neutral", 100), ("Blink", 18)),
            new Face("bored", ("Blink", 42), ("Fcl_BRW_Sorrow", 20), ("Fcl_MTH_Neutral", 50)),
            new Face("smug", ("Fcl_BRW_Angry", 15), ("Fcl_MTH_Fun", 35), ("Fcl_EYE_Joy", 10)),
        };

        public static readonly Face[] Gestures =
        {
            new Face("laugh", ("Fcl_MTH_Joy", 100), ("Fcl_EYE_Joy", 100), ("Fcl_BRW_Joy", 100)), // VRoid MTH_Joy opens the mouth
            new Face("smile", ("Fcl_MTH_Fun", 90), ("Fcl_EYE_Joy", 45), ("Fcl_BRW_Joy", 50)),
            new Face("sorrow", ("Fcl_MTH_Sorrow", 90), ("Fcl_EYE_Sorrow", 80), ("Fcl_BRW_Sorrow", 100)),
            new Face("surprise", ("Fcl_MTH_Surprised", 100), ("Fcl_EYE_Surprised", 100), ("Fcl_BRW_Surprised", 100)),
            new Face("anger", ("Fcl_MTH_Angry", 90), ("Fcl_EYE_Angry", 80), ("Fcl_BRW_Angry", 100)),
            new Face("wink", ("Fcl_EYE_Joy_R", 100), ("Fcl_MTH_Fun", 45), ("Fcl_BRW_Joy", 40)),
            new Face("pout", ("Fcl_MTH_Angry", 45), ("Fcl_MTH_Up", 40), ("Fcl_BRW_Sorrow", 40)),
        };

        // A gesture eases in, holds and eases back to the resting face (seconds).
        public const float GestureIn = 0.25f;
        public const float GestureHold = 2.2f;
        public const float GestureOut = 0.45f;
        public const float GestureLength = GestureIn + GestureHold + GestureOut;

        // Weight of a gesture at time t since it started: 0..1.
        public static float GestureEnvelope(float t)
        {
            if (t <= 0f || t >= GestureLength) return 0f;
            if (t < GestureIn) return t / GestureIn;
            if (t < GestureIn + GestureHold) return 1f;
            return 1f - (t - GestureIn - GestureHold) / GestureOut;
        }

        public static int ValidMood(int index) => index >= 0 && index < Moods.Length ? index : 0;

        // NPC: Neutral is the most common; each trait that fits a face adds to it (same weights as IdleStances).
        public const int NeutralWeight = 4;
        public const int MoodWeight = 1;
        public const int TraitBonus = 3;

        static readonly Dictionary<string, string> ByTrait = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["optimist"] = "happy", ["lucky"] = "happy",
            ["loyal"] = "serious", ["protector"] = "serious",
            ["spiteful"] = "stern", ["reckless"] = "stern",
            ["loner"] = "poker",
            ["coward"] = "shy",
            ["doomsayer"] = "sad", ["nostalgic"] = "sad",
            ["lazy"] = "bored", ["glutton"] = "bored",
            ["proud"] = "smug", ["braggart"] = "smug", ["greedy"] = "smug", ["knowitall"] = "smug",
        };

        public static int Pick(IReadOnlyList<string> traitIds, int seed)
        {
            var weights = new int[Moods.Length];
            for (int i = 0; i < Moods.Length; i++) weights[i] = i == 0 ? NeutralWeight : MoodWeight;
            if (traitIds != null)
                foreach (var id in traitIds)
                    if (id != null && ByTrait.TryGetValue(id, out var mood)) weights[IndexOf(mood)] += TraitBonus;

            int total = 0;
            foreach (var w in weights) total += w;
            int roll = new Random(seed).Next(total);
            for (int i = 0; i < weights.Length; i++)
            {
                roll -= weights[i];
                if (roll < 0) return i;
            }
            return 0;
        }

        public static int IndexOf(string id)
        {
            for (int i = 0; i < Moods.Length; i++) if (Moods[i].Id == id) return i;
            return 0;
        }
    }
}
