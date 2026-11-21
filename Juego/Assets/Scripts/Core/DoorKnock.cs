namespace AdventurersGuild.Core
{
    public enum KnockAnswer
    {
        NoKnock,
        Nobody,
        Welcome,
        Neutral,
        AlreadyTalked,
        Refused,
        SleepyOpen,
        SleepyRefused
    }

    public static class DoorKnock
    {
        public const int GrudgeRegard = 5;
        public const int FriendRegard = 10;
        public const int RivalRegard = -10;
        public const double AnswerDelay = 2.0;
        public const int VisitWeight = 1;

        public static int Regard(Adventurer a)
        {
            if (a == null) return 0;
            int sum = 0;
            if (a.Memories != null)
            {
                foreach (var m in a.Memories.WithBoss())
                {
                    switch (m.Feeling)
                    {
                        case Feeling.Pride:
                        case Feeling.Affection:
                        case Feeling.Joy:
                            sum += m.Weight;
                            break;
                        case Feeling.Grudge:
                        case Feeling.Fear:
                        case Feeling.Shame:
                            sum -= m.Weight;
                            break;
                    }
                }
            }
            return sum - a.Grudges * GrudgeRegard;
        }

        public static KnockAnswer Answer(Home home, bool ownerAround, bool asleep, int regard, bool knockedToday)
        {
            if (home == null || home.Owner == null || home.ForSale) return KnockAnswer.NoKnock;
            if (!ownerAround) return KnockAnswer.Nobody;
            if (asleep) return regard >= FriendRegard ? KnockAnswer.SleepyOpen : KnockAnswer.SleepyRefused;
            if (regard >= FriendRegard) return KnockAnswer.Welcome;
            if (regard <= RivalRegard) return KnockAnswer.Refused;
            return knockedToday ? KnockAnswer.AlreadyTalked : KnockAnswer.Neutral;
        }

        public static bool Opens(KnockAnswer k) =>
            k == KnockAnswer.NoKnock || k == KnockAnswer.Welcome || k == KnockAnswer.Neutral || k == KnockAnswer.SleepyOpen;

        public static void RememberVisit(Adventurer owner, KnockAnswer k, int day, string place)
        {
            if (owner?.Memories == null) return;
            switch (k)
            {
                case KnockAnswer.Welcome:
                case KnockAnswer.Neutral:
                case KnockAnswer.SleepyOpen:
                    owner.Memories.Add(MemoryKind.BossVisit, Memory.BossId, place, day, Feeling.Affection, VisitWeight);
                    break;
                case KnockAnswer.Refused:
                case KnockAnswer.SleepyRefused:
                case KnockAnswer.AlreadyTalked:
                    owner.Memories.Add(MemoryKind.BossVisit, Memory.BossId, place, day, Feeling.Grudge, VisitWeight);
                    break;
            }
        }
    }
}
