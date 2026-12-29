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

        // Who knocks is the guild's own adventurer when there is no Boss: what counts is how the owner gets on with him.
        public static int Regard(Guild guild, Adventurer owner)
        {
            if (owner == null || guild?.PlayerAdventurer == null) return Regard(owner);
            int affinity = guild.RelationWithPlayer(owner);
            return affinity >= Guild.FriendAffinity ? FriendRegard : affinity <= Guild.RivalAffinity ? RivalRegard : 0;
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
            Feeling? feeling = k switch
            {
                KnockAnswer.Welcome or KnockAnswer.Neutral or KnockAnswer.SleepyOpen => Feeling.Affection,
                KnockAnswer.Refused or KnockAnswer.SleepyRefused or KnockAnswer.AlreadyTalked => Feeling.Grudge,
                _ => null,
            };
            // The same memory each time, with how the last visit went.
            if (feeling is Feeling f) owner.Memories.Add(MemoryKind.BossVisit, Memory.BossId, place, day, f, VisitWeight).Feeling = f;
        }
    }
}
