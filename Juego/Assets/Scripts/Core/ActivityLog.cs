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
            list.Add(new LogEntry(tab, day, hour, actor, SpanishText.Polish(text)));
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

        // Replaces every occurrence of oldName in actor fields and as a whole word in entry texts across all tabs.
        public void ReplaceName(string oldName, string newName)
        {
            if (string.IsNullOrEmpty(oldName) || string.IsNullOrEmpty(newName) || oldName == newName) return;
            for (int t = 0; t < TabCount; t++)
            {
                var list = tabs[t];
                for (int i = 0; i < list.Count; i++)
                {
                    var e = list[i];
                    string actor = string.Equals(e.Actor, oldName, StringComparison.Ordinal) ? newName : e.Actor;
                    string text = ReplaceWholeWord(e.Text, oldName, newName);
                    if (!ReferenceEquals(actor, e.Actor) || !ReferenceEquals(text, e.Text))
                        list[i] = new LogEntry(e.Tab, e.Day, e.Hour, actor, text);
                }
            }
        }

        // Replaces oldName with newName only when not embedded inside a longer word (letters, digits or underscore).
        public static string ReplaceWholeWord(string text, string oldName, string newName)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(oldName) || newName == null || oldName == newName)
                return text;
            int first = text.IndexOf(oldName, StringComparison.Ordinal);
            if (first < 0) return text;

            bool oldStartsWord = IsWordChar(oldName[0]);
            bool oldEndsWord = IsWordChar(oldName[oldName.Length - 1]);
            System.Text.StringBuilder sb = null;
            int copyFrom = 0;
            int pos = first;
            while (pos >= 0)
            {
                int end = pos + oldName.Length;
                bool leftOk = !oldStartsWord || pos == 0 || !IsWordChar(text[pos - 1]);
                bool rightOk = !oldEndsWord || end == text.Length || !IsWordChar(text[end]);
                if (leftOk && rightOk)
                {
                    sb ??= new System.Text.StringBuilder(text.Length);
                    sb.Append(text, copyFrom, pos - copyFrom);
                    sb.Append(newName);
                    copyFrom = end;
                    pos = end < text.Length ? text.IndexOf(oldName, end, StringComparison.Ordinal) : -1;
                }
                else
                {
                    pos = pos + 1 < text.Length ? text.IndexOf(oldName, pos + 1, StringComparison.Ordinal) : -1;
                }
            }
            if (sb == null) return text;
            sb.Append(text, copyFrom, text.Length - copyFrom);
            return sb.ToString();
        }

        public static bool ContainsWholeWord(string text, string word)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(word)) return false;
            bool startsWord = IsWordChar(word[0]);
            bool endsWord = IsWordChar(word[word.Length - 1]);
            int pos = text.IndexOf(word, StringComparison.Ordinal);
            while (pos >= 0)
            {
                int end = pos + word.Length;
                bool leftOk = !startsWord || pos == 0 || !IsWordChar(text[pos - 1]);
                bool rightOk = !endsWord || end == text.Length || !IsWordChar(text[end]);
                if (leftOk && rightOk) return true;
                pos = pos + 1 < text.Length ? text.IndexOf(word, pos + 1, StringComparison.Ordinal) : -1;
            }
            return false;
        }

        static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '_';
    }
}
