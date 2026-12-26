using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public static class StreamTuning
    {
        public const int HypeMax = 100;
        public const int HypePerCheer = 15;
        public const float HypeBuffSeconds = 30f;
        public const float HypeXpBonus = 0.10f;
        public const float HypeRegenBonus = 0.15f;
        public const float CheerCooldownSeconds = 12f;
        public const float PollDurationSeconds = 60f;
    }

    public sealed class StreamHypeState
    {
        public int Value { get; private set; }
        public float BuffSecondsLeft { get; private set; }
        public bool BlessingActive => BuffSecondsLeft > 0f;
        public float Share => Math.Clamp(Value / (float)StreamTuning.HypeMax, 0f, 1f);
        readonly Dictionary<string, double> lastCheer = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);

        // Returns true if this cheer triggered the full Community Blessing buff.
        public bool Cheer(string userId, double nowSeconds, int amount = StreamTuning.HypePerCheer)
        {
            if (string.IsNullOrEmpty(userId)) return false;
            if (lastCheer.TryGetValue(userId, out double prev) && nowSeconds - prev < StreamTuning.CheerCooldownSeconds)
                return false;
            lastCheer[userId] = nowSeconds;
            Value = Math.Min(StreamTuning.HypeMax, Value + Math.Max(1, amount));
            if (Value >= StreamTuning.HypeMax)
            {
                Value = 0;
                BuffSecondsLeft = StreamTuning.HypeBuffSeconds;
                return true;
            }
            return false;
        }

        public void Tick(float dt)
        {
            if (dt > 0f && BuffSecondsLeft > 0f)
                BuffSecondsLeft = Math.Max(0f, BuffSecondsLeft - dt);
        }

        public void Reset()
        {
            Value = 0;
            BuffSecondsLeft = 0f;
            lastCheer.Clear();
        }
    }

    public sealed class StreamPollState
    {
        public string Question { get; private set; }
        public string[] Options { get; private set; } = Array.Empty<string>();
        public int[] Counts { get; private set; } = Array.Empty<int>();
        public float SecondsLeft { get; private set; }
        public bool Active => SecondsLeft > 0f && Options.Length > 0;
        readonly Dictionary<string, int> votesByUser = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        public void Start(string question, string[] options, float durationSeconds = StreamTuning.PollDurationSeconds)
        {
            Question = question ?? "";
            Options = options ?? Array.Empty<string>();
            Counts = new int[Options.Length];
            votesByUser.Clear();
            SecondsLeft = Math.Max(1f, durationSeconds);
        }

        public bool Vote(string userId, int oneBasedOption)
        {
            if (!Active || string.IsNullOrEmpty(userId)) return false;
            int idx = oneBasedOption - 1;
            if (idx < 0 || idx >= Options.Length) return false;
            if (votesByUser.TryGetValue(userId, out int oldIdx))
            {
                if (oldIdx == idx) return true;
                Counts[oldIdx] = Math.Max(0, Counts[oldIdx] - 1);
            }
            votesByUser[userId] = idx;
            Counts[idx]++;
            return true;
        }

        public int TotalVotes
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < Counts.Length; i++) sum += Counts[i];
                return sum;
            }
        }

        public int WinningIndex()
        {
            int best = 0;
            for (int i = 1; i < Counts.Length; i++)
                if (Counts[i] > Counts[best]) best = i;
            return best;
        }

        // Returns the winning option text when the poll expires this tick, else null.
        public string Tick(float dt)
        {
            if (!Active || dt <= 0f) return null;
            SecondsLeft -= dt;
            if (SecondsLeft > 0f) return null;
            SecondsLeft = 0f;
            return Options.Length > 0 ? Options[WinningIndex()] : null;
        }
    }

    public readonly struct ViewerDuelResult
    {
        public readonly Adventurer Winner;
        public readonly Adventurer Loser;
        public readonly int Rounds;
        public readonly bool CloseFinish;

        public ViewerDuelResult(Adventurer winner, Adventurer loser, int rounds, bool closeFinish)
        {
            Winner = winner;
            Loser = loser;
            Rounds = rounds;
            CloseFinish = closeFinish;
        }
    }

    public static class ViewerDuelRules
    {
        public static ViewerDuelResult Resolve(Adventurer a, Adventurer b, Random rng)
        {
            double scoreA = PowerOf(a) * (0.82 + (rng?.NextDouble() ?? 0.5) * 0.36);
            double scoreB = PowerOf(b) * (0.82 + (rng?.NextDouble() ?? 0.5) * 0.36);
            double gap = Math.Abs(scoreA - scoreB) / Math.Max(1.0, Math.Max(scoreA, scoreB));
            bool aWins = scoreA >= scoreB;
            int rounds = 3 + (rng?.Next(5) ?? 2);
            return new ViewerDuelResult(aWins ? a : b, aWins ? b : a, rounds, gap < 0.12);
        }

        static double PowerOf(Adventurer a) =>
            a == null ? 1.0 : a.Level * 3.0 + (int)a.Rank * 10.0 + a.Gear * 4.0;
    }
}
