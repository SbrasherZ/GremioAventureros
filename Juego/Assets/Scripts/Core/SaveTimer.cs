namespace AdventurersGuild.Core
{
    // Groups the saves that the town asks for on its own (a group back, a house bought, a viewer's command) into one:
    // writing the guild takes longer the bigger it is, and several could fall in the same second.
    public sealed class SaveTimer
    {
        public const double Delay = 2.0; // real seconds: the most a request waits, and so the most a crash can lose

        double dueAt = double.PositiveInfinity;
        public bool Pending => !double.IsPositiveInfinity(dueAt);

        // A later request does not push back the one already waiting.
        public void Ask(double now) { if (!Pending) dueAt = now + Delay; }
        public bool Due(double now) => now >= dueAt;
        public void Written() => dueAt = double.PositiveInfinity;
    }
}
