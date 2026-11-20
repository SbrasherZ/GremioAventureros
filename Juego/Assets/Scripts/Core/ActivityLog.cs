using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public enum LogTab { Adventures, Needs, Social, Deaths, Sales, Town }

    public readonly struct LogEntry
    {
        public readonly LogTab Tab;
        public readonly int Day;
        public readonly double Hour;
        public readonly string Actor;
        public readonly string Text;

        public LogEntry(LogTab tab, int day, double hour, string actor, string text)
        {
            Tab = tab;
            Day = day;
            Hour = hour;
            Actor = actor;
            Text = text;
        }
    }

    // Ring-capped per-tab activity history for the guild UI; not persisted in save files.
    public class ActivityLog
    {
        public const int MaxEntriesPerTab = 300;

        static readonly int TabCount = Enum.GetValues(typeof(LogTab)).Length;
        readonly List<LogEntry>[] tabs;

        public ActivityLog()
        {
            tabs = new List<LogEntry>[TabCount];
            for (int i = 0; i < TabCount; i++) tabs[i] = new List<LogEntry>();
        }

        public void Add(LogTab tab, int day, double hour, string actor, string text)
        {
            var list = tabs[(int)tab];
            if (list.Count >= MaxEntriesPerTab) list.RemoveAt(0);
            list.Add(new LogEntry(tab, day, hour, actor, text));
        }

        public int Count(LogTab tab) => tabs[(int)tab].Count;

        // Returns entries for the given tab newest first, optionally filtered to one actor name.
        public List<LogEntry> Entries(LogTab tab, string actor = null)
        {
            var list = tabs[(int)tab];
            var result = new List<LogEntry>(list.Count);
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var entry = list[i];
                if (actor == null || string.Equals(entry.Actor, actor, StringComparison.Ordinal))
                    result.Add(entry);
            }
            return result;
        }

        public void Clear()
        {
            for (int i = 0; i < TabCount; i++) tabs[i].Clear();
        }
    }
}
